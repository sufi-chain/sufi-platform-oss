using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class HostVersionTests
{
    [Fact]
    public void Host_assembly_version_follows_sufi_version()
    {
        var props = ReadRepoFile("Directory.Build.props");
        var versions = ReadRepoFile("versions.props");

        Assert.Contains("<SufiVersion>", versions, StringComparison.Ordinal);
        Assert.Contains("<Version>$(SufiVersion)</Version>", props, StringComparison.Ordinal);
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
