using Microsoft.AspNetCore.Http;
using SufiChain.SufiPlatform.SufiCMS;

namespace SufiChain.SufiPlatform.SufiOSS.Zones;

/// <summary>
/// Public website routes that render as static SSR with interactive islands.
/// All other host routes stay Interactive Server.
/// </summary>
public static class PublicSsrPaths
{
    public static bool Matches(PathString path)
    {
        return CMSRouteMatcher.IsCMSPublicRoute(path.HasValue ? path.Value : "/");
    }

    public static bool Matches(string? path)
    {
        return CMSRouteMatcher.IsCMSPublicRoute(path);
    }
}
