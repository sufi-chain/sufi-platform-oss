namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class SetupRequest
{
    public string Language { get; set; } = "en";

    public string DisplayName { get; set; } = "";

    public string AppUrl { get; set; } = "http://localhost:8080";

    public string Database { get; set; } = SetupDatabases.Sqlite;

    public string? ConnectionString { get; set; }

    public string? Redis { get; set; }

    public string? Qdrant { get; set; }

    public bool SeedCoreStaffRoles { get; set; } = true;

    public string BusinessPack { get; set; } = "";

    public string[] AdditionalPacks { get; set; } = [];

    public string DataDirectory { get; set; } = "";

    public int HostPort { get; set; } = 8080;

    public string WebImage { get; set; } = SetupImages.DefaultWeb;

    public string MigratorImage { get; set; } = SetupImages.DefaultMigrator;

    public string ContainerName { get; set; } = "sufichain-oss-web";

    public string MigratorContainerName { get; set; } = "sufichain-oss-migrator";

    public bool Headless { get; set; }

    public bool UseDocker { get; set; }

    public string HostExecutable { get; set; } = "";

    public string MigratorExecutable { get; set; } = "";

    public bool SkipInstall { get; set; }

    public bool OpenBrowser { get; set; } = true;

    public string OssRoot { get; set; } = "";
}

public static class SetupDatabases
{
    public const string Sqlite = "sqlite";
    public const string SqlServer = "sqlserver";
    public const string PostgreSql = "postgres";
    public const string MySql = "mysql";
    public const string MariaDb = "mariadb";
    public const string Mongo = "mongo";

    public static readonly string[] All =
    [
        Sqlite, SqlServer, PostgreSql, MySql, MariaDb, Mongo
    ];
}

public static class SetupImages
{
    public const string DefaultWeb = "ghcr.io/sufi-chain/sufi-platform-oss:latest";
    public const string DefaultMigrator = "ghcr.io/sufi-chain/sufi-platform-oss-migrator:latest";
    public const string LocalWeb = "127.0.0.1:5000/sufi-chain/sufi-platform-oss:local";
    public const string LocalMigrator = "127.0.0.1:5000/sufi-chain/sufi-platform-oss-migrator:local";
}
