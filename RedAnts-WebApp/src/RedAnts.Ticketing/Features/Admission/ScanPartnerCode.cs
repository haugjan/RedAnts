using RedAnts.Ticketing.Domain.Admission;
using RedAnts.Ticketing.Domain.Sales;

namespace RedAnts.Ticketing.Features.Admission;

public static class ScanPartnerCode
{
    public const string NotAllowed = "Ungültiger Code — fremde Tickets sind an diesem Anlass nicht zugelassen.";
    public const string AlreadyInside = "Dieses Partnerticket ist bereits eingecheckt.";
    public const string NotCheckedIn = "Dieses Partnerticket ist nicht eingecheckt.";

    public sealed record Command(int EventId, string Scanned, ScanMode Mode, string? ScannedBy);

    public sealed class Handler(IFreeEntryRepository freeEntries, IOccupancyReader occupancy)
    {
        public async Task<ScanOutcome> HandleAsync(Command command)
        {
            var quota = await freeEntries.GetQuotaAsync(command.EventId);
            if (!quota.AllowsPartnerCodes)
                return new ScanOutcome(AdmissionOutcome.Rejected, null, null, NotAllowed,
                    await occupancy.GetAsync(command.EventId));

            var code = PartnerTicketCode.From(command.Scanned);
            var entry = await freeEntries.FindPartnerTicketAsync(command.EventId, code);
            var now = SwissTime.Timestamp;

            if (command.Mode == ScanMode.CheckOut)
            {
                if (entry is not { IsInside: true })
                    return await RejectAsync(command.EventId, code, NotCheckedIn);

                entry.Revoke(command.ScannedBy, now);
                await freeEntries.SaveAsync(entry);
                return await OutcomeAsync(command.EventId, AdmissionOutcome.CheckedOut, code);
            }

            if (entry is { IsInside: true })
            {
                var prior = entry.Logs.LastOrDefault(l => l.Type == VisitLogType.CheckIn);
                return new ScanOutcome(AdmissionOutcome.Rejected, TicketType.FreeEntry, code.Reference, AlreadyInside,
                    await occupancy.GetAsync(command.EventId), FreeEntryType.PartnerClub.DisplayName(), null,
                    prior?.OccurredAt, prior?.ScannedBy, Partner: true);
            }

            if (entry is null)
            {
                var before = await occupancy.GetAsync(command.EventId);
                var granted = await freeEntries.CountGrantedAsync(command.EventId, FreeEntryType.PartnerClub);
                if (quota.Allows(FreeEntryType.PartnerClub, granted, before) is CheckResult.Denied denied)
                    return new ScanOutcome(AdmissionOutcome.Rejected, TicketType.FreeEntry, code.Reference, denied.Cause.Message,
                        before, FreeEntryType.PartnerClub.DisplayName(), Partner: true);

                entry = FreeEntry.GrantPartnerTicket(command.EventId, code, command.ScannedBy, now);
            }
            else
            {
                entry.Readmit(command.ScannedBy, now);
            }

            await freeEntries.SaveAsync(entry);
            return await OutcomeAsync(command.EventId, AdmissionOutcome.CheckedIn, code);
        }

        private async Task<ScanOutcome> OutcomeAsync(int eventId, AdmissionOutcome outcome, PartnerTicketCode code) =>
            new(outcome, TicketType.FreeEntry, code.Reference, null, await occupancy.GetAsync(eventId),
                FreeEntryType.PartnerClub.DisplayName(), Partner: true);

        private async Task<ScanOutcome> RejectAsync(int eventId, PartnerTicketCode code, string reason) =>
            new(AdmissionOutcome.Rejected, TicketType.FreeEntry, code.Reference, reason,
                await occupancy.GetAsync(eventId), FreeEntryType.PartnerClub.DisplayName(), Partner: true);
    }
}
