using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SufiChain.SufiPlatform.SufiOSS.Hosting;
using SufiChain.SufiPlatform.Tenants;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Navigation;
using SufiChain.SufiPlatform.UI.Routing;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

public static class SufiOSSHostOnlyEnforcement
{
    public static void Apply(ServiceConfigurationContext context)
    {
        context.Services.Configure<AbpMultiTenancyOptions>(SufiOSSHostOnly.Apply);
        context.Services.Replace(ServiceDescriptor.Scoped<ITenantSelectorVisibilityService, SufiOSSHostOnlyTenantSelectorVisibility>());
        context.Services.TryAddTransient<ITenantRepository, SufiOSSHostOnlyTenantRepository>();
        context.Services.TryAddTransient<ITenantDomainStore, SufiOSSHostOnlyTenantDomainStore>();
        context.Services.Configure<SufiRouterOptions>(options =>
        {
            options.AdditionalAssemblies.RemoveAll(assembly =>
                SufiOSSHostOnly.IsTenantOnboardingAssembly(assembly.GetName().Name));
        });
        context.Services.Configure<SufiNavigationOptions>(options =>
        {
            if (options.MenuContributors.All(contributor => contributor is not SufiOSSHostOnlyMenuContributor))
            {
                options.MenuContributors.Add(new SufiOSSHostOnlyMenuContributor());
            }
        });
        context.Services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, SufiOSSHostOnlyStartupFilter>());
    }
}
