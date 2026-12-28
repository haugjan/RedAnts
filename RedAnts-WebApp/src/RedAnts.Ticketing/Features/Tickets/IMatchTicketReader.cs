namespace RedAnts.Ticketing.Features.Tickets;

public sealed record MatchTicketLine(Guid Uuid, int EventId, string CategoryLabel, decimal Price);

public interface IMatchTicketReader
{
    Task<IReadOnlyList<MatchTicketLine>> ResolveAsync(int? bundleId, Guid? uuid);
}
