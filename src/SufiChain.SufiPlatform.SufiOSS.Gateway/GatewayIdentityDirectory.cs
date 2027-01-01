using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;
using IIdentityUserRepository = SufiChain.SufiPlatform.Identity.IIdentityUserRepository;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewayLocalUser
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
}

public sealed class GatewayIdentityDirectory : ITransientDependency
{
    private readonly IIdentityUserRepository _users;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IGuidGenerator _guids;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public GatewayIdentityDirectory(
        IIdentityUserRepository users,
        UserManager<IdentityUser> userManager,
        IGuidGenerator guids,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _users = users;
        _userManager = userManager;
        _guids = guids;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public Task<GatewayLocalUser?> FindAdminAsync() => FindByUserNameAsync("admin");

    public async Task<bool> AdminHasDefaultPasswordAsync()
    {
        var admin = await _userManager.FindByNameAsync(IdentityDataSeedConsts.AdminUserNameDefaultValue);
        if (admin is null)
        {
            return false;
        }

        return await _userManager.CheckPasswordAsync(admin, IdentityDataSeedConsts.AdminPasswordDefaultValue);
    }

    public async Task SetAdminPasswordAsync(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("A new admin password is required.");
        }

        if (string.Equals(password, IdentityDataSeedConsts.AdminPasswordDefaultValue, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Choose a password other than the default admin password.");
        }

        using var uow = _unitOfWorkManager.Begin();
        var admin = await _userManager.FindByNameAsync(IdentityDataSeedConsts.AdminUserNameDefaultValue)
            ?? throw new InvalidOperationException("The local OSS admin user was not created.");
        var token = await _userManager.GeneratePasswordResetTokenAsync(admin);
        var result = await _userManager.ResetPasswordAsync(admin, token, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }

        await uow.CompleteAsync();
    }

    public async Task<GatewayLocalUser?> FindByUserNameAsync(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return null;
        }

        var user = await _users.FindByNormalizedUserNameAsync(userName.Trim().ToUpperInvariant());
        return user is null ? null : ToLocalUser(user);
    }

    public async Task<GatewayLocalUser?> FindByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return null;
        }

        var user = await _users.FindAsync(id);
        return user is null ? null : ToLocalUser(user);
    }

    public async Task<GatewayLocalUser?> FindByEmailAndPhoneAsync(string email, string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        var user = await _users.FindByNormalizedEmailAsync(GatewayContact.NormalizeEmail(email));
        if (user is null || !GatewayContact.Matches(email, phoneNumber, user.Email, user.PhoneNumber))
        {
            return null;
        }

        return ToLocalUser(user);
    }

    public async Task<GatewayLocalUser> ClaimSeededAdminAsync(string email, string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new InvalidOperationException("Email and mobile phone are required.");
        }

        using var uow = _unitOfWorkManager.Begin();
        var admin = await _users.FindByNormalizedUserNameAsync("ADMIN")
            ?? throw new InvalidOperationException("The local OSS admin user was not created.");
        var taken = await _users.FindByNormalizedEmailAsync(GatewayContact.NormalizeEmail(email));
        if (taken is not null && taken.Id != admin.Id)
        {
            throw new InvalidOperationException("That email already belongs to another local OSS user.");
        }

        if (!string.IsNullOrWhiteSpace(admin.PhoneNumber)
            && !GatewayContact.Matches(email, phoneNumber, admin.Email, admin.PhoneNumber))
        {
            throw new InvalidOperationException("The local OSS admin is already linked to another email and mobile phone.");
        }

        var persisted = await _userManager.FindByIdAsync(admin.Id.ToString())
            ?? throw new InvalidOperationException("The local OSS admin user was not created.");
        if (!GatewayContact.SameEmail(persisted.Email, email))
        {
            var emailResult = await _userManager.SetEmailAsync(persisted, email.Trim());
            if (!emailResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", emailResult.Errors.Select(error => error.Description)));
            }
        }

        if (!GatewayContact.SamePhone(persisted.PhoneNumber, phoneNumber))
        {
            var phoneResult = await _userManager.SetPhoneNumberAsync(persisted, phoneNumber.Trim());
            if (!phoneResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", phoneResult.Errors.Select(error => error.Description)));
            }
        }

        var updated = await _userManager.UpdateAsync(persisted);
        if (!updated.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", updated.Errors.Select(error => error.Description)));
        }

        await uow.CompleteAsync();
        return ToLocalUser(persisted);
    }

    public async Task<GatewayLocalUser> CreateAsync(
        string userName,
        string email,
        string password,
        string? name,
        string? surname,
        string phoneNumber,
        IReadOnlyList<string> roleNames)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new InvalidOperationException("Email and mobile phone are required.");
        }

        using var uow = _unitOfWorkManager.Begin();
        var existing = await FindByUserNameAsync(userName);
        if (existing is not null)
        {
            throw new InvalidOperationException("That local user name is already in use.");
        }

        var taken = await FindByEmailAndPhoneAsync(email, phoneNumber);
        if (taken is not null)
        {
            throw new InvalidOperationException("That email and mobile phone already belong to a local OSS user.");
        }

        var user = new IdentityUser(_guids.Create(), userName.Trim(), email.Trim());
        user.Name = name;
        user.Surname = surname;
        var created = await _userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", created.Errors.Select(error => error.Description)));
        }

        var persisted = await _userManager.FindByIdAsync(user.Id.ToString())
            ?? throw new InvalidOperationException("The local OSS user was created but could not be reloaded.");
        var phoneResult = await _userManager.SetPhoneNumberAsync(persisted, phoneNumber.Trim());
        if (!phoneResult.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", phoneResult.Errors.Select(error => error.Description)));
        }

        foreach (var role in roleNames.Where(role => !string.IsNullOrWhiteSpace(role)).Select(role => role.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var assigned = await _userManager.AddToRoleAsync(persisted, role);
            if (!assigned.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", assigned.Errors.Select(error => error.Description)));
            }
        }

        await uow.CompleteAsync();
        return ToLocalUser(persisted);
    }

    private static GatewayLocalUser ToLocalUser(IdentityUser user) => new()
    {
        Id = user.Id,
        UserName = user.UserName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        PhoneNumber = user.PhoneNumber ?? string.Empty
    };
}
