using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;

namespace RedAnts.Show.Features.Players.Infrastructure;

public sealed class RosterRepository(IDJSettings settings) : IRosterRepository
{
    public const string Key = "Show:Roster";

    public async Task<Roster> GetAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(Key) is not { Length: > 0 } json) return Roster.Empty;
        try { return JsonSerializer.Deserialize<Roster>(json, ShowJson.Options) ?? Roster.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Spielerinnen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(Roster roster) =>
        settings.SetAsync(Key, JsonSerializer.Serialize(roster, ShowJson.Options));
}