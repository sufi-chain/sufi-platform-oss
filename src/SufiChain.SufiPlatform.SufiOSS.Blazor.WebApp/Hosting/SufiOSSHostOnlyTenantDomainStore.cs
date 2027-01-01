using SufiChain.SufiPlatform.Tenants;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

/// <summary>
/// Host-only OSS has no tenant public hosts. CMS still resolves
/// <see cref="ITenantDomainStore"/> for the public-host gate.
/// </summary>
public sealed class SufiOSSHostOnlyTenantDomainStore : ITenantDomainStore
{
    public Task<string?> FindTenantNameByHostAsync(string host) =>
        Task.FromResult<string?>(null);

    public Task<string?> FindPrimaryHostAsync(Guid tenantId) =>
        Task.FromResult<string?>(null);

    public Task<IReadOnlyList<TenantPublicHost>> ListPublicHostsAsync() =>
        Task.FromResult<IReadOnlyList<TenantPublicHost>>(Array.Empty<TenantPublicHost>());
}
