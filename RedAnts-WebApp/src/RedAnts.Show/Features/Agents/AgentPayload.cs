using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;

namespace RedAnts.Show.Features.Agents;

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
// backoffice offers it wherever an LED medium can be chosen. Home says whose clip it is: the
// away ones carry the guests' name and crest, such as their timeout.
public sealed record StandaloneClipPayload(string Id, string Label, bool Home = true);

// A picture or clip for the LED wall; Url is where the agent downloads the file.
public sealed record LedMediumPayload(string Id, string Name, string Kind, string Url, int Width = 0, int Height = 0);

public sealed record AnimationTemplatesBundle(string Version, IReadOnlyList<AnimationTemplateFile> Files);

public sealed record AnimationTemplateFile(string Name, string Content);

public sealed record TabChoice(string Id, string Name);

public sealed record TabDeckVariant(string DeckId, string League, string Tab, Deck Layout);

public sealed record TabBoardPayload(
    IReadOnlyList<TabChoice> Leagues,
    IReadOnlyList<TabChoice> Tabs,
    string DefaultLeague,
    IReadOnlyList<TabDeckVariant> Variants);
