# Automotive.Net.Adapters.Sqlite

[All packages](README.md)

## SqliteStore

`class` in `Automotive.Net.Adapters.Sqlite`

Local-first storage in one SQLite file: entities as JSON documents and an outbox for later synchronisation.

| Member | Description |
|---|---|
| `new SqliteStore(string path)` |  |
| `IOutboxStore Outbox` |  |
| `IRepository<T> Repository<T>()` |  |
| `void Dispose()` |  |
