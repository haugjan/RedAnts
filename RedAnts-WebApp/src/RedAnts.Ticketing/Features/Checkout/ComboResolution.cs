using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Catalog;

namespace RedAnts.Ticketing.Features.Checkout;

public sealed class ComboResolution(IEventPriceRepository prices, IEventReader events)
{
    public abstract record Result
    {
        public sealed record None : Result;

        public sealed record Partner(ComboPartner Combo) : Result;

        public sealed record Blocked(string Message) : Result;
    }

    public async Task<Result> ResolveAsync(AvailableTicketCategory category)
    {
        if (category.PartnerEventId is not { } partnerId || partnerId <= 0) return new Result.None();

        var partner = await events.FindByIdAsync(partnerId);
        if (partner is null)
            return new Result.Blocked("Das Kombiticket ist nicht verfügbar: der Partneranlass fehlt.");

        var row = (await prices.GetByEventAsync(partnerId))?.Categories.FirstOrDefault(c => c.TierId == category.TierId);
        if (row is null)
            return new Result.Blocked($"Das Kombiticket ist nicht verfügbar: «{partner.Name}» bietet «{category.Name}» nicht an.");
        if (!row.IsOnSale(SwissTime.Today))
            return new Result.Blocked($"Das Kombiticket ist nicht mehr verfügbar: der Verkauf für «{partner.Name}» ist beendet.");

        return new Result.Partner(new ComboPartner(partnerId, partner.Name, category.TierId, Money.Of(category.PartnerPrice)));
    }
}
