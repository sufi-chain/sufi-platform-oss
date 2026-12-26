using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiOSS.Gateway;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;

namespace SufiChain.SufiPlatform.SufiOSS;

[AllowAnonymous]
[Route("account/sufibot-sign-in")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class SufiBotSignInController : Controller
{
    private readonly BrowserSignInTicketStore _tickets;
    private readonly IdentityUserManager _users;
    private readonly SignInManager<IdentityUser> _signIn;

    public SufiBotSignInController(
        BrowserSignInTicketStore tickets,
        IdentityUserManager users,
        SignInManager<IdentityUser> signIn)
    {
        _tickets = tickets;
        _users = users;
        _signIn = signIn;
    }

    [HttpGet]
    public async Task<IActionResult> SignIn([FromQuery] string? ticket)
    {
        var consumed = _tickets.Consume(ticket);
        if (consumed is null)
        {
            return Redirect(LoginRedirect(BrowserSignInTicketStore.DefaultReturnUrl));
        }

        var user = await _users.FindByIdAsync(consumed.UserId.ToString());
        if (user is null || !user.IsActive || !await _signIn.CanSignInAsync(user))
        {
            return Redirect(LoginRedirect(consumed.ReturnUrl));
        }

        await _signIn.SignInAsync(user, isPersistent: true);
        return LocalRedirect(BrowserSignInTicketStore.SafeReturnUrl(consumed.ReturnUrl));
    }

    private static string LoginRedirect(string returnUrl) =>
        $"/account/login?returnUrl={Uri.EscapeDataString(BrowserSignInTicketStore.SafeReturnUrl(returnUrl))}";
}
