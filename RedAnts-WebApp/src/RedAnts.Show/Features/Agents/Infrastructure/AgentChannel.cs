using Microsoft.AspNetCore.SignalR;

namespace RedAnts.Show.Features.Agents.Infrastructure;

public sealed class AgentChannel(IHubContext<AgentHub> hub) : IAgentChannel
{
    public Task SyncAsync(string hallId, AgentPayload payload) =>
        hub.Clients.Group(AgentHub.GroupOf(hallId)).SendAsync("Sync", payload);

    public Task PanicAsync(string hallId) =>
        hub.Clients.Group(AgentHub.GroupOf(hallId)).SendAsync("Panic");

    // The icon mode travels as its own message: agents from before it ignore an unknown
    // method, while a third argument on "Bord" would make them drop the board switch.
    public async Task BoardAsync(string hallId, string league, string tab, bool icons)
    {
        var group = hub.Clients.Group(AgentHub.GroupOf(hallId));
        await group.SendAsync("Icons", icons);
        await group.SendAsync("Bord", league, tab);
    }
}
