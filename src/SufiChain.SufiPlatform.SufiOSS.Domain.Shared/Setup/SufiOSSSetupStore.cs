using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public static class SufiOSSSetupStore
{
    public const string DefaultPath = "data/oss-setup.json";

    public static string ResolvePath(string? configuredPath = null)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.IsPathRooted(configuredPath) ? configuredPath : Path.GetFullPath(configuredPath);
        }

        var dataDirectory = Environment.GetEnvironmentVariable("SUFIOSS_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(dataDirectory))
        {
            return Path.GetFullPath(Path.Combine(dataDirectory, DefaultPath));
        }

        return Path.GetFullPath(DefaultPath);
    }

    public static bool Exists(string? configuredPath = null) => File.Exists(ResolvePath(configuredPath));

    public static SufiOSSSetupDocument? Load(string? configuredPath = null)
    {
        var path = ResolvePath(configuredPath);
        if (!File.Exists(path))
        {
            return null;
        }

        var document = JsonSerializer.Deserialize<SufiOSSSetupDocument>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (document is null)
        {
            return null;
        }

        var dataDirectory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dataDirectory))
        {
            SufiOSSSqliteDatabase.AdoptLegacyFile(dataDirectory);
        }

        var rewritten = SufiOSSSqliteDatabase.RewriteConnectionString(document.ConnectionString);
        if (!string.Equals(rewritten, document.ConnectionString, StringComparison.Ordinal))
        {
            document.ConnectionString = rewritten;
            Save(document, configuredPath);
        }

        return document;
    }

    public static void Save(SufiOSSSetupDocument document, string? configuredPath = null)
    {
        var path = ResolvePath(configuredPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
    }
}
