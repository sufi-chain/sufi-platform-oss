using SufiChain.SufiPlatform.SufiOSS.Setup;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public static class SetupDefaults
{
    public const string ComposeNetwork = "sufichain-oss";
    public const string RedisCompose = "redis:6379";
    public const string QdrantCompose = "http://qdrant:6334";
    public const string RedisHost = "host.docker.internal:6379";
    public const string QdrantHost = "http://host.docker.internal:6334";
    public const string SqliteContainer = "Data Source=/app/data/sufiplatform.db;Default Timeout=30";

    public static readonly string[] BusinessPacks =
    [
        "contractor",
        "repairshop",
        "clinic",
        "propertymanager",
        "agency",
        "retail"
    ];

    public static string NormalizeDatabase(string? value)
    {
        var raw = (value ?? SetupDatabases.Sqlite).Trim();
        if (raw.Equals("Sqlite", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.Sqlite, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.Sqlite;
        }

        if (raw.Equals("SqlServer", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.SqlServer, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.SqlServer;
        }

        if (raw.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase) || raw.Equals("postgresql", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.PostgreSql, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.PostgreSql;
        }

        if (raw.Equals("MySql", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.MySql, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.MySql;
        }

        if (raw.Equals("MariaDB", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.MariaDb, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.MariaDb;
        }

        if (raw.Equals("MongoDB", StringComparison.OrdinalIgnoreCase) || raw.Equals(SetupDatabases.Mongo, StringComparison.OrdinalIgnoreCase) || raw.Equals(SufiOSSPersistenceKinds.Mongo, StringComparison.OrdinalIgnoreCase))
        {
            return SetupDatabases.Mongo;
        }

        return SetupDatabases.Sqlite;
    }

    public static string? ComposeProfile(string database) => NormalizeDatabase(database) switch
    {
        SetupDatabases.SqlServer => "sqlserver",
        SetupDatabases.PostgreSql => "postgres",
        SetupDatabases.MySql => "mysql",
        SetupDatabases.MariaDb => "mariadb",
        SetupDatabases.Mongo => "mongo",
        _ => null
    };

    public static string SuggestedConnection(string database) => NormalizeDatabase(database) switch
    {
        SetupDatabases.SqlServer => "Server=sqlserver,1433;Database=SufiPlatform;User Id=sa;Password=Your3Strong2Password;TrustServerCertificate=True",
        SetupDatabases.PostgreSql => "Host=postgres;Port=5432;Database=SufiPlatform;Username=sufi;Password=Your3Strong2Password",
        SetupDatabases.MySql => "Server=mysql;Port=3306;Database=SufiPlatform;User=sufi;Password=Your3Strong2Password",
        SetupDatabases.MariaDb => "Server=mariadb;Port=3306;Database=SufiPlatform;User=sufi;Password=Your3Strong2Password",
        SetupDatabases.Mongo => "mongodb://mongo:27017/SufiPlatform",
        _ => SqliteContainer
    };

    public static SufiOSSSetupDocument ToDocument(SetupRequest request, string redis, string qdrant)
    {
        var database = NormalizeDatabase(request.Database);
        var mongo = database == SetupDatabases.Mongo;
        return new SufiOSSSetupDocument
        {
            DisplayName = request.DisplayName?.Trim() ?? "",
            AppUrl = request.AppUrl.Trim(),
            Persistence = mongo ? SufiOSSPersistenceKinds.Mongo : SufiOSSPersistenceKinds.Ef,
            EfProvider = mongo ? null : database switch
            {
                SetupDatabases.SqlServer => SufiOSSEfProviders.SqlServer,
                SetupDatabases.PostgreSql => SufiOSSEfProviders.PostgreSql,
                SetupDatabases.MySql => SufiOSSEfProviders.MySql,
                SetupDatabases.MariaDb => SufiOSSEfProviders.MariaDB,
                _ => SufiOSSEfProviders.Sqlite
            },
            ConnectionString = string.IsNullOrWhiteSpace(request.ConnectionString)
                ? SuggestedConnection(database)
                : request.ConnectionString.Trim(),
            Redis = redis,
            Qdrant = qdrant,
            PersonaSeed = new SufiOSSPersonaSeedSettings
            {
                SeedCoreStaffRoles = request.SeedCoreStaffRoles,
                BusinessPack = SufiOSSPersonaSeedSettings.NormalizePackKey(request.BusinessPack),
                AdditionalPacks = (request.AdditionalPacks ?? [])
                    .Select(SufiOSSPersonaSeedSettings.NormalizePackKey)
                    .Where(pack => pack.Length > 0)
                    .Distinct(StringComparer.Ordinal)
                    .ToList()
            }
        };
    }

    public static bool IsLocalUrl(string? appUrl)
    {
        if (!Uri.TryCreate(appUrl, UriKind.Absolute, out var uri))
        {
            return true;
        }

        return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("::1", StringComparison.OrdinalIgnoreCase);
    }

    public static string FindOssRoot(string? start = null)
    {
        var dir = new DirectoryInfo(start ?? AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SufiChain.SufiPlatform.SufiOSS.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
