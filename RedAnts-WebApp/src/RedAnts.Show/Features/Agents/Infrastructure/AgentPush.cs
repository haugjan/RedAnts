using RedAnts.Show.Features.Halls;

namespace RedAnts.Show.Features.Agents.Infrastructure;

public sealed class AgentPush(AgentPayloadBuilder payloads, IHallReader halls, IAgentChannel channel, IAgentConnections connections) : IAgentPush
{
    public async Task AllAsync()
    {
        foreach (var hall in await halls.ListAsync())
            await HallAsync(hall.Id);
    }

    public async Task GameAsync(string gameId)
    {
        foreach (var hall in await halls.ListAsync())
            if (hall.ActiveGameId == gameId) await HallAsync(hall.Id);
    }

    public async Task HallAsync(string hallId)
    {
        if (!connections.IsConnected(hallId)) return;
        if (await payloads.PayloadAsync(hallId) is { } payload)
            await channel.SyncAsync(hallId, payload);
    }
}
