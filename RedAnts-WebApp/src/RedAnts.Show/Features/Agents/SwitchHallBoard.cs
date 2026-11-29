namespace RedAnts.Show.Features.Agents;

public static class SwitchHallBoard
{
    // Icons false: the Streamdecks show only the label, in a much larger font.
    public sealed record Command(string HallId, string League, string Tab, bool Icons = true);

    public sealed class Handler(IAgentConnections connections, IAgentChannel channel)
    {
        public async Task<bool> HandleAsync(Command command)
        {
            if (!connections.IsConnected(command.HallId)) return false;
            await channel.BoardAsync(command.HallId, command.League, command.Tab, command.Icons);
            return true;
        }
    }
}
