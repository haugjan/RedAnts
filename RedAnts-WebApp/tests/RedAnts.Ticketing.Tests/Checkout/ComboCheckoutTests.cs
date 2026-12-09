using RedAnts.Ticketing.Domain;
using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Catalog;
using RedAnts.Ticketing.Features.Checkout;
using RedAnts.Ticketing.Features.Checkout.Infrastructure;
using Xunit;

namespace RedAnts.Ticketing.Tests.Checkout;

public class ComboCheckoutTests
{
    private const int EventA = 21;
    private const int EventB = 22;
    private const int Tier = 3;

    private static EventPrice PriceRow(int eventId, decimal price, DateOnly? availableUntil = null,
        int? partnerEventId = null, decimal partnerPrice = 0m) =>
        EventPrice.FromPersistence(eventId, eventId, null, null,
            [CategoryPrice.FromPersistence(TicketCategory.Adult, price, null, availableUntil, Tier, 0, partnerEventId, partnerPrice)]);

    private static AvailableTicketCategory ComboOffer(decimal price = 10m, decimal partnerPrice = 0m) =>
        new(Tier, "Kombi Erwachsene", price, true, null)
        {
            PartnerEventId = EventB,
            PartnerEventName = "Cupspiel",
            PartnerPrice = partnerPrice
        };

    private static AddEventTicketsToCart.Handler Handler(InMemoryCart cart, InMemoryEventPrices prices, AvailableTicketCategory offer)
    {
        var pricing = new QuickBuyPricing();
        pricing.Categories.Add(offer);
        var events = new ComboEvents();
        return new AddEventTicketsToCart.Handler(cart, new StubConversionRules(), pricing, events,
            new ComboResolution(prices, events));
    }

    [Fact]
    public void Snapshot_splits_a_combo_line_into_one_item_per_event()
    {
        var cart = Cart.Empty();
        cart.AddEventTickets(EventA, "Eventspiel", Tier, "Kombi Erwachsene", "Kombi", Money.Of(10m), 2,
            new ComboPartner(EventB, "Cupspiel", Tier, Money.Of(4m)));

        var snapshot = OrderSnapshot.FromCart(cart, false, CheckoutSource.Checkout);

        Assert.Equal(2, snapshot.Items.Count);
        Assert.Equal([EventA, EventB], snapshot.EventIds);
        Assert.Equal(6m, snapshot.Items[0].UnitPrice);
        Assert.Equal(4m, snapshot.Items[1].UnitPrice);
        Assert.Equal("Cupspiel", snapshot.Items[1].EventName);
        Assert.Equal(2, Assert.Single(snapshot.EventDemand(EventB)).Quantity);
        Assert.All(snapshot.Items, i => Assert.False(i.IsSeasonPass));
        Assert.All(snapshot.Items, i => Assert.False(i.IsConversion));
    }

    [Fact]
    public void Session_json_round_trips_the_combo()
    {
        var cart = Cart.Empty();
        cart.AddEventTickets(EventA, "Eventspiel", Tier, "Kombi Erwachsene", "Kombi", Money.Of(10m), 1,
            new ComboPartner(EventB, "Cupspiel", Tier, Money.Of(2.5m)));

        var restored = CartJson.Read(CartJson.Write(cart));

        var combo = Assert.Single(restored.Items).Combo;
        Assert.NotNull(combo);
        Assert.Equal(EventB, combo.EventId);
        Assert.Equal("Cupspiel", combo.EventName);
        Assert.Equal(Tier, combo.TierId);
        Assert.Equal(2.5m, combo.Price.Amount);
    }

    [Fact]
    public async Task Adding_a_combo_tier_books_both_events()
    {
        var cart = new InMemoryCart();
        var prices = new InMemoryEventPrices();
        prices.Seed(PriceRow(EventB, 20m));

        var result = await Handler(cart, prices, ComboOffer(partnerPrice: 4m))
            .HandleAsync(new AddEventTicketsToCart.Command(EventA, Tier, 2));

        Assert.True(result.Added);
        var line = Assert.Single(result.Cart.Items);
        Assert.True(line.IsCombo);
        Assert.Equal(EventB, line.Combo!.EventId);
        Assert.Equal(20m, result.Cart.TotalAmount.Amount);
        Assert.Equal(2, Assert.Single(result.Cart.EventDemand(EventB)).Quantity);
    }

