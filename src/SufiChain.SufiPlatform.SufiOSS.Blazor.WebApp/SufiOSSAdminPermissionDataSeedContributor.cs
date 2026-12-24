using SufiChain.SufiPlatform.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// Grants the host admin role every defined permission, including modules composed after the first seed.
/// </summary>
public class SufiOSSAdminPermissionDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IPermissionDefinitionManager _permissionDefinitionManager;
    private readonly IPermissionDataSeeder _permissionDataSeeder;

    public SufiOSSAdminPermissionDataSeedContributor(
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionDataSeeder permissionDataSeeder)
    {
        _permissionDefinitionManager = permissionDefinitionManager;
        _permissionDataSeeder = permissionDataSeeder;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var permissions = await _permissionDefinitionManager.GetPermissionsAsync();
        var names = permissions
            .Where(permission => permission.IsEnabled)
            .Select(permission => permission.Name)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        await _permissionDataSeeder.SeedAsync(
            SufiChain.SufiPlatform.Authorization.Permissions.RolePermissionValueProvider.ProviderName,
            "admin",
            names,
            context.TenantId);
    }
}
