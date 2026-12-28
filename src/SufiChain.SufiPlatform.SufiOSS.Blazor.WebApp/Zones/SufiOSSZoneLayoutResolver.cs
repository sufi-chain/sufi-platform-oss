using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;
using SufiChain.SufiPlatform.SufiCMS;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor;
using SufiChain.SufiTheme;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS.Zones;

public sealed class SufiOSSZoneLayoutResolver : ISufiOSSZoneLayoutResolver, ISingletonDependency
{
    public Type Resolve(string uri)
    {
        var path = AbsolutePath(uri);

        if (IsZone(path, CMSRouteMatcher.PanelPreviewPrefix))
        {
            return CMSLayouts.Public;
        }

        if (IsZone(path, "/panel"))
        {
            return SufiLayouts.DualSidebar;
        }

        if (KbPublicPath.IsKnowledgeBase(path))
        {
            return KnowledgeBaseLayouts.Public;
        }

        if (IsZone(path, "/account")
            || path.Equals("/account/access-denied", StringComparison.OrdinalIgnoreCase))
        {
            return typeof(Account.SufiOSSAccountLayout);
        }

        if (IsZone(path, "/support")
            || IsZone(path, "/f")
            || IsZone(path, "/forms")
            || IsZone(path, "/public/forms")
            || IsCulturePrefixedForm(path))
        {
            return SufiLayouts.Empty;
        }

        if (CMSRouteMatcher.IsCMSPublicRoute(path))
        {
            return CMSLayouts.Public;
        }

        return SufiLayouts.DualSidebar;
    }

    private static string AbsolutePath(string uri)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return "/";
        }

        var absoluteUri = Uri.TryCreate(uri, UriKind.Absolute, out var absolute)
            ? absolute
            : new Uri(new Uri("https://sufi.local"), uri);
        return absoluteUri.AbsolutePath;
    }

    private static bool IsCulturePrefixedForm(string path)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length >= 2
            && CMSRouteMatcher.IsCultureSegment(segments[0])
            && segments[1].Equals("forms", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsZone(string path, string zonePrefix)
    {
        if (path.Equals(zonePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return path.StartsWith(zonePrefix + "/", StringComparison.OrdinalIgnoreCase);
    }
}
