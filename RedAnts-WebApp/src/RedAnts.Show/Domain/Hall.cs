using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RedAnts.Show.Domain;

public sealed record HallDevices(
    string VmixHost = "",
    int VmixPort = 8099,
    string SednaHost = "",
    int SednaPort = 27182,
    string ClockType = "iCast",
    int ClockPort = 50085,
    string ClockSource = "",
    string ImageFolder = "",
    int PeriodMinutes = 20,
    int LedWidth = 1920,
    int LedHeight = 996,
    int LedSignalHeight = 1080,
    int BandWidth = 2304,
    int BandHeight = 192,
    int BandStrips = 4,
    string NdiMachine = "",
    string NdiSource = "",
    string NdiBandSource = "", string Ma3Host = "", int Ma3Port = 8000, string Ma3Prefix = "", string LightReset = "")
{
    // The band is one long strip that travels as a stack: its segments lie on top of each other
    // and the hall's system lays them side by side again. Dreifachturnhalle: four of 2304 × 192,
    // AXA Arena: six of 960 × 90.
    public int BandLength => BandWidth * BandStrips;

    public int BandSignalHeight => BandHeight * BandStrips;
}

public sealed record HallCapabilities(
    bool Sound = true,
    bool Clock = true,
    bool Vmix = true,
    bool Led = true,
    bool Light = false,
    bool Players = true)
{
    public static readonly HallCapabilities Default = new();
}

public sealed record LedTemplate(string Event, string Command);

public sealed record OverlayTitle(string Kind, string Input, int Channel, IReadOnlyDictionary<string, string> Fields);

public sealed partial record Hall(
    string Id,
    string Name,
    string AgentKey,
    int TeamId,
    int Season,
    HallDevices Devices,
    IReadOnlyList<LedTemplate> LedTemplates,
    IReadOnlyList<OverlayTitle> OverlayTitles,
    string? ActiveGameId = null,
    IReadOnlyList<Deck>? Decks = null,
    HallCapabilities? Offered = null,
    string BreakMusicId = "",
    bool Hidden = false,
    string DefaultScreen = "",
    PersonalSponsors? Sponsors = null,
    bool PlayerAnimations = false,
    string DefaultDeck = "",
    IReadOnlyList<string>? BoardDecks = null)
{
    public HallCapabilities Offers => Offered ?? HallCapabilities.Default;

    public PersonalSponsors SponsorLogos => Sponsors ?? PersonalSponsors.None;

    public const string FallbackScreen = "spiel-nla";

    public string Screen => DefaultScreen is { Length: > 0 } chosen ? chosen : FallbackScreen;

    public const int RedAntsWomen = 428665;

    public static Hall Create(string id, string name)
    {
        ValidationException.ThrowIfBlank(id, nameof(Id), "Kennung");
        ValidationException.ThrowIfBlank(name, nameof(Name), "Name");
        var slug = id.Trim().ToLowerInvariant();
        if (!IdPattern().IsMatch(slug))
            throw new ValidationException(nameof(Id), "Kennung: nur Kleinbuchstaben, Ziffern und Bindestrich, 2 bis 40 Zeichen.");
        return new Hall(slug, name.Trim(), NewKey(), RedAntsWomen, SeasonOf(SwissTime.Today), new HallDevices(), [], []);
    }

    public static int SeasonOf(DateOnly day) => day.Month >= 7 ? day.Year : day.Year - 1;

    public static string NewKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    public bool AcceptsKey(string? key) =>
        !string.IsNullOrEmpty(key)
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(AgentKey));

    public Hall Validated()
    {
        ValidationException.ThrowIfBlank(Name, nameof(Name), "Name");
        ValidationException.ThrowIfLongerThan(Name, 60, nameof(Name), "Name");
        if (Season is < 2020 or > 2100) throw new ValidationException(nameof(Season), "Saison: Jahr zwischen 2020 und 2100.");
        if (TeamId <= 0) throw new ValidationException(nameof(TeamId), "Team-ID von swissunihockey ist Pflicht.");
        return this with { Name = Name.Trim() };
    }

    public Hall WithActiveGame(string? gameId) =>
        this with { ActiveGameId = string.IsNullOrWhiteSpace(gameId) ? null : gameId.Trim() };

    public Hall WithNewKey() => this with { AgentKey = NewKey() };

    public Hall WithDevices(HallDevices devices)
    {
        foreach (var (port, device) in new[] { (devices.VmixPort, "vMix"), (devices.SednaPort, "sedna"), (devices.ClockPort, "Matchuhr"), (devices.Ma3Port, "grandMA3") })
            if (port is < 1 or > 65535)
                throw new ValidationException(nameof(Devices), $"Port für {device}: 1 bis 65535.");
        if (devices.PeriodMinutes is < 1 or > 60)
            throw new ValidationException(nameof(HallDevices.PeriodMinutes), "Drittel: 1 bis 60 Minuten.");
        return this with
        {
            Devices = devices with
            {
                VmixHost = devices.VmixHost.Trim(),
                SednaHost = devices.SednaHost.Trim(),
                Ma3Host = devices.Ma3Host.Trim(),
                Ma3Prefix = devices.Ma3Prefix.Trim().Trim('/'),
                LightReset = devices.LightReset.Trim(),
                ClockSource = devices.ClockSource.Trim(),
                ImageFolder = devices.ImageFolder.Trim(),
            },
        };
    }

    public Hall Offer(HallCapabilities offered) => this with { Offered = offered };

    public Hall UseScreen(string? screen) => this with { DefaultScreen = screen?.Trim() ?? "" };

    public static bool DeckShown(IReadOnlyList<string>? chosen, string? deckId) =>
        chosen is not { Count: > 0 } || chosen.Contains(deckId ?? "", StringComparer.OrdinalIgnoreCase);

    public bool ShowsDeck(string? deckId) => DeckShown(BoardDecks, deckId);

    public IReadOnlyList<BoardDeck> DecksShown(IReadOnlyList<BoardDeck> decks) => decks.Where(deck => ShowsDeck(deck.Id)).ToList();

    public Hall ShowDecks(IEnumerable<string> chosen, IReadOnlyList<BoardDeck> known)
    {
        var wanted = chosen.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var kept = known.Select(deck => deck.Id).Where(wanted.Contains).ToList();
        var shown = kept.Count == 0 || kept.Count == known.Count ? null : kept;
        var standard = DeckShown(shown, DefaultDeck) ? DefaultDeck : "";
        return this with { BoardDecks = shown, DefaultDeck = standard };
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,39}$")]
    private static partial Regex IdPattern();
}
