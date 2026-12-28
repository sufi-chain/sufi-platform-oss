using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace SufiChain.SufiPlatform.SufiOSS.Hosting;

public static class SufiOSSFileAccessSecret
{
    public const string FileName = "file-access.secret";

    public static void Apply(IConfigurationManager configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration["FileManager:FileAccessTokenSecret"])
            || !string.IsNullOrWhiteSpace(configuration["StringEncryption:DefaultPassPhrase"]))
        {
            return;
        }

        configuration["FileManager:FileAccessTokenSecret"] = LoadOrCreate(ResolveDataDirectory());
    }

    public static string LoadOrCreate(string dataDirectory)
    {
        var folder = Path.Combine(Path.GetFullPath(dataDirectory), "data");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileName);
        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path).Trim();
            if (!string.IsNullOrWhiteSpace(existing))
            {
                return existing;
            }
        }

        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        File.WriteAllText(path, secret + Environment.NewLine);
        return secret;
    }

    private static string ResolveDataDirectory()
    {
        var configured = Environment.GetEnvironmentVariable("SUFIOSS_DATA_DIR");
        return string.IsNullOrWhiteSpace(configured) ? Directory.GetCurrentDirectory() : configured;
    }
}
