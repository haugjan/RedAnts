using System.Globalization;
using System.Text;
using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.Board;

public sealed record LedClipJob(
    string Clip,
    string Penalty,
    string First,
    string Last,
    string Number,
    string? Photo,
    IReadOnlyList<string> Sponsors,
    string Club,
    string? Logo);

public sealed class LedClipJobs(RosterPayload roster, Game? game, PreviewTeams teams)
{
    public const string Page = "/_content/RedAnts.Show/show/led/preview.html";

    const int MaxSponsors = 3;
    const int ShortestPart = 3;

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static readonly LedClipJobs None = new(new RosterPayload([]), null, PreviewTeams.Sample);

    public string Url(LedClip clip) => Page + "#" + Uri.EscapeDataString(JsonSerializer.Serialize(Job(clip), Json));

    public LedClipJob Job(LedClip clip)
    {
        var home = clip.Side != "away";
        var team = game is { } known ? PreviewTeams.Team(known, clip.Side) : null;
        var teamName = team?.LongName is { Length: > 0 } longName ? longName : teams.Of(clip.Side);
        var club = (home ? roster.Clubs.FirstOrDefault(c => c.IsHome) : null) ?? ClubOf(teamName, team?.ShortName ?? "");
        var player = club is null ? null : PlayerOf(club, clip.Player);
        var (first, last) = player is { } found ? (found.FirstName, found.LastName) : Split(clip.Player.Name);
        return new LedClipJob(
            clip.Kind,
            clip.Penalty,
            first,
            last,
            clip.Player.Number > 0 ? clip.Player.Number.ToString(CultureInfo.InvariantCulture) : "",
            player?.Portrait,
            home && player is not null ? player.Sponsors.Take(MaxSponsors).ToList() : [],
            club?.Name is { Length: > 0 } name ? name : teamName,
            home ? null : club?.Logo);
    }

    RosterClubPayload? ClubOf(string longName, string shortName)
    {
        var names = new[] { Key(longName), Key(shortName) }.Where(name => name.Length > 0).Distinct().ToList();
        if (names.Count == 0) return null;
        var keyed = roster.Clubs.Select(club => (club, key: Key(club.Name))).Where(entry => entry.key.Length > 0).ToList();
        if (keyed.FirstOrDefault(entry => names.Contains(entry.key)) is { club: { } exact }) return exact;
        return keyed
            .Select(entry => (entry.club, overlap: names.Max(name => Overlap(entry.key, name))))
            .Where(entry => entry.overlap >= ShortestPart)
            .OrderByDescending(entry => entry.overlap)
            .Select(entry => entry.club)
            .FirstOrDefault();
    }

    static int Overlap(string club, string team) =>
        club.Contains(team, StringComparison.Ordinal) ? team.Length
        : team.Contains(club, StringComparison.Ordinal) ? club.Length
        : 0;

    static RosterPlayerPayload? PlayerOf(RosterClubPayload club, Player player)
    {
        var name = Key(player.Name);
        var byNumber = club.Players.Where(candidate => player.Number > 0 && int.TryParse(candidate.Number, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number == player.Number).ToList();
        var byName = club.Players.Where(candidate => name.Length > 0 && (name == Key(candidate.FirstName + candidate.LastName) || name == Key(candidate.LastName + candidate.FirstName))).ToList();
        return byNumber.FirstOrDefault(byName.Contains) ?? byName.FirstOrDefault() ?? byNumber.FirstOrDefault();
    }

    static (string First, string Last) Split(string name)
    {
        var trimmed = name.Trim();
        var space = trimmed.IndexOf(' ');
        return space < 1 ? ("", trimmed) : (trimmed[..space], trimmed[(space + 1)..].Trim());
    }

    public static string Key(string? text) =>
        new((text ?? "").Normalize(NormalizationForm.FormD)
            .Where(letter => char.IsLetterOrDigit(letter) && CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            .Select(char.ToLowerInvariant)
            .Select(letter => letter switch { 'ø' => 'o', 'ł' => 'l', 'đ' => 'd', 'ß' => 's', _ => letter })
            .ToArray());
}
