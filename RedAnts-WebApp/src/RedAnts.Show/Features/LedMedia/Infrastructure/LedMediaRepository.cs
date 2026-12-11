using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

public sealed class LedMediaRepository(ShowDocuments documents) : ILedMediaRepository
{
    public const string Key = "Show:LedMedia";

    public async Task<LedMediaLibrary> GetAsync()
    {
        if (await documents.ReadAsync(Key) is not { } json) return LedMediaLibrary.Empty;
        try { return JsonSerializer.Deserialize<LedMediaLibrary>(json, ShowJson.Options) ?? LedMediaLibrary.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten LED-Medien ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(LedMediaLibrary library) =>
        documents.WriteAsync(Key, JsonSerializer.Serialize(library, ShowJson.Options));
}
