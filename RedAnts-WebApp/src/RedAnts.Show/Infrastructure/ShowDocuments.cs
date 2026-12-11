using NPoco;

namespace RedAnts.Show.Infrastructure;

public sealed class ShowDocuments(ShowDatabase database)
{
    public async Task<string?> ReadAsync(string key)
    {
        var row = await database.RunAsync(db => db.FirstOrDefaultAsync<DJSettingRecord>(
            "SELECT [Key],[Value],[UpdatedAt] FROM [show].[Settings] WHERE [Key] = @0", key));
        return row?.Value is { Length: > 0 } value ? value : null;
    }

    public Task WriteAsync(string key, string value) => database.RunAsync(async db =>
    {
        var now = DateTime.UtcNow;
        var updated = await db.ExecuteAsync(
            "UPDATE [show].[Settings] SET [Value] = @0, [UpdatedAt] = @1 WHERE [Key] = @2", value, now, key);
        if (updated == 0)
            await db.InsertAsync(new DJSettingRecord { Key = key, Value = value, UpdatedAt = now });
    });
}
