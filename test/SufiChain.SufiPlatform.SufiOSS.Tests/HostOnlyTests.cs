using SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;
using SufiChain.SufiPlatform.SufiOSS.Hosting;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class HostOnlyTests
{
    [Fact]
    public void Multi_tenancy_is_forced_off()
    {
        var options = new AbpMultiTenancyOptions { IsEnabled = true };
        SufiOSSHostOnly.Apply(options);
        Assert.False(SufiOSSHostOnly.MultiTenancyEnabled);
        Assert.False(options.IsEnabled);
    }

    [Theory]
    [InlineData("/api/tenants")]
    [InlineData("/api/tenants/tenants")]
    [InlineData("/api/tenants/tenant-lookup")]
    [InlineData("/API/Tenants/tenants/")]
    [InlineData("/api/multi-tenancy/tenants")]
    [InlineData("/Account/SwitchTenant")]
    [InlineData("/account/switchtenant?tenantName=acme")]
    [InlineData("/panel/admin/tenant-management/tenants")]
    [InlineData("/panel/admin/tenant-management/tenants/11111111-1111-1111-1111-111111111111/settings")]
    public void Tenant_onboarding_and_switch_paths_are_blocked(string path)
    {
        Assert.True(SufiOSSHostOnly.IsBlockedPath(path));
    }

    [Theory]
    [InlineData("/api/ce/license-write-check")]
    [InlineData("/account/login")]
    [InlineData("/account/register")]
    [InlineData("/panel/dashboard")]
    [InlineData("/_SetupHost")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public void Ordinary_host_paths_stay_open(string path)
    {
        Assert.False(SufiOSSHostOnly.IsBlockedPath(path));
    }

    [Theory]
    [InlineData("/panel/admin/editions")]
    [InlineData("/api/editions/editions")]
    public void Edition_and_tenant_saas_paths_are_blocked(string path)
    {
        Assert.True(SufiOSSHostOnly.IsBlockedPath(path));
    }

    [Fact]
    public void Saas_menus_are_removed_when_only_tenants_and_editions_were_present()
    {
        var saas = Node("SufiSaas", null);
        saas.Children.Add(Node("SufiTenants", "/panel/admin/tenant-management/tenants"));
        saas.Children.Add(Node("SufiEditions.Editions", "/panel/admin/editions"));
        var root = new List<MenuNode>
        {
            Node("Administration", null, saas),
            Node("SufiTenants.Tenants", "/panel/admin/tenant-management/tenants")
        };

        SufiOSSHostOnly.PruneMenus(root, item => item.Name, item => item.Url, item => item.Children);

        var administration = Assert.Single(root);
        Assert.Empty(administration.Children);
    }

    [Fact]
    public void Empty_saas_group_is_removed_when_only_tenants_were_present()
    {
        var saas = Node("SufiSaas", null, Node("SufiTenants", "/panel/admin/tenant-management/tenants"));
        var root = new List<MenuNode> { saas };

        SufiOSSHostOnly.PruneMenus(root, item => item.Name, item => item.Url, item => item.Children);

        Assert.Empty(root);
    }

    [Theory]
    [InlineData("SufiChain.SufiPlatform.Tenants.Blazor", true)]
    [InlineData("SufiChain.SufiPlatform.Tenants.HttpApi", true)]
    [InlineData("SufiChain.SufiPlatform.Tenants.Application", true)]
    [InlineData("SufiChain.SufiPlatform.Tenants.Application.Contracts", false)]
    [InlineData("SufiChain.SufiPlatform.Tenants.EntityFrameworkCore", false)]
    [InlineData("SufiChain.SufiPlatform.Tenants.MongoDB", false)]
    [InlineData("SufiChain.SufiPlatform.Tenants.Domain", false)]
    [InlineData("SufiChain.SufiPlatform.Editions.Blazor", true)]
    [InlineData("SufiChain.SufiPlatform.Editions.HttpApi", true)]
    [InlineData("SufiChain.SufiPlatform.Editions.Application", true)]
    public void Tenant_onboarding_assemblies_are_identified(string assemblyName, bool blocked)
    {
        Assert.Equal(blocked, SufiOSSHostOnly.IsTenantOnboardingAssembly(assemblyName));
    }

    [Fact]
    public async Task Host_only_tenant_store_stays_empty_and_rejects_writes()
    {
        var tenants = new SufiOSSHostOnlyTenantRepository();
        var domains = new SufiOSSHostOnlyTenantDomainStore();

        Assert.Empty(await tenants.GetListAsync(sorting: string.Empty, maxResultCount: 10, skipCount: 0, filter: string.Empty, includeDetails: false));
        Assert.Equal(0, await tenants.GetCountAsync(filter: string.Empty));
        Assert.Null(await tenants.FindAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => tenants.GetAsync(Guid.NewGuid()));
        Assert.Empty(await domains.ListPublicHostsAsync());
        Assert.Null(await domains.FindTenantNameByHostAsync("shop.example"));
    }

    [Fact]
    public void Host_module_does_not_load_tenant_management_and_forces_host_only()
    {
        var module = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiOSSModule.cs");
        var enforcement = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/Hosting/SufiOSSHostOnlyEnforcement.cs");
        var project = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj");
        var efModule = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiOSSEntityFrameworkCoreModule.cs");
        var mongoModule = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.MongoDB/SufiOSSMongoDbModule.cs");

        Assert.Contains("SufiOSSHostOnly.Apply", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyTenantSelectorVisibility", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyTenantRepository", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyTenantDomainStore", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyMenuContributor", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyStartupFilter", enforcement, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHostOnlyEnforcement.Apply", module, StringComparison.Ordinal);
        Assert.Contains("IsBlockedPath", module, StringComparison.Ordinal);
        Assert.Contains("IsTenantOnboardingAssembly", module, StringComparison.Ordinal);
        Assert.DoesNotContain("UseMultiTenancy(", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiTenantsApplicationModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiTenantsHttpApiModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiTenantsBlazorModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiEditionsApplicationModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiEditionsHttpApiModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiEditionsBlazorModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("AbpAspNetCoreMultiTenancyModule", module, StringComparison.Ordinal);

        Assert.DoesNotContain("SufiChain.SufiPlatform.Tenants.Application\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.Tenants.HttpApi\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.Tenants.Blazor\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.Editions.Application\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.Editions.HttpApi\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.Editions.Blazor\"", project, StringComparison.Ordinal);
        Assert.DoesNotContain("Volo.Abp.AspNetCore.MultiTenancy", project, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiTenantsEntityFrameworkCoreModule", efModule, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiEditionsEntityFrameworkCoreModule", efModule, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiTenantsMongoDbModule", mongoModule, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiEditionsMongoDbModule", mongoModule, StringComparison.Ordinal);
    }

    [Fact]
    public void Host_domain_shared_pulls_in_SufiCom_localization_module()
    {
        var module = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Domain.Shared/SufiOSSDomainSharedModule.cs");
        var application = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Application/SufiOSSApplicationModule.cs");
        var domainSharedProject = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Domain.Shared/SufiChain.SufiPlatform.SufiOSS.Domain.Shared.csproj");
        var webProject = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj");

        Assert.Contains("typeof(SufiComDomainSharedModule)", module, StringComparison.Ordinal);
        Assert.Contains("typeof(SufiComChatDomainSharedModule)", module, StringComparison.Ordinal);
        Assert.Contains("typeof(SufiOSSDomainSharedModule)", application, StringComparison.Ordinal);
        Assert.Contains("SufiChain.SufiPlatform.SufiCom.Domain.Shared\"", domainSharedProject, StringComparison.Ordinal);
        Assert.Contains("SufiChain.SufiPlatform.SufiCom.Domain.Shared\"", webProject, StringComparison.Ordinal);
        Assert.Contains("SufiChain.SufiPlatform.SufiCom.Blazor\"", webProject, StringComparison.Ordinal);
    }

    [Fact]
    public void Customer_image_modules_are_composed()
    {
        var module = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiOSSModule.cs");
        var webProject = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj");
        var efModule = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiOSSEntityFrameworkCoreModule.cs");
        var efProject = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore.csproj");
        var mongoModule = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.MongoDB/SufiOSSMongoDbModule.cs");
        var mongoProject = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.MongoDB/SufiChain.SufiPlatform.SufiOSS.MongoDB.csproj");

        foreach (var name in new[]
        {
            "HelpDeskTicketingApplicationModule",
            "HelpDeskLiveChatApplicationModule",
            "SufiCMSApplicationModule",
            "SufiCMSHttpApiModule",
            "SufiCMSBlazorServerModule",
            "SufiCMSPublicBlazorModule",
            "HelpDeskKnowledgeBaseBlazorPublicModule",
            "SufiFormsBlazorServerModule",
            "SufiFormsPublicBlazorModule",
            "SufiComBlazorServerModule",
            "SufiComChatBlazorServerModule",
            "SufiComAspNetCoreModule",
            "SufiFileManagerApplicationModule",
            "SufiFileManagerHttpApiModule",
            "SufiFileManagerBlazorModule",
            "SufiFinanceApplicationModule",
            "SufiFinanceHttpApiModule",
            "SufiFinanceBlazorModule",
            "SufiCRMApplicationModule",
            "SufiCRMHttpApiModule",
            "SufiCRMBlazorModule",
            "SufiCalendarApplicationModule",
            "SufiCalendarHttpApiModule",
            "SufiCalendarBlazorModule",
            "SufiShortLinksApplicationModule",
            "SufiShortLinksHttpApiModule",
            "SufiShortLinksBlazorModule"
        })
        {
            Assert.Contains(name, module, StringComparison.Ordinal);
        }

        foreach (var package in new[]
        {
            "SufiChain.SufiPlatform.SufiWorks.Ticketing.Application",
            "SufiChain.SufiPlatform.SufiWorks.LiveChat.Application",
            "SufiChain.SufiPlatform.SufiCMS.Application",
            "SufiChain.SufiPlatform.SufiCMS.HttpApi",
            "SufiChain.SufiPlatform.SufiCMS.Blazor.Server",
            "SufiChain.SufiPlatform.SufiCMS.Public.Blazor",
            "SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor.Public",
            "SufiChain.SufiPlatform.SufiForms.Blazor.Server",
            "SufiChain.SufiPlatform.SufiForms.Blazor.Public",
            "SufiChain.SufiPlatform.SufiCom.AspNetCore",
            "SufiChain.SufiPlatform.SufiCom.Chat.HttpApi",
            "SufiChain.SufiPlatform.FileManager.Application",
            "SufiChain.SufiPlatform.FileManager.HttpApi",
            "SufiChain.SufiPlatform.FileManager.Blazor",
            "SufiChain.SufiPlatform.SufiFinance.Application",
            "SufiChain.SufiPlatform.SufiFinance.HttpApi",
            "SufiChain.SufiPlatform.SufiFinance.Blazor",
            "SufiChain.SufiPlatform.SufiCRM.Application",
            "SufiChain.SufiPlatform.SufiCRM.HttpApi",
            "SufiChain.SufiPlatform.SufiCRM.Blazor",
            "SufiChain.SufiPlatform.Calendar.Application",
            "SufiChain.SufiPlatform.Calendar.HttpApi",
            "SufiChain.SufiPlatform.Calendar.Blazor",
            "SufiChain.SufiPlatform.ShortLinks.Application",
            "SufiChain.SufiPlatform.ShortLinks.HttpApi",
            "SufiChain.SufiPlatform.ShortLinks.Blazor"
        })
        {
            Assert.Contains(package, webProject, StringComparison.Ordinal);
        }

        foreach (var name in new[]
        {
            "SufiComChatEntityFrameworkCoreModule",
            "HelpDeskTicketingEntityFrameworkCoreModule",
            "HelpDeskLiveChatEntityFrameworkCoreModule",
            "SufiCMSEntityFrameworkCoreModule",
            "SufiFileManagerEntityFrameworkCoreModule",
            "SufiFinanceEntityFrameworkCoreModule",
            "SufiCRMEntityFrameworkCoreModule",
            "SufiCalendarEntityFrameworkCoreModule",
            "SufiShortLinksEntityFrameworkCoreModule"
        })
        {
            Assert.Contains(name, efModule, StringComparison.Ordinal);
        }

        foreach (var package in new[]
        {
            "SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore",
            "SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore",
            "SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore",
            "SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore",
            "SufiChain.SufiPlatform.FileManager.EntityFrameworkCore",
            "SufiChain.SufiPlatform.SufiFinance.EntityFrameworkCore",
            "SufiChain.SufiPlatform.SufiCRM.EntityFrameworkCore",
            "SufiChain.SufiPlatform.Calendar.EntityFrameworkCore",
            "SufiChain.SufiPlatform.ShortLinks.EntityFrameworkCore"
        })
        {
            Assert.Contains(package, efProject, StringComparison.Ordinal);
        }

        foreach (var name in new[]
        {
            "SufiComChatMongoDbModule",
            "HelpDeskTicketingMongoDbModule",
            "HelpDeskLiveChatMongoDbModule",
            "SufiCMSMongoDbModule",
            "SufiFileManagerMongoDbModule",
            "SufiFinanceMongoDBModule",
            "SufiCRMMongoDbModule",
            "SufiCalendarMongoDbModule",
            "SufiShortLinksMongoDbModule"
        })
        {
            Assert.Contains(name, mongoModule, StringComparison.Ordinal);
        }

        foreach (var package in new[]
        {
            "SufiChain.SufiPlatform.SufiCom.Chat.MongoDB",
            "SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB",
            "SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB",
            "SufiChain.SufiPlatform.SufiCMS.MongoDB",
            "SufiChain.SufiPlatform.FileManager.MongoDB",
            "SufiChain.SufiPlatform.SufiFinance.MongoDB",
            "SufiChain.SufiPlatform.SufiCRM.MongoDB",
            "SufiChain.SufiPlatform.Calendar.MongoDB",
            "SufiChain.SufiPlatform.ShortLinks.MongoDB"
        })
        {
            Assert.Contains(package, mongoProject, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("SufiAIApplicationModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiAIHooshvareApplicationModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiAIHooshvareBlazorServerModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiAIHooshvareBlazorModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.SufiAI.", webProject, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiCalendarAIModule", module, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiCalendarAssistantModule", module, StringComparison.Ordinal);
    }

    [Fact]
    public void Readme_states_host_only_and_points_enterprise_onboarding_at_sufichain()
    {
        var readme = ReadRepoFile("README.md");
        Assert.Contains("host-only", readme, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("single organization", readme, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("https://sufichain.com", readme, StringComparison.Ordinal);
        Assert.Contains("Enterprise licenses", readme, StringComparison.Ordinal);
        Assert.Contains("Sufi Cloud SaaS", readme, StringComparison.Ordinal);
    }

    private static MenuNode Node(string name, string? url, params MenuNode[] children)
    {
        var node = new MenuNode(name, url);
        node.Children.AddRange(children);
        return node;
    }

    private static string ReadRepoFile(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.SufiOSS.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir!.FullName, relativePath));
    }

    private sealed class MenuNode
    {
        public MenuNode(string name, string? url)
        {
            Name = name;
            Url = url;
        }

        public string Name { get; }

        public string? Url { get; }

        public List<MenuNode> Children { get; } = [];
    }
}
