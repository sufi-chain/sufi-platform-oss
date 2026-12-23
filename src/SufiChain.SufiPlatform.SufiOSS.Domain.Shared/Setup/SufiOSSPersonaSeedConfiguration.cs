using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace SufiChain.SufiPlatform.SufiOSS.Setup;

/// <summary>
/// Maps the first-run setup document's PersonaSeed values into the standard
/// <c>SufiIdentity:PersonaSeed</c> configuration keys read by the Identity data seed contributor.
/// Precedence: environment variables, then oss-setup.json, then appsettings.json, then code defaults.
/// </summary>
public static class SufiOSSPersonaSeedConfiguration
{
    public const string SectionPath = "SufiIdentity:PersonaSeed";
    public const string EnvironmentPrefix = "SufiIdentity__PersonaSeed__";

    public static void Apply(
        IConfiguration configuration,
        SufiOSSPersonaSeedSettings? settings,
        Func<string, string?>? readEnvironmentVariable = null,
        Func<IEnumerable<string>>? listEnvironmentVariables = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (settings is null)
        {
            return;
        }

        readEnvironmentVariable ??= Environment.GetEnvironmentVariable;
        listEnvironmentVariables ??= ListEnvironmentVariables;

        if (readEnvironmentVariable(EnvironmentPrefix + "SeedCoreStaffRoles") is null)
        {
            configuration[SectionPath + ":SeedCoreStaffRoles"] = settings.SeedCoreStaffRoles ? "true" : "false";
        }

        if (readEnvironmentVariable(EnvironmentPrefix + "BusinessPack") is null)
        {
            configuration[SectionPath + ":BusinessPack"] = settings.BusinessPack ?? string.Empty;
        }

        var environmentHasAdditionalPacks = listEnvironmentVariables()
            .Any(name => name.StartsWith(EnvironmentPrefix + "AdditionalPacks", StringComparison.OrdinalIgnoreCase));
        if (!environmentHasAdditionalPacks)
        {
            configuration[SectionPath + ":AdditionalPacks"] = string.Join(",", settings.AdditionalPacks ?? []);
        }
    }

    private static IEnumerable<string> ListEnvironmentVariables()
    {
        return Environment.GetEnvironmentVariables()
            .Keys
            .Cast<object>()
            .Select(key => key?.ToString() ?? string.Empty);
    }
}
