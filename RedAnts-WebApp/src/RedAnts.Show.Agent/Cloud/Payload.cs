using System.Text.Json;
using System.Text.Json.Serialization;

namespace RedAnts.Show.Agent.Cloud;

public static class PayloadJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static readonly JsonSerializerOptions Pretty = new(Options) { WriteIndented = true };
}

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

public sealed record PersonalSponsors(
    string HomeFolder = "",
    string AwayFolder = "",
    IReadOnlyDictionary<string, int>? Home = null,
    IReadOnlyDictionary<string, int>? Away = null,
    bool OnGoal = true,
    bool OnPenalty = true,
    bool OnName = true,
    bool OnBestPlayer = true,
    string BorderColor = PersonalSponsors.DefaultBorder)
{
    public const string DefaultBorder = "#FFF000";
    public const string CoachKey = "coach";
    public const string TopScorerKey = "00";

    public static readonly PersonalSponsors None = new();

    private static readonly IReadOnlyDictionary<string, int> Nothing = new Dictionary<string, int>();

    public string Folder(string side) => IsAway(side) ? AwayFolder : HomeFolder;

    public int Count(string side, string key) =>
        ((IsAway(side) ? Away : Home) ?? Nothing).TryGetValue(key, out var count) ? count : 0;

    public string? Logo(string side, string key, int index = 1) =>
        index >= 1 && Count(side, key) >= index && Folder(side).Length > 0
            ? Join(Folder(side), $"{key}_{index}.png")
            : null;

    public bool Shows(string titleKind) => titleKind.ToLowerInvariant() switch
    {
        "player_event" => OnGoal,
        "penalty" => OnPenalty,
        "name" => OnName,
        "bestplayer" => OnBestPlayer,
        CoachKey => true,
        _ => false,
    };

    public string Border => BorderColor is { Length: > 0 } chosen ? chosen : DefaultBorder;

    private static bool IsAway(string side) => side.Equals("away", StringComparison.OrdinalIgnoreCase);

    private static string Join(string folder, string file)
    {
        var trimmed = folder.TrimEnd('/', '\\');
        var separator = trimmed.Contains('/') && !trimmed.Contains('\\') ? "/" : "\\";
        return trimmed + separator + file;
    }
}

public sealed record AutomationRule(string StateId, string Value, string SceneId);

public static class KeyKinds
{
    public const string Empty = "leer";
    public const string Music = "musik";
    public const string Steps = "befehle";
    public const string Special = "spezial";
    public const string Page = "seite";
    public const string Live = "anzeige";
}

public static class KeyActions
{
    public const string MusicPlay = "musik.start";
    public const string MusicStop = "musik.stopp";
    public const string MusicFade = "musik.fade";
    public const string VmixShow = "vmix.ein";
    public const string VmixText = "vmix.text";
    public const string VmixHide = "vmix.aus";
    public const string LedStart = "led.start";
    public const string LedStop = "led.stopp";
    public const string LedMedium = "led.medium";
    public const string LedBand = "led.bande";
    public const string LedLoop = "led.schleife";

    // Die Werbeschlaufe: eine Spielerin nach der anderen mit ihren Sponsoren, acht
    // Sekunden jede, bis die naechste LED-Aktion kommt. Sie braucht kein Ziel, denn
    // wer gezeigt wird, steht im Spiel.
    public const string LedAdverts = "led.werbung";
    public const string Wait = "warten";

    // Wartet, bis das Musikstueck zu Ende ist. So braucht ein Ablauf keine Dauer, die beim
    // naechsten Song nicht mehr stimmt.
    public const string WaitForMusic = "warten.musik";

    // Waits for what is on the wall to finish instead of a number somebody had to guess.
    public const string WaitForContent = "warten.inhalt";

    public const string MediumPrefix = "medium:";
    public const string ClipPrefix = "vorlage:";
    public const string LoopPrefix = "schleife:";

    public const int LoopHoldMs = 10000;

    public static IReadOnlyList<string> LoopIds(string? target) =>
        (target ?? "").StartsWith(LoopPrefix, StringComparison.OrdinalIgnoreCase)
            ? target![LoopPrefix.Length..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];
}

