using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class SufiBotApiMachineAuth
{
    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var secret = context.Request.Headers["X-SufiBot-Secret"].ToString();
        if (string.IsNullOrWhiteSpace(secret))
        {
            await next(context);
            return;
        }

        if (!LoopbackGuard.IsLoopback(context.Connection.RemoteIpAddress))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "SufiBot API calls accept loopback only." });
            return;
        }

        var secrets = context.RequestServices.GetRequiredService<GatewaySecretStore>();
        if (!secrets.Matches(secret))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "The gateway secret is missing or wrong." });
            return;
        }

        var email = context.Request.Headers["X-SufiBot-Email"].ToString();
        var phone = context.Request.Headers["X-SufiBot-Phone"].ToString();
        var directory = context.RequestServices.GetRequiredService<GatewayIdentityDirectory>();
        var user = await directory.FindByEmailAndPhoneAsync(email, phone);
        if (user is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "No local user matches that email and mobile phone." });
            return;
        }

        var impersonator = context.RequestServices.GetRequiredService<GatewayUserImpersonator>();
        using (await impersonator.ChangeAsync(user.Id, context))
        {
            await next(context);
        }
    }
}
