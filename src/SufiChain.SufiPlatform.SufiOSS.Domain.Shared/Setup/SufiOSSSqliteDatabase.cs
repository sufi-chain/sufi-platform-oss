namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public static class SufiOSSSqliteDatabase
{
    public const string FileName = "sufiplatform.db";
    public const string LegacyFileName = "sufioss.db";

    public static string AdoptLegacyFile(string dataDirectory)
    {
        var current = Path.Combine(dataDirectory, FileName);
        var legacy = Path.Combine(dataDirectory, LegacyFileName);
        if (!File.Exists(current) && File.Exists(legacy))
        {
            File.Move(legacy, current);
        }

        return current;
    }

    public static string RewriteConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString ?? "";
        }

        return connectionString.Replace(LegacyFileName, FileName, StringComparison.OrdinalIgnoreCase);
    }
}
