namespace RedAnts.Show.Features.Agents;

public static class GetAgentPayload
{
    public sealed record Query(string HallId);

    public sealed class Handler(AgentPayloadBuilder payloads)
    {
        public Task<AgentPayload?> HandleAsync(Query query) => payloads.PayloadAsync(query.HallId);
    }
}
