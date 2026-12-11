using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

public sealed class LedMediaRepository(ShowDocuments documents) : ILedMediaRepository
{
    public const string Key = "Show:LedMedia";

    public async Task<LedMediaLibrary> GetAsync()
    {
        if (await documents.LoadAsync(Key) is not { } stored) return LedMediaLibrary.Empty;
        try { return (JsonSerializer.Deserialize<LedMediaLibrary>(stored.Value, ShowJson.Options) ?? LedMediaLibrary.Empty) with { Version = stored.Version }; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten LED-Medien ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public async Task<LedMediaLibrary> SaveAsync(LedMediaLibrary library) =>
        library with { Version = await documents.SaveAsync(Key, JsonSerializer.Serialize(library, ShowJson.Options), library.Version) };
}
