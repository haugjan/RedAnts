using System.Text.Json.Serialization;
namespace RedAnts.Show.Domain;

public sealed record RosterPlayer(
    string Id,
    string FirstName,
    string LastName,
    string? Number = null,
    string? SwissUnihockeyId = null,
    string? Portrait = null,
    IReadOnlyList<string>? Sponsors = null,
    string? Team = null)
{
    public const int MaxSponsors = 3;

    public IReadOnlyList<string> SponsorLogos => Sponsors ?? [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public sealed record RosterClub(
    string Id,
    string Name,
    string? Logo = null,
    bool IsHome = false,
    IReadOnlyList<RosterPlayer>? Players = null)
{
    public IReadOnlyList<RosterPlayer> Members => Players ?? [];

    public string? PictureOf(RosterPlayer player) => player.Portrait ?? Logo;
}

public sealed record Roster(IReadOnlyList<RosterClub>? Clubs = null, [property: JsonIgnore] int Version = 0)
{
    public static readonly Roster Empty = new();

    public IReadOnlyList<RosterClub> Teams => Clubs ?? [];

    public RosterClub? Club(string id) => Teams.FirstOrDefault(club => club.Id == id);

    public RosterClub? ClubNamed(string name) => Teams.FirstOrDefault(club => string.Equals(club.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string NameKey(string firstName, string lastName) =>
        new string($"{firstName}{lastName}".Normalize(System.Text.NormalizationForm.FormD)
            .Where(letter => char.IsLetter(letter) && System.Globalization.CharUnicodeInfo.GetUnicodeCategory(letter) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(char.ToLowerInvariant)
            .ToArray());

    public static string NewId() => Guid.NewGuid().ToString("N")[..12];

    public Roster Validated()
    {
        var clubs = Teams.Select(Clean).ToList();

        if (clubs.FirstOrDefault(club => club.Name.Length == 0) is not null)
            throw new DomainException("Jeder Verein braucht einen Namen.");

        if (clubs.GroupBy(club => club.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1) is { } twice)
            throw new DomainException($"Den Verein «{twice.Key}» gibt es zweimal.");

        if (clubs.Count(club => club.IsHome) > 1)
            throw new DomainException("Nur ein Verein kann der eigene sein.");

        foreach (var club in clubs)
        {
            if (club.Members.FirstOrDefault(player => player.FirstName.Length == 0 && player.LastName.Length == 0) is not null)
                throw new DomainException($"{club.Name}: Jede Spielerin braucht einen Vor- oder Nachnamen.");

            if (club.Members.FirstOrDefault(player => player.SponsorLogos.Count > RosterPlayer.MaxSponsors) is { } crowded)
                throw new DomainException($"{club.Name}: {crowded.FullName} hat mehr als {RosterPlayer.MaxSponsors} Sponsoren.");

            if (club.Members.FirstOrDefault(player => player.Number is { } number && !IsNumber(number)) is { } wrong)
                throw new DomainException($"{club.Name}: Die Stammnummer von {wrong.FullName} ist keine Zahl.");

            if (club.Members.FirstOrDefault(player => player.SwissUnihockeyId is { } id && !id.All(char.IsAsciiDigit)) is { } odd)
                throw new DomainException($"{club.Name}: Die Swiss-Unihockey-ID von {odd.FullName} besteht nur aus Ziffern.");
        }

        var ids = clubs.SelectMany(club => club.Members.Select(player => (club, player)))
            .Where(entry => entry.player.SwissUnihockeyId is not null)
            .GroupBy(entry => entry.player.SwissUnihockeyId)
            .FirstOrDefault(group => group.Count() > 1);
        if (ids is not null)
            throw new DomainException($"Die Swiss-Unihockey-ID {ids.Key} ist mehreren Spielerinnen zugeordnet: {string.Join(", ", ids.Select(entry => entry.player.FullName))}.");

        return this with { Clubs = clubs };
    }

    private static RosterClub Clean(RosterClub club) => club with
    {
        Id = string.IsNullOrWhiteSpace(club.Id) ? NewId() : club.Id.Trim(),
        Name = (club.Name ?? "").Trim(),
        Logo = Blank(club.Logo),
        Players = club.Members.Select(Clean).ToList(),
    };

    private static RosterPlayer Clean(RosterPlayer player) => player with
    {
        Id = string.IsNullOrWhiteSpace(player.Id) ? NewId() : player.Id.Trim(),
        FirstName = (player.FirstName ?? "").Trim(),
        LastName = (player.LastName ?? "").Trim(),
        Number = Blank(player.Number),
        SwissUnihockeyId = Blank(player.SwissUnihockeyId),
        Portrait = Blank(player.Portrait),
        Sponsors = player.SponsorLogos.Select(Blank).OfType<string>().ToList(),
        Team = Blank(player.Team),
    };

    private static bool IsNumber(string number) => number.Length is > 0 and <= 3 && number.All(char.IsAsciiDigit);

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
