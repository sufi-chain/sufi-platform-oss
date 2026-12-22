using SufiChain.SufiPlatform.UI.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

/// <summary>
/// The account layout hides the tenant switcher when this returns false.
/// </summary>
public sealed class SufiOSSHostOnlyTenantSelectorVisibility : ITenantSelectorVisibilityService
{
    public Task<(bool Show, string Mode)> GetOptionsAsync() =>
        Task.FromResult((false, "None"));
}
