using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;
using IIdentityUserRepository = SufiChain.SufiPlatform.Identity.IIdentityUserRepository;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewayUserImpersonator : ITransientDependency
{
    private readonly IIdentityUserRepository _users;
    private readonly IUserClaimsPrincipalFactory<IdentityUser> _principalFactory;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ICurrentPrincipalAccessor _principalAccessor;

    public GatewayUserImpersonator(
        IIdentityUserRepository users,
        IUserClaimsPrincipalFactory<IdentityUser> principalFactory,
        UserManager<IdentityUser> userManager,
        ICurrentPrincipalAccessor principalAccessor)
    {
        _users = users;
        _principalFactory = principalFactory;
        _userManager = userManager;
        _principalAccessor = principalAccessor;
    }

    public async Task<IDisposable> ChangeAsync(Guid userId, HttpContext? httpContext = null)
    {
        var user = await _users.GetAsync(userId);
        var created = await _principalFactory.CreateAsync(user);
        var claims = created.Claims.ToList();
        if (!claims.Any(claim => claim.Type == AbpClaimTypes.UserId))
        {
            claims.Add(new Claim(AbpClaimTypes.UserId, user.Id.ToString()));
        }

        if (!claims.Any(claim => claim.Type == AbpClaimTypes.UserName) && !string.IsNullOrWhiteSpace(user.UserName))
        {
            claims.Add(new Claim(AbpClaimTypes.UserName, user.UserName));
        }

        foreach (var role in await _userManager.GetRolesAsync(user))
        {
            if (!claims.Any(claim => claim.Type == AbpClaimTypes.Role && claim.Value == role))
            {
                claims.Add(new Claim(AbpClaimTypes.Role, role));
            }
        }

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(claims, authenticationType: "SufiBotGateway", AbpClaimTypes.UserName, AbpClaimTypes.Role));
        var previousUser = httpContext?.User;
        if (httpContext is not null)
        {
            httpContext.User = principal;
        }

        var accessorScope = _principalAccessor.Change(principal);
        return new ImpersonationScope(accessorScope, httpContext, previousUser);
    }

    public async Task<Guid?> FindAdminUserIdAsync()
    {
        var admin = await _users.FindByNormalizedUserNameAsync("ADMIN");
        return admin?.Id;
    }

    private sealed class ImpersonationScope : IDisposable
    {
        private readonly IDisposable _accessorScope;
        private readonly HttpContext? _httpContext;
        private readonly ClaimsPrincipal? _previousUser;

        public ImpersonationScope(IDisposable accessorScope, HttpContext? httpContext, ClaimsPrincipal? previousUser)
        {
            _accessorScope = accessorScope;
            _httpContext = httpContext;
            _previousUser = previousUser;
        }

        public void Dispose()
        {
            _accessorScope.Dispose();
            if (_httpContext is not null && _previousUser is not null)
            {
                _httpContext.User = _previousUser;
            }
        }
    }
}
