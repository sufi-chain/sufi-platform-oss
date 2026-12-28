using SufiChain.SufiPlatform.SufiOSS.Setup;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class SetupWizardTests
{
    [Fact]
    public void Native_setup_has_no_license_fields()
    {
        var texts = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/SetupTexts.cs");
        var gui = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Gui/MainWindow.cs");
        var cli = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Cli/Program.cs");
        var engine = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/SetupEngine.cs");
        var program = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/Program.cs");
        var project = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj");
        var combined = texts + gui + cli + engine;

        Assert.Contains("SufiOSS setup", texts, StringComparison.Ordinal);
        Assert.Contains("DisplayName", gui, StringComparison.Ordinal);
        Assert.Contains("PublicUrl", gui, StringComparison.Ordinal);
        Assert.Contains("Display name", texts, StringComparison.Ordinal);
        Assert.Contains("Public URL", texts, StringComparison.Ordinal);
        Assert.Contains("--docker", cli, StringComparison.Ordinal);
        Assert.Contains("RunNativeAsync", engine, StringComparison.Ordinal);
        Assert.DoesNotContain("Community" + " Edition", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Licence token", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("License key", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Public key", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("confirm URL", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tenant name", combined, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RunMigratorAsync", engine, StringComparison.Ordinal);
        Assert.Contains("StartWebAsync", engine, StringComparison.Ordinal);
        Assert.Contains("SufiOSSHeadlessSetup.TryWriteFromEnvironment", program, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiOSSSetupHost", program, StringComparison.Ordinal);
        Assert.DoesNotContain("SufiChain.SufiPlatform.SufiOSS.Setup", project, StringComparison.Ordinal);
        Assert.Contains("--headless", cli, StringComparison.Ordinal);
        Assert.Contains("--shell", cli, StringComparison.Ordinal);
    }

    [Fact]
    public void SetupWizard_completes_with_zero_license_data()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-setup-");
        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            var model = new SufiOSSSetupDocument
            {
                DisplayName = "Workspace",
                AppUrl = "http://localhost:8080",
                Persistence = SufiOSSPersistenceKinds.Ef,
                EfProvider = SufiOSSEfProviders.Sqlite,
                ConnectionString = "Data Source=/app/data/sufiplatform.db",
                Redis = "redis:6379",
                Qdrant = "http://qdrant:6334"
            };

            var error = SufiOSSSetupCompletion.TrySave(model, path);

            Assert.Null(error);
            Assert.True(File.Exists(path));
            var json = File.ReadAllText(path);
            Assert.DoesNotContain("license", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("licence", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("PublicKey", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ConfirmUrl", json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("http://localhost:8080", json, StringComparison.Ordinal);
            Assert.Contains("redis:6379", json, StringComparison.Ordinal);
            Assert.Contains("qdrant:6334", json, StringComparison.Ordinal);
            Assert.Contains("sufiplatform.db", json, StringComparison.Ordinal);
            Assert.Empty(Directory.GetFiles(directory.FullName, "*license*"));
            Assert.Empty(Directory.GetFiles(directory.FullName, "*licence*"));
            Assert.False(File.Exists(Path.Combine(directory.FullName, "ce-license.json")));
            Assert.False(File.Exists(Path.Combine(directory.FullName, "oss-license.json")));

            var loaded = SufiOSSSetupStore.Load(path);
            Assert.NotNull(loaded);
            Assert.Equal(model.AppUrl, loaded.AppUrl);
            Assert.Equal(model.Persistence, loaded.Persistence);
            Assert.Equal(model.ConnectionString, loaded.ConnectionString);
            Assert.Equal(model.Redis, loaded.Redis);
            Assert.Equal(model.Qdrant, loaded.Qdrant);
            Assert.Equal(model.DisplayName, loaded.DisplayName);

            var propertyNames = typeof(SufiOSSSetupDocument).GetProperties().Select(property => property.Name).ToArray();
            Assert.DoesNotContain("LicenseToken", propertyNames);
            Assert.DoesNotContain("PublicKeyPem", propertyNames);
            Assert.DoesNotContain("ConfirmUrl", propertyNames);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void SetupWizard_does_not_require_license_data()
    {
        var error = SufiOSSSetupCompletion.TrySave(new SufiOSSSetupDocument());
        Assert.Equal("Public URL is required.", error);
        Assert.DoesNotContain("licen", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OpenSource_wording_is_translated_for_en_fa_ar_and_es()
    {
        var texts = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/SetupTexts.cs");
        Assert.Contains("SufiOSS setup", texts, StringComparison.Ordinal);
        Assert.Contains("راه‌اندازی SufiOSS", texts, StringComparison.Ordinal);
        Assert.Contains("إعداد SufiOSS", texts, StringComparison.Ordinal);
        Assert.Contains("Configuración SufiOSS", texts, StringComparison.Ordinal);
        Assert.Contains("\"fa\"", texts, StringComparison.Ordinal);
        Assert.Contains("\"ar\"", texts, StringComparison.Ordinal);
        Assert.Contains("\"es\"", texts, StringComparison.Ordinal);
    }

    [Fact]
    public void Headless_setup_writes_the_same_document_from_environment()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-headless-");
        var previous = new Dictionary<string, string?>
        {
            ["SufiOSS__AppUrl"] = Environment.GetEnvironmentVariable("SufiOSS__AppUrl"),
            ["SufiOSS__ConnectionString"] = Environment.GetEnvironmentVariable("SufiOSS__ConnectionString"),
            ["SufiOSS__EfProvider"] = Environment.GetEnvironmentVariable("SufiOSS__EfProvider"),
            ["SufiOSS__Persistence"] = Environment.GetEnvironmentVariable("SufiOSS__Persistence")
        };

        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            Environment.SetEnvironmentVariable("SufiOSS__AppUrl", "http://localhost:18080");
            Environment.SetEnvironmentVariable("SufiOSS__ConnectionString", "Data Source=/app/data/sufiplatform.db");
            Environment.SetEnvironmentVariable("SufiOSS__EfProvider", SufiOSSEfProviders.Sqlite);
            Environment.SetEnvironmentVariable("SufiOSS__Persistence", SufiOSSPersistenceKinds.Ef);

            Assert.True(SufiOSSHeadlessSetup.TryWriteFromEnvironment(path));
            var loaded = SufiOSSSetupStore.Load(path);
            Assert.NotNull(loaded);
            Assert.Equal("http://localhost:18080", loaded.AppUrl);
            Assert.Equal(SufiOSSEfProviders.Sqlite, loaded.EfProvider);
            Assert.DoesNotContain("license", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            foreach (var pair in previous)
            {
                Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            }

            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Headless_setup_writes_persona_seed_values_from_environment()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-headless-persona-");
        var names = new[]
        {
            "SufiOSS__AppUrl",
            "SufiOSS__ConnectionString",
            "SufiOSS__EfProvider",
            "SufiIdentity__PersonaSeed__SeedCoreStaffRoles",
            "SufiIdentity__PersonaSeed__BusinessPack",
            "SufiIdentity__PersonaSeed__AdditionalPacks",
            "SufiIdentity__PersonaSeed__AdditionalPacks__0"
        };
        var previous = names.ToDictionary(name => name, Environment.GetEnvironmentVariable);

        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            Environment.SetEnvironmentVariable("SufiOSS__AppUrl", "http://localhost:18080");
            Environment.SetEnvironmentVariable("SufiOSS__ConnectionString", "Data Source=/app/data/sufiplatform.db");
            Environment.SetEnvironmentVariable("SufiOSS__EfProvider", SufiOSSEfProviders.Sqlite);
            Environment.SetEnvironmentVariable("SufiIdentity__PersonaSeed__SeedCoreStaffRoles", "false");
            Environment.SetEnvironmentVariable("SufiIdentity__PersonaSeed__BusinessPack", " Clinic ");
            Environment.SetEnvironmentVariable("SufiIdentity__PersonaSeed__AdditionalPacks", "retail");
            Environment.SetEnvironmentVariable("SufiIdentity__PersonaSeed__AdditionalPacks__0", "agency");

            Assert.True(SufiOSSHeadlessSetup.TryWriteFromEnvironment(path));
            var loaded = SufiOSSSetupStore.Load(path);

            Assert.NotNull(loaded);
            Assert.False(loaded.PersonaSeed.SeedCoreStaffRoles);
            Assert.Equal("clinic", loaded.PersonaSeed.BusinessPack);
            Assert.Equal(["retail", "agency"], loaded.PersonaSeed.AdditionalPacks);
        }
        finally
        {
            foreach (var pair in previous)
            {
                Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            }

            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Setup_store_reads_the_data_directory_environment()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-data-dir-");
        var previous = Environment.GetEnvironmentVariable("SUFIOSS_DATA_DIR");
        try
        {
            Environment.SetEnvironmentVariable("SUFIOSS_DATA_DIR", directory.FullName);
            var expected = Path.GetFullPath(Path.Combine(directory.FullName, "data", "oss-setup.json"));
            Assert.Equal(expected, SufiOSSSetupStore.ResolvePath());
        }
        finally
        {
            Environment.SetEnvironmentVariable("SUFIOSS_DATA_DIR", previous);
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Native_process_starts_from_the_published_folder()
    {
        var native = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/NativeProcess.cs");
        Assert.Contains("Path.GetDirectoryName(executablePath)", native, StringComparison.Ordinal);
        Assert.Contains("SUFIOSS_DATA_DIR", native, StringComparison.Ordinal);
        Assert.Contains("FileManager__FileAccessTokenSecret", native, StringComparison.Ordinal);
    }

    [Fact]
    public void File_access_secret_is_created_once_under_the_shop_data_folder()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-file-secret-");
        try
        {
            var first = SufiChain.SufiPlatform.SufiOSS.Hosting.SufiOSSFileAccessSecret.LoadOrCreate(directory.FullName);
            var second = SufiChain.SufiPlatform.SufiOSS.Hosting.SufiOSSFileAccessSecret.LoadOrCreate(directory.FullName);
            Assert.False(string.IsNullOrWhiteSpace(first));
            Assert.Equal(first, second);
            Assert.True(File.Exists(Path.Combine(directory.FullName, "data", "file-access.secret")));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Sqlite_units_of_work_stay_non_transactional()
    {
        var module = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiOSSEntityFrameworkCoreModule.cs");
        var manager = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiOSSSqliteUnitOfWorkManager.cs");
        Assert.Contains("UnitOfWorkTransactionBehavior.Disabled", module, StringComparison.Ordinal);
        Assert.Contains("SufiOSSSqliteUnitOfWorkManager", module, StringComparison.Ordinal);
        Assert.Contains("sqliteOptions.IsTransactional = false", manager, StringComparison.Ordinal);
    }

    [Fact]
    public void Sqlite_migrator_rewrites_sql_server_column_types_and_filters()
    {
        var migrator = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.EntityFrameworkCore/SufiOSSEfSchemaMigrator.cs");
        Assert.Contains("SanitizeSqliteSql", migrator, StringComparison.Ordinal);
        Assert.Contains("SufiOSSEfProviders.Sqlite", migrator, StringComparison.Ordinal);
        var rewritten = SufiOSSEfSchemaMigrator.SanitizeSqliteSql(
            "CREATE UNIQUE INDEX \"IX\" ON \"Tickets\" (\"TenantId\") WHERE [IsDeleted] = 0; \"WidgetOptions\" nvarchar(max) NOT NULL");
        Assert.Contains("WHERE \"IsDeleted\" = 0", rewritten, StringComparison.Ordinal);
        Assert.Contains("\"WidgetOptions\" TEXT NOT NULL", rewritten, StringComparison.Ordinal);
        Assert.DoesNotContain("nvarchar(max)", rewritten, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("[IsDeleted]", rewritten, StringComparison.Ordinal);
    }

    [Fact]
    public void Migrator_refuses_to_run_without_setup()
    {
        var migrator = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.DbMigrator/Program.cs");
        Assert.Contains("SufiOSS setup file is missing", migrator, StringComparison.Ordinal);
        Assert.Contains("return 2;", migrator, StringComparison.Ordinal);
        Assert.Contains("SeedInSeparateUowAsync", migrator, StringComparison.Ordinal);
        Assert.DoesNotContain("Skipping migrate until first-run wizard saves.", migrator, StringComparison.Ordinal);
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
