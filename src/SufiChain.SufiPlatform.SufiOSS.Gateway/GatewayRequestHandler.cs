using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewayRequestHandler : ITransientDependency
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly GatewaySecretStore _secrets;
    private readonly IdentityLinkStore _links;
    private readonly GatewayLedger _ledger;
    private readonly IGatewayBusinessActions _business;
    private readonly GatewayUserImpersonator _impersonator;
    private readonly GatewayIdentityDirectory _directory;
    private readonly GatewayStaffAccess _staffAccess;
    private readonly BrowserSignInTicketStore _browserTickets;

    public GatewayRequestHandler(
        GatewaySecretStore secrets,
        IdentityLinkStore links,
        GatewayLedger ledger,
        IGatewayBusinessActions business,
        GatewayUserImpersonator impersonator,
        GatewayIdentityDirectory directory,
        GatewayStaffAccess staffAccess,
        BrowserSignInTicketStore browserTickets)
    {
        _secrets = secrets;
        _links = links;
        _ledger = ledger;
        _business = business;
        _impersonator = impersonator;
        _directory = directory;
        _staffAccess = staffAccess;
        _browserTickets = browserTickets;
    }

    public async Task HandleAsync(HttpContext context)
    {
        _ledger.EnsureCreated();
        if (!DirectLoopback.IsDirect(context))
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, new { error = "The gateway accepts loopback only." });
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        if (HttpMethods.IsGet(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/health", StringComparison.OrdinalIgnoreCase))
        {
            await WriteAsync(context, StatusCodes.Status200OK, new { status = "ok", paused = _ledger.IsPaused });
            return;
        }

        if (!_secrets.Matches(context.Request.Headers["X-SufiRun-Secret"]))
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, new { error = "The gateway secret is missing or wrong." });
            return;
        }

        try
        {
            if (await TryHandleMachineIdentityAsync(context, path))
            {
                return;
            }
        }
        catch (Exception ex)
        {
            await WriteAsync(context, StatusCodes.Status500InternalServerError, new { error = ex.Message });
            return;
        }

        if (HttpMethods.IsGet(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/proof/chat-sessions", StringComparison.OrdinalIgnoreCase))
        {
            var count = await _business.CountPlatformChatSessionsAsync(context.RequestAborted);
            await WriteAsync(context, StatusCodes.Status200OK, new { customerSessions = count, paused = _ledger.IsPaused });
            return;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/chat/contact-session", StringComparison.OrdinalIgnoreCase))
        {
            await HandleContactSessionAsync(context);
            return;
        }

        var email = context.Request.Headers["X-SufiRun-Email"].ToString();
        var phone = context.Request.Headers["X-SufiRun-Phone"].ToString();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, new { error = "The signed-in email and mobile phone are required." });
            return;
        }

        var localUser = await _directory.FindByEmailAndPhoneAsync(email, phone);
        if (localUser is null)
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, new { error = "This email and mobile phone have no local OSS user." });
            return;
        }

        var identity = string.IsNullOrWhiteSpace(context.Request.Headers["X-SufiRun-Identity"].ToString())
            ? GatewayContact.NormalizeEmail(email)
            : context.Request.Headers["X-SufiRun-Identity"].ToString();
        var localUserId = localUser.Id;

        var idempotencyKey = context.Request.Headers["X-SufiRun-Idempotency-Key"].ToString();
        if (string.IsNullOrWhiteSpace(idempotencyKey) && !path.EndsWith("/list-articles", StringComparison.OrdinalIgnoreCase))
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "An idempotency key is required." });
            return;
        }

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var cached = _ledger.FindIdempotentResult(idempotencyKey);
            if (cached is not null)
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(cached);
                return;
            }
        }

        var isPrivateRead = path.EndsWith("/list-articles", StringComparison.OrdinalIgnoreCase);
        var isChange = !isPrivateRead;
        if (_ledger.IsPaused && (isChange || isPrivateRead))
        {
            await WriteAsync(context, StatusCodes.Status503ServiceUnavailable, new { error = "Gateway changes and private reads are paused because audit cannot be written." });
            return;
        }

        using var _ = await _impersonator.ChangeAsync(localUserId, context);
        try
        {
            object result = path switch
            {
                var value when value.EndsWith("/save-file", StringComparison.OrdinalIgnoreCase)
                    => await SaveFileAsync(context, identity, localUserId, idempotencyKey),
                var value when value.EndsWith("/link-file", StringComparison.OrdinalIgnoreCase)
                    => await LinkFileAsync(context, identity, localUserId, idempotencyKey),
                var value when value.EndsWith("/unlink-file", StringComparison.OrdinalIgnoreCase)
                    => await UnlinkFileAsync(context, identity, localUserId, idempotencyKey),
                var value when value.EndsWith("/list-articles", StringComparison.OrdinalIgnoreCase)
                    => await ListArticlesAsync(context),
                var value when value.EndsWith("/prepare-reply", StringComparison.OrdinalIgnoreCase)
                    => await PrepareReplyAsync(context, identity, localUserId, idempotencyKey),
                _ => throw new InvalidOperationException("Unknown gateway tool.")
            };
            await WriteAsync(context, StatusCodes.Status200OK, result);
        }
        catch (InvalidOperationException ex) when (ex.Message == "Unknown gateway tool.")
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            await WriteAsync(context, StatusCodes.Status500InternalServerError, new { error = ex.Message, paused = _ledger.IsPaused });
        }
    }

    private async Task<SaveFileResult> SaveFileAsync(HttpContext context, string identity, Guid localUserId, string key)
    {
        var request = await ReadAsync<SaveFileRequest>(context) ?? throw new InvalidOperationException("Save file input is required.");
        MaybeCustomerSession(context, request);
        _ledger.SavePending(key, "save-file", JsonSerializer.Serialize(request));
        var saved = await _business.SaveFileAsync(request, context.RequestAborted);
        try
        {
            _ledger.Complete(key, "save-file", identity, localUserId, JsonSerializer.Serialize(saved), FailAudit(context));
            return saved;
        }
        catch
        {
            await _business.DeleteFileAsync(saved.FileId, context.RequestAborted);
            throw;
        }
    }

    private async Task<LinkFileResult> LinkFileAsync(HttpContext context, string identity, Guid localUserId, string key)
    {
        var request = await ReadAsync<LinkFileRequest>(context) ?? throw new InvalidOperationException("Link file input is required.");
        _ledger.SavePending(key, "link-file", JsonSerializer.Serialize(request));
        var linked = await _business.LinkFileAsync(request, context.RequestAborted);
        _ledger.Complete(key, "link-file", identity, localUserId, JsonSerializer.Serialize(linked), FailAudit(context));
        return linked;
    }

    private async Task<UnlinkFileResult> UnlinkFileAsync(HttpContext context, string identity, Guid localUserId, string key)
    {
        var request = await ReadAsync<UnlinkFileRequest>(context) ?? throw new InvalidOperationException("Unlink file input is required.");
        _ledger.SavePending(key, "unlink-file", JsonSerializer.Serialize(request));
        var unlinked = await _business.UnlinkFileAsync(request, context.RequestAborted);
        _ledger.Complete(key, "unlink-file", identity, localUserId, JsonSerializer.Serialize(unlinked), FailAudit(context));
        return unlinked;
    }

    private async Task<ListArticlesResult> ListArticlesAsync(HttpContext context)
    {
        var request = await ReadAsync<ListArticlesRequest>(context) ?? new ListArticlesRequest();
        return await _business.ListArticlesAsync(request, context.RequestAborted);
    }

    private async Task<PrepareReplyResult> PrepareReplyAsync(HttpContext context, string identity, Guid localUserId, string key)
    {
        var request = await ReadAsync<PrepareReplyRequest>(context) ?? throw new InvalidOperationException("Prepare reply input is required.");
        _ledger.SavePending(key, "prepare-reply", JsonSerializer.Serialize(request));
        var prepared = await _business.PrepareReplyAsync(request, context.RequestAborted);
        _ledger.Complete(key, "prepare-reply", identity, localUserId, JsonSerializer.Serialize(prepared), FailAudit(context));
        return prepared;
    }

    private async Task HandleContactSessionAsync(HttpContext context)
    {
        if (!_secrets.Matches(context.Request.Headers["X-SufiRun-Secret"]))
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, new { error = "The gateway secret is missing or wrong." });
            return;
        }

        var email = context.Request.Headers["X-SufiRun-Email"].ToString();
        var phone = context.Request.Headers["X-SufiRun-Phone"].ToString();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, new { error = "The signed-in email and mobile phone are required." });
            return;
        }

        var localUser = await _directory.FindByEmailAndPhoneAsync(email, phone);
        if (localUser is null)
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, new { error = "This email and mobile phone have no local OSS user." });
            return;
        }

        var request = await ReadAsync<ContactSessionRequest>(context);
        if (request is null || request.ContactId == Guid.Empty)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "A CRM contact id is required." });
            return;
        }

        using var _ = await _impersonator.ChangeAsync(localUser.Id, context);
        try
        {
            var result = await _business.FindOrCreateContactSessionAsync(request, context.RequestAborted);
            await WriteAsync(context, StatusCodes.Status200OK, result);
        }
        catch (Exception ex)
        {
            await WriteAsync(context, StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    private void MaybeCustomerSession(HttpContext context, SaveFileRequest request)
    {
        if (!string.Equals(context.Request.Headers["X-SufiRun-Customer-Channel"], "1", StringComparison.Ordinal))
        {
            return;
        }

        var contact = context.Request.Headers["X-SufiRun-Contact"].ToString();
        if (!string.IsNullOrWhiteSpace(contact))
        {
            _ledger.RememberCustomerSession(contact);
        }
    }

    private static bool FailAudit(HttpContext context)
    {
        return string.Equals(Environment.GetEnvironmentVariable("SUFIRUN_GATEWAY_ALLOW_PROOF"), "1", StringComparison.Ordinal)
            && string.Equals(context.Request.Headers["X-SufiRun-Fail-Audit"], "1", StringComparison.Ordinal);
    }

    private static async Task<T?> ReadAsync<T>(HttpContext context)
    {
        if (context.Request.ContentLength is 0 or null && !context.Request.HasJsonContentType())
        {
            return default;
        }

        return await JsonSerializer.DeserializeAsync<T>(context.Request.Body, JsonOptions);
    }

    private static async Task WriteAsync(HttpContext context, int status, object body)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(body));
    }

    private async Task<bool> TryHandleMachineIdentityAsync(HttpContext context, string path)
    {
        if (HttpMethods.IsGet(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/admin-password", StringComparison.OrdinalIgnoreCase))
        {
            var usesDefault = await _directory.AdminHasDefaultPasswordAsync();
            await WriteAsync(context, StatusCodes.Status200OK, new { defaultPassword = usesDefault });
            return true;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/admin-password", StringComparison.OrdinalIgnoreCase))
        {
            var change = await ReadAsync<AdminPasswordRequest>(context);
            if (change is null || string.IsNullOrWhiteSpace(change.Password))
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "A new admin password is required." });
                return true;
            }

            try
            {
                await _directory.SetAdminPasswordAsync(change.Password);
                await WriteAsync(context, StatusCodes.Status200OK, new { defaultPassword = false });
            }
            catch (InvalidOperationException ex)
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = ex.Message });
            }

            return true;
        }

        if (HttpMethods.IsGet(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/admin", StringComparison.OrdinalIgnoreCase))
        {
            var admin = await _directory.FindAdminAsync();
            if (admin is null)
            {
                await WriteAsync(context, StatusCodes.Status404NotFound, new { error = "The local OSS admin user was not created." });
                return true;
            }

            await WriteAsync(context, StatusCodes.Status200OK, UserBody(admin));
            return true;
        }

        if (HttpMethods.IsGet(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/user", StringComparison.OrdinalIgnoreCase))
        {
            var email = context.Request.Query["email"].ToString();
            var phone = context.Request.Query["phone"].ToString();
            var userName = context.Request.Query["userName"].ToString();
            GatewayLocalUser? user = null;
            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(phone))
            {
                user = await _directory.FindByEmailAndPhoneAsync(email, phone);
            }
            else if (!string.IsNullOrWhiteSpace(userName))
            {
                user = await _directory.FindByUserNameAsync(userName);
            }

            if (user is null)
            {
                await WriteAsync(context, StatusCodes.Status404NotFound, new { error = "That local OSS user was not found." });
                return true;
            }

            await WriteAsync(context, StatusCodes.Status200OK, UserBody(user));
            return true;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/users", StringComparison.OrdinalIgnoreCase))
        {
            var create = await ReadAsync<IdentityCreateRequest>(context);
            if (create is null
                || string.IsNullOrWhiteSpace(create.UserName)
                || string.IsNullOrWhiteSpace(create.Email)
                || string.IsNullOrWhiteSpace(create.PhoneNumber)
                || string.IsNullOrWhiteSpace(create.Password))
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "User name, email, mobile phone, and password are required." });
                return true;
            }

            try
            {
                var created = await _directory.CreateAsync(
                    create.UserName,
                    create.Email,
                    create.Password,
                    create.Name,
                    create.Surname,
                    create.PhoneNumber,
                    create.RoleNames ?? []);
                if ((create.RoleNames ?? []).Any(role =>
                        string.Equals(role, GatewayStaffAccess.SupervisorRoleName, StringComparison.OrdinalIgnoreCase)))
                {
                    await _staffAccess.GrantSupervisorProjectsAsync(context);
                }

                await WriteAsync(context, StatusCodes.Status200OK, UserBody(created));
            }
            catch (InvalidOperationException ex)
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = ex.Message });
            }

            return true;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/link", StringComparison.OrdinalIgnoreCase))
        {
            var link = await ReadAsync<IdentityLinkRequest>(context);
            if (link is null
                || string.IsNullOrWhiteSpace(link.Email)
                || string.IsNullOrWhiteSpace(link.PhoneNumber))
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "Email and mobile phone are required." });
                return true;
            }

            try
            {
                GatewayLocalUser? localUser;
                if (link.AsAdmin)
                {
                    localUser = await _directory.ClaimSeededAdminAsync(link.Email, link.PhoneNumber);
                }
                else
                {
                    localUser = await _directory.FindByEmailAndPhoneAsync(link.Email, link.PhoneNumber);
                    if (localUser is null && link.LocalUserId != Guid.Empty)
                    {
                        localUser = await _directory.FindByIdAsync(link.LocalUserId);
                    }
                    else if (localUser is null && !string.IsNullOrWhiteSpace(link.LocalUserName))
                    {
                        localUser = await _directory.FindByUserNameAsync(link.LocalUserName);
                    }

                    if (localUser is not null
                        && !GatewayContact.Matches(link.Email, link.PhoneNumber, localUser.Email, localUser.PhoneNumber))
                    {
                        localUser = null;
                    }
                }

                if (localUser is null)
                {
                    await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "No local OSS user matches that email and mobile phone." });
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(link.Identity))
                {
                    _links.Link(link.Identity, localUser.Id);
                }

                await WriteAsync(context, StatusCodes.Status200OK, UserBody(localUser, linked: true));
            }
            catch (InvalidOperationException ex)
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = ex.Message });
            }

            return true;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/browser-sign-in", StringComparison.OrdinalIgnoreCase))
        {
            var email = context.Request.Headers["X-SufiRun-Email"].ToString();
            var phone = context.Request.Headers["X-SufiRun-Phone"].ToString();
            var identity = context.Request.Headers["X-SufiRun-Identity"].ToString();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(identity))
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = "The signed-in identity, email, and mobile phone are required." });
                return true;
            }

            var localUser = await _directory.FindByEmailAndPhoneAsync(email, phone);
            var linkedUserId = _links.FindLocalUserId(identity);
            if (localUser is null || linkedUserId is null || linkedUserId.Value != localUser.Id)
            {
                await WriteAsync(context, StatusCodes.Status403Forbidden, new { error = "That sufichain.com identity is not linked to a local OSS user." });
                return true;
            }

            var requested = await ReadAsync<BrowserSignInRequest>(context);
            var returnUrl = BrowserSignInTicketStore.SafeReturnUrl(requested?.ReturnUrl);
            var ticket = _browserTickets.Issue(localUser.Id, returnUrl);
            await WriteAsync(context, StatusCodes.Status200OK, new { ticket, returnUrl });
            return true;
        }

        if (HttpMethods.IsPost(context.Request.Method) && path.Equals($"{GatewayPaths.RoutePrefix}/identity/staff-projects", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await _staffAccess.GrantSupervisorProjectsAsync(context);
                await WriteAsync(context, StatusCodes.Status200OK, new { granted = true });
            }
            catch (InvalidOperationException ex)
            {
                await WriteAsync(context, StatusCodes.Status400BadRequest, new { error = ex.Message });
            }

            return true;
        }

        return false;
    }

    private static object UserBody(GatewayLocalUser user, bool linked = false) => new
    {
        linked,
        userId = user.Id,
        userName = user.UserName,
        email = user.Email,
        phoneNumber = user.PhoneNumber
    };

    private sealed class IdentityLinkRequest
    {
        public string Identity { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public Guid LocalUserId { get; set; }
        public string? LocalUserName { get; set; }
        public bool AsAdmin { get; set; }
    }

    private sealed class BrowserSignInRequest
    {
        public string? ReturnUrl { get; set; }
    }

    private sealed class AdminPasswordRequest
    {
        public string Password { get; set; } = string.Empty;
    }

    private sealed class IdentityCreateRequest
    {
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Surname { get; set; }
        public List<string>? RoleNames { get; set; }
    }
}
