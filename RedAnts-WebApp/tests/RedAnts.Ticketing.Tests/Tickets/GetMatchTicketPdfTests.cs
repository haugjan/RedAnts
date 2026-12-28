using RedAnts.Ticketing.Domain;
using RedAnts.Ticketing.Features.Tickets;
using RedAnts.Ticketing.Tests.Catalog;
using RedAnts.Ticketing.Tests.Checkout;
using Xunit;

namespace RedAnts.Ticketing.Tests.Tickets;

public class GetMatchTicketPdfTests
{
    private const int EventId = 42;
    private static readonly Guid First = Guid.Parse("12cfca5b-1111-2222-3333-444444444444");
    private static readonly Guid Second = Guid.Parse("bd8910f6-1111-2222-3333-444444444444");

    private readonly StubMatchTickets _lines = new();
    private readonly StubEvents _events = new();
    private readonly StubVenues _venues = new();
    private readonly StubTicketTokens _tokens = new();
    private readonly StubQr _qr = new();
    private readonly StubTeamLogos _logos = new();
    private readonly SpyMatchTicketPdf _pdf = new();

    public GetMatchTicketPdfTests()
    {
        _events.Events.Add(Event.FromPersistence(EventId, "Red Ants vs. Wizards Bern Burgdorf", null, 3,
            new DateOnly(2027, 1, 17), new TimeOnly(17, 30), false, 7, EventStatus.Open,
            null, "/media/home.png", "/media/away.png", null, null, "CUP 1/2 Final"));
        _venues.Venues.Add(Venue.FromPersistence(7, "WIN4 AXA Arena", null, null, null, "Grüzefeldstrasse 32\n8400 Winterthur"));
        _lines.Bundles[5] =
        [
            new MatchTicketLine(First, EventId, "Erwachsene", 1m),
            new MatchTicketLine(Second, EventId, "Jugendliche 6 bis 19 Jahre", 0m)
        ];
    }

    private GetMatchTicketPdf.Handler Handler =>
        new(_lines, _events, _venues, _tokens, _qr, new StubPublicBaseUrl(), _logos, _pdf);

    [Fact]
    public async Task A_bundle_becomes_one_page_per_ticket_with_the_match_on_every_page()
    {
        var pdf = await Handler.HandleAsync(new GetMatchTicketPdf.Query(5, null));

        Assert.NotNull(pdf);
        Assert.Equal("redants-tickets-bundle-5.pdf", pdf.FileName);
        var model = _pdf.Last!;
        Assert.Equal("HEIMSPIEL|CUP 1/2 Final", model.Kicker);
        Assert.Equal("Wizards Bern Burgdorf", model.Opponent);
        Assert.Equal("So. 17. Jan. 2027", model.DateText);
        Assert.Equal("17:30", model.TimeText);
        Assert.Equal("WIN4 AXA Arena, Winterthur", model.VenueName);
        Assert.Equal("Freie Platzwahl", model.SeatText);
        Assert.Equal(2, model.Pages.Count);
        Assert.Equal("12CFCA5B", model.Pages[0].TicketRef);
        Assert.Equal("CHF 1.00", model.Pages[0].PriceText);
        Assert.Equal("Gratis", model.Pages[1].PriceText);
        Assert.Equal("Jugendliche 6 bis 19 Jahre", model.Pages[1].CategoryLabel);
    }

    [Fact]
    public async Task Without_a_competition_the_kicker_is_the_home_game_alone_and_the_opponent_comes_from_the_name()
    {
        _events.Events.Clear();
        _events.Events.Add(Event.FromPersistence(EventId, "Red Ants vs. Floorball Chur United", null, 3,
            new DateOnly(2027, 1, 16), new TimeOnly(18, 0), true, 0, EventStatus.Open, null, null, null, null));
        _lines.Bundles[5] = [new MatchTicketLine(First, EventId, "Erwachsene", 10m)];

        var pdf = await Handler.HandleAsync(new GetMatchTicketPdf.Query(5, null));

        Assert.NotNull(pdf);
        var model = _pdf.Last!;
        Assert.Equal("HEIMSPIEL", model.Kicker);
        Assert.Equal("Floorball Chur United", model.Opponent);
        Assert.Null(model.TimeText);
        Assert.Null(model.VenueName);
        Assert.Equal("club"u8.ToArray(), model.HomeLogo);
        Assert.Null(model.AwayLogo);
    }

    [Fact]
    public async Task A_single_ticket_is_named_after_its_number_and_an_empty_selection_stays_empty()
    {
        _lines.Single[Second] = new MatchTicketLine(Second, EventId, "Erwachsene", 12.5m);

        var pdf = await Handler.HandleAsync(new GetMatchTicketPdf.Query(null, Second));

        Assert.NotNull(pdf);
        Assert.Equal("redants-tickets-bd8910f6.pdf", pdf.FileName);
        Assert.Equal("CHF 12.50", _pdf.Last!.Pages[0].PriceText);
        Assert.Null(await Handler.HandleAsync(new GetMatchTicketPdf.Query(99, null)));
    }
}

internal sealed class StubMatchTickets : IMatchTicketReader
{
    public Dictionary<int, IReadOnlyList<MatchTicketLine>> Bundles { get; } = new();
    public Dictionary<Guid, MatchTicketLine> Single { get; } = new();

    public Task<IReadOnlyList<MatchTicketLine>> ResolveAsync(int? bundleId, Guid? uuid)
    {
        if (uuid is { } one)
            return Task.FromResult<IReadOnlyList<MatchTicketLine>>(
                Single.TryGetValue(one, out var line) ? [line] : []);
        return Task.FromResult(bundleId is { } id ? Bundles.GetValueOrDefault(id) ?? [] : []);
    }
}

internal sealed class StubTeamLogos : ITeamLogos
{
    public byte[]? ClubLogo() => "club"u8.ToArray();

    public byte[]? FromMedia(string? url) => url is null ? null : System.Text.Encoding.UTF8.GetBytes(url);
}

internal sealed class SpyMatchTicketPdf : IMatchTicketPdf
{
    public MatchTicketPdfModel? Last { get; private set; }

    public byte[] Render(MatchTicketPdfModel model)
    {
        Last = model;
        return [1, 2, 3];
    }
}
