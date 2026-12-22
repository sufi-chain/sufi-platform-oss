namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public static class SufiOSSHeadlessSetup
{
    public static bool TryWriteFromEnvironment(string? configuredPath = null)
    {
        if (SufiOSSSetupStore.Exists(configuredPath))
        {
            return true;
        }

        var appUrl = First("SufiOSS__AppUrl", "SUFIOSS_APP_URL");
        var connection = First("SufiOSS__ConnectionString", "SUFIOSS_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(appUrl) || string.IsNullOrWhiteSpace(connection))
        {
            return false;
        }

        var model = new SufiOSSSetupDocument
        {
            DisplayName = First("SufiOSS__DisplayName", "SUFIOSS_DISPLAY_NAME"),
            AppUrl = appUrl,
            Persistence = First("SufiOSS__Persistence", "SUFIOSS_PERSISTENCE") ?? SufiOSSPersistenceKinds.Ef,
            EfProvider = First("SufiOSS__EfProvider", "SUFIOSS_EF_PROVIDER") ?? SufiOSSEfProviders.Sqlite,
            ConnectionString = connection,
            Redis = First("SufiOSS__Redis", "SUFIOSS_REDIS"),
            Qdrant = First("SufiOSS__Qdrant", "SUFIOSS_QDRANT")
        };

        return SufiOSSSetupCompletion.TrySave(model, configuredPath) is null;
    }

    private static string? First(params string[] names)
    {
        foreach (var name in names)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
