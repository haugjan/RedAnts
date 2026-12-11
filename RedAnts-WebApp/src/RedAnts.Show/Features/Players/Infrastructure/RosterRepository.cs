using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Players.Infrastructure;

public sealed class RosterRepository(ShowDocuments documents) : IRosterRepository
{
    public const string Key = "Show:Roster";

    public async Task<Roster> GetAsync()
    {
        if (await documents.LoadAsync(Key) is not { } stored) return Roster.Empty;
        try { return (JsonSerializer.Deserialize<Roster>(stored.Value, ShowJson.Options) ?? Roster.Empty) with { Version = stored.Version }; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Spielerinnen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public async Task<Roster> SaveAsync(Roster roster) =>
        roster with { Version = await documents.SaveAsync(Key, JsonSerializer.Serialize(roster, ShowJson.Options), roster.Version) };
}
