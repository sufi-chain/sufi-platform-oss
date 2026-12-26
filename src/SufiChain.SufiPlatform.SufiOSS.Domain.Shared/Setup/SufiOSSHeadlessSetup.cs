using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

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
            Qdrant = First("SufiOSS__Qdrant", "SUFIOSS_QDRANT"),
            Culture = SufiOSSCulture.Normalize(First("SufiOSS__Culture", "SUFIOSS_CULTURE")),
            FilesPath = First("SufiOSS__FilesPath", "SUFIOSS_FILES_PATH"),
            PersonaSeed = ReadPersonaSeed()
        };

        return SufiOSSSetupCompletion.TrySave(model, configuredPath) is null;
    }

    private static SufiOSSPersonaSeedSettings ReadPersonaSeed()
    {
        var seedCore = true;
        var seedCoreRaw = First("SufiIdentity__PersonaSeed__SeedCoreStaffRoles", "SUFIOSS_CORE_STAFF_ROLES");
        if (!string.IsNullOrWhiteSpace(seedCoreRaw)
            && !bool.TryParse(seedCoreRaw.Trim(), out seedCore))
        {
            throw new InvalidOperationException(
                $"Invalid SufiIdentity__PersonaSeed__SeedCoreStaffRoles value '{seedCoreRaw}'. Use true or false.");
        }

        var packs = new List<string>(SufiOSSPersonaSeedSettings.ParsePackList(
            First("SufiIdentity__PersonaSeed__AdditionalPacks", "SUFIOSS_ADDITIONAL_PACKS")));

        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string name
                && name.StartsWith(SufiOSSPersonaSeedConfiguration.EnvironmentPrefix + "AdditionalPacks__", StringComparison.OrdinalIgnoreCase)
                && entry.Value is string value)
            {
                packs.AddRange(SufiOSSPersonaSeedSettings.ParsePackList(value));
            }
        }

        return new SufiOSSPersonaSeedSettings
        {
            SeedCoreStaffRoles = seedCore,
            BusinessPack = SufiOSSPersonaSeedSettings.NormalizePackKey(
                First("SufiIdentity__PersonaSeed__BusinessPack", "SUFIOSS_BUSINESS_PACK")),
            AdditionalPacks = packs.Distinct(StringComparer.Ordinal).ToList()
        };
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
