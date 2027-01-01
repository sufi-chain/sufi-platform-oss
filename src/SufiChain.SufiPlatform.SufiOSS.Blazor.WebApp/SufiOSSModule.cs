using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Features.Blazor;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.Blazor;
using SufiChain.SufiPlatform.FileManager.Blazor.Public;
using SufiChain.SufiPlatform.FileManager.Blazor.Server;
using SufiChain.SufiPlatform.SufiWorks;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiWorks.LiveChat;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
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
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Server;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCRM;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.PaymentTransport;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Blazor.Public;
using SufiChain.SufiPlatform.SufiForms.Blazor.Server;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Tags.Blazor;
using SufiChain.SufiPlatform.Tags.Blazor.Server;
using SufiChain.SufiPlatform.UI.Localization;
using SufiChain.SufiPlatform.UI.Routing;
using SufiChain.SufiPlatform.Users;
using SufiChain.SufiPlatform.Users.Blazor.Public;
using SufiChain.SufiTheme;
using SufiChain.SufiTheme.Blazor.Server;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Localization;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Timing;
using Volo.Abp.Autofac;
using Volo.Abp.Caching.StackExchangeRedis;
using Volo.Abp.Modularity;
using Volo.Abp.Swashbuckle;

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
    typeof(SufiUsersApplicationModule),
    typeof(SufiUsersBlazorPublicModule),
    typeof(SufiLocalizationApplicationModule),
    typeof(SufiLocalizationHttpApiModule),
    typeof(SufiLocalizationBlazorModule),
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
    typeof(HelpDeskKnowledgeBaseBlazorPublicModule),
    typeof(HelpDeskTicketingApplicationModule),
    typeof(HelpDeskTicketingHttpApiModule),
    typeof(HelpDeskTicketingBlazorModule),
    typeof(HelpDeskLiveChatApplicationModule),
    typeof(HelpDeskLiveChatHttpApiModule),
    typeof(HelpDeskLiveChatBlazorModule),
    typeof(SufiFormsApplicationModule),
    typeof(SufiFormsHttpApiModule),
    typeof(SufiFormsBlazorServerModule),
    typeof(SufiFormsPublicBlazorModule),
    typeof(SufiComApplicationModule),
    typeof(SufiComHttpApiModule),
    typeof(SufiComAspNetCoreModule),
    typeof(SufiComForeignHostGatewayModule),
    typeof(SufiComBlazorPublicModule),
    typeof(SufiComBlazorServerModule),
    typeof(SufiComChatApplicationModule),
    typeof(SufiComChatHttpApiModule),
    typeof(SufiComChatBlazorPublicModule),
    typeof(SufiComChatBlazorServerModule),
    typeof(SufiCMSApplicationModule),
    typeof(SufiCMSHttpApiModule),
    typeof(SufiCMSBlazorServerModule),
    typeof(SufiCMSPublicBlazorModule),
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
    typeof(SufiThemeBlazorServerModule),
    typeof(AbpSwashbuckleModule),
    typeof(SufiChain.SufiPlatform.SufiOSS.Gateway.SufiOSSGatewayModule))]
