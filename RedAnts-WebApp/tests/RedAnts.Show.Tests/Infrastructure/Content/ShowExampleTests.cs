using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.Infrastructure.Content;

public class ShowExampleTests
{
    private static MusicItem Piece(string id, string name, int songs = 1, bool random = false) =>
        new(id, name, "", songs, random);

    private static readonly IReadOnlyList<MusicItem> Library =
    [
        Piece("m6", "Vor/Nach Spiel / Pause · Aufwärmmusik vor Spiel", 39, true),
        Piece("m7", "Vor/Nach Spiel / Pause · 2. Wartesong bis Teams bereit"),
        Piece("m8", "Vor/Nach Spiel / Pause · 4. Einlaufmusik"),
        Piece("m14", "Special Situations · Happy Birthday"),
        Piece("m5", "Spielunterbruch", 91, true),
        Piece("m3", "Strafe Red Ants"),
        Piece("m4", "Strafe Gegner"),
        Piece("m13", "Penalty"),
        Piece("m1", "Tor Red Ants"),
        Piece("m2", "Tor Gegner"),
        Piece("m9", "Time Out"),
    ];

    [Fact]
    public void The_example_hall_offers_everything()
    {
        var hall = ShowExampleSeeder.Example(Library);

        Assert.Equal(ShowExampleSeeder.HallId, hall.Id);
        Assert.True(hall.Offers is { Sound: true, Clock: true, Vmix: true, Led: true });
        Assert.Equal("m5", hall.BreakMusicId);
        hall.Validated();
    }

    [Fact]
    public void Without_a_library_the_example_still_builds_a_valid_hall()
    {
        var hall = ShowExampleSeeder.Example([]);

        Assert.Equal("", hall.BreakMusicId);
        hall.Validated();
    }
}
