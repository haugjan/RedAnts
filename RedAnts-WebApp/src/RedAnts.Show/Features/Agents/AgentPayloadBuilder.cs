using RedAnts.Show.Features.Animations;
using RedAnts.Show.Features.Games;
using RedAnts.Show.Features.Halls;
using RedAnts.Show.Features.LedMedia;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.Players;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Setup;
using RedAnts.Show.Features.TabBoards;

namespace RedAnts.Show.Features.Agents;

public sealed class AgentPayloadBuilder(
    IHallRepository halls,
    IGameRepository games,
    IMusicLibrary music,
    IShowSetup setup,
    ITabBoardRepository boards,
    IRosterRepository rosters,
    IRosterMedia rosterMedia,
    ILedMediaRepository ledMedia,
    ILedMediaFiles ledFiles,
    IAnimationTemplateRepository animationTemplates,
    IAnimationTemplateDefaults animationDefaults)
{
    public async Task<AgentPayload?> PayloadAsync(string hallId)
    {
        var hall = await halls.GetByIdAsync(hallId);
        if (hall is null) return null;
        var game = hall.ActiveGameId is { } id ? await games.GetByIdAsync(id) : null;
        var show = await setup.GetAsync();
        var board = await boards.GetAsync();
        var configured = hall with
        {
            AgentKey = "",
            OverlayTitles = show.Titles,
            LedTemplates = show.Led,
            Decks = hall.DecksShown(board.Decks).Select(BoardCompiler.Waiting).ToList(),
        };
        var animations = (await animationTemplates.GetAsync()).Effective(animationDefaults.All());
        return new AgentPayload(configured, game, SwissTime.Timestamp, await music.AllAsync(), Tabs(hall, board, game),
            await RosterAsync(), await MediaAsync(), AnimationTemplateVersion.Of(animations), Standalone(animations), await BandsAsync());
    }

    private async Task<IReadOnlyList<BandPairPayload>> BandsAsync() =>
        (await ledMedia.GetAsync()).Combined.Select(pair => new BandPairPayload(pair.Wall, pair.Band)).ToList();

    // A clip that places no player stands on its own, so a sequence may show it like a medium.
    // A band template places no player either, but it belongs on the other surface.
    private static IReadOnlyList<StandaloneClipPayload> Standalone(IReadOnlyList<AnimationTemplate> animations) =>
        AnimationClips.From(animations).Where(clip => clip.Team && !clip.Band).Select(clip => new StandaloneClipPayload(clip.Id, clip.Label, clip.Home)).ToList();

    private async Task<IReadOnlyList<LedMediumPayload>> MediaAsync()
    {
        var library = await ledMedia.GetAsync();
        if (library.Items.Count == 0) return [];
        var urls = await ledFiles.UrlsAsync(library.Items.Select(m => m.File).Distinct().ToList());
        return library.Items
            .Where(m => urls.ContainsKey(m.File))
            .Select(m => new LedMediumPayload(m.Id, m.Name, m.Kind, urls[m.File], m.Width, m.Height))
            .ToList();
    }

    private async Task<RosterPayload> RosterAsync()
    {
        var roster = await rosters.GetAsync();
        var keys = RosterPayload.PictureKeys(roster);
        var urls = keys.Count == 0 ? new Dictionary<string, string>() : await rosterMedia.UrlsAsync(keys);
        return RosterPayload.From(roster, urls);
    }

    private static TabBoardPayload? Tabs(Hall hall, TabBoard board, Game? game)
    {
        var variants = (
            from deck in hall.DecksShown(board.Decks)
            from league in board.Leagues
            from tab in BoardTabs.All
            where board.Drives(deck, tab.Id)
            select new TabDeckVariant(deck.Id, league.Id, tab.Id, board.Compile(deck, tab.Id, league.Id)))
            .ToList();
        if (variants.Count == 0) return null;
        return new TabBoardPayload(
            board.Leagues.Select(l => new TabChoice(l.Id, l.Name)).ToList(),
            BoardTabs.All.Select(t => new TabChoice(t.Id, t.Label)).ToList(),
            board.LeagueOf(game?.League),
            variants);
    }
}
