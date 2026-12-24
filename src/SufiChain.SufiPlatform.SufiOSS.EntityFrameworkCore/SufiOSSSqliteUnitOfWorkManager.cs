using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// Shared-file SQLite cannot host one write transaction per module DbContext.
/// Explicit <c>isTransactional: true</c> callers still begin IMMEDIATE transactions
/// even when the default transaction behavior is disabled, so this manager keeps
/// every unit of work non-transactional. SaveChanges still commits each context.
/// </summary>
public sealed class SufiOSSSqliteUnitOfWorkManager : IUnitOfWorkManager
{
    private readonly UnitOfWorkManager _inner;

    public SufiOSSSqliteUnitOfWorkManager(UnitOfWorkManager inner)
    {
        _inner = inner;
    }

    public IUnitOfWork? Current => _inner.Current;

    public IUnitOfWork Begin(AbpUnitOfWorkOptions options, bool requiresNew = false)
    {
        return _inner.Begin(WithoutTransaction(options), requiresNew);
    }

    public void BeginReserved(string reservationName, AbpUnitOfWorkOptions options)
    {
        _inner.BeginReserved(reservationName, WithoutTransaction(options));
    }

    public IUnitOfWork Reserve(string reservationName, bool requiresNew = false)
    {
        return _inner.Reserve(reservationName, requiresNew);
    }

    public bool TryBeginReserved(string reservationName, AbpUnitOfWorkOptions options)
    {
        return _inner.TryBeginReserved(reservationName, WithoutTransaction(options));
    }

    private static AbpUnitOfWorkOptions WithoutTransaction(AbpUnitOfWorkOptions options)
    {
        var sqliteOptions = options.Clone();
        sqliteOptions.IsTransactional = false;
        return sqliteOptions;
    }
}
