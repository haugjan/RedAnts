using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Setup.Infrastructure;

public sealed class ShowSetupRepository(ShowDocuments documents) : IShowSetup
{
    public const string TitlesKey = "Show:Titles";
    public const string LedKey = "Show:Led";

    public async Task<ShowSetup> GetAsync() =>
        new ShowSetup(await ReadAsync<OverlayTitle>(TitlesKey), await ReadAsync<LedTemplate>(LedKey));

    public async Task SaveAsync(ShowSetup setup)
    {
        await documents.WriteAsync(TitlesKey, JsonSerializer.Serialize(setup.Titles, ShowJson.Options));
        await documents.WriteAsync(LedKey, JsonSerializer.Serialize(setup.Led, ShowJson.Options));
    }

    private async Task<IReadOnlyList<T>> ReadAsync<T>(string key)
    {
        if (await documents.ReadAsync(key) is not { } json) return [];
        try { return JsonSerializer.Deserialize<List<T>>(json, ShowJson.Options) ?? []; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Einstellungen ({key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }
}
