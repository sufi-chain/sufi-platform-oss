using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class SufiRunApiMachineAuth
{
    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var secret = context.Request.Headers["X-SufiRun-Secret"].ToString();
        if (string.IsNullOrWhiteSpace(secret))
        {
            await next(context);
            return;
        }

        if (!LoopbackGuard.IsLoopback(context.Connection.RemoteIpAddress))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "Sufi Run API calls accept loopback only." });
            return;
        }

        var secrets = context.RequestServices.GetRequiredService<GatewaySecretStore>();
        if (!secrets.Matches(secret))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "The gateway secret is missing or wrong." });
            return;
        }

        var email = context.Request.Headers["X-SufiRun-Email"].ToString();
        var phone = context.Request.Headers["X-SufiRun-Phone"].ToString();
        var directory = context.RequestServices.GetRequiredService<GatewayIdentityDirectory>();
        var user = await directory.FindByEmailAndPhoneAsync(email, phone);
        if (user is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "No local user matches that email and mobile phone." });
            return;
        }

        var write = IsWrite(context.Request.Method);
        var ledger = context.RequestServices.GetRequiredService<GatewayLedger>();
        ledger.EnsureCreated();
        if (write && ledger.IsPaused)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { error = "The shop write ledger is paused after an audit failure." });
            return;
        }

        var impersonator = context.RequestServices.GetRequiredService<GatewayUserImpersonator>();
        using (await impersonator.ChangeAsync(user.Id, context))
        {
            if (!write)
            {
                await next(context);
                return;
            }

            var key = await IdempotencyKeyAsync(context);
            var cached = ledger.FindIdempotentResult(key);
            if (cached is not null)
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(cached);
                return;
            }

            var originalBody = context.Response.Body;
            await using var buffer = new MemoryStream();
            context.Response.Body = buffer;
            try
            {
                await next(context);
                buffer.Position = 0;
                var resultJson = await new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true).ReadToEndAsync();
                if (context.Response.StatusCode is >= 200 and < 300)
                {
                    try
                    {
                        ledger.Complete(
                            key,
                            $"{context.Request.Method} {context.Request.Path}",
                            email,
                            user.Id,
                            string.IsNullOrWhiteSpace(resultJson) ? "{}" : resultJson,
                            failAudit: false);
                    }
                    catch
                    {
                        var uow = context.RequestServices.GetService<IUnitOfWorkManager>()?.Current;
                        if (uow is not null) await uow.RollbackAsync();
                        context.Response.Body = originalBody;
                        context.Response.Clear();
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                        await context.Response.WriteAsJsonAsync(new { error = "The shop write was not applied because the audit failed." });
                        return;
                    }
                }

                context.Response.Body = originalBody;
                buffer.Position = 0;
                await buffer.CopyToAsync(originalBody);
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }
    }

    private static bool IsWrite(string method) =>
        HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static async Task<string> IdempotencyKeyAsync(HttpContext context)
    {
        var header = context.Request.Headers["X-SufiRun-Idempotency-Key"].ToString();
        if (!string.IsNullOrWhiteSpace(header)) return header.Trim();
        context.Request.EnableBuffering();
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;
        var raw = $"{context.Request.Method}:{context.Request.Path}:{body}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}
