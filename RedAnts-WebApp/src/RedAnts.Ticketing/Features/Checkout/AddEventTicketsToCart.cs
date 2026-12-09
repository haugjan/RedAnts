using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Catalog;

namespace RedAnts.Ticketing.Features.Checkout;

public static class AddEventTicketsToCart
{
    public sealed record Command(int EventId, int TierId, int Quantity, int? OfferEventId = null);

    public sealed record Result(bool Added, string CategoryName, string? Message, Cart Cart);

    public sealed class Handler(
        ICartRepository carts,
        IEventConversionRuleRepository conversionRules,
        IEventPricing pricing,
        IEventReader events,
        ComboResolution combos)
    {
        public async Task<Result> HandleAsync(Command command)
        {
            var quantity = Math.Max(1, command.Quantity);
            var offeringEventId = command.OfferEventId is > 0 ? command.OfferEventId.Value : command.EventId;

            if (await conversionRules.GetConversionOnlyAsync(offeringEventId))
                return new Result(false, "", "Für diesen Anlass sind normale Ticketkäufe nicht möglich (nur Kartenumwandlung).", carts.Load());

            var available = await pricing.FindAvailableByTierAsync(command.EventId, command.TierId, command.OfferEventId);
            var evt = await events.FindByIdAsync(offeringEventId);
            if (available is not { Available: true } || evt is null)
                return new Result(false, available?.Name ?? "", null, carts.Load());

            var combo = await combos.ResolveAsync(available);
            if (combo is ComboResolution.Result.Blocked blocked)
                return new Result(false, available.Name, blocked.Message, carts.Load());

            var cart = carts.Load();
            cart.AddEventTickets(offeringEventId, evt.Name, available.TierId, available.Name, available.StandardName(),
                Money.Of(available.Price), quantity, (combo as ComboResolution.Result.Partner)?.Combo);
            carts.Save(cart);
            return new Result(true, available.Name, null, cart);
        }
    }
}
