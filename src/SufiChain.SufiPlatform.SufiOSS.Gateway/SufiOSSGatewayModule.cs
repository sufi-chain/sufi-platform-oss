using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiCom.Chat;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

[DependsOn(
    typeof(AbpAspNetCoreMvcModule),
    typeof(HelpDeskApplicationModule),
    typeof(HelpDeskKnowledgeBaseApplicationModule),
    typeof(HelpDeskTicketingApplicationModule),
    typeof(SufiFileManagerApplicationModule),
    typeof(SufiComChatApplicationModule))]
public class SufiOSSGatewayModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<GatewaySecretStore>();
        context.Services.AddSingleton<IdentityLinkStore>();
        context.Services.AddSingleton<BrowserSignInTicketStore>();
        context.Services.AddSingleton<GatewayLedger>();
        context.Services.AddTransient<IGatewayBusinessActions, LiveGatewayBusinessActions>();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        app.ApplicationServices.GetRequiredService<GatewaySecretStore>().GetOrCreate();
        app.ApplicationServices.GetRequiredService<GatewayLedger>().EnsureCreated();
        app.Use(async (httpContext, next) =>
        {
            if (httpContext.Request.Path.StartsWithSegments(GatewayPaths.RoutePrefix))
            {
                var handler = httpContext.RequestServices.GetRequiredService<GatewayRequestHandler>();
                await handler.HandleAsync(httpContext);
                return;
            }

            await next(httpContext);
        });
    }
}
