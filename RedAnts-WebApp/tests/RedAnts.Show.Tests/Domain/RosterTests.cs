using RedAnts.Domain;
using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Domain;

public class RosterTests
{
    private static RosterPlayer Player(string first = "Zoe", string last = "Kläy", string? number = "17", string? swissUnihockeyId = null, IReadOnlyList<string>? sponsors = null) =>
        new("", first, last, number, swissUnihockeyId, null, sponsors);

    private static Roster With(params RosterClub[] clubs) => new(clubs);

    private static RosterClub Club(string name, params RosterPlayer[] players) => new("", name, null, false, players);

    [Fact]
    public void Names_and_numbers_are_trimmed_and_missing_ids_are_filled()
    {
        var roster = With(Club("  Red Ants ", Player("  Zoe ", " Kläy  ", " 17 "))).Validated();

        var club = Assert.Single(roster.Teams);
        var player = Assert.Single(club.Members);
        Assert.Equal("Red Ants", club.Name);
        Assert.Equal(("Zoe", "Kläy", "17"), (player.FirstName, player.LastName, player.Number));
        Assert.False(string.IsNullOrEmpty(club.Id));
        Assert.False(string.IsNullOrEmpty(player.Id));
    }

    [Fact]
    public void Blank_optional_fields_become_null() =>
        Assert.Null(With(Club("Jets", Player(number: "  ", swissUnihockeyId: ""))).Validated().Teams[0].Members[0].Number);

    [Fact]
    public void A_club_without_a_name_is_refused() =>
        Assert.Throws<DomainException>(() => With(Club("  ")).Validated());

    [Fact]
    public void The_same_club_twice_is_refused() =>
        Assert.Throws<DomainException>(() => With(Club("Jets"), Club("jets")).Validated());

    [Fact]
    public void Only_one_club_can_be_the_home_club() =>
        Assert.Throws<DomainException>(() => With(Club("Red Ants") with { IsHome = true }, Club("Jets") with { IsHome = true }).Validated());

    [Fact]
    public void A_player_needs_at_least_one_name() =>
        Assert.Throws<DomainException>(() => With(Club("Jets", Player(" ", " "))).Validated());

    [Fact]
    public void A_player_may_go_by_one_name_only() =>
        Assert.Equal("Lea", With(Club("Jets", Player("Lea", ""))).Validated().Teams[0].Members[0].FullName);

    [Fact]
    public void More_than_three_sponsors_are_refused() =>
        Assert.Throws<DomainException>(() => With(Club("Jets", Player(sponsors: ["a", "b", "c", "d"]))).Validated());

    [Fact]
    public void Empty_sponsor_slots_are_dropped() =>
        Assert.Equal(["a"], With(Club("Jets", Player(sponsors: ["a", " "]))).Validated().Teams[0].Members[0].SponsorLogos);

    [Theory]
    [InlineData("x7")]
    [InlineData("1234")]
    public void A_number_that_is_no_jersey_number_is_refused(string number) =>
        Assert.Throws<DomainException>(() => With(Club("Jets", Player(number: number))).Validated());

    [Fact]
    public void A_player_without_a_regular_number_is_fine() =>
        Assert.Null(With(Club("Jets", Player(number: null))).Validated().Teams[0].Members[0].Number);

    [Fact]
    public void A_swiss_unihockey_id_holds_digits_only() =>
        Assert.Throws<DomainException>(() => With(Club("Jets", Player(swissUnihockeyId: "48a"))).Validated());

    [Fact]
    public void A_swiss_unihockey_id_belongs_to_one_player_only() =>
        Assert.Throws<DomainException>(() => With(
            Club("Red Ants", Player("Lea", "Suter", swissUnihockeyId: "481020")),
            Club("Jets", Player("Finja", "Helbling", swissUnihockeyId: "481020"))).Validated());

    [Fact]
    public void Two_players_may_share_a_number_because_juniors_switch_numbers() =>
        Assert.Equal(2, With(Club("Red Ants", Player("Zoe", "Kläy", "17"), Player("Mia", "Muster", "17"))).Validated().Teams[0].Members.Count);

    [Fact]
    public void Without_a_portrait_the_picture_is_the_club_logo()
    {
        var club = new RosterClub("c", "Jets", "logo-key", false, [Player()]);

        Assert.Equal("logo-key", club.PictureOf(club.Members[0]));
        Assert.Equal("portrait-key", club.PictureOf(club.Members[0] with { Portrait = "portrait-key" }));
    }
}
