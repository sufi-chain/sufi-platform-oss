using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiOSS.Hosting;

/// <summary>
/// Open Source is a single-organization host. Tenant creation, tenant switching,
/// and multi-tenant onboarding stay off. Those flows belong to Sufi Cloud SaaS
/// and custom Enterprise licenses from https://sufichain.com.
/// </summary>
public static class SufiOSSHostOnly
{
    public const bool MultiTenancyEnabled = false;

    public const string SaasMenuName = "SufiSaas";

    public const string EnterpriseOnboardingUrl = "https://sufichain.com";

    public static readonly string[] BlockedPathPrefixes =
    [
        "/api/tenants",
        "/api/multi-tenancy",
        "/api/editions",
        "/account/switchtenant",
        "/panel/admin/tenant-management",
        "/panel/admin/editions"
    ];

    public static readonly string[] BlockedMenuNames =
    [
        "SufiTenants",
        "SufiTenants.Tenants",
        "SufiEditions",
        "SufiEditions.Editions"
    ];

    public static void Apply(AbpMultiTenancyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.IsEnabled = MultiTenancyEnabled;
    }

    public static bool IsBlockedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var value = path.Trim();
        var query = value.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            value = value[..query];
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        foreach (var prefix in BlockedPathPrefixes)
        {
            if (value.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || value.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsBlockedMenu(string? name, string? url)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            foreach (var blocked in BlockedMenuNames)
            {
                if (name.Equals(blocked, StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith(blocked + ".", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return IsBlockedPath(url);
    }

    public static bool ShouldRemoveMenu(string? name, string? url, int remainingChildCount)
    {
        if (IsBlockedMenu(name, url))
        {
            return true;
        }

        return string.Equals(name, SaasMenuName, StringComparison.Ordinal)
            && remainingChildCount == 0
            && string.IsNullOrEmpty(url);
    }

    public static void PruneMenus<T>(
        IList<T> items,
        Func<T, string> name,
        Func<T, string?> url,
        Func<T, IList<T>> children)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(children);

        for (var index = items.Count - 1; index >= 0; index--)
        {
            var item = items[index];
            PruneMenus(children(item), name, url, children);
            if (ShouldRemoveMenu(name(item), url(item), children(item).Count))
            {
                items.RemoveAt(index);
            }
        }
    }

    public static bool IsTenantOnboardingAssembly(string? assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            return false;
        }

        return assemblyName.EndsWith(".Tenants.Blazor", StringComparison.Ordinal)
            || assemblyName.EndsWith(".Tenants.HttpApi", StringComparison.Ordinal)
            || assemblyName.EndsWith(".Tenants.Application", StringComparison.Ordinal)
            || assemblyName.EndsWith(".Editions.Blazor", StringComparison.Ordinal)
            || assemblyName.EndsWith(".Editions.HttpApi", StringComparison.Ordinal)
            || assemblyName.EndsWith(".Editions.Application", StringComparison.Ordinal)
            || assemblyName.EndsWith(".SufiSaas", StringComparison.Ordinal)
            || assemblyName.Contains(".SufiSaas.", StringComparison.Ordinal);
    }
}