    [Fact]
    public async Task A_partner_without_that_tier_blocks_the_combo()
    {
        var cart = new InMemoryCart();
        var prices = new InMemoryEventPrices();
        prices.Seed(EventPrice.FromPersistence(EventB, EventB, null, null, []));

        var result = await Handler(cart, prices, ComboOffer())
            .HandleAsync(new AddEventTicketsToCart.Command(EventA, Tier, 1));

        Assert.False(result.Added);
        Assert.Contains("Cupspiel", result.Message);
        Assert.True(cart.Load().IsEmpty);
    }

    [Fact]
    public async Task A_closed_partner_sale_window_blocks_the_combo()
    {
        var cart = new InMemoryCart();
        var prices = new InMemoryEventPrices();
        prices.Seed(PriceRow(EventB, 20m, SwissTime.Today.AddDays(-1)));

        var result = await Handler(cart, prices, ComboOffer())
            .HandleAsync(new AddEventTicketsToCart.Command(EventA, Tier, 1));

        Assert.False(result.Added);
        Assert.Contains("beendet", result.Message);
        Assert.True(cart.Load().IsEmpty);
    }

    [Fact]
    public async Task Buying_the_combo_from_the_partner_page_books_the_same_two_events()
    {
        var cart = new InMemoryCart();
        var prices = new InMemoryEventPrices();
        prices.Seed(PriceRow(EventB, 20m));

        var result = await Handler(cart, prices, ComboOffer(partnerPrice: 5m))
            .HandleAsync(new AddEventTicketsToCart.Command(EventB, Tier, 1, OfferEventId: EventA));

        Assert.True(result.Added);
        var line = Assert.Single(result.Cart.Items);
        Assert.Equal(EventA, line.EventId);
        Assert.Equal(EventB, line.Combo!.EventId);
        Assert.Equal(10m, result.Cart.TotalAmount.Amount);

        var allocations = result.Cart.Allocations();
        Assert.Equal(5m, allocations.Single(a => a.EventId == EventA).UnitPrice.Amount);
        Assert.Equal(5m, allocations.Single(a => a.EventId == EventB).UnitPrice.Amount);
    }

    [Fact]
    public async Task The_mirrored_offer_alone_is_enough_to_book_the_owning_event()
    {
        var cart = new InMemoryCart();
        var prices = new InMemoryEventPrices();
        prices.Seed(PriceRow(EventB, 20m));
        var mirrored = ComboOffer(partnerPrice: 5m) with { OfferEventId = EventA };

        var result = await Handler(cart, prices, mirrored)
            .HandleAsync(new AddEventTicketsToCart.Command(EventB, Tier, 1));

        Assert.True(result.Added);
        var line = Assert.Single(result.Cart.Items);
        Assert.Equal(EventA, line.EventId);
        Assert.Equal(EventB, line.Combo!.EventId);
        Assert.Equal([EventA, EventB], result.Cart.EventIds);
    }

    [Fact]
    public async Task A_tier_without_a_partner_stays_a_plain_ticket()
    {
        var cart = new InMemoryCart();

        var result = await Handler(cart, new InMemoryEventPrices(), new AvailableTicketCategory(Tier, "Erwachsene", 20m, true, null))
            .HandleAsync(new AddEventTicketsToCart.Command(EventA, Tier, 1));

        Assert.True(result.Added);
        Assert.False(Assert.Single(result.Cart.Items).IsCombo);
        Assert.Equal([EventA], result.Cart.EventIds);
    }
}

internal sealed class ComboEvents : IEventReader
{
    private static readonly Event EventA = Event.FromPersistence(21, "Eventspiel", null, 1,
        new DateOnly(2027, 1, 16), new TimeOnly(18, 0), false, 1, EventStatus.Open, null, null, null, null);

    private static readonly Event EventB = Event.FromPersistence(22, "Cupspiel", null, 1,
        new DateOnly(2027, 1, 17), new TimeOnly(16, 0), false, 1, EventStatus.Open, null, null, null, null);

    public Task<IReadOnlyList<Event>> GetAllAsync() => Task.FromResult<IReadOnlyList<Event>>([EventA, EventB]);

    public Task<IReadOnlyList<Event>> GetPublicOpenAsync() => GetAllAsync();

    public Task<IReadOnlyList<Event>> GetUpcomingForScanningAsync() => GetAllAsync();

    public Task<IReadOnlyList<Event>> GetBySeasonAsync(int seasonId) => GetAllAsync();

    public Task<Event?> FindByIdAsync(int id) =>
        Task.FromResult(id == EventA.Id ? EventA : id == EventB.Id ? EventB : null);
}
