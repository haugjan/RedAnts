using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.Games;
using RedAnts.Show.Features.Halls;
using Xunit;

namespace RedAnts.Show.Tests.Games;

public class GameFromAgentTests
{
    private sealed class Halls(Hall hall) : IHallRepository
    {
        public Task<Hall?> GetByIdAsync(string id) => Task.FromResult(hall.Id == id ? hall : null);
        public Task SaveAsync(Hall saved) => Task.CompletedTask;
        public Task DeleteAsync(string id) => Task.CompletedTask;
    }

    private sealed class Games(Game stored) : IGameRepository
    {
        public Game Stored { get; private set; } = stored;
        public int Writes { get; private set; }
        public Task<Game?> GetByIdAsync(string id) => Task.FromResult(Stored.Id == id ? Stored : null);
        public Task SaveAsync(Game game) { Stored = game; Writes++; return Task.CompletedTask; }
        public Task DeleteAsync(string id) => Task.CompletedTask;
    }

    private sealed class RecordingPush : IAgentPush
    {
        public List<string> Pushed { get; } = [];
        public Task AllAsync() { Pushed.Add("all"); return Task.CompletedTask; }
        public Task HallAsync(string hallId) { Pushed.Add("hall:" + hallId); return Task.CompletedTask; }
        public Task GameAsync(string gameId) { Pushed.Add("game:" + gameId); return Task.CompletedTask; }
    }

    private static Game Loaded() =>
        Game.Manual("4711", "Red Ants – Piranha") with { Commentator1 = "alt" };

    private static (SaveGameFromAgent.Handler Handler, Games Games, RecordingPush Push) Build(string? activeGame = "4711")
    {
        var hall = Hall.Create("win4", "WIN4 Stratos") with { ActiveGameId = activeGame };
        var games = new Games(Loaded());
        var push = new RecordingPush();
        return (new SaveGameFromAgent.Handler(new Halls(hall), games, push, NullLogger<SaveGameFromAgent.Handler>.Instance), games, push);
    }

    private static string Json(Game game) => JsonSerializer.Serialize(game, ShowJson.Options);

    [Fact]
    public async Task The_game_edited_in_the_hall_lands_in_the_cloud_and_reaches_the_other_halls()
    {
        var (handler, games, push) = Build();
        var edited = Loaded() with { Commentator1 = "Nina Muster" };

        await handler.HandleAsync(new SaveGameFromAgent.Command("win4", Json(edited)));

        Assert.Equal("Nina Muster", games.Stored.Commentator1);
        Assert.Equal(["game:4711"], push.Pushed);
    }

    [Fact]
    public async Task A_game_the_hall_does_not_play_is_ignored()
    {
        var (handler, games, push) = Build();
        var foreign = Game.Manual("9999", "Fremdes Spiel");

        await handler.HandleAsync(new SaveGameFromAgent.Command("win4", Json(foreign)));

        Assert.Equal(0, games.Writes);
        Assert.Empty(push.Pushed);
    }

    [Fact]
    public async Task A_hall_without_an_active_game_is_ignored()
    {
        var (handler, games, _) = Build(activeGame: null);

        await handler.HandleAsync(new SaveGameFromAgent.Command("win4", Json(Loaded())));

        Assert.Equal(0, games.Writes);
    }

    [Fact]
    public async Task Rubbish_from_the_hall_does_not_throw()
    {
        var (handler, games, _) = Build();

        await handler.HandleAsync(new SaveGameFromAgent.Command("win4", "kein json"));

        Assert.Equal(0, games.Writes);
    }

    [Fact]
    public async Task A_roster_with_the_same_number_twice_is_refused()
    {
        var (handler, games, _) = Build();
        var broken = Loaded() with
        {
            Home = GameTeam.Empty(GameTeam.HomeColor) with
            {
                Players = [new Player(7, "Eine"), new Player(7, "Andere")],
            },
        };

        await handler.HandleAsync(new SaveGameFromAgent.Command("win4", Json(broken)));

        Assert.Equal(0, games.Writes);
    }
}
