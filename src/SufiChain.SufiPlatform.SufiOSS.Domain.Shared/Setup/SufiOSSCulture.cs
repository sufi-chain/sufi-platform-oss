using System;

namespace SufiChain.SufiPlatform.SufiOSS.Setup;

public static class SufiOSSCulture
{
    public const string Default = "fa";

    public static readonly string[] Supported = ["fa", "en", "ar", "es"];

    public static string Normalize(string? value)
    {
        var raw = (value ?? string.Empty).Trim().ToLowerInvariant();
        if (raw.Length >= 2)
        {
            var code = raw[..2];
            foreach (var culture in Supported)
            {
                if (culture == code)
                {
                    return culture;
                }
            }
        }

        return Default;
    }

    public static bool IsSupported(string? value)
    {
        var normalized = Normalize(value);
        var raw = (value ?? string.Empty).Trim().ToLowerInvariant();
        return raw.Length == 0 || raw == normalized || raw.StartsWith(normalized + "-", StringComparison.Ordinal);
    }
}
