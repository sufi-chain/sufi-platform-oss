using System;
using System.Collections.Generic;
using System.Linq;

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

    public string? Culture { get; set; }

    public string? FilesPath { get; set; }

    public List<string> TrustedProxies { get; set; } = [];

    public SufiOSSPersonaSeedSettings PersonaSeed { get; set; } = new();
}

public class SufiOSSPersonaSeedSettings
{
    public bool SeedCoreStaffRoles { get; set; } = true;

    public string BusinessPack { get; set; } = string.Empty;

    public List<string> AdditionalPacks { get; set; } = [];

    public static string NormalizePackKey(string? value)
    {
        return (value ?? string.Empty).Trim().ToLowerInvariant();
    }

    public static string[] ParsePackList(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizePackKey)
            .Where(pack => pack.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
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
