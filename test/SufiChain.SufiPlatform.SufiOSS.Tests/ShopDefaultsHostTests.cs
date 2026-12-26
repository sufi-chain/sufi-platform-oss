using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class ShopDefaultsHostTests
{
    [Fact]
    public void Oss_host_registers_shop_languages_and_branding_http()
    {
        var module = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp", "SufiOSSModule.cs")));

        Assert.Contains("LanguageInfo(\"fa\"", module);
        Assert.Contains("LanguageInfo(\"en\"", module);
        Assert.Contains("LanguageInfo(\"ar\"", module);
        Assert.Contains("LanguageInfo(\"es\"", module);
        Assert.Contains("SufiBrandingApplicationModule", module);
        Assert.DoesNotContain("SufiOSSPreferredLanguageService", module);
    }

    [Fact]
    public void Oss_host_defaults_file_manager_to_the_shop_files_folder()
    {
        var seed = File.ReadAllText(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp", "SufiOSSShopDefaultsSeedContributor.cs")));

        Assert.Contains("FileSystem", seed);
        Assert.Contains("FileManagerStorageSettingNames.DefaultProvider", seed);
        Assert.Contains("\"files\"", seed);
    }
}
