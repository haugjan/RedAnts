using RedAnts.Ticketing.Features.Catalog.Infrastructure;
using RedAnts.Ticketing.Features.Checkout;
using Xunit;

namespace RedAnts.Ticketing.Tests.Catalog;

public class ComboTeaserTests
{
    private static AvailableTicketCategory Plain(int tierId, bool available = true) =>
        new(tierId, "Erwachsene", 20m, available, null);

    private static AvailableTicketCategory Combo(int tierId, string partner, bool available = true) =>
        new(tierId, "Kombi Erwachsene", 10m, available, null) { PartnerEventId = 99, PartnerEventName = partner };

    [Fact]
    public void An_event_without_a_combo_advertises_nothing()
    {
        Assert.Null(SaleOffers.ComboWith([Plain(1), Plain(2)]));
    }

    [Fact]
    public void The_partner_name_of_an_offered_combo_is_advertised()
    {
        Assert.Equal("Cupspiel", SaleOffers.ComboWith([Plain(1), Combo(2, "Cupspiel")]));
    }

    [Fact]
    public void A_combo_that_is_no_longer_available_is_not_advertised()
    {
        Assert.Null(SaleOffers.ComboWith([Plain(1), Combo(2, "Cupspiel", available: false)]));
    }

    [Fact]
    public void Two_tiers_of_the_same_combo_are_named_once()
    {
        Assert.Equal("Cupspiel", SaleOffers.ComboWith([Combo(1, "Cupspiel"), Combo(2, "Cupspiel")]));
    }
}