public static class SpecialKeys
{
    public const string GoalHome = "tor-heim";
    public const string GoalAway = "tor-gast";
    public const string PenaltyHome = "strafe-heim";
    public const string PenaltyAway = "strafe-gast";
    public const string BestPlayerHome = "bestplayer-heim";
    public const string BestPlayerAway = "bestplayer-gast";
    public const string PlayerHome = "spieler-heim";
    public const string PlayerAway = "spieler-gast";
    public const string Starting6Home = "starting6-heim";
    public const string Starting6Away = "starting6-gast";
    public const string GuestLogo = "logo-gast";
    public const string OverlayToggle = "einblender";
    public const string ClockToggle = "uhr";
    public const string MusicToggle = "musik-an-aus";
    public const string AutoBreakMusic = "auto-pausenmusik";
    public const string MusicStop = "musik-stopp";
    public const string MusicFade = "musik-fade";
    public const string MusicNext = "musik-vor";
    public const string MusicPrevious = "musik-zurueck";
    public const string MusicPause = "musik-pause";
    public const string Spectators = "zuschauer";
    public const string SponsorNext = "sponsor-vor";
    public const string LedReset = "led-zuruecksetzen";
    public const string VmixReset = "vmix-zuruecksetzen";
    public const string GoalSpeakerHome = "tor-speaker-heim";
    public const string GoalSpeakerAway = "tor-speaker-gast";
    public const string PenaltySpeakerHome = "strafe-speaker-heim";
    public const string PenaltySpeakerAway = "strafe-speaker-gast";
    public const string BigSaveHome = "bigsave-heim";
    public const string SquadIntroHome = "kadervorstellung-heim";
    public const string SquadIntroAway = "kadervorstellung-gast";

    public static bool ChoosesPlayer(string special) => special is GoalHome or GoalAway or PenaltyHome or PenaltyAway
        or BestPlayerHome or BestPlayerAway or PlayerHome or PlayerAway or Starting6Home or Starting6Away
        or GoalSpeakerHome or GoalSpeakerAway or PenaltySpeakerHome or PenaltySpeakerAway or BigSaveHome or SquadIntroHome or SquadIntroAway;

    // Keys that only bring a player onto the LED wall, with no livestream title.
    public static bool LedOnly(string? special) => IsSpeaker(special) || special is BigSaveHome or SquadIntroHome or SquadIntroAway;

    public static bool IsSpeaker(string? special) => special is GoalSpeakerHome or GoalSpeakerAway or PenaltySpeakerHome or PenaltySpeakerAway;

    public static bool NeedsVmix(string special) => special is OverlayToggle or ClockToggle or Spectators or SponsorNext;

    public static bool NeedsSound(string special) => special is MusicToggle or AutoBreakMusic or MusicStop
        or MusicFade or MusicNext or MusicPrevious or MusicPause;

    public static bool NeedsClock(string special) => special is AutoBreakMusic or ClockToggle;

    public static bool NeedsLed(string special) => special is LedReset;

    public static bool Offered(string special, HallCapabilities offers) =>
        (!NeedsSound(special) || offers.Sound) && (!NeedsClock(special) || offers.Clock) && (!NeedsVmix(special) || offers.Vmix)
        && (!NeedsLed(special) || offers.Led);

    public static bool PicksPlayer(string special, HallCapabilities offers) =>
        ChoosesPlayer(special) && offers.Players;

    // The guests' best player can also be announced without a player, when the guests' roster is empty.
    public static bool ShowsWithoutPlayer(string special) => special is BestPlayerAway;

    public static string Side(string special) =>
        special.EndsWith("-heim", StringComparison.Ordinal) ? "home"
        : special.EndsWith("-gast", StringComparison.Ordinal) ? "away"
        : "";
}

public sealed record KeyStep(string Action, string? Target = null, int? Ms = null, string? Event = null, string Side = "", string Text = "");

public sealed record DeckKey(
    int Number,
    string Kind,
    string Label = "",
    string Color = "#2b3038",
    string? Icon = null,
    string? MusicId = null,
    string? Special = null,
    string? PageId = null,
    string? Live = null,
    IReadOnlyList<KeyStep>? Steps = null,
    bool HomeAfter = false,
    bool Livestream = true,
    bool Led = true)
{
    public IReadOnlyList<KeyStep> Sequence => Steps ?? [];

    public bool IsEmpty => Kind == KeyKinds.Empty;
}

public sealed record DeckPage(string Id, string Name, string? ParentId, IReadOnlyList<DeckKey> Keys)
{
    public const string HomeId = "start";

    public bool IsHome => Id == HomeId;

