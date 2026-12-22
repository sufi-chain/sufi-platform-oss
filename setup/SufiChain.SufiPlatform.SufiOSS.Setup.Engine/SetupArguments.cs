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
