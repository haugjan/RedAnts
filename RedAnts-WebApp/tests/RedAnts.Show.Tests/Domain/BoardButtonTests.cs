using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Domain;

public class BoardButtonTests
{
    private static readonly string[] Known = ["lupl", "u21", "u17"];

    private static BoardButton Button() => new("tor", "Tor", "#d02d38", new ButtonAction(KeyKinds.Music, MusicId: "tor"));

    [Fact]
    public void Offering_a_button_in_a_league_keeps_the_order_of_the_known_leagues()
    {
        var limited = Button().OfferIn("u17", true, Known).OfferIn("lupl", true, Known);

        Assert.Equal(["lupl", "u17"], limited.Leagues);
        Assert.True(limited.OfferedIn("u17"));
        Assert.False(limited.OfferedIn("u21"));
    }

    [Fact]
    public void Withdrawing_the_last_league_leaves_an_empty_list_and_offering_everywhere_clears_it()
    {
        var none = Button().OfferIn("lupl", true, Known).OfferIn("LUPL", false, Known);

        Assert.Empty(none.Leagues!);
        Assert.Null(none.OfferedEverywhere().Leagues);
    }

    [Fact]
    public void A_league_variant_is_added_and_removed_by_name()
    {
        var variant = new ButtonAction(KeyKinds.Music, MusicId: "tor-u21");

        var varied = Button().VaryPerLeague(true).VaryIn("u21", variant);
        var plain = varied.VaryIn("U21", null);

        Assert.Equal(variant, varied.ActionIn("u21"));
        Assert.Equal(Button().Action, varied.ActionIn("lupl"));
        Assert.Empty(plain.PerLeague!);
        Assert.Null(plain.VaryPerLeague(false).PerLeague);
    }

    [Fact]
    public void A_new_button_gets_a_free_id_and_plays_music()
    {
        var board = TabBoard.Empty with { Buttons = [Button()] };

        var added = board.NewButton("Tor");

        Assert.Equal("tor-2", added.Id);
        Assert.Equal(KeyKinds.Music, added.Action.Kind);
    }
}
