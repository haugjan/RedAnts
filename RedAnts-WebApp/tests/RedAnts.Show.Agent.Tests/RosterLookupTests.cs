using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

public class RosterLookupTests
{
    static RosterPlayerPayload Member(string id, string first, string last, string? number) =>
        new(id, first, last, number, $"/media/{id}.png", [], null);

    static readonly RosterClubPayload Ants = new("ra", "Red Ants Rychenberg Winterthur", "/media/ra.png", true, [
        Member("zoe", "Zoë", "Kläy", "17"),
        Member("anna", "Anna", "Řezáčová", "9"),
        Member("lena", "Lena", "Müller", "21"),
        Member("mia", "Mia", "Meier", "21"),
    ]);

    static readonly RosterClubPayload Jets = new("jets", "Kloten-Dietlikon Jets", "/media/jets.png", false, [
        Member("sara", "Sara", "Frei", "4"),
    ]);

    static readonly RosterClubPayload Piranha = new("pi", "Piranha Chur", null, false, []);

    static readonly RosterPayload Roster = new([Piranha, Jets, Ants]);

    static GameTeam Team(string longName, string shortName) => GameTeam.Empty with { LongName = longName, ShortName = shortName };

    static readonly GameTeam Home = Team("Red Ants", "RA");

    [Fact]
    public void Home_player_is_found_by_number()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(17, "Z. Kläy"), home: true);

        Assert.Equal("ra", match?.Club.Id);
        Assert.Equal("zoe", match?.Player?.Id);
    }

    [Fact]
    public void Name_matches_without_diacritics_and_case()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(99, "anna rezacova"), home: true);

        Assert.Equal("anna", match?.Player?.Id);
    }

    [Fact]
    public void Umlauts_match_the_plain_spelling()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(0, "ZOE KLAY"), home: true);

        Assert.Equal("zoe", match?.Player?.Id);
    }

    [Fact]
    public void Last_name_first_is_matched()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(0, "Řezáčová Anna"), home: true);

        Assert.Equal("anna", match?.Player?.Id);
    }

    [Fact]
    public void Number_and_name_agreement_wins_over_a_shared_number()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(21, "Mia Meier"), home: true);

        Assert.Equal("mia", match?.Player?.Id);
    }

    [Fact]
    public void Name_wins_when_the_number_points_elsewhere()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(17, "Lena Müller"), home: true);

        Assert.Equal("lena", match?.Player?.Id);
    }

    [Fact]
    public void Unknown_player_still_yields_the_club()
    {
        var match = RosterLookup.Find(Roster, Home, new Player(55, "Nora Unbekannt"), home: true);

        Assert.NotNull(match);
        Assert.Equal("ra", match.Club.Id);
        Assert.Null(match.Player);
    }

    [Fact]
    public void Away_club_is_found_by_short_name_contained_in_the_club_name()
    {
        var match = RosterLookup.Find(Roster, Team("UHC Kloten-Dietlikon", "Jets"), new Player(4, "Sara Frei"), home: false);

        Assert.Equal("jets", match?.Club.Id);
        Assert.Equal("sara", match?.Player?.Id);
    }

    [Fact]
    public void Away_club_is_found_by_exact_long_name_ignoring_case()
    {
        var match = RosterLookup.Find(Roster, Team("piranha chur", ""), new Player(1, "X"), home: false);

        Assert.Equal("pi", match?.Club.Id);
        Assert.Null(match?.Player);
    }

    [Fact]
    public void Unknown_away_club_gives_nothing()
    {
        Assert.Null(RosterLookup.Find(Roster, Team("Floorball Köniz", "Köniz"), new Player(4, "Sara Frei"), home: false));
        Assert.Null(RosterLookup.Find(null, Home, new Player(17, "Zoë Kläy"), home: true));
    }

    [Fact]
    public void Picture_file_names_are_stable_and_keep_the_extension()
    {
        var first = RosterPictures.FileName("/media/abc/Portrait.JPG?rmode=max");

        Assert.Equal(first, RosterPictures.FileName("/media/abc/Portrait.JPG?rmode=max"));
        Assert.EndsWith(".jpg", first);
        Assert.NotEqual(first, RosterPictures.FileName("/media/abd/Portrait.JPG"));
        Assert.EndsWith(".png", RosterPictures.FileName("https://cdn.example/logo"));
        Assert.Null(RosterPictures.FileName(" "));
    }

    [Fact]
    public void Relative_picture_urls_resolve_against_the_cloud()
    {
        Assert.Equal("https://show.redants.ch/media/abc/x.png", RosterPictures.Source("https://show.redants.ch/", "/media/abc/x.png")?.ToString());
        Assert.Equal("https://cdn.example/x.png", RosterPictures.Source("https://show.redants.ch", "https://cdn.example/x.png")?.ToString());
        Assert.Null(RosterPictures.Source("https://show.redants.ch", "file:///c:/x.png"));
    }
}
