using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Deck;

namespace RedAnts.Show.Agent.Tests;

// Eine Taste bleibt leer, wo die Halle das Gerät nicht hat. Ein Befehl, den dieser Test nicht
// kennt, würde sie auch in einer Halle leer lassen, die das Gerät hat: darum jedes led.*.
public class KeyOfferTests
{
    static readonly HallCapabilities OhneLed = new(Sound: true, Clock: true, Vmix: true, Led: false, Light: false, Players: true);
    static readonly HallCapabilities MitLed = new(Sound: true, Clock: true, Vmix: true, Led: true, Light: false, Players: true);

    static DeckKey Key(string action, string? target = null) =>
        new(1, KeyKinds.Steps, "Taste", "#000", Steps: [new KeyStep(action, target)]);

    [Theory]
    [InlineData(KeyActions.LedStart)]
    [InlineData(KeyActions.LedStop)]
    [InlineData(KeyActions.LedMedium)]
    [InlineData(KeyActions.LedBand)]
    [InlineData(KeyActions.LedLoop)]
    [InlineData(KeyActions.LedAdverts)]
    public void Every_led_step_needs_the_wall(string action)
    {
        Assert.True(DeckKeys.Offered(Key(action), MitLed), action);
        Assert.False(DeckKeys.Offered(Key(action), OhneLed), action);
    }

    [Fact]
    public void Music_and_the_livestream_follow_their_own_devices()
    {
        Assert.True(DeckKeys.Offered(Key(KeyActions.MusicPlay, "m1"), OhneLed));
        Assert.True(DeckKeys.Offered(Key(KeyActions.VmixShow, "title:timeout"), OhneLed));
        Assert.False(DeckKeys.Offered(Key(KeyActions.MusicPlay, "m1"),
            OhneLed with { Sound = false }));
    }

    // Ein Ablauf, der nur wartet, hängt an keinem Gerät; er darf die Taste nicht leer machen,
    // solange ein anderer Schritt etwas tut.
    [Fact]
    public void Waiting_alone_decides_nothing()
    {
        var key = new DeckKey(1, KeyKinds.Steps, "Pause", "#000",
            Steps: [new KeyStep(KeyActions.WaitForMusic), new KeyStep(KeyActions.MusicPlay, "m1")]);

        Assert.True(DeckKeys.Offered(key, OhneLed));
    }
}