    public DeckKey KeyAt(int number) => Keys.FirstOrDefault(k => k.Number == number) ?? new DeckKey(number, KeyKinds.Empty);
}

public sealed record DeckLayout(
    string Id,
    string Name,
    int Columns,
    int Rows,
    IReadOnlyList<DeckPage> Pages,
    int PanicKey = 0,
    int BackKey = 0)
{
    public int Count => Columns * Rows;

    public int Panic => PanicKey > 0 ? PanicKey : Count;

    public int Back => BackKey > 0 ? BackKey : Count - Columns + 1;

    public DeckPage Home => Pages.FirstOrDefault(p => p.IsHome) ?? Pages.FirstOrDefault() ?? new DeckPage(DeckPage.HomeId, "Startseite", null, []);

    public DeckPage? Page(string? id) => id is null ? null : Pages.FirstOrDefault(p => p.Id == id);

    public bool Reserved(int number, bool home = false) => number == Panic || (!home && number == Back);
}

public sealed record MusicItem(string Id, string Name, string Folder, int Songs, bool Random, string SongsJson = "[]", string Icon = "", string Color = "", string Subtitle = "")
{
    public string Display => Folder.Length > 0 ? $"{Folder} · {Name}" : Name;
}

public sealed record OverlayTitle(string Kind, string Input, int Channel, IReadOnlyDictionary<string, string> Fields);

public sealed record Hall(
    string Id,
    string Name,
    int TeamId,
    int Season,
    HallDevices Devices,
    IReadOnlyList<LedTemplate> LedTemplates,
    IReadOnlyList<OverlayTitle> OverlayTitles,
    string? ActiveGameId = null,
    IReadOnlyList<DeckLayout>? Decks = null,
    HallCapabilities? Offered = null,
    string BreakMusicId = "",
    string DefaultScreen = "",
    PersonalSponsors? Sponsors = null,
    bool PlayerAnimations = false,
    string DefaultDeck = "",
    IReadOnlyList<string>? BoardDecks = null)
{
    public static readonly Hall Offline = new("", "Keine Halle", 0, 0, new HallDevices(), [], []);

    public HallCapabilities Offers => Offered ?? HallCapabilities.Default;

    public PersonalSponsors SponsorLogos => Sponsors ?? PersonalSponsors.None;

    public const string FallbackScreen = "spiel-nla";

    public string Screen => DefaultScreen is { Length: > 0 } chosen ? chosen : FallbackScreen;

    public DeckLayout? DeckOf(string id) => Decks?.FirstOrDefault(d => d.Id == id);

    public string ResolveDeck(string? requested)
    {
        if (Decks is not { Count: > 0 } decks) return requested ?? "";
        var standard = decks.FirstOrDefault(d => d.Id.Equals(DefaultDeck, StringComparison.OrdinalIgnoreCase));
        if (requested is not { Length: > 0 }) return (standard ?? decks[0]).Id;
        if (decks.FirstOrDefault(d => d.Id.Equals(requested, StringComparison.OrdinalIgnoreCase)) is { } exact) return exact.Id;
        var named = decks.Where(d => NameWords(d.Name).Contains(requested, StringComparer.OrdinalIgnoreCase)).ToList();
        if (named.Count > 0) return (named.FirstOrDefault(d => d == standard) ?? named[0]).Id;
        return standard?.Id ?? (decks.Count == 1 ? decks[0].Id : requested);
    }

    static string[] NameWords(string name) =>
        name.Split(name.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries);

    public string? LedCommand(string eventName) =>
        LedTemplates.FirstOrDefault(t => t.Event.Equals(eventName, StringComparison.OrdinalIgnoreCase))?.Command;

    public OverlayTitle? Title(string kind) =>
        OverlayTitles.FirstOrDefault(t => t.Kind.Equals(kind, StringComparison.OrdinalIgnoreCase));
}

public enum GameSource { SwissUnihockey, File, Manual }

public sealed record Player(int Number, string Name, string Position = "", string? Photo = null, string? Sponsor = null)
{
    public string Display => Number.ToString();
}

