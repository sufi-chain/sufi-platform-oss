using SufiChain.SufiPlatform.SufiOSS.Setup;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class LanguageSetupTests
{
    [Theory]
    [InlineData(null, "fa")]
    [InlineData("", "fa")]
    [InlineData("fa-IR", "fa")]
    [InlineData("EN", "en")]
    [InlineData("ar", "ar")]
    [InlineData("es-ES", "es")]
    [InlineData("de", "fa")]
    public void Culture_normalizes_to_a_supported_shop_language(string? input, string expected)
    {
        Assert.Equal(expected, SufiOSSCulture.Normalize(input));
    }

    [Fact]
    public void Setup_document_stores_culture_and_files_path()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-culture-");
        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            var error = SufiOSSSetupCompletion.TrySave(
                new SufiOSSSetupDocument
                {
                    DisplayName = "Peymankar",
                    AppUrl = "http://127.0.0.1:18087",
                    Persistence = "ef",
                    EfProvider = "Sqlite",
                    ConnectionString = "Data Source=shop.db",
                    Culture = "fa-IR",
                    FilesPath = Path.Combine(directory.FullName, "files")
                },
                path);

            Assert.Null(error);
            var loaded = SufiOSSSetupStore.Load(path);
            Assert.NotNull(loaded);
            Assert.Equal("fa", loaded.Culture);
            Assert.Equal(Path.Combine(directory.FullName, "files"), loaded.FilesPath);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Legacy_setup_without_culture_loads()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-culture-legacy-");
        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            File.WriteAllText(path, """
                {
                  "Persistence": "ef",
                  "EfProvider": "Sqlite",
                  "ConnectionString": "Data Source=/app/data/sufiplatform.db",
                  "AppUrl": "http://localhost:8080"
                }
                """);

            var loaded = SufiOSSSetupStore.Load(path);
            Assert.NotNull(loaded);
            Assert.True(string.IsNullOrWhiteSpace(loaded.Culture));
            Assert.Equal("fa", SufiOSSCulture.Normalize(loaded.Culture));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
