using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.Account.Blazor;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server;
using SufiChain.SufiPlatform.Branding;
using SufiChain.SufiPlatform.Branding.Blazor;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Calendar.Blazor.Public;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Dashboard;
using SufiChain.SufiPlatform.Dashboard.Blazor;
using SufiChain.SufiPlatform.Editions;
using SufiChain.SufiPlatform.Editions.Blazor;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Features.Blazor;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using SufiChain.SufiPlatform.FileManager.Blazor.Server;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Blazor;
using SufiChain.SufiPlatform.Identity.Blazor.Public;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.Localization.Blazor;
using SufiChain.SufiPlatform.Menus;
using SufiChain.SufiPlatform.Menus.Blazor;
using SufiChain.SufiPlatform.Menus.Blazor.Server;
using SufiChain.SufiPlatform.Permissions;
using SufiChain.SufiPlatform.Permissions.Identity;
using SufiChain.SufiPlatform.Permissions.OpenIddict;
using SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;
using SufiChain.SufiPlatform.SufiOSS.Hosting;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.Settings.Blazor;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Server;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.PaymentTransport;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Tags.Blazor;
using SufiChain.SufiPlatform.Tags.Blazor.Server;
using SufiChain.SufiPlatform.UI.Localization;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiPlatform.Users.Blazor.Public;
using SufiChain.SufiTheme.Blazor.Server;
using Volo.Abp;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiOSS;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpCachingStackExchangeRedisModule),
    typeof(SufiOSSApplicationModule),
    typeof(SufiAuthenticationServerModule),
    typeof(SufiAccountApplicationModule),
    typeof(SufiAccountHttpApiModule),
    typeof(SufiAccountBlazorModule),
    typeof(SufiIdentityApplicationModule),
    typeof(SufiIdentityHttpApiModule),
    typeof(SufiIdentityBlazorModule),
    typeof(SufiIdentityBlazorPublicModule),
    typeof(SufiUsersBlazorPublicModule),
    typeof(SufiLocalizationApplicationModule),
    typeof(SufiLocalizationHttpApiModule),
    typeof(SufiLocalizationBlazorModule),
    typeof(SufiEditionsApplicationModule),
    typeof(SufiEditionsHttpApiModule),
    typeof(SufiEditionsBlazorModule),
    typeof(SufiBrandingApplicationModule),
    typeof(SufiBrandingBlazorModule),
    typeof(SufiDashboardApplicationModule),
    typeof(SufiDashboardBlazorModule),
    typeof(SufiSettingsApplicationModule),
    typeof(SufiSettingsHttpApiModule),
    typeof(SufiSettingsBlazorModule),
    typeof(SufiPermissionsApplicationModule),
    typeof(SufiPermissionsHttpApiModule),
    typeof(SufiPermissionsDomainIdentityModule),
    typeof(SufiPermissionsDomainOpenIddictModule),
    typeof(SufiFeaturesApplicationModule),
    typeof(SufiFeaturesHttpApiModule),
    typeof(SufiFeaturesBlazorModule),
    typeof(SufiMenusApplicationModule),
    typeof(SufiMenusHttpApiModule),
    typeof(SufiMenusBlazorModule),
    typeof(SufiMenusBlazorServerModule),
    typeof(SufiTagsApplicationModule),
    typeof(SufiTagsHttpApiModule),
    typeof(SufiTagsBlazorModule),
    typeof(SufiTagsBlazorServerModule),
    typeof(SufiCaptchaModule),
    typeof(HelpDeskApplicationModule),
    typeof(HelpDeskBlazorModule),
    typeof(HelpDeskKnowledgeBaseApplicationModule),
    typeof(HelpDeskKnowledgeBaseHttpApiModule),
    typeof(HelpDeskKnowledgeBaseBlazorModule),
    typeof(HelpDeskKnowledgeBaseBlazorServerModule),
    typeof(SufiFormsApplicationModule),
    typeof(SufiComApplicationModule),
    typeof(SufiComForeignHostGatewayModule),
    typeof(SufiComBlazorPublicModule),
    typeof(SufiComChatBlazorPublicModule),
    typeof(SufiCMSApplicationModule),
    typeof(SufiCMSHttpApiModule),
    typeof(SufiCMSBlazorServerModule),
    typeof(SufiFileManagerApplicationModule),
    typeof(SufiFileManagerHttpApiModule),
    typeof(SufiFileManagerBlazorModule),
    typeof(SufiFileManagerBlazorPublicModule),
    typeof(SufiFileManagerBlazorServerModule),
    typeof(SufiFinanceApplicationModule),
    typeof(SufiFinanceHttpApiModule),
    typeof(SufiFinanceBlazorModule),
    typeof(SufiFinancePaymentsApplicationModule),
    typeof(SufiFinancePaymentsHttpApiModule),
    typeof(SufiFinancePaymentsBlazorModule),
    typeof(SufiFinancePaymentTransportBlazorModule),
    typeof(SufiFinanceWalletsApplicationModule),
    typeof(SufiFinanceWalletsHttpApiModule),
    typeof(SufiFinanceWalletsBlazorModule),
    typeof(SufiFinanceInvoicingApplicationModule),
    typeof(SufiFinanceInvoicingHttpApiModule),
    typeof(SufiFinanceInvoicingBlazorModule),
    typeof(SufiFinanceExchangeRatesApplicationModule),
    typeof(SufiFinanceExchangeRatesHttpApiModule),
    typeof(SufiFinanceExchangeRatesBlazorModule),
    typeof(SufiCRMApplicationModule),
    typeof(SufiCRMHttpApiModule),
    typeof(SufiCRMBlazorModule),
    typeof(SufiCRMContactsApplicationModule),
    typeof(SufiCRMContactsHttpApiModule),
    typeof(SufiCRMContactsBlazorModule),
    typeof(SufiCalendarApplicationModule),
    typeof(SufiCalendarHttpApiModule),
    typeof(SufiCalendarBlazorModule),
    typeof(SufiCalendarBlazorPublicModule),
    typeof(SufiShortLinksApplicationModule),
    typeof(SufiShortLinksHttpApiModule),
    typeof(SufiShortLinksBlazorModule),
    typeof(SufiShortLinksBlazorServerModule),
    typeof(SufiThemeBlazorServerModule))]
