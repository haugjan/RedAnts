using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// Was ein Clip ueber sich sagt, liegt als Notiz neben ihm. Ohne sie nimmt der Agent an, dass
// Bande und Scoreboard dabei sind, und das waere fuer ein Vollbild die falsche Playlist.
public class ClipShapeNoteTests
{
    static ClipJob Job(string key) => new(key, "gastro", "", "home", 0, "", "Gastro", null, [], "Red Ants", null);

    [Fact]
    public void Without_a_note_the_agent_assumes_band_and_scoreboard() =>
        Assert.Equal((true, true), new ClipLibrary().ShapeOf(Job("ohne-notiz-" + Guid.NewGuid().ToString("N"))));

    [Fact]
    public void A_note_is_read_back_the_way_it_was_written()
    {
        var library = new ClipLibrary();
        var job = Job("notiz-" + Guid.NewGuid().ToString("N"));
        try
        {
            library.Note(library.PathOf(job), band: true, scoreboard: false);

            Assert.Equal((true, false), library.ShapeOf(job));
        }
        finally
        {
            var file = library.ShapePathOf(library.PathOf(job));
            if (File.Exists(file)) File.Delete(file);
        }
    }

    // Ein Clip aus einer früheren Fassung hat keine Notiz. Er muss trotzdem laufen: lieber die
    // angenommene Playlist als ein Standbild statt der Animation.
    [Fact]
    public void A_clip_without_a_note_is_still_played()
    {
        var library = new ClipLibrary();
        var job = Job("ohne-notiz-" + Guid.NewGuid().ToString("N"));
        var clip = library.PathOf(job);
        Directory.CreateDirectory(ClipLibrary.Folder);
        File.WriteAllBytes(clip, [0]);
        try
        {
            Assert.True(library.Has(job));
            Assert.False(library.Noted(job));
            Assert.Equal((true, true), library.ShapeOf(job));
        }
        finally { File.Delete(clip); }
    }

    [Fact]
    public void The_playlist_follows_what_the_clip_says()
    {
        Assert.Equal("live-bande-scoreboard", ScreenPlaylists.Name(band: true, scoreboard: true));
        Assert.Equal("live-bande-voll", ScreenPlaylists.Name(band: true, scoreboard: false));
        Assert.Equal("live-scoreboard", ScreenPlaylists.Name(band: false, scoreboard: true));
        Assert.Equal("live-voll", ScreenPlaylists.Name(band: false, scoreboard: false));
        foreach (var name in ScreenPlaylists.All) Assert.True(ScreenPlaylists.Is(name), name);
        Assert.False(ScreenPlaylists.Is("spiel-nla"));
    }
}
