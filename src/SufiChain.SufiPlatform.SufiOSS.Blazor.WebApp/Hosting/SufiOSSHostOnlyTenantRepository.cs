using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.Hosting;

/// <summary>
/// Host-only OSS has no tenant store. CMS still asks for <see cref="ITenantRepository"/>
/// while it seeds the custom-domain host index, so this repository stays empty.
/// </summary>
public sealed class SufiOSSHostOnlyTenantRepository : ITenantRepository
{
    public bool? IsChangeTrackingEnabled => false;

    public string? EntityName { get; set; }

    public string ProviderName => "SufiOSSHostOnly";

    public Task<Tenant?> FindAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        Task.FromResult<Tenant?>(null);

    public Task<Tenant> GetAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default) =>
        throw new EntityNotFoundException(typeof(Tenant), id);

    public Task<List<Tenant>> GetListAsync(bool includeDetails = false, CancellationToken cancellationToken = default) =>
        Task.FromResult(new List<Tenant>());

    public Task<long> GetCountAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<List<Tenant>> GetPagedListAsync(
        int skipCount,
        int maxResultCount,
        string sorting,
        bool includeDetails = false,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new List<Tenant>());

    public Task<Tenant> InsertAsync(Tenant entity, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task InsertManyAsync(IEnumerable<Tenant> entities, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task<Tenant> UpdateAsync(Tenant entity, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task UpdateManyAsync(IEnumerable<Tenant> entities, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task DeleteAsync(Tenant entity, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task DeleteAsync(Guid id, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task DeleteManyAsync(IEnumerable<Tenant> entities, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task DeleteManyAsync(IEnumerable<Guid> ids, bool autoSave = false, CancellationToken cancellationToken = default) =>
        throw HostOnly();

    public Task<Tenant> FindByNameAsync(
        string normalizedName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<Tenant>(null!);

    public Task<Tenant> FindByDatabaseNameAsync(
        string databaseName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<Tenant>(null!);

    public Task<Tenant> FindByPrimarySubdomainAsync(
        string primarySubdomain,
        bool includeDetails = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<Tenant>(null!);

    public Task<Tenant> FindByDomainHostAsync(
        string host,
        bool includeDetails = true,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<Tenant>(null!);

    public Task<List<Tenant>> GetListAsync(
        string sorting = null!,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string filter = null!,
        bool includeDetails = false,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new List<Tenant>());

    public Task<long> GetCountAsync(string filter = null!, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<List<Tenant>> GetListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new List<Tenant>());

    private static InvalidOperationException HostOnly() =>
        new("SufiOSS is host-only and does not store tenants.");
}
