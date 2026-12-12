using RedAnts.Ticketing.Domain.Admission;
using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Admission;

namespace RedAnts.Ticketing.Features.Catalog;

public static class SetEventFreeEntryQuotas
{
    public sealed record Command(
        int EventId,
        IReadOnlyDictionary<FreeEntryType, int?> Quotas,
        IReadOnlyDictionary<FreeEntryType, int?> FixedCounts,
        bool PartnerCodes = false);

    public sealed class Handler(IFreeEntryRepository freeEntries)
    {
        public Task HandleAsync(Command command) =>
            freeEntries.SaveQuotaAsync(command.EventId,
                FreeEntryQuota.Create(command.Quotas, command.FixedCounts, command.PartnerCodes));
    }
}
