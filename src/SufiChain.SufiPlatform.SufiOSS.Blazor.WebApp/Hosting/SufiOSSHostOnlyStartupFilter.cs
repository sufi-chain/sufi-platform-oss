using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiOSS.Hosting;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

/// <summary>
/// Rejects tenant onboarding and tenant-switch requests before later middleware can handle them.
/// </summary>
public sealed class SufiOSSHostOnlyStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (SufiOSSHostOnly.IsBlockedPath(context.Request.Path.Value))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                await nextMiddleware(context);
            });

            next(app);
        };
    }
}
