using Microsoft.Data.SqlClient;
using NPoco;

namespace RedAnts.Show.Infrastructure;

public sealed record ShowDocument(string Value, int Version);

public sealed class ShowDocuments(ShowDatabase database)
{
    public const string PreviousSuffix = ":Previous";

    private const string Select = "SELECT [Key],[Value],[UpdatedAt],[Version] FROM [show].[Settings] WHERE [Key] = @0";

    public async Task<string?> ReadAsync(string key) => (await LoadAsync(key))?.Value;

    public async Task<ShowDocument?> LoadAsync(string key)
    {
        var row = await database.RunAsync(db => db.FirstOrDefaultAsync<DJSettingRecord>(Select, key));
        return row?.Value is { Length: > 0 } value ? new ShowDocument(value, row.Version) : null;
    }

    public Task WriteAsync(string key, string value) => database.RunAsync(db => UpsertAsync(db, key, value, DateTime.UtcNow));

    public Task<int> SaveAsync(string key, string value, int expectedVersion) => database.RunAsync(async db =>
    {
        var now = DateTime.UtcNow;
        var stored = await db.FirstOrDefaultAsync<DJSettingRecord>(Select, key);
        if (stored is null)
        {
            if (expectedVersion != 0) throw Conflict();
            await InsertFirstAsync(db, key, value, now);
            return 1;
        }
        if (stored.Version != expectedVersion) throw Conflict();
        if (stored.Value is { Length: > 0 } previous) await UpsertAsync(db, key + PreviousSuffix, previous, now);
        var updated = await db.ExecuteAsync(
            "UPDATE [show].[Settings] SET [Value] = @0, [UpdatedAt] = @1, [Version] = @2 WHERE [Key] = @3 AND [Version] = @4",
            value, now, expectedVersion + 1, key, expectedVersion);
        if (updated == 0) throw Conflict();
        return expectedVersion + 1;
    });

    private static async Task UpsertAsync(IDatabase db, string key, string value, DateTime now)
    {
        var updated = await db.ExecuteAsync(
            "UPDATE [show].[Settings] SET [Value] = @0, [UpdatedAt] = @1 WHERE [Key] = @2", value, now, key);
        if (updated == 0)
            await db.InsertAsync(new DJSettingRecord { Key = key, Value = value, UpdatedAt = now });
    }

    private static async Task InsertFirstAsync(IDatabase db, string key, string value, DateTime now)
    {
        try { await db.InsertAsync(new DJSettingRecord { Key = key, Value = value, UpdatedAt = now, Version = 1 }); }
        catch (SqlException e) when (e.Number is 2627 or 2601) { throw Conflict(); }
    }

    private static ConcurrencyException Conflict() =>
        new("Jemand anders hat diese Daten zwischenzeitlich gespeichert. Bitte die Seite neu laden und die Änderung wiederholen.");
}
