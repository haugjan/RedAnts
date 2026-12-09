using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Admission.Infrastructure;
using RedAnts.Ticketing.Features.Stats;
using RedAnts.Ticketing.Features.Stats.Infrastructure;
using Xunit;

namespace RedAnts.Ticketing.Tests.Stats;

public class FixedEntriesTests
{
    [Fact]
    public void Sums_the_pre_recorded_persons_of_every_event_per_type()
    {
        var counts = FixedEntries.ByType([
            new EventFreeEntryQuotaRecord { EventId = 1, HelperFixed = 6, PlayerFixed = 14 },
            new EventFreeEntryQuotaRecord { EventId = 2, HelperFixed = 4, StaffFixed = null }
        ]);

        Assert.Equal(10, counts[FreeEntryType.Helper]);
        Assert.Equal(14, counts[FreeEntryType.Player]);
        Assert.False(counts.ContainsKey(FreeEntryType.Staff));
    }

    [Fact]
    public void Keeps_scanned_and_pre_recorded_free_entries_apart()
    {
        var slices = FixedEntries.MergeFree(
            [((int)FreeEntryType.Helper, 2), ((int)FreeEntryType.Child, 5)],
            new Dictionary<FreeEntryType, int> { [FreeEntryType.Helper] = 6, [FreeEntryType.Player] = 14 });

        var helper = slices.Single(s => s.FreeEntryType == (int)FreeEntryType.Helper);
        Assert.Equal((2, 6, 8), (helper.Scanned, helper.Fixed, helper.Count));

        var player = slices.Single(s => s.FreeEntryType == (int)FreeEntryType.Player);
        Assert.Equal((0, 14, 14), (player.Scanned, player.Fixed, player.Count));

        Assert.Equal(5, slices.Single(s => s.FreeEntryType == (int)FreeEntryType.Child).Count);
    }

    [Fact]
    public void Counts_the_pre_recorded_persons_as_free_entries_in_the_type_breakdown()
    {
        var withFreeEntries = FixedEntries.MergeTypes(
            [new VisitTypeSlice((int)TicketType.FreeEntry, 3)], 20);
        Assert.Equal(23, Assert.Single(withFreeEntries).Count);

        var withoutFreeEntries = FixedEntries.MergeTypes(
            [new VisitTypeSlice((int)TicketType.EventTicket, 80)], 20);
        Assert.Equal(
            [((int)TicketType.EventTicket, 80), ((int)TicketType.FreeEntry, 20)],
            withoutFreeEntries.Select(s => (s.TicketType, s.Count)));
    }

    [Fact]
    public void Lists_the_box_office_flex_tickets_next_to_the_other_flex_tickets()
    {
        var slices = FixedEntries.MergeTypes([
            new VisitTypeSlice((int)TicketType.SeasonSingle, 7, BoxOffice: true),
            new VisitTypeSlice((int)TicketType.SeasonPass, 40),
            new VisitTypeSlice((int)TicketType.SeasonSingle, 12)
        ], 0);

        Assert.Equal(
            [((int)TicketType.SeasonSingle, 12, false), ((int)TicketType.SeasonSingle, 7, true), ((int)TicketType.SeasonPass, 40, false)],
            slices.Select(s => (s.TicketType, s.Count, s.BoxOffice)));
    }
}
