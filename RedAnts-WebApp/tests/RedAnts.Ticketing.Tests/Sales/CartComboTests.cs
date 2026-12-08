using RedAnts.Ticketing.Domain.Sales;
using Xunit;

namespace RedAnts.Ticketing.Tests.Sales;

public class CartComboTests
{
    private const int EventA = 10;
    private const int EventB = 11;

    private static ComboPartner Partner(decimal price = 0m) => new(EventB, "Cupspiel", 3, Money.Of(price));

    private static Cart WithCombo(int quantity = 1, decimal price = 10m, decimal partnerPrice = 0m)
    {
        var cart = Cart.Empty();
        cart.AddEventTickets(EventA, "Eventspiel", 3, "Kombi Erwachsene", "Kombi", Money.Of(price), quantity, Partner(partnerPrice));
        return cart;
    }

    [Fact]
    public void Combo_line_allocates_the_price_across_both_events()
    {
        var allocations = WithCombo(quantity: 2, price: 10m, partnerPrice: 4m).Allocations();

        Assert.Equal(2, allocations.Count);
        Assert.Equal(EventA, allocations[0].EventId);
        Assert.Equal(6m, allocations[0].UnitPrice.Amount);
        Assert.Equal(2, allocations[0].Quantity);
        Assert.Equal(EventB, allocations[1].EventId);
        Assert.Equal("Cupspiel", allocations[1].EventName);
        Assert.Equal(4m, allocations[1].UnitPrice.Amount);
        Assert.Equal(2, allocations[1].Quantity);
        Assert.All(allocations, a => Assert.False(a.IsConversion));
    }

    [Fact]
    public void Combo_charges_the_combined_price_once_per_ticket()
    {
        var cart = WithCombo(quantity: 3, price: 10m);

        Assert.Equal(30m, cart.TotalAmount.Amount);
        Assert.Equal(3, cart.TotalQuantity);
        Assert.Single(cart.Items);
    }

    [Fact]
    public void Combo_counts_towards_both_events()
    {
        var cart = WithCombo(quantity: 2);

        Assert.Equal([EventA, EventB], cart.EventIds);
        Assert.True(cart.HasRegularTicketsFor(EventA));
        Assert.True(cart.HasRegularTicketsFor(EventB));

        var demandB = Assert.Single(cart.EventDemand(EventB));
        Assert.Equal(3, demandB.TierId);
        Assert.Equal(2, demandB.Quantity);
        Assert.False(demandB.IsConversion);
    }

    [Fact]
    public void Changed_quantity_applies_to_the_partner_event_too()
    {
        var cart = WithCombo(quantity: 1);
        cart.SetQuantity(cart.Items[0].Key, 4);

        Assert.Equal(4, Assert.Single(cart.EventDemand(EventA)).Quantity);
        Assert.Equal(4, Assert.Single(cart.EventDemand(EventB)).Quantity);
    }

    [Fact]
    public void Removing_the_combo_removes_the_partner_ticket()
    {
        var cart = WithCombo();
        cart.Remove(cart.Items[0].Key);

        Assert.True(cart.IsEmpty);
        Assert.Empty(cart.EventDemand(EventB));
    }

    [Fact]
    public void Combo_and_plain_ticket_of_the_same_tier_stay_apart()
    {
        var cart = WithCombo();
        cart.AddEventTickets(EventA, "Eventspiel", 3, "Erwachsene", "Erw", Money.Of(20m), 1);

        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(2, cart.Items.Select(i => i.Key).Distinct().Count());
        Assert.Equal(30m, cart.TotalAmount.Amount);
        Assert.Equal(2, cart.EventDemand(EventA).Sum(d => d.Quantity));
        Assert.Equal(1, Assert.Single(cart.EventDemand(EventB)).Quantity);
    }

    [Fact]
    public void Same_combo_added_twice_merges_into_one_line()
    {
        var cart = WithCombo();
        cart.AddEventTickets(EventA, "Eventspiel", 3, "Kombi Erwachsene", "Kombi", Money.Of(10m), 2, Partner());

        var line = Assert.Single(cart.Items);
        Assert.Equal(3, line.Quantity);
        Assert.True(line.IsCombo);
    }

    [Fact]
    public void A_partner_may_not_be_the_event_itself()
    {
        var cart = Cart.Empty();

        Assert.Throws<DomainException>(() => cart.AddEventTickets(EventA, "Eventspiel", 3, "Kombi", "Kombi",
            Money.Of(10m), 1, new ComboPartner(EventA, "Eventspiel", 3, Money.Zero)));
    }

    [Fact]
    public void A_partner_share_above_the_combo_price_is_rejected()
    {
        var cart = Cart.Empty();

        Assert.Throws<DomainException>(() => cart.AddEventTickets(EventA, "Eventspiel", 3, "Kombi", "Kombi",
            Money.Of(10m), 1, Partner(12m)));
    }

    [Fact]
    public void A_free_combo_allocates_nothing_to_either_side()
    {
        var allocations = WithCombo(quantity: 1, price: 0m).Allocations();

        Assert.All(allocations, a => Assert.True(a.UnitPrice.IsZero));
        Assert.True(WithCombo(quantity: 1, price: 0m).TotalAmount.IsZero);
    }
}
