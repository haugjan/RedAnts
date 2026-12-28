namespace RedAnts.Ticketing.Domain;

public sealed class Event
{
    private static readonly string[] OpponentSeparators = [" vs. ", " vs ", " gegen ", " – ", " - "];

    public int Id { get; private set; }
    public string Name { get; private set; }
    public string? Text { get; private set; }
    public int SeasonId { get; private set; }
    public DateOnly Date { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public bool TimeUnknown { get; private set; }
    public int VenueId { get; private set; }
    public EventStatus Status { get; private set; }
    public string? ImageUrl { get; private set; }
    public string? HomeTeamLogoUrl { get; private set; }
    public string? AwayTeamLogoUrl { get; private set; }
    public string? AccessSecret { get; private set; }
    public string? Opponent { get; private set; }
    public string? Competition { get; private set; }

    public string OpponentName => string.IsNullOrWhiteSpace(Opponent) ? OpponentFromName(Name) : Opponent.Trim();

    private Event(int id, string name, string? text, int seasonId, DateOnly date, TimeOnly startTime,
        bool timeUnknown, int venueId, EventStatus status, string? imageUrl, string? homeTeamLogoUrl,
        string? awayTeamLogoUrl, string? accessSecret, string? opponent, string? competition)
    {
        Id = id;
        Name = name;
        Text = text;
        SeasonId = seasonId;
        Date = date;
        StartTime = startTime;
        TimeUnknown = timeUnknown;
        VenueId = venueId;
        Status = status;
        ImageUrl = imageUrl;
        HomeTeamLogoUrl = homeTeamLogoUrl;
        AwayTeamLogoUrl = awayTeamLogoUrl;
        AccessSecret = accessSecret;
        Opponent = opponent;
        Competition = competition;
    }

    public static Event FromPersistence(int id, string name, string? text, int seasonId, DateOnly date,
        TimeOnly startTime, bool timeUnknown, int venueId, EventStatus status, string? imageUrl,
        string? homeTeamLogoUrl, string? awayTeamLogoUrl, string? accessSecret,
        string? opponent = null, string? competition = null) =>
        new(id, name ?? "", text, seasonId, date, startTime, timeUnknown, venueId, status,
            imageUrl, homeTeamLogoUrl, awayTeamLogoUrl, accessSecret, opponent, competition);

    public static string OpponentFromName(string? eventName)
    {
        var name = (eventName ?? "").Trim();
        foreach (var separator in OpponentSeparators)
        {
            var at = name.IndexOf(separator, StringComparison.OrdinalIgnoreCase);
            if (at >= 0) return name[(at + separator.Length)..].Trim();
        }
        return name;
    }
}
