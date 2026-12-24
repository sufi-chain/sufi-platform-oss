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

        return JsonSerializer.Deserialize<SufiOSSSetupDocument>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }

    public static void Save(SufiOSSSetupDocument document, string? configuredPath = null)
    {
        var path = ResolvePath(configuredPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
    }
}
