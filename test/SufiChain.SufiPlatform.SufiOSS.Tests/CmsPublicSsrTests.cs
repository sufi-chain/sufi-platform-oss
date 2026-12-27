using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class CmsPublicSsrTests
{
    [Fact]
    public void Public_cms_routes_use_static_ssr()
    {
        var app = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/App.razor");
        var renderMode = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/App.razor.cs");
        var paths = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/Zones/PublicSsrPaths.cs");

        Assert.Contains("HeadOutlet @rendermode=\"PageRenderMode\"", app, StringComparison.Ordinal);
        Assert.Contains("Routes @rendermode=\"PageRenderMode\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("HeadOutlet @rendermode=\"InteractiveServer\"", app, StringComparison.Ordinal);
        Assert.DoesNotContain("Routes @rendermode=\"InteractiveServer\"", app, StringComparison.Ordinal);
        Assert.Contains("PublicSsrPaths.Matches(path)", renderMode, StringComparison.Ordinal);
        Assert.Contains("return null;", renderMode, StringComparison.Ordinal);
        Assert.Contains("CMSRouteMatcher.IsCMSPublicRoute", paths, StringComparison.Ordinal);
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
