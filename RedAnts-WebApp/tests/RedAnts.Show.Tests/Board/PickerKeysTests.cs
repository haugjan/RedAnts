using RedAnts.Show.Domain;
using RedAnts.Show.Features.Board;
using Xunit;

namespace RedAnts.Show.Tests.Board;

public class PickerKeysTests
{
    static readonly BoardDeck Small = new("d", "Deck", 5, 3);
    static readonly BoardDeck Large = new("d", "Deck", 8, 4);

    static readonly Player Anna = new(23, "Anna Beispiel");
    static readonly Player Lea = new(7, "Lea Muster");

    static PreviewPick Pick(string purpose, string side = "home", Player? suggested = null, string penalty = "") =>
        new(purpose, side, true, true, suggested, penalty);

    static List<Player> Team(int count) => Enumerable.Range(1, count).Select(n => new Player(n, $"Spielerin {n}")).ToList();

    [Fact]
    public void A_penalty_first_asks_for_the_kind_of_penalty_on_deck_keys()
    {
        var keys = PickerKeys.Of(Small, Pick(PreviewPick.PenaltyLive, penalty: "2'"), PreviewTeams.Sample, [Anna]);

        var lengths = keys.Where(k => k.Kind == PickerKey.Length).ToList();

        Assert.Equal(["2'", "2'+2'", "10'", "Spieldauer"], lengths.Select(k => k.Value));
        Assert.All(lengths, k => Assert.NotNull(k.Icon));
        Assert.DoesNotContain(keys, k => k.Kind == PickerKey.Choice);
    }

    [Fact]
    public void After_the_kind_the_players_follow_as_keys()
    {
        var pick = Pick(PreviewPick.PenaltyLive, penalty: "10'") with { LengthChosen = true };

        var keys = PickerKeys.Of(Small, pick, PreviewTeams.Sample, [Anna, Lea]);

        Assert.Equal(2, keys.Count(k => k.Kind == PickerKey.Choice));
        Assert.Contains("10'", keys.Single(k => k.Kind == PickerKey.Head).Label);
    }

    [Fact]
    public void Back_and_panic_stay_where_the_streamdeck_has_them()
    {
        var keys = PickerKeys.Of(Small, Pick(PreviewPick.ScorerLive), PreviewTeams.Sample, [Anna]);

        Assert.Equal(1, keys.Single(k => k.Kind == PickerKey.Back).Number);
        Assert.Equal(Small.Panic, keys.Single(k => k.Kind == PickerKey.Panic).Number);
        Assert.Equal(2, keys.Single(k => k.Kind == PickerKey.Head).Number);
    }

    [Fact]
    public void A_goal_offers_the_own_goal_key_after_the_players()
    {
        var keys = PickerKeys.Of(Large, Pick(PreviewPick.ScorerLive), PreviewTeams.Sample, [Anna, Lea]);

        var own = keys.Single(k => k.Kind == PickerKey.Without);

        Assert.Equal("Eigentor", own.Label);
        Assert.True(own.Number > keys.Where(k => k.Kind == PickerKey.Choice).Max(k => k.Number));
    }

    [Fact]
    public void The_speaker_key_shows_the_first_scorer_as_suggestion()
    {
        var keys = PickerKeys.Of(Large, Pick(PreviewPick.ScorerLed, suggested: Anna), PreviewTeams.Sample, [Anna, Lea]);

        var first = keys.Single(k => k.Number == 3);

        Assert.Equal(Anna, first.Player);
        Assert.Equal(PickerKeys.ActiveColor, first.Color);
    }

    [Fact]
    public void The_scorer_cannot_be_her_own_assist()
    {
        var keys = PickerKeys.Of(Large, Pick(PreviewPick.AssistLed), PreviewTeams.Sample, [Anna, Lea], taken: Anna);

        Assert.False(keys.Single(k => k.Player == Anna).Presses);
        Assert.Equal("Kein Assist", keys.Single(k => k.Kind == PickerKey.Without).Label);
    }

    [Fact]
    public void A_large_team_on_a_small_deck_uses_the_keypad()
    {
        var team = Team(22);
        var deck = new BoardDeck("d", "Deck", 5, 3);

        var keys = PickerKeys.Of(deck, Pick(PreviewPick.PlayerLed), PreviewTeams.Sample, team, entry: "1");

        Assert.Equal(10, keys.Count(k => k.Kind == PickerKey.Digit));
        Assert.Contains(keys, k => k.Kind == PickerKey.Choice && k.Player?.Number == 1);
    }

    [Fact]
    public void Starting_six_marks_the_shown_players_and_ends_with_done()
    {
        var keys = PickerKeys.Of(Large, Pick(PreviewPick.Starting6), PreviewTeams.Sample, [Anna, Lea], done: new HashSet<int> { 23 });

        Assert.Equal(PickerKeys.ActiveColor, keys.Single(k => k.Player == Anna).Color);
        Assert.Single(keys, k => k.Kind == PickerKey.Done);
    }

    [Fact]
    public void Guests_get_the_guest_colour() =>
        Assert.All(PickerKeys.Of(Large, Pick(PreviewPick.ScorerLive, "away"), PreviewTeams.Sample, [Lea]).Where(k => k.Kind == PickerKey.Choice),
            k => Assert.Equal(PickerKeys.AwayColor, k.Color));

    [Theory]
    [InlineData("", "4", "4")]
    [InlineData("1", "7", "17")]
    [InlineData("17", "3", "3")]
    [InlineData("17", null, "1")]
    public void Typing_a_number_keeps_two_digits(string entry, string? digit, string expected) =>
        Assert.Equal(expected, PickerKeys.Type(entry, digit));
}
