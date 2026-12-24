using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.UI.Branding;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IBrandingProvider))]
public class SufiOSSBrandingProvider : DefaultBrandingProvider, IScopedDependency
{
    public override string AppName
    {
        get
        {
            var displayName = SufiOSSSetupStore.Load()?.DisplayName;
            return string.IsNullOrWhiteSpace(displayName) ? "Sufi Platform" : displayName.Trim();
        }
    }
}
