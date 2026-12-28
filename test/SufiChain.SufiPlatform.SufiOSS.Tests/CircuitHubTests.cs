using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class CircuitHubTests
{
    [Fact]
    public void Interactive_server_hub_accepts_panel_circuit_state()
    {
        var module = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiOSSModule.cs");

        Assert.Contains("AddInteractiveServerComponents()", module, StringComparison.Ordinal);
        Assert.Contains("AddHubOptions", module, StringComparison.Ordinal);
        Assert.Contains("MaximumReceiveMessageSize", module, StringComparison.Ordinal);
        Assert.Contains("Blazor:Circuit:MaximumReceiveMessageSizeBytes", module, StringComparison.Ordinal);
        Assert.Contains("1024 * 1024", module, StringComparison.Ordinal);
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
