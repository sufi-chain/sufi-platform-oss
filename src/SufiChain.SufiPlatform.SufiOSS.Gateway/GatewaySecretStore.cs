using System.Security.Cryptography;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewaySecretStore
{
    public string GetOrCreate()
    {
        var configured = Environment.GetEnvironmentVariable("SUFIBOT_GATEWAY_SECRET");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        var path = GatewayPaths.SecretPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path))
        {
            return File.ReadAllText(path).Trim();
        }

        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        File.WriteAllText(path, secret);
        return secret;
    }

    public bool Matches(string? presented)
    {
        if (string.IsNullOrWhiteSpace(presented))
        {
            return false;
        }

        var expected = GetOrCreate();
        var left = System.Text.Encoding.UTF8.GetBytes(presented.Trim());
        var right = System.Text.Encoding.UTF8.GetBytes(expected);
        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }
}
