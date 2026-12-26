using Microsoft.Extensions.Configuration;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.SufiOSS.Setup.Engine;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class PersonaSeedSetupTests
{
    [Fact]
    public void Setup_document_defaults_to_core_staff_roles_and_no_packs()
    {
        var document = new SufiOSSSetupDocument();

        Assert.NotNull(document.PersonaSeed);
        Assert.True(document.PersonaSeed.SeedCoreStaffRoles);
        Assert.Equal("", document.PersonaSeed.BusinessPack);
        Assert.Empty(document.PersonaSeed.AdditionalPacks);
    }

    [Fact]
    public void Legacy_setup_document_without_persona_section_loads_with_new_install_defaults()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-persona-legacy-");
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
            Assert.True(loaded.PersonaSeed.SeedCoreStaffRoles);
            Assert.Equal("", loaded.PersonaSeed.BusinessPack);
            Assert.Empty(loaded.PersonaSeed.AdditionalPacks);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Persona_seed_values_round_trip_through_oss_setup_json()
    {
        var directory = Directory.CreateTempSubdirectory("sufi-oss-persona-roundtrip-");
        try
        {
            var path = Path.Combine(directory.FullName, "oss-setup.json");
            var model = new SufiOSSSetupDocument
            {
                AppUrl = "http://localhost:8080",
                Persistence = SufiOSSPersistenceKinds.Ef,
                EfProvider = SufiOSSEfProviders.Sqlite,
                ConnectionString = "Data Source=/app/data/sufiplatform.db",
                PersonaSeed = new SufiOSSPersonaSeedSettings
                {
                    SeedCoreStaffRoles = false,
                    BusinessPack = "clinic",
                    AdditionalPacks = ["retail", "agency"]
                }
            };

            Assert.Null(SufiOSSSetupCompletion.TrySave(model, path));
            var loaded = SufiOSSSetupStore.Load(path);

            Assert.NotNull(loaded);
            Assert.False(loaded.PersonaSeed.SeedCoreStaffRoles);
            Assert.Equal("clinic", loaded.PersonaSeed.BusinessPack);
            Assert.Equal(["retail", "agency"], loaded.PersonaSeed.AdditionalPacks);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Setup_document_values_override_appsettings_when_no_environment_variable_is_set()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "false",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = "retail",
            ["SufiIdentity:PersonaSeed:AdditionalPacks:0"] = "agency"
        });
        var settings = new SufiOSSPersonaSeedSettings
        {
            SeedCoreStaffRoles = true,
            BusinessPack = "contractor",
            AdditionalPacks = ["repairshop"]
        };

        SufiOSSPersonaSeedConfiguration.Apply(
            configuration,
            settings,
            readEnvironmentVariable: _ => null,
            listEnvironmentVariables: () => []);

        Assert.Equal("true", configuration["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"]);
        Assert.Equal("contractor", configuration["SufiIdentity:PersonaSeed:BusinessPack"]);
        Assert.Equal("repairshop", configuration["SufiIdentity:PersonaSeed:AdditionalPacks"]);
    }

    [Fact]
    public void Environment_variables_take_precedence_over_setup_document_values()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"] = "false",
            ["SufiIdentity:PersonaSeed:BusinessPack"] = "clinic",
            ["SufiIdentity:PersonaSeed:AdditionalPacks"] = "agency"
        });
        var settings = new SufiOSSPersonaSeedSettings
        {
            SeedCoreStaffRoles = true,
            BusinessPack = "contractor",
            AdditionalPacks = ["repairshop"]
        };

        SufiOSSPersonaSeedConfiguration.Apply(
            configuration,
            settings,
            readEnvironmentVariable: name => name switch
            {
                "SufiIdentity__PersonaSeed__SeedCoreStaffRoles" => "false",
                "SufiIdentity__PersonaSeed__BusinessPack" => "clinic",
                "SufiIdentity__PersonaSeed__AdditionalPacks__0" => "agency",
                _ => null
            },
            listEnvironmentVariables: () => ["SufiIdentity__PersonaSeed__AdditionalPacks__0"]);

        Assert.Equal("false", configuration["SufiIdentity:PersonaSeed:SeedCoreStaffRoles"]);
        Assert.Equal("clinic", configuration["SufiIdentity:PersonaSeed:BusinessPack"]);
        Assert.Equal("agency", configuration["SufiIdentity:PersonaSeed:AdditionalPacks"]);
    }

    [Fact]
    public void Setup_arguments_parse_persona_flags()
    {
        var request = SetupArguments.Parse(
            ["--pack", " Contractor ", "--additional-packs", "Retail, clinic; RETAIL", "--headless"],
            headlessDefault: true);

        Assert.Equal("contractor", request.BusinessPack);
        Assert.Equal(["retail", "clinic"], request.AdditionalPacks);
        Assert.True(request.SeedCoreStaffRoles);

        var withoutCore = SetupArguments.Parse(["--pack", "clinic", "--no-core-staff-roles", "--headless"], headlessDefault: true);

        Assert.Equal("clinic", withoutCore.BusinessPack);
        Assert.False(withoutCore.SeedCoreStaffRoles);
        Assert.Empty(withoutCore.AdditionalPacks);
    }

    [Fact]
    public void Setup_defaults_copy_persona_values_into_the_document()
    {
        var request = new SetupRequest
        {
            DisplayName = "Shop",
            AppUrl = "http://localhost:8080",
            Database = SetupDatabases.Sqlite,
            ConnectionString = "Data Source=/app/data/sufiplatform.db",
            SeedCoreStaffRoles = true,
            BusinessPack = " RepairShop ",
            AdditionalPacks = ["Retail", "repairshop", "clinic"]
        };

        var document = SetupDefaults.ToDocument(request, "", "");

        Assert.True(document.PersonaSeed.SeedCoreStaffRoles);
        Assert.Equal("repairshop", document.PersonaSeed.BusinessPack);
        Assert.Equal(["retail", "repairshop", "clinic"], document.PersonaSeed.AdditionalPacks);
    }

    [Fact]
    public void Setup_wizard_exposes_persona_fields_and_cli_flags()
    {
        var texts = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/SetupTexts.cs");
        var gui = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Gui/MainWindow.cs");
        var cli = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Cli/Program.cs");
        var arguments = ReadRepoFile("setup/SufiChain.SufiPlatform.SufiOSS.Setup.Engine/SetupArguments.cs");
        var migrator = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.DbMigrator/Program.cs");
        var host = ReadRepoFile("src/SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp/Program.cs");

        Assert.Contains("BusinessPack", gui, StringComparison.Ordinal);
        Assert.Contains("_additionalPacks", gui, StringComparison.Ordinal);
        Assert.Contains("_coreStaffRoles", gui, StringComparison.Ordinal);
        Assert.Contains("--additional-packs", arguments, StringComparison.Ordinal);
        Assert.Contains("--pack", arguments, StringComparison.Ordinal);
        Assert.Contains("--no-core-staff-roles", arguments, StringComparison.Ordinal);
        Assert.Contains("BusinessPack", texts, StringComparison.Ordinal);
        Assert.Contains("texts.BusinessPack", cli, StringComparison.Ordinal);
        Assert.Contains("SufiOSSPersonaSeedConfiguration.Apply", migrator, StringComparison.Ordinal);
        Assert.Contains("SufiOSSPersonaSeedConfiguration.Apply", host, StringComparison.Ordinal);
    }

    private static IConfigurationRoot BuildConfiguration(IDictionary<string, string?> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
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