public sealed record GameTeam(
    int? TeamId,
    string LongName,
    string ShortName,
    string Color,
    string? LogoUrl,
    string Coach,
    IReadOnlyList<Player> Players,
    IReadOnlyList<int> Starting6,
    IReadOnlyList<IReadOnlyList<int>> Lines,
    IReadOnlyList<int> Goalies,
    int? TopScorer = null)
{
    public static readonly GameTeam Empty = new(null, "", "", "", null, "", [], [], [], []);

    public Player? TopScorerPlayer => TopScorer is { } number ? Find(number) : null;

    public Player? Find(int number) => Players.FirstOrDefault(p => p.Number == number);

    public IReadOnlyList<Player> Starting6Players =>
        Starting6.Select(Find).OfType<Player>().ToList();

    public bool HasStarting6 => Starting6.Count == 6 && Starting6.All(n => Find(n) is not null);
}

public sealed record Game(
    string Id,
    GameSource Source,
    string Title,
    string League,
    DateTime? Date,
    string Location,
    GameTeam Home,
    GameTeam Away,
    string Referee1,
    string Referee2,
    string Commentator1,
    string Commentator2,
    DateTimeOffset LoadedAt,
    int Spectators = 0)
{
    public static readonly Game None = new("", GameSource.Manual, "", "", null, "", GameTeam.Empty, GameTeam.Empty, "", "", "", "", DateTimeOffset.MinValue);

    public const string TopScorerLabel = "Topscorer";

    public string? WhatStopsSaving()
    {
        foreach (var (team, label) in new[] { (Home, "Heim"), (Away, "Gast") })
        {
            if (team.Players.Count == 0) continue;
            if (team.Players.FirstOrDefault(p => p.Number <= 0) is { } unnumbered)
                return $"{label}: {unnumbered.Name} ist als 00 erfasst. Bitte die echte Rückennummer eintragen.";
            if (team.TopScorer is not { } marked)
                return $"{label}: {TopScorerLabel} fehlt. Bitte auswählen.";
            if (team.Find(marked) is null)
                return $"{label}: {TopScorerLabel} mit Nummer {marked} steht nicht im Kader.";
        }
        return null;
    }

    public GameTeam Side(string side) =>
        side.Equals("away", StringComparison.OrdinalIgnoreCase) ? Away : Home;

    public string OwnSide(int teamId) =>
        teamId > 0 && Away.TeamId == teamId && Home.TeamId != teamId ? "away" : "home";
}

public sealed record AgentPayload(
    Hall Hall,
    Game? Game,
    DateTimeOffset SentAt,
    IReadOnlyList<MusicItem>? Music = null,
    TabBoardPayload? Tabs = null,
    RosterPayload? Roster = null,
    IReadOnlyList<LedMediumPayload>? Media = null,
    string? AnimationTemplates = null,
    IReadOnlyList<StandaloneClipPayload>? Animations = null,
    IReadOnlyList<BandPairPayload>? Bands = null);

// What the band carries while a given content is on the wall. Wall is a medium's id or an
// animation's name, Band is the id of the medium the band shows meanwhile.
public sealed record BandPairPayload(string Wall, string Band);

// A clip that places no player: it can go on the wall on its own, like a medium, and the
// backoffice offers it wherever an LED medium can be chosen. Home says whose clip it is.
public sealed record StandaloneClipPayload(string Id, string Label, bool Home = true);

public sealed record LedMediumPayload(string Id, string Name, string Kind, string Url, int Width = 0, int Height = 0)
{
    // 0 means the file was stored before sizes were kept; then it travels as it is.
    public bool Measures(int width, int height) => Width == width && Height == height;

    public const string Clip = "clip";
    public const string Html = "html";

    public bool IsClip => Kind == Clip;

    public bool IsHtml => Kind == Html;

    public bool IsPicture => !IsClip && !IsHtml;
}

public sealed record TabChoice(string Id, string Name);

public sealed record TabDeckVariant(string DeckId, string League, string Tab, DeckLayout Layout);

public sealed record TabBoardPayload(
    IReadOnlyList<TabChoice> Leagues,
    IReadOnlyList<TabChoice> Tabs,
    string DefaultLeague,
    IReadOnlyList<TabDeckVariant> Variants);

public sealed record RosterPayload(IReadOnlyList<RosterClubPayload> Clubs);

public sealed record RosterClubPayload(string Id, string Name, string? Logo, bool IsHome, IReadOnlyList<RosterPlayerPayload> Players);

public sealed record RosterPlayerPayload(
    string Id,
    string FirstName,
    string LastName,
    string? Number,
    string? Portrait,
    IReadOnlyList<string> Sponsors,
    string? Team);
