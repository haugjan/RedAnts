using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Setup.Infrastructure;

public sealed class ShowSetupRepository(ShowDocuments documents) : IShowSetup
{
    public const string Key = "Show:Setup";
    public const string FormerTitlesKey = "Show:Titles";
    public const string FormerLedKey = "Show:Led";

    public async Task<ShowSetup> GetAsync()
    {
        if (await documents.LoadAsync(Key) is { } stored)
        {
            try { return (JsonSerializer.Deserialize<ShowSetup>(stored.Value, ShowJson.Options) ?? ShowSetup.Empty) with { Version = stored.Version }; }
            catch (JsonException e) { throw Unreadable(Key, e); }
        }
        return new ShowSetup(await FormerAsync<OverlayTitle>(FormerTitlesKey), await FormerAsync<LedTemplate>(FormerLedKey));
    }

    public async Task<ShowSetup> SaveAsync(ShowSetup setup) =>
        setup with { Version = await documents.SaveAsync(Key, JsonSerializer.Serialize(setup, ShowJson.Options), setup.Version) };

    private async Task<IReadOnlyList<T>> FormerAsync<T>(string key)
    {
        if (await documents.ReadAsync(key) is not { } json) return [];
        try { return JsonSerializer.Deserialize<List<T>>(json, ShowJson.Options) ?? []; }
        catch (JsonException e) { throw Unreadable(key, e); }
    }

    private static DomainException Unreadable(string key, JsonException e) =>
        new($"Die gespeicherten Einstellungen ({key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}");
}
