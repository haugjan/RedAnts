using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

public sealed class LedMediaRepository(IDJSettings settings) : ILedMediaRepository
{
    public const string Key = "Show:LedMedia";

    public async Task<LedMediaLibrary> GetAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(Key) is not { Length: > 0 } json) return LedMediaLibrary.Empty;
        try { return JsonSerializer.Deserialize<LedMediaLibrary>(json, ShowJson.Options) ?? LedMediaLibrary.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten LED-Medien ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(LedMediaLibrary library) =>
        settings.SetAsync(Key, JsonSerializer.Serialize(library, ShowJson.Options));
}
