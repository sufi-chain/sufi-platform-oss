using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public static class SetupArguments
{
    public static SetupRequest Parse(string[] args, bool headlessDefault = false)
    {
        var request = new SetupRequest
        {
            Headless = headlessDefault || HasFlag(args, "--headless") || Environment.GetEnvironmentVariable("SUFIOSS_HEADLESS") == "1",
            SkipInstall = HasFlag(args, "--skip-install"),
            UseDocker = HasFlag(args, "--docker"),
            SeedCoreStaffRoles = ParseCoreStaffRoles(args),
            BusinessPack = SufiOSSPersonaSeedSettings.NormalizePackKey(First(
                Value(args, "--pack"),
                Environment.GetEnvironmentVariable("SUFIOSS_BUSINESS_PACK"),
                Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__BusinessPack"),
                "")),
            AdditionalPacks = ParseAdditionalPacks(args),
            HostExecutable = First(Value(args, "--host"), Environment.GetEnvironmentVariable("SUFIOSS_HOST"), "")!,
            MigratorExecutable = First(Value(args, "--migrator"), Environment.GetEnvironmentVariable("SUFIOSS_MIGRATOR"), "")!,
            OpenBrowser = !HasFlag(args, "--no-open"),
            Language = First(Value(args, "--lang"), Environment.GetEnvironmentVariable("SUFIOSS_LANG"), "en")!,
            DisplayName = First(Value(args, "--name"), Environment.GetEnvironmentVariable("SUFIOSS_DISPLAY_NAME"), Environment.GetEnvironmentVariable("SufiOSS__DisplayName"), "")!,
            AppUrl = First(Value(args, "--url"), Environment.GetEnvironmentVariable("SUFIOSS_APP_URL"), Environment.GetEnvironmentVariable("SufiOSS__AppUrl"), "http://localhost:8080")!,
            Database = SetupDefaults.NormalizeDatabase(First(Value(args, "--db"), Environment.GetEnvironmentVariable("SUFIOSS_EF_PROVIDER"), Environment.GetEnvironmentVariable("SUFIOSS_DATABASE"), "sqlite")),
            ConnectionString = First(Value(args, "--connection"), Environment.GetEnvironmentVariable("SUFIOSS_CONNECTION_STRING"), Environment.GetEnvironmentVariable("SufiOSS__ConnectionString")),
            Redis = First(Value(args, "--redis"), Environment.GetEnvironmentVariable("SUFIOSS_REDIS"), Environment.GetEnvironmentVariable("SufiOSS__Redis")),
            Qdrant = First(Value(args, "--qdrant"), Environment.GetEnvironmentVariable("SUFIOSS_QDRANT"), Environment.GetEnvironmentVariable("SufiOSS__Qdrant")),
            DataDirectory = First(Value(args, "--data"), Environment.GetEnvironmentVariable("SUFIOSS_DATA_DIR"), "")!,
            WebImage = First(Value(args, "--image"), Environment.GetEnvironmentVariable("OSS_WEB_IMAGE"), SetupImages.DefaultWeb)!,
            MigratorImage = First(Value(args, "--migrator-image"), Environment.GetEnvironmentVariable("OSS_MIGRATOR_IMAGE"), SetupImages.DefaultMigrator)!,
            ContainerName = First(Value(args, "--container"), Environment.GetEnvironmentVariable("SUFIOSS_CONTAINER_NAME"), "sufichain-oss-web")!,
            OssRoot = First(Value(args, "--root"), Environment.GetEnvironmentVariable("SUFIOSS_ROOT"), "")!
        };

        if (int.TryParse(First(Value(args, "--port"), Environment.GetEnvironmentVariable("SUFIOSS_HOST_PORT")), out var port) && port > 0)
        {
            request.HostPort = port;
        }
        else if (Uri.TryCreate(request.AppUrl, UriKind.Absolute, out var uri) && uri.IsDefaultPort == false)
        {
            request.HostPort = uri.Port;
        }

        if (string.Equals(Environment.GetEnvironmentVariable("SUFIOSS_PERSISTENCE"), "mongo", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(Value(args, "--db")))
        {
            request.Database = SetupDatabases.Mongo;
        }

        request.MigratorContainerName = request.ContainerName + "-migrator";
        if (request.Headless)
        {
            request.OpenBrowser = false;
        }

        return request;
    }

    public static bool HasFlag(string[] args, string name) => args.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));

    public static string? Value(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static bool ParseCoreStaffRoles(string[] args)
    {
        if (HasFlag(args, "--no-core-staff-roles"))
        {
            return false;
        }

        var raw = First(
            Value(args, "--core-staff-roles"),
            Environment.GetEnvironmentVariable("SUFIOSS_CORE_STAFF_ROLES"),
            Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__SeedCoreStaffRoles"));

        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        if (!bool.TryParse(raw.Trim(), out var enabled))
        {
            throw new InvalidOperationException($"Invalid core staff role value '{raw}'. Use true or false.");
        }

        return enabled;
    }

    private static string[] ParseAdditionalPacks(string[] args)
    {
        var packs = new List<string>(SufiOSSPersonaSeedSettings.ParsePackList(First(
            Value(args, "--additional-packs"),
            Environment.GetEnvironmentVariable("SUFIOSS_ADDITIONAL_PACKS"),
            Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__AdditionalPacks"))));

        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string name
                && name.StartsWith("SufiIdentity__PersonaSeed__AdditionalPacks__", StringComparison.OrdinalIgnoreCase)
                && entry.Value is string value)
            {
                packs.AddRange(SufiOSSPersonaSeedSettings.ParsePackList(value));
            }
        }

        return packs.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static string? First(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
