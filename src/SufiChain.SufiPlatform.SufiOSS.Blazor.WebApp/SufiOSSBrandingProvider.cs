using SufiChain.SufiPlatform.Branding.Settings;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.UI.Branding;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiOSS;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IBrandingProvider))]
public class SufiOSSBrandingProvider : DefaultBrandingProvider, IScopedDependency
{
    private readonly ISettingProvider _settingProvider;

    public SufiOSSBrandingProvider(ISettingProvider settingProvider)
    {
        _settingProvider = settingProvider;
    }

    public override string AppName
    {
        get
        {
            var branded = _settingProvider.GetOrNullAsync(BrandingSettings.AppName).GetAwaiter().GetResult();
            if (!string.IsNullOrWhiteSpace(branded))
            {
                return branded.Trim();
            }

            var displayName = SufiOSSSetupStore.Load()?.DisplayName;
            return string.IsNullOrWhiteSpace(displayName) ? "Sufi Platform" : displayName.Trim();
        }
    }
}
