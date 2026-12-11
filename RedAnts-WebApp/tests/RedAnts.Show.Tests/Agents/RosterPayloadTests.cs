using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;
using Xunit;

namespace RedAnts.Show.Tests.Agents;

public class RosterPayloadTests
{
    private const string Logo = "11111111-1111-1111-1111-111111111111";
    private const string Portrait = "22222222-2222-2222-2222-222222222222";
    private const string Sponsor = "33333333-3333-3333-3333-333333333333";
    private const string Gone = "44444444-4444-4444-4444-444444444444";

    private static readonly Roster Roster = new([
        new RosterClub("ra", "Red Ants", Logo, true, [
            new RosterPlayer("p1", "Lena", "Müller", "7", "991", Portrait, [Sponsor, Gone], "NLA"),
            new RosterPlayer("p2", "Anna", "Řezáčová", null, null, Gone, null, null),
        ]),
        new RosterClub("jets", "Kloten-Dietlikon Jets", Gone),
    ]);

    private static readonly Dictionary<string, string> Urls = new()
    {
        [Logo] = "/media/a/logo.png",
        [Portrait] = "/media/b/lena.jpg",
        [Sponsor] = "https://cdn.example/sponsor.svg",
    };

    [Fact]
    public void Picture_keys_cover_logos_portraits_and_sponsors_once()
    {
        var keys = RosterPayload.PictureKeys(Roster);

        Assert.Equal(new[] { Logo, Portrait, Sponsor, Gone }.Order(), keys.Order());
    }

    [Fact]
    public void Keys_become_urls_and_unknown_keys_are_dropped()
    {
        var payload = RosterPayload.From(Roster, Urls);

        Assert.Equal(2, payload.Clubs.Count);
        var home = payload.Clubs[0];
        Assert.True(home.IsHome);
        Assert.Equal("/media/a/logo.png", home.Logo);
        var lena = home.Players[0];
        Assert.Equal(("p1", "Lena", "Müller", "7", "NLA"), (lena.Id, lena.FirstName, lena.LastName, lena.Number, lena.Team));
        Assert.Equal("/media/b/lena.jpg", lena.Portrait);
        Assert.Equal(["https://cdn.example/sponsor.svg"], lena.Sponsors);
        var anna = home.Players[1];
        Assert.Null(anna.Portrait);
        Assert.Null(anna.Number);
        Assert.Empty(anna.Sponsors);
        var jets = payload.Clubs[1];
        Assert.False(jets.IsHome);
        Assert.Null(jets.Logo);
        Assert.Empty(jets.Players);
    }
}
