using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.AspNetCore.Authentication;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server.Controllers;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;

namespace SufiChain.SufiPlatform.SufiOSS;

[AllowAnonymous]
public class SufiOSSAccountController : SufiAccountController
{
    public SufiOSSAccountController(
        IOptions<SufiAuthenticationOptions> options,
        ILoginCompletionTokenStore tokenStore,
        SignInManager<IdentityUser> signInManager,
        IdentityUserManager userManager,
        IOptions<TenantSwitchOptions> tenantOptions,
        IAccountSecurityLogAppService securityLogAppService)
        : base(options, tokenStore, signInManager, userManager, tenantOptions, securityLogAppService)
    {
    }
}
