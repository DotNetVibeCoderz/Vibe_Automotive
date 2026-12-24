using System.Runtime.CompilerServices;
using Automotive.Net.Core;
using Microsoft.Data.Sqlite;

namespace Automotive.Net.Adapters.Sqlite;

/// <summary>Local-first storage in one SQLite file: entities as JSON documents and an outbox for later synchronisation.</summary>
public sealed class SqliteStore : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <param name="path">Database file, or <c>:memory:</c>.</param>
    public SqliteStore(string path)
    {
        _connection = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        _connection.Open();
        using var c = _connection.CreateCommand();
        c.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS entity (kind TEXT NOT NULL, id TEXT NOT NULL, json TEXT NOT NULL, PRIMARY KEY (kind, id)) WITHOUT ROWID;
            CREATE TABLE IF NOT EXISTS outbox (id TEXT PRIMARY KEY, type TEXT NOT NULL, payload TEXT NOT NULL, created TEXT NOT NULL, attempts INTEGER NOT NULL, sent TEXT);
            CREATE TABLE IF NOT EXISTS inbox (id TEXT PRIMARY KEY) WITHOUT ROWID;
            """;
        c.ExecuteNonQuery();
    }

    public IRepository<T> Repository<T>() where T : class, IEntity => new SqliteRepository<T>(this);
    public IOutboxStore Outbox => new SqliteOutbox(this);

    internal async ValueTask<TResult> ExecuteAsync<TResult>(string sql, Func<SqliteCommand, CancellationToken, Task<TResult>> run, CancellationToken token, params (string Name, object? Value)[] parameters)
    {
        // One connection, one command at a time: SQLite serialises writers anyway.
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            using var c = _connection.CreateCommand();
            c.CommandText = sql;
            foreach (var (name, value) in parameters) c.Parameters.AddWithValue(name, value ?? DBNull.Value);
            return await run(c, token).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public void Dispose() { _connection.Dispose(); _gate.Dispose(); }
}

internal sealed class SqliteRepository<T>(SqliteStore store) : IRepository<T> where T : class, IEntity
{
    private static readonly string Kind = typeof(T).Name;

    public ValueTask<T?> FindAsync(string id, CancellationToken cancellationToken = default) =>
        store.ExecuteAsync("SELECT json FROM entity WHERE kind = $k AND id = $i", async (c, t) => await c.ExecuteScalarAsync(t).ConfigureAwait(false) is string s ? AutomotiveJson.Deserialize<T>(s) : null, cancellationToken, ("$k", Kind), ("$i", id));

    public async ValueTask SaveAsync(T entity, CancellationToken cancellationToken = default) =>
        await store.ExecuteAsync("INSERT INTO entity VALUES ($k, $i, $j) ON CONFLICT (kind, id) DO UPDATE SET json = $j", (c, t) => c.ExecuteNonQueryAsync(t), cancellationToken, ("$k", Kind), ("$i", entity.Id), ("$j", AutomotiveJson.Serialize(entity))).ConfigureAwait(false);

    public async ValueTask<bool> DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        await store.ExecuteAsync("DELETE FROM entity WHERE kind = $k AND id = $i", (c, t) => c.ExecuteNonQueryAsync(t), cancellationToken, ("$k", Kind), ("$i", id)).ConfigureAwait(false) > 0;

    public async IAsyncEnumerable<T> ListAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Read in pages so that callers may save entities while they enumerate.
        string last = "";
        while (true)
        {
            var page = await store.ExecuteAsync("SELECT id, json FROM entity WHERE kind = $k AND id > $l ORDER BY id LIMIT 200", async (c, t) =>
            {
                var rows = new List<(string Id, string Json)>();
                using var r = await c.ExecuteReaderAsync(t).ConfigureAwait(false);
                while (await r.ReadAsync(t).ConfigureAwait(false)) rows.Add((r.GetString(0), r.GetString(1)));
                return rows;
            }, cancellationToken, ("$k", Kind), ("$l", last)).ConfigureAwait(false);
            if (page.Count == 0) yield break;
            foreach (var (_, json) in page) yield return AutomotiveJson.Deserialize<T>(json);
            last = page[^1].Id;
        }
    }
}

internal sealed class SqliteOutbox(SqliteStore store) : IOutboxStore
{
    public async ValueTask AddAsync(OutboxMessage message, CancellationToken cancellationToken = default) =>
        await store.ExecuteAsync("INSERT INTO outbox VALUES ($i, $t, $p, $c, $a, $s)", (c, t) => c.ExecuteNonQueryAsync(t), cancellationToken,
            ("$i", message.Id.ToString("N")), ("$t", message.Type), ("$p", message.Payload), ("$c", message.CreatedAt.UtcDateTime.ToString("O")), ("$a", message.Attempts), ("$s", message.SentAt?.UtcDateTime.ToString("O"))).ConfigureAwait(false);

    public ValueTask<IReadOnlyList<OutboxMessage>> PendingAsync(int max, CancellationToken cancellationToken = default) =>
        store.ExecuteAsync("SELECT id, type, payload, created, attempts FROM outbox WHERE sent IS NULL ORDER BY created, rowid LIMIT $m", async (c, t) =>
        {
            var rows = new List<OutboxMessage>();
            using var r = await c.ExecuteReaderAsync(t).ConfigureAwait(false);
            while (await r.ReadAsync(t).ConfigureAwait(false))
                rows.Add(new(Guid.Parse(r.GetString(0)), r.GetString(1), r.GetString(2), DateTimeOffset.Parse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind), r.GetInt32(4)));
            return (IReadOnlyList<OutboxMessage>)rows;
        }, cancellationToken, ("$m", max));

    public async ValueTask UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default) =>
        await store.ExecuteAsync("UPDATE outbox SET attempts = $a, sent = $s WHERE id = $i", (c, t) => c.ExecuteNonQueryAsync(t), cancellationToken,
            ("$i", message.Id.ToString("N")), ("$a", message.Attempts), ("$s", message.SentAt?.UtcDateTime.ToString("O"))).ConfigureAwait(false);

    public async ValueTask<bool> TryAcceptAsync(Guid messageId, CancellationToken cancellationToken = default) =>
        await store.ExecuteAsync("INSERT OR IGNORE INTO inbox VALUES ($i)", (c, t) => c.ExecuteNonQueryAsync(t), cancellationToken, ("$i", messageId.ToString("N"))).ConfigureAwait(false) > 0;
}
