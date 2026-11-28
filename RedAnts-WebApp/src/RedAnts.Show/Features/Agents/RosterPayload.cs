using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Agents;

public sealed record RosterPayload(IReadOnlyList<RosterClubPayload> Clubs)
{
    public static IReadOnlyCollection<string> PictureKeys(Roster roster) =>
        roster.Teams
            .SelectMany(club => club.Members.SelectMany(player => player.SponsorLogos.Prepend(player.Portrait)).Prepend(club.Logo))
            .OfType<string>()
            .Where(key => key.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static RosterPayload From(Roster roster, IReadOnlyDictionary<string, string> urls)
    {
        string? Url(string? key) => key is { Length: > 0 } && urls.TryGetValue(key, out var url) && url.Length > 0 ? url : null;

        return new RosterPayload(roster.Teams.Select(club => new RosterClubPayload(
                club.Id,
                club.Name,
                Url(club.Logo),
                club.IsHome,
                club.Members.Select(player => new RosterPlayerPayload(
                        player.Id,
                        player.FirstName,
                        player.LastName,
                        player.Number,
                        Url(player.Portrait),
                        player.SponsorLogos.Select(Url).OfType<string>().ToList(),
                        player.Team))
                    .ToList()))
            .ToList());
    }
}
