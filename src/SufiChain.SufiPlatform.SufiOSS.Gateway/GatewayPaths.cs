using SufiChain.SufiPlatform.SufiOSS.Setup;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class GatewayPaths
{
    public const string RoutePrefix = "/sufi-bot-gateway";
    public const string SecretFileName = "sufibot-gateway.secret";
    public const string LedgerFileName = "sufibot-gateway.db";
    public const string IdentityFileName = "sufibot-identity-links.json";

    public static string DataDirectory()
    {
        var setupPath = SufiOSSSetupStore.ResolvePath();
        return Path.GetDirectoryName(setupPath) ?? Path.GetFullPath("data");
    }

    public static string SecretPath() => Path.Combine(DataDirectory(), SecretFileName);

    public static string LedgerPath() => Path.Combine(DataDirectory(), LedgerFileName);

    public static string IdentityPath() => Path.Combine(DataDirectory(), IdentityFileName);
}
