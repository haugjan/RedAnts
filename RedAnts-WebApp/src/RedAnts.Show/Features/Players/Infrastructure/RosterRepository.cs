using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Players.Infrastructure;

public sealed class RosterRepository(ShowDocuments documents) : IRosterRepository
{
    public const string Key = "Show:Roster";

    public async Task<Roster> GetAsync()
    {
        if (await documents.ReadAsync(Key) is not { } json) return Roster.Empty;
        try { return JsonSerializer.Deserialize<Roster>(json, ShowJson.Options) ?? Roster.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Spielerinnen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(Roster roster) =>
        documents.WriteAsync(Key, JsonSerializer.Serialize(roster, ShowJson.Options));
}
