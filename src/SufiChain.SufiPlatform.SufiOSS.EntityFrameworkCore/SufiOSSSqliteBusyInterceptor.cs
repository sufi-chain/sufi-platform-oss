using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SufiChain.SufiPlatform.SufiOSS;

/// <summary>
/// Enables SQLite WAL and a busy timeout so background workers and UI writes can share one file.
/// </summary>
public sealed class SufiOSSSqliteBusyInterceptor : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        ApplyPragmas(connection);
    }

    public override Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        ApplyPragmas(connection);
        return Task.CompletedTask;
    }

    private static void ApplyPragmas(DbConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA busy_timeout=30000; PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;";
        command.ExecuteNonQuery();
    }
}
