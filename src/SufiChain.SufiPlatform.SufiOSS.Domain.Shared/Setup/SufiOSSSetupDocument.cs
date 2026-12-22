namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public class SufiOSSSetupDocument
{
    public string Persistence { get; set; } = "ef";

    public string? EfProvider { get; set; }

    public string? ConnectionString { get; set; }

    public string? Redis { get; set; }

    public string? Qdrant { get; set; }

    public string? AppUrl { get; set; }

    public string? DisplayName { get; set; }
}

public static class SufiOSSPersistenceKinds
{
    public const string Ef = "ef";
    public const string Mongo = "mongo";
}

public static class SufiOSSEfProviders
{
    public const string SqlServer = "SqlServer";
    public const string PostgreSql = "PostgreSql";
    public const string MySql = "MySql";
    public const string MariaDB = "MariaDB";
    public const string Sqlite = "Sqlite";
}
