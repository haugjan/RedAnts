using RedAnts.Show.Agent.Music;
using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

public class LedMediaTests
{
    static readonly LedMediumPayload Cup = new("cup-halbfinal", "Cup-Halbfinal", "bild", "/media/abc/cup.png");

    static (KeyRunner Runner, List<string> Faults) Build(bool led = true)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with { Id = "win4", Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: led) };
        store.Apply(new AgentPayload(hall, Game.None, DateTimeOffset.Now, [], Media: [Cup]));
        var live = new LiveGame();
        var runner = new KeyRunner(store, live, new ShowStates(NullLogger<ShowStates>.Instance),
            new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance), new MusicWatch(),
            NullLogger<KeyRunner>.Instance);
        var faults = new List<string>();
        runner.Failed += faults.Add;
        return (runner, faults);
    }

    static Task Show(KeyRunner runner, string target) =>
        runner.RunAsync([new KeyStep(KeyActions.LedMedium, target)], KeyContext.None, CancellationToken.None);

    [Fact]
    public async Task A_medium_that_is_no_longer_listed_says_so_on_the_deck()
    {
        var (runner, faults) = Build();

        await Show(runner, KeyActions.MediumPrefix + "weg");

        Assert.Contains(faults, f => f.Contains("«weg»"));
    }

    [Fact]
    public async Task Without_the_ndi_output_the_medium_reports_why_it_stays_off()
    {
        var (runner, faults) = Build();

        await Show(runner, KeyActions.MediumPrefix + Cup.Id);

        Assert.Contains(faults, f => f.Contains("NDI"));
    }

    [Fact]
    public async Task A_hall_without_led_wall_ignores_the_medium()
    {
        var (runner, faults) = Build(led: false);

        await Show(runner, KeyActions.MediumPrefix + Cup.Id);

        Assert.Empty(faults);
    }

    [Fact]
    public void The_payload_finds_a_medium_by_its_id()
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        store.Apply(new AgentPayload(Hall.Offline with { Id = "win4" }, Game.None, DateTimeOffset.Now, [], Media: [Cup]));

        Assert.Equal(Cup, store.MediumOf("CUP-HALBFINAL"));
        Assert.Null(store.MediumOf("anderes"));
    }

    [Fact]
    public void Each_medium_has_its_own_local_file_keeping_the_extension()
    {
        var clip = Cup with { Id = "intro", Kind = LedMediumPayload.Clip, Url = "/media/xyz/intro.mp4" };
        var page = Cup with { Id = "gastro", Kind = LedMediumPayload.Html, Url = "/media/def/gastro.html" };

        Assert.EndsWith(".png", Animations.LedMediaFiles.PathOf(Cup));
        Assert.EndsWith(".mp4", Animations.LedMediaFiles.PathOf(clip));
        Assert.EndsWith(".html", Animations.LedMediaFiles.PathOf(page));
        Assert.NotEqual(Animations.LedMediaFiles.PathOf(Cup), Animations.LedMediaFiles.PathOf(clip));
    }

    [Fact]
    public async Task An_empty_sequence_says_so_on_the_deck()
    {
        var (runner, faults) = Build();

        await runner.RunAsync([new KeyStep(KeyActions.LedLoop, KeyActions.LoopPrefix)], KeyContext.None, CancellationToken.None);

        Assert.Contains(faults, f => f.Contains("kein Medium"));
    }

    [Fact]
    public async Task A_sequence_names_the_medium_it_cannot_find()
    {
        var (runner, faults) = Build();

        await runner.RunAsync([new KeyStep(KeyActions.LedLoop, KeyActions.LoopPrefix + "cup-halbfinal,weg")], KeyContext.None, CancellationToken.None);

        Assert.Contains(faults, f => f.Contains("«weg»"));
        Assert.Contains(faults, f => f.Contains("NDI"));
    }

    [Fact]
    public async Task A_hall_without_led_wall_ignores_the_sequence()
    {
        var (runner, faults) = Build(led: false);

        await runner.RunAsync([new KeyStep(KeyActions.LedLoop, KeyActions.LoopPrefix + Cup.Id)], KeyContext.None, CancellationToken.None);

        Assert.Empty(faults);
    }

    [Theory]
    [InlineData("schleife:a,b,c", 3)]
    [InlineData("schleife: a , b ", 2)]
    [InlineData("schleife:", 0)]
    [InlineData("medium:a", 0)]
    [InlineData(null, 0)]
    public void The_sequence_reads_its_media_from_the_target(string? target, int count) =>
        Assert.Equal(count, KeyActions.LoopIds(target).Count);

    [Fact]
    public void A_page_is_neither_a_picture_nor_a_clip()
    {
        var page = Cup with { Kind = LedMediumPayload.Html };

        Assert.True(page.IsHtml);
        Assert.False(page.IsClip);
        Assert.False(Cup.IsHtml);
    }

    [Fact]
    public void The_clip_of_a_page_is_named_after_its_content()
    {
        var folder = Directory.CreateTempSubdirectory("redants-pages").FullName;
        try
        {
            var first = Path.Combine(folder, "gastro.html");
            File.WriteAllText(first, "<html><body>Gastro</body></html>");
            var before = Animations.MediaClips.PathOf(first);
            File.WriteAllText(first, "<html><body>Gastro neu</body></html>");

            Assert.EndsWith(".mp4", before);
            Assert.NotEqual(before, Animations.MediaClips.PathOf(first));
        }
        finally { Directory.Delete(folder, true); }
    }
}
