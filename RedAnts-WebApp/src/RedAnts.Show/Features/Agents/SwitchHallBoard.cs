namespace RedAnts.Show.Features.Agents;

public static class SwitchHallBoard
{
    public sealed record Command(string HallId, string League, string Tab);

    public sealed class Handler(IAgentConnections connections, IAgentChannel channel)
    {
        public async Task<bool> HandleAsync(Command command)
        {
            if (!connections.IsConnected(command.HallId)) return false;
            await channel.BoardAsync(command.HallId, command.League, command.Tab);
            return true;
        }
    }
}
