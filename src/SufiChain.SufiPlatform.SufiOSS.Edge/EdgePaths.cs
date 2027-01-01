namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class EdgePaths
{
    public static string Home()
    {
        var configured = Environment.GetEnvironmentVariable("SUFI_OSS_EDGE_HOME");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(configured.Trim());
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SufiOSS",
            "edge");
    }

    public static string RoutesFile(string home) =>
        Environment.GetEnvironmentVariable("SUFI_OSS_EDGE_ROUTES")?.Trim() is { Length: > 0 } configured
            ? Path.GetFullPath(configured)
            : Path.Combine(home, "routes.json");
}
