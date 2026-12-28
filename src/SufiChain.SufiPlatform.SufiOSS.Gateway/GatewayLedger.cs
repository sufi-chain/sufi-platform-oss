using Microsoft.Data.Sqlite;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public sealed class GatewayLedger
{
    private readonly string _path;
    private readonly object _gate = new();

    public GatewayLedger(string? path = null)
    {
        _path = path ?? GatewayPaths.LedgerPath();
    }

    public bool IsPaused { get; private set; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Idempotency (
              Key TEXT PRIMARY KEY,
              Tool TEXT NOT NULL,
              ResultJson TEXT NOT NULL,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Audit (
              Id TEXT PRIMARY KEY,
              Tool TEXT NOT NULL,
              Identity TEXT NOT NULL,
              LocalUserId TEXT NOT NULL,
              IdempotencyKey TEXT NOT NULL,
              Status TEXT NOT NULL,
              Detail TEXT,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Pending (
              IdempotencyKey TEXT PRIMARY KEY,
              Tool TEXT NOT NULL,
              PayloadJson TEXT NOT NULL,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS FileLinks (
              FileId TEXT PRIMARY KEY,
              TicketId TEXT NOT NULL,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS PreparedReplies (
              Id TEXT PRIMARY KEY,
              TicketId TEXT NOT NULL,
              Body TEXT NOT NULL,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS CustomerSessions (
              ContactKey TEXT PRIMARY KEY,
              SessionId TEXT NOT NULL,
              CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS State (
              Name TEXT PRIMARY KEY,
              Value TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
        IsPaused = ReadState(connection, "paused") == "1";
    }

    public string? FindIdempotentResult(string key)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT ResultJson, CreatedAt FROM Idempotency WHERE Key = $key";
        command.Parameters.AddWithValue("$key", key);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var created = reader.GetString(1);
        if (DateTime.TryParse(created, out var at) && DateTime.UtcNow - at.ToUniversalTime() > TimeSpan.FromHours(24))
        {
            reader.Close();
            using var expire = connection.CreateCommand();
            expire.CommandText = "DELETE FROM Idempotency WHERE Key = $key";
            expire.Parameters.AddWithValue("$key", key);
            expire.ExecuteNonQuery();
            return null;
        }

        return reader.GetString(0);
    }

    public void SavePending(string key, string tool, string payloadJson)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Pending (IdempotencyKey, Tool, PayloadJson, CreatedAt)
            VALUES ($key, $tool, $payload, $created)
            ON CONFLICT(IdempotencyKey) DO UPDATE SET PayloadJson = excluded.PayloadJson
            """;
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$tool", tool);
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public void Complete(
        string key,
        string tool,
        string identity,
        Guid localUserId,
        string resultJson,
        bool failAudit)
    {
        lock (_gate)
        {
            using var connection = Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                if (failAudit)
                {
                    throw new InvalidOperationException("Forced audit failure.");
                }

                InsertAudit(connection, transaction, tool, identity, localUserId, key, "completed", null);
                using (var idempotency = connection.CreateCommand())
                {
                    idempotency.Transaction = transaction;
                    idempotency.CommandText =
                        """
                        INSERT INTO Idempotency (Key, Tool, ResultJson, CreatedAt)
                        VALUES ($key, $tool, $result, $created)
                        ON CONFLICT(Key) DO UPDATE SET Tool = excluded.Tool, ResultJson = excluded.ResultJson, CreatedAt = excluded.CreatedAt
                        """;
                    idempotency.Parameters.AddWithValue("$key", key);
                    idempotency.Parameters.AddWithValue("$tool", tool);
                    idempotency.Parameters.AddWithValue("$result", resultJson);
                    idempotency.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
                    idempotency.ExecuteNonQuery();
                }

                using (var pending = connection.CreateCommand())
                {
                    pending.Transaction = transaction;
                    pending.CommandText = "DELETE FROM Pending WHERE IdempotencyKey = $key";
                    pending.Parameters.AddWithValue("$key", key);
                    pending.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                Pause(connection);
                throw;
            }
        }
    }

    public void RememberFileLink(Guid fileId, Guid ticketId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO FileLinks (FileId, TicketId, CreatedAt)
            VALUES ($file, $ticket, $created)
            ON CONFLICT(FileId) DO UPDATE SET TicketId = excluded.TicketId
            """;
        command.Parameters.AddWithValue("$file", fileId.ToString());
        command.Parameters.AddWithValue("$ticket", ticketId.ToString());
        command.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    public void ForgetFileLink(Guid fileId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM FileLinks WHERE FileId = $file";
        command.Parameters.AddWithValue("$file", fileId.ToString());
        command.ExecuteNonQuery();
    }

    public Guid RememberPreparedReply(Guid ticketId, string body)
    {
        var id = Guid.NewGuid();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO PreparedReplies (Id, TicketId, Body, CreatedAt)
            VALUES ($id, $ticket, $body, $created)
            """;
        command.Parameters.AddWithValue("$id", id.ToString());
        command.Parameters.AddWithValue("$ticket", ticketId.ToString());
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        return id;
    }

    public string RememberCustomerSession(string contactKey)
    {
        using var connection = Open();
        using (var existing = connection.CreateCommand())
        {
            existing.CommandText = "SELECT SessionId FROM CustomerSessions WHERE ContactKey = $key";
            existing.Parameters.AddWithValue("$key", contactKey);
            if (existing.ExecuteScalar() is string sessionId)
            {
                return sessionId;
            }
        }

        var created = Guid.NewGuid().ToString();
        using var insert = connection.CreateCommand();
        insert.CommandText =
            """
            INSERT INTO CustomerSessions (ContactKey, SessionId, CreatedAt)
            VALUES ($key, $session, $created)
            """;
        insert.Parameters.AddWithValue("$key", contactKey);
        insert.Parameters.AddWithValue("$session", created);
        insert.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        insert.ExecuteNonQuery();
        return created;
    }

    public int CustomerSessionCount()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM CustomerSessions";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int AuditCount()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Audit";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private void Pause(SqliteConnection connection)
    {
        IsPaused = true;
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO State (Name, Value) VALUES ('paused', '1')
            ON CONFLICT(Name) DO UPDATE SET Value = '1'
            """;
        command.ExecuteNonQuery();
    }

    private static void InsertAudit(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string tool,
        string identity,
        Guid localUserId,
        string key,
        string status,
        string? detail)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO Audit (Id, Tool, Identity, LocalUserId, IdempotencyKey, Status, Detail, CreatedAt)
            VALUES ($id, $tool, $identity, $user, $key, $status, $detail, $created)
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$tool", tool);
        command.Parameters.AddWithValue("$identity", identity);
        command.Parameters.AddWithValue("$user", localUserId.ToString());
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$detail", (object?)detail ?? DBNull.Value);
        command.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
    }

    private static string? ReadState(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM State WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);
        return command.ExecuteScalar() as string;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection($"Data Source={_path}");
        connection.Open();
        return connection;
    }
}
