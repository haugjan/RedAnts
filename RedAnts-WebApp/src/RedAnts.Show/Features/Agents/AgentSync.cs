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

public sealed class AgentSync(
    IHallRepository halls,
    IHallReader hallList,
    IGameRepository games,
    IMusicLibrary music,
    IShowSetup setup,
    ITabBoardRepository boards,
    IRosterRepository rosters,
    IRosterMedia rosterMedia,
    ILedMediaRepository ledMedia,
    ILedMediaFiles ledFiles,
    IAnimationTemplateRepository animationTemplates,
    IAnimationTemplateDefaults animationDefaults,
    IAgentChannel channel,
    IAgentConnections connections)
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
            Decks = board.Decks.Select(BoardCompiler.Waiting).ToList(),
        };
        return new AgentPayload(configured, game, SwissTime.Timestamp, await music.AllAsync(), Tabs(board, game), await RosterAsync(), await MediaAsync(), await AnimationVersionAsync());
    }

    private async Task<string> AnimationVersionAsync() =>
        AnimationTemplateVersion.Of((await animationTemplates.GetAsync()).Effective(animationDefaults.All()));

    private async Task<IReadOnlyList<LedMediumPayload>> MediaAsync()
    {
        var library = await ledMedia.GetAsync();
        if (library.Items.Count == 0) return [];
        var urls = await ledFiles.UrlsAsync(library.Items.Select(m => m.File).Distinct().ToList());
        return library.Items
            .Where(m => urls.ContainsKey(m.File))
            .Select(m => new LedMediumPayload(m.Id, m.Name, m.Kind, urls[m.File]))
            .ToList();
    }

    private async Task<RosterPayload> RosterAsync()
    {
        var roster = await rosters.GetAsync();
        var keys = RosterPayload.PictureKeys(roster);
        var urls = keys.Count == 0 ? new Dictionary<string, string>() : await rosterMedia.UrlsAsync(keys);
        return RosterPayload.From(roster, urls);
    }

    private static TabBoardPayload? Tabs(TabBoard board, Game? game)
    {
        var variants = (
            from deck in board.Decks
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

    public async Task PushAllAsync()
    {
        foreach (var hall in await hallList.ListAsync())
            await PushAsync(hall.Id);
    }

    public async Task PushGameAsync(string gameId)
    {
        foreach (var hall in await hallList.ListAsync())
            if (hall.ActiveGameId == gameId) await PushAsync(hall.Id);
    }

    public async Task PushAsync(string hallId)
    {
        if (!connections.IsConnected(hallId)) return;
        if (await PayloadAsync(hallId) is { } payload)
            await channel.SyncAsync(hallId, payload);
    }
}
