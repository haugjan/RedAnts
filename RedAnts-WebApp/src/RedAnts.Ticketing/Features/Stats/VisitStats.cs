namespace RedAnts.Ticketing.Features.Stats;

public sealed record VisitTypeSlice(int TicketType, int Count, bool BoxOffice = false);

public sealed record FreeEntrySlice(int FreeEntryType, int Scanned, int Fixed = 0)
{
    public int Count => Scanned + Fixed;
}

public sealed record CategorySlice(int Category, int Count);

public sealed record ArrivalBucket(string Label, int Count);

public sealed record UtilizationBucket(string Label, int Count);

public sealed record PresaleBucket(string Label, int Count);

public sealed record FlexFunnel(int Produced, int Sold, int Gifted, int Redeemed, int Open, int BoxOffice = 0);

public sealed record PassUtilization(
    int PassCount, double AvgGames, int Phantom, IReadOnlyList<UtilizationBucket> Buckets);

public sealed record MemberUsage(int Total, int Active);

public sealed record ReferenceRow(string Reference, string Kind, int Category, int Issued, int Redeemed);

public sealed record SeasonVisitStats(
    int TotalVisits,
    int EventCount,
    IReadOnlyDictionary<int, int> PerEvent,
    IReadOnlyList<VisitTypeSlice> TypeBreakdown,
    IReadOnlyList<FreeEntrySlice> FreeEntryBreakdown,
    IReadOnlyList<CategorySlice> SalesByCategory,
    IReadOnlyList<PresaleBucket> Presale,
    FlexFunnel Flex,
    PassUtilization Passes,
    MemberUsage Members,
    IReadOnlyList<ReferenceRow> References,
    int FixedEntries = 0)
{
    public int TotalPresent => TotalVisits + FixedEntries;
}

public sealed record EventVisitStats(
    int TotalVisits,
    int PeakInside,
    string? PeakAtLabel,
    int? MedianArrivalMinutes,
    int? AverageArrivalMinutes,
    int FreeEntries,
    int EventTicketsSold,
    int EventTicketsRedeemed,
    int NoShow,
    int? PresaleSharePercent,
    IReadOnlyList<ArrivalBucket> Arrivals,
    IReadOnlyList<VisitTypeSlice> TypeBreakdown,
    IReadOnlyList<FreeEntrySlice> FreeEntryBreakdown,
    int FixedEntries = 0)
{
    public int TotalPresent => TotalVisits + FixedEntries;
}
