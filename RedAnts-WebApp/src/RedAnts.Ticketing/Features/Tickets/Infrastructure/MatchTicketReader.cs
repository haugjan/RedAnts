using NPoco;
using RedAnts.Ticketing.Domain.Sales;
using Umbraco.Cms.Infrastructure.Scoping;

namespace RedAnts.Ticketing.Features.Tickets.Infrastructure;

public sealed class MatchTicketReader(IScopeProvider scopeProvider) : IMatchTicketReader
{
    private const string Select = @"
        SELECT t.Uuid, t.EventId, t.Category, t.Price, COALESCE(parent.Name, tier.Name) AS TierName
        FROM EventTickets t
        LEFT JOIN SeasonPriceTiers tier ON tier.Id = t.TierId
        LEFT JOIN SeasonPriceTiers parent ON parent.Id = tier.PromoOfTierId";

    public async Task<IReadOnlyList<MatchTicketLine>> ResolveAsync(int? bundleId, Guid? uuid)
    {
        using var scope = scopeProvider.CreateScope(autoComplete: true);
        var rows = uuid is { } single
            ? await scope.Database.FetchAsync<Row>(Select + " WHERE t.Uuid = @0", single.ToString())
            : bundleId is { } bid
                ? await scope.Database.FetchAsync<Row>(Select + " WHERE t.BundleId = @0 ORDER BY t.Id", bid)
                : [];
        return rows.Select(Map).Where(line => line.Uuid != Guid.Empty).ToList();
    }

    private static MatchTicketLine Map(Row row) => new(
        Guid.TryParse(row.Uuid, out var parsed) ? parsed : Guid.Empty,
        row.EventId,
        string.IsNullOrWhiteSpace(row.TierName) ? ((TicketCategory)row.Category).DisplayName() : row.TierName.Trim(),
        row.Price);

    public sealed class Row
    {
        public string Uuid { get; set; } = "";
        public int EventId { get; set; }
        public int Category { get; set; }
        public decimal Price { get; set; }
        public string? TierName { get; set; }
    }
}
