using RedAnts.Ticketing.Domain.Admission;
using RedAnts.Ticketing.Domain.Sales;
using RedAnts.Ticketing.Features.Admission;
using Xunit;

namespace RedAnts.Ticketing.Tests.Admission;

public class PartnerTicketScanTests
{
    private const int EventId = 42;
    private const string Code = "https://tickets.hc-rychenberg.ch/t/9f3c21";

    private readonly InMemoryFreeEntries _freeEntries = new();
    private readonly StubOccupancy _occupancy = new();

    private ScanPartnerCode.Handler Scan => new(_freeEntries, _occupancy);
    private CanAdmitPartnerTickets.Handler CanAdmit => new(_freeEntries);

    private static FreeEntryQuota Allowing(int? quota = null) =>
        FreeEntryQuota.Create(
            new Dictionary<FreeEntryType, int?> { [FreeEntryType.PartnerClub] = quota },
            new Dictionary<FreeEntryType, int?>(),
            allowsPartnerCodes: true);

    private Task<ScanOutcome> ScanAsync(ScanMode mode = ScanMode.CheckIn, string code = Code, string? by = "Anna") =>
        Scan.HandleAsync(new ScanPartnerCode.Command(EventId, code, mode, by));

    [Fact]
    public async Task An_event_without_partner_tickets_rejects_the_foreign_code()
    {
        var outcome = await ScanAsync();

        Assert.Equal(AdmissionOutcome.Rejected, outcome.Outcome);
        Assert.Equal(ScanPartnerCode.NotAllowed, outcome.Reason);
        Assert.False(outcome.Partner);
        Assert.Empty(_freeEntries.Stored);
        Assert.False(await CanAdmit.HandleAsync(new CanAdmitPartnerTickets.Check(EventId)));
    }

    [Fact]
    public async Task A_foreign_code_is_admitted_as_a_partner_club_entry()
    {
        _freeEntries.Quota = Allowing();

        var outcome = await ScanAsync();

        Assert.Equal(AdmissionOutcome.CheckedIn, outcome.Outcome);
        Assert.True(outcome.Partner);
        Assert.Equal(TicketType.FreeEntry, outcome.Type);
        Assert.Equal(FreeEntryType.PartnerClub.DisplayName(), outcome.CategoryLabel);
        Assert.Equal(PartnerTicketCode.From(Code).Reference, outcome.Reference);
        var entry = Assert.Single(_freeEntries.Stored);
        Assert.Equal(FreeEntryType.PartnerClub, entry.Type);
        Assert.True(entry.IsInside);
        Assert.Equal(PartnerTicketCode.From(Code).Hash, entry.PartnerCode?.Hash);
        Assert.True(await CanAdmit.HandleAsync(new CanAdmitPartnerTickets.Check(EventId)));
    }

    [Fact]
    public async Task The_same_code_is_not_admitted_twice()
    {
        _freeEntries.Quota = Allowing();
        await ScanAsync();

        var outcome = await ScanAsync(by: "Beat");

        Assert.Equal(AdmissionOutcome.Rejected, outcome.Outcome);
        Assert.Equal(ScanPartnerCode.AlreadyInside, outcome.Reason);
        Assert.True(outcome.Partner);
        Assert.Equal("Anna", outcome.PriorBy);
        Assert.Single(_freeEntries.Stored);
    }

    [Fact]
    public async Task A_second_foreign_code_gets_its_own_entry()
    {
        _freeEntries.Quota = Allowing();
        await ScanAsync();

        var outcome = await ScanAsync(code: Code + "-2");

        Assert.Equal(AdmissionOutcome.CheckedIn, outcome.Outcome);
        Assert.Equal(2, _freeEntries.Stored.Count);
    }

    [Fact]
    public async Task Checking_out_and_re_entering_uses_the_same_entry()
    {
        _freeEntries.Quota = Allowing(quota: 1);
        await ScanAsync();

        var out1 = await ScanAsync(ScanMode.CheckOut);
        var in2 = await ScanAsync();

        Assert.Equal(AdmissionOutcome.CheckedOut, out1.Outcome);
        Assert.Equal(AdmissionOutcome.CheckedIn, in2.Outcome);
        Assert.True(in2.Partner);
        var entry = Assert.Single(_freeEntries.Stored);
        Assert.True(entry.IsInside);
        Assert.Equal(3, entry.Logs.Count);
    }

    [Fact]
    public async Task Checking_out_an_unknown_code_is_rejected()
    {
        _freeEntries.Quota = Allowing();

        var outcome = await ScanAsync(ScanMode.CheckOut);

        Assert.Equal(AdmissionOutcome.Rejected, outcome.Outcome);
        Assert.Equal(ScanPartnerCode.NotCheckedIn, outcome.Reason);
        Assert.Empty(_freeEntries.Stored);
    }

    [Fact]
    public async Task The_partner_quota_of_the_event_caps_the_foreign_tickets()
    {
        _freeEntries.Quota = Allowing(quota: 1);
        await ScanAsync();

        var outcome = await ScanAsync(code: Code + "-2");

        Assert.Equal(AdmissionOutcome.Rejected, outcome.Outcome);
        Assert.Equal($"Kontingent für {FreeEntryType.PartnerClub.DisplayName()} erschöpft (1/1).", outcome.Reason);
        Assert.Single(_freeEntries.Stored);
    }

    [Fact]
    public async Task A_full_hall_still_admits_partner_tickets()
    {
        _freeEntries.Quota = Allowing();
        _occupancy.Current = new Occupancy(120, 120);

        Assert.Equal(AdmissionOutcome.CheckedIn, (await ScanAsync()).Outcome);
    }

    [Fact]
    public void The_same_scanned_text_always_yields_the_same_reference()
    {
        var code = PartnerTicketCode.From("  " + Code + "  ");

        Assert.Equal(PartnerTicketCode.From(Code).Hash, code.Hash);
        Assert.Equal(PartnerTicketCode.HashLength, code.Hash.Length);
        Assert.DoesNotContain(Code, code.Hash);
        Assert.Equal(8, code.Reference.Length);
        Assert.Throws<ValidationException>(() => PartnerTicketCode.From("   "));
    }
}
