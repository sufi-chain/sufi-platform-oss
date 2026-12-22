using SufiChain.SufiPlatform.SufiOSS.Hosting;
using SufiChain.SufiPlatform.UI.Navigation;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

/// <summary>
/// Drops tenant-management entries after other contributors run.
/// </summary>
public sealed class SufiOSSHostOnlyMenuContributor : IMenuContributor
{
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        SufiOSSHostOnly.PruneMenus(
            context.Menu.Items,
            item => item.Name,
            item => item.Url,
            item => item.Items);
        return Task.CompletedTask;
    }
}
