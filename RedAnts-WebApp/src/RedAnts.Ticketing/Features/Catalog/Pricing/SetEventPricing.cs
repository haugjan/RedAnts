using RedAnts.Ticketing.Domain.Sales;

namespace RedAnts.Ticketing.Features.Catalog.Pricing;

public sealed record EventCategoryPriceInput(int TierId, decimal Price, int? Quota, DateOnly? AvailableUntil,
    int? PartnerEventId = null, decimal PartnerPrice = 0m);

public static class SetEventPricing
{
    public const string PartnerIsSelf = "Ein Anlass kann nicht mit sich selbst kombiniert werden.";

    public sealed record Command(int EventId, IReadOnlyList<EventCategoryPriceInput> Categories);

    public sealed class Handler(IEventPriceRepository prices)
    {
        public async Task HandleAsync(Command command)
        {
            foreach (var combo in command.Categories.Where(c => c.PartnerEventId is > 0))
                await RequireUsablePartnerAsync(command.EventId, combo);

            var categories = command.Categories
                .Select(c => CategoryPrice.Create(default, Money.Stored(c.Price), c.Quota, c.AvailableUntil, c.TierId,
                    c.PartnerEventId, c.PartnerPrice))
                .ToList();
            var existing = await prices.GetByEventAsync(command.EventId);
            var updated = existing?.WithCategories(categories)
                ?? EventPrice.Create(command.EventId, null, null, categories);
            await prices.SaveAsync(updated);
        }

        private async Task RequireUsablePartnerAsync(int eventId, EventCategoryPriceInput combo)
        {
            var partnerId = combo.PartnerEventId!.Value;
            if (partnerId == eventId) throw new DomainException(PartnerIsSelf);

            var partner = await prices.GetByEventAsync(partnerId);
            var row = partner?.Categories.FirstOrDefault(c => c.TierId == combo.TierId);
            if (row is null)
                throw new DomainException("Der Partneranlass muss dieselbe Preisstufe anbieten. Bitte sie dort zuerst aktivieren.");
            if (row.PartnerEventId == eventId)
                throw new DomainException("Der Partneranlass verweist für diese Stufe bereits zurück. Die Kombi wird nur auf einer Seite konfiguriert.");
        }
    }
}