public class SufiOSSModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Configure, not PreConfigure: preconfigured controllers lose their in-process
        // unit-of-work and authorization interceptors.
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(SufiUsersApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(SufiDashboardApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(HelpDeskTicketingApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(SufiBrandingApplicationModule).Assembly);
        });
        Configure<AbpClockOptions>(options =>
        {
            options.Kind = DateTimeKind.Utc;
        });
        context.Services.AddHttpContextAccessor();
        var configuration = context.Services.GetConfiguration();
        var trustedProxies = (configuration["SufiOSS:TrustedProxies"] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        context.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            var created = SufiChain.SufiPlatform.SufiOSS.Gateway.SufiOSSForwardedHeaders.Create(trustedProxies);
            options.ForwardedHeaders = created.ForwardedHeaders;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            foreach (var proxy in created.KnownProxies)
            {
                options.KnownProxies.Add(proxy);
            }
        });
        context.Services.AddSufiOSSOperationalHealth(configuration);
        context.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddHubOptions(options =>
            {
                // Panel prerender state exceeds SignalR's 32 KB default, so StartCircuit
                // fails and the browser reports that the circuit host is not initialized.
                options.MaximumReceiveMessageSize = configuration.GetValue(
                    "Blazor:Circuit:MaximumReceiveMessageSizeBytes",
                    1024 * 1024);
            });
        ConfigureLocalization();
        Configure<SufiThemeBlazorOptions>(options =>
        {
            options.Layout = SufiLayouts.DualSidebar;
            options.IconRailDarkMode = true;
            options.ExpandOnHover = true;
            options.IconRailHomeUrl = "/panel/dashboard";
            options.MobileShortcuts.Add(new MobileMenuShortcut(
                "SufiOSS.Home",
                "Home",
                "/panel/dashboard",
                "home",
                order: 0));
        });
        Configure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.LoginPath = "/account/login";
            options.LogoutPath = "/account/logout";
            options.AccessDeniedPath = "/account/access-denied";
        });
        Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.Remove(typeof(SufiAccountBlazorModule).Assembly);
        });
        SufiOSSHostOnlyEnforcement.Apply(context);
        context.Services.AddAbpSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "SufiOSS API",
                Version = "v1",
                Description = "RESTful API for SufiOSS modules"
            });
            options.DocInclusionPredicate((_, description) =>
            {
                if (description.ActionDescriptor is not Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor actionDescriptor)
                {
                    return false;
                }

                var controllerNamespace = actionDescriptor.ControllerTypeInfo.Namespace ?? "";
                if (controllerNamespace.StartsWith("Volo.Abp"))
                {
                    return false;
                }

                return controllerNamespace.StartsWith("SufiChain.SufiPlatform");
            });
            options.CustomSchemaIds(type => type.FullName);
        });
    }

    private void ConfigureLocalization()
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new Volo.Abp.Localization.LanguageInfo("fa", "fa", "فارسی"));
            options.Languages.Add(new Volo.Abp.Localization.LanguageInfo("en", "en", "English"));
            options.Languages.Add(new Volo.Abp.Localization.LanguageInfo("ar", "ar", "العربية"));
            options.Languages.Add(new Volo.Abp.Localization.LanguageInfo("es", "es", "Español"));
        });
        Configure<Microsoft.AspNetCore.RequestLocalization.AbpRequestLocalizationOptions>(options =>
        {
            options.RequestLocalizationOptionConfigurators.Add((_, localizationOptions) =>
            {
                SufiOSSRequestCulture.Apply(localizationOptions);
                return Task.CompletedTask;
            });
        });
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
            SufiChain.SufiPlatform.SufiOSS.Gateway.DirectLoopback.Mark(httpContext);
            if (SufiOSSHostOnly.IsBlockedPath(httpContext.Request.Path.Value))
            {
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(httpContext);
        });
        app.UseForwardedHeaders();
        app.UseAbpRequestLocalization();
        app.UseCorrelationId();
        app.UseStaticFiles();
        app.Use(async (httpContext, next) =>
        {
            var branding = httpContext.RequestServices.GetRequiredService<SufiChain.SufiPlatform.UI.Branding.IBrandingProvider>();
            if (await SufiChain.SufiPlatform.SufiOSS.Hosting.SufiOssPwa.TryWriteAsync(httpContext, branding))
            {
                return;
            }

            await next(httpContext);
        });
        app.UseSufiCMSDelivery();
        app.UseSufiCMSPublicCutover();
        app.UseSufiCMSSeoEndpoints();
        app.UseSufiCMSRedirects();
        app.UseRouting();
        app.UseAuthentication();
        app.UseUnitOfWork();
        app.UseAbpTimeZone();
        app.Use(SufiChain.SufiPlatform.SufiOSS.Gateway.SufiRunApiMachineAuth.InvokeAsync);
        app.UseAuthorization();
        app.UseAntiforgery();
        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "SufiOSS API");
        });
        app.UseConfiguredEndpoints(endpoints =>
        {
            var routerOptions = endpoints.ServiceProvider
                .GetRequiredService<IOptions<SufiRouterOptions>>()
                .Value;
            var assemblies = routerOptions.AdditionalAssemblies
                .Where(assembly => assembly != typeof(SufiAccountBlazorModule).Assembly)
                .Where(assembly => !SufiOSSHostOnly.IsTenantOnboardingAssembly(assembly.GetName().Name))
                .Distinct()
                .ToArray();
            endpoints.MapSufiOSSOperationalHealth();
            endpoints.MapChatHub();
            endpoints.MapInboxHub();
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

[DependsOn(typeof(SufiOSSModule), typeof(SufiOSSMongoDbModule))]
public class SufiOSSMongoHostModule : AbpModule
{
    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        SufiOSSHostOnlyEnforcement.Apply(context);
    }
}
