using RedAnts.Ticketing.Domain;
using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Catalog.Pricing;
using Xunit;

namespace RedAnts.Ticketing.Tests.Catalog;

public class EventComboPricingTests
{
    private const int EventA = 42;
    private const int EventB = 43;
    private const int Tier = 3;

    private static EventPrice PartnerPrice(int? partnerEventId = null) =>
        EventPrice.FromPersistence(9, EventB, null, null,
            [CategoryPrice.FromPersistence(TicketCategory.Adult, 20m, null, null, Tier, 0, partnerEventId)]);

    private static SetEventPricing.Command Combo(int? partnerEventId, decimal partnerPrice = 0m) =>
        new(EventA, [new EventCategoryPriceInput(Tier, 10m, null, null, partnerEventId, partnerPrice)]);

    [Fact]
    public async Task A_partner_event_is_stored_with_its_share()
    {
        var prices = new RecordingEventPrices();
        prices.Seed(PartnerPrice());

        await new SetEventPricing.Handler(prices).HandleAsync(Combo(EventB, 4m));

        var saved = prices.Saved.Single(p => p.EventId == EventA);
        var category = Assert.Single(saved.Categories);
        Assert.Equal(EventB, category.PartnerEventId);
        Assert.Equal(4m, category.PartnerPrice.Amount);
        Assert.True(category.HasPartner);
    }

    [Fact]
    public async Task An_event_cannot_be_combined_with_itself()
    {
        var prices = new RecordingEventPrices();

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            new SetEventPricing.Handler(prices).HandleAsync(Combo(EventA)));

        Assert.Equal(SetEventPricing.PartnerIsSelf, error.Message);
        Assert.Empty(prices.Saved);
    }

    [Fact]
    public async Task A_partner_without_that_tier_is_rejected()
    {
        var prices = new RecordingEventPrices();
        prices.Seed(EventPrice.FromPersistence(9, EventB, null, null, []));

        await Assert.ThrowsAsync<DomainException>(() =>
            new SetEventPricing.Handler(prices).HandleAsync(Combo(EventB)));

        Assert.Empty(prices.Saved);
    }

    [Fact]
    public async Task A_partner_pointing_back_is_rejected()
    {
        var prices = new RecordingEventPrices();
        prices.Seed(PartnerPrice(partnerEventId: EventA));

        await Assert.ThrowsAsync<DomainException>(() =>
            new SetEventPricing.Handler(prices).HandleAsync(Combo(EventB)));

        Assert.Empty(prices.Saved);
    }

    [Fact]
    public async Task A_share_above_the_combo_price_is_rejected()
    {
        var prices = new RecordingEventPrices();
        prices.Seed(PartnerPrice());

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            new SetEventPricing.Handler(prices).HandleAsync(Combo(EventB, 12m)));

        Assert.Equal(CategoryPrice.PartnerPriceAbovePrice, error.Message);
        Assert.Empty(prices.Saved);
    }

    [Fact]
    public async Task A_share_without_a_partner_is_rejected()
    {
        var prices = new RecordingEventPrices();

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            new SetEventPricing.Handler(prices).HandleAsync(Combo(null, 4m)));

        Assert.Equal(CategoryPrice.PartnerPriceWithoutPartner, error.Message);
        Assert.Empty(prices.Saved);
    }
}
