using SufiChain.SufiPlatform.Branding;
using SufiChain.SufiPlatform.Ddd;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.SufiOSS;

[DependsOn(
    typeof(SufiOSSDomainSharedModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiBrandingApplicationModule))]
public class SufiOSSApplicationModule : AbpModule
{
}
