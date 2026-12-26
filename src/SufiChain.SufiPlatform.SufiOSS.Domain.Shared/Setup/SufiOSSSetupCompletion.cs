using System.IO;

namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public static class SufiOSSSetupCompletion
{
    public static string? TrySave(SufiOSSSetupDocument model, string? configuredPath = null)
    {
        if (string.IsNullOrWhiteSpace(model.AppUrl))
        {
            return "Public URL is required.";
        }

        if (string.Equals(model.Persistence, SufiOSSPersistenceKinds.Ef, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(model.EfProvider))
        {
            return "Choose an EF provider. SQL Server is not assumed.";
        }

        if (string.IsNullOrWhiteSpace(model.ConnectionString))
        {
            return "Connection string is required after you choose the engine.";
        }

        model.Culture = SufiOSSCulture.Normalize(model.Culture);
        if (!string.IsNullOrWhiteSpace(model.FilesPath) && !Path.IsPathRooted(model.FilesPath.Trim()))
        {
            return "File storage folder must be a full local path.";
        }

        SufiOSSSetupStore.Save(model, configuredPath);
        return null;
    }
}
