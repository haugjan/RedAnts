using System.Globalization;
using System.Text;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

public static class RosterLookup
{
    const int ShortestPart = 3;

    public static RosterMatch? Find(RosterPayload? roster, GameTeam team, Player player, bool home)
    {
        if (roster is not { Clubs.Count: > 0 }) return null;
        var club = (home ? roster.Clubs.FirstOrDefault(c => c.IsHome) : null) ?? ClubOf(roster.Clubs, team);
        return club is null ? null : new RosterMatch(club, PlayerOf(club, player));
    }

    static readonly Dictionary<char, char> Plain = new (char Letter, string Marked)[]
    {
        ('a', "àáâãäåāăąǎȁȃ"), ('c', "çćĉċč"), ('d', "ďđ"), ('e', "èéêëēĕėęěȅȇ"), ('g', "ĝğġģ"), ('h', "ĥħ"),
        ('i', "ìíîïĩīĭįıǐ"), ('j', "ĵ"), ('k', "ķ"), ('l', "ĺļľŀł"), ('n', "ñńņňŉ"), ('o', "òóôõöøōŏőǒ"),
        ('r', "ŕŗř"), ('s', "śŝşšș"), ('t', "ţťŧț"), ('u', "ùúûüũūŭůűųǔ"), ('w', "ŵ"), ('y', "ýÿŷ"), ('z', "źżž"),
    }.SelectMany(entry => entry.Marked.Select(marked => (marked, entry.Letter))).ToDictionary(pair => pair.marked, pair => pair.Letter);

    public static string Key(string? text) =>
        new((text ?? "").Normalize(NormalizationForm.FormD)
            .Where(letter => char.IsLetterOrDigit(letter) && CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            .Select(char.ToLowerInvariant)
            .Select(letter => Plain.GetValueOrDefault(letter, letter))
            .ToArray());

    static RosterClubPayload? ClubOf(IReadOnlyList<RosterClubPayload> clubs, GameTeam team)
    {
        var names = new[] { Key(team.LongName), Key(team.ShortName) }.Where(name => name.Length > 0).Distinct().ToList();
        if (names.Count == 0) return null;
        var keyed = clubs.Select(club => (club, key: Key(club.Name))).Where(entry => entry.key.Length > 0).ToList();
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
        var byNumber = club.Players.Where(candidate => SameNumber(candidate, player)).ToList();
        var byName = club.Players.Where(candidate => SameName(candidate, player)).ToList();
        return byNumber.FirstOrDefault(byName.Contains) ?? byName.FirstOrDefault() ?? byNumber.FirstOrDefault();
    }

    static bool SameNumber(RosterPlayerPayload candidate, Player player) =>
        player.Number > 0
        && int.TryParse(candidate.Number, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
        && number == player.Number;

    static bool SameName(RosterPlayerPayload candidate, Player player)
    {
        var name = Key(player.Name);
        return name.Length > 0
            && (name == Key(candidate.FirstName + candidate.LastName) || name == Key(candidate.LastName + candidate.FirstName));
    }
}