public class SufiOSSModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddRazorComponents()
            .AddInteractiveServerComponents();
        context.Services.Replace(ServiceDescriptor.Scoped<IPreferredLanguageService, SufiOSSPreferredLanguageService>());
        SufiOSSHostOnlyEnforcement.Apply(context);
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        SufiOSSHostOnlyEnforcement.Apply(context);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.Use(async (httpContext, next) =>
        {
            if (SufiOSSHostOnly.IsBlockedPath(httpContext.Request.Path.Value))
            {
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(httpContext);
        });
        app.UseAbpRequestLocalization();
        app.UseCorrelationId();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseUnitOfWork();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.UseConfiguredEndpoints(endpoints =>
        {
            var routerOptions = endpoints.ServiceProvider
                .GetRequiredService<IOptions<SufiRouterOptions>>()
                .Value;
            var assemblies = routerOptions.AdditionalAssemblies
                .Append(typeof(SufiAccountBlazorModule).Assembly)
                .Where(assembly => !SufiOSSHostOnly.IsTenantOnboardingAssembly(assembly.GetName().Name))
                .Distinct()
                .ToArray();
            endpoints.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode()
                .AddAdditionalAssemblies(assemblies);
        });
    }
}

[DependsOn(typeof(SufiOSSModule), typeof(SufiOSSEntityFrameworkCoreModule))]
public class SufiOSSEfHostModule : AbpModule
{
    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        SufiOSSHostOnlyEnforcement.Apply(context);
    }
}

public sealed class SufiOSSPreferredLanguageService : IPreferredLanguageService
{
    public Task SetAsync(string cultureName) => Task.CompletedTask;
}

[DependsOn(typeof(SufiOSSModule), typeof(SufiOSSMongoDbModule))]
public class SufiOSSMongoHostModule : AbpModule
{
    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        SufiOSSHostOnlyEnforcement.Apply(context);
    }
}
