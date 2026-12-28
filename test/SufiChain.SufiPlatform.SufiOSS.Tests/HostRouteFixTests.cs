using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiOSS.Pages;
using SufiChain.SufiPlatform.SufiOSS.Zones;
using SufiChain.SufiTheme;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class HostRouteFixTests
{
    private const string WebApp = "src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/";

    [Fact]
    public void Profile_route_hosts_the_shared_account_profile_page()
    {
        var page = typeof(PortalProfile);
        var route = Assert.Single(page.GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>());

        Assert.Equal("/panel/portal/profile", route.Template);
        Assert.True(page.IsDefined(typeof(AuthorizeAttribute), true));
        Assert.Contains(
            "<SufiChain.SufiPlatform.Account.Blazor.Pages.Profile />",
            ReadRepoFile(WebApp + "Pages/PortalProfile.razor"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Conventional_controllers_keep_their_interceptors()
    {
        var module = ReadRepoFile(WebApp + "SufiOSSModule.cs");

        Assert.DoesNotContain("PreConfigure<AbpAspNetCoreMvcOptions>", module, StringComparison.Ordinal);
        Assert.Contains("Configure<AbpAspNetCoreMvcOptions>", module, StringComparison.Ordinal);
        foreach (var assembly in new[]
                 {
                     "SufiUsersApplicationModule",
                     "SufiDashboardApplicationModule",
                     "HelpDeskTicketingApplicationModule",
                     "SufiBrandingApplicationModule"
                 })
        {
            Assert.Contains($"options.ConventionalControllers.Create(typeof({assembly}).Assembly);", module, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Host_clock_is_utc_and_applies_the_user_time_zone()
    {
        var module = ReadRepoFile(WebApp + "SufiOSSModule.cs");

        Assert.Contains("Configure<AbpClockOptions>", module, StringComparison.Ordinal);
        Assert.Contains("options.Kind = DateTimeKind.Utc;", module, StringComparison.Ordinal);
        var unitOfWork = module.IndexOf("app.UseUnitOfWork();", StringComparison.Ordinal);
        var timeZone = module.IndexOf("app.UseAbpTimeZone();", StringComparison.Ordinal);
        Assert.True(unitOfWork >= 0 && timeZone > unitOfWork);
    }

    [Theory]
    [InlineData("/en/forms/support-desk")]
    [InlineData("http://127.0.0.1:8080/fa/forms/support-desk?x=1")]
    [InlineData("/forms/support-desk")]
    public void Public_form_routes_use_the_empty_layout(string uri)
    {
        SufiLayouts.Empty = typeof(EmptyLayoutMarker);
        Assert.Equal(typeof(EmptyLayoutMarker), new SufiOSSZoneLayoutResolver().Resolve(uri));
    }

    private sealed class EmptyLayoutMarker;

    [Fact]
    public void Culture_prefixed_knowledge_base_and_form_routes_stay_interactive()
    {
        Assert.False(PublicSsrPaths.Matches("/en/forms/support-desk"));
        Assert.False(PublicSsrPaths.Matches("/en/kb/visitor-support/fa"));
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
}
