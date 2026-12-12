namespace RedAnts.Ticketing.Features.Admission;

public static class CanAdmitPartnerTickets
{
    public sealed record Check(int EventId);

    public sealed class Handler(IFreeEntryRepository freeEntries)
    {
        public async Task<bool> HandleAsync(Check check) =>
            check.EventId > 0 && (await freeEntries.GetQuotaAsync(check.EventId)).AllowsPartnerCodes;
    }
}
