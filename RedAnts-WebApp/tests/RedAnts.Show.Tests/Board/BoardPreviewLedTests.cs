using RedAnts.Show.Domain;
using RedAnts.Show.Features.Board;
using Xunit;

namespace RedAnts.Show.Tests.Board;

// Die Vorschau im Bord sagt, was auf der Wand steht. Ohne die LED-Befehle blieb sie beim
// Grundbild stehen, während in der Halle die Pause lief.
public class BoardPreviewLedTests
{
    static readonly BoardFunctions All = new(Sound: true, Clock: true, Livestream: true, Led: true, Players: true);

    static BoardPreview Start => BoardPreview.Start with
    {
        Media = [new LedMedium("lidl", "LIDL", LedMediaKinds.Clip, "f1"), new LedMedium("fp-screen", "FP Screen", LedMediaKinds.Clip, "f2")],
    };

    static BoardPreview After(params KeyStep[] steps) => Start.Run(steps, All);

    [Fact]
    public void A_medium_is_named_the_way_the_backoffice_names_it()
    {
        var preview = After(new KeyStep(KeyActions.LedMedium, KeyActions.MediumPrefix + "lidl"));

        Assert.Equal(BoardPreview.Medium, preview.Led);
        Assert.Equal("LIDL", preview.LedText);
    }

    [Fact]
    public void An_animation_is_named_by_its_template()
    {
        var preview = After(new KeyStep(KeyActions.LedMedium, KeyActions.ClipPrefix + "gastro"));

        Assert.Equal(BoardPreview.Animation, preview.Led);
        Assert.Equal("gastro", preview.LedText);
    }

    [Fact]
    public void A_sequence_lists_what_it_cycles()
    {
        var preview = After(new KeyStep(KeyActions.LedLoop, KeyActions.LoopTarget(["fp-screen", "lidl"])));

        Assert.Equal(BoardPreview.Sequence, preview.Led);
        Assert.Equal("FP Screen · LIDL", preview.LedText);
    }

    [Fact]
    public void The_advert_loop_says_so()
    {
        Assert.Equal(BoardPreview.Adverts, After(new KeyStep(KeyActions.LedAdverts)).Led);
    }

    [Fact]
    public void Sending_the_wall_home_clears_the_preview()
    {
        var preview = After(
            new KeyStep(KeyActions.LedMedium, KeyActions.MediumPrefix + "lidl"),
            new KeyStep(KeyActions.LedStop));

        Assert.Null(preview.Led);
    }

    [Fact]
    public void A_hall_without_a_wall_shows_nothing_of_it()
    {
        var preview = Start.Run([new KeyStep(KeyActions.LedMedium, KeyActions.MediumPrefix + "lidl")], All with { Led = false });

        Assert.Null(preview.Led);
    }
}
