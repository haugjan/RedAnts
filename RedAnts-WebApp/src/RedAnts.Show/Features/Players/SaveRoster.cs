using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.Players;

public static class SaveRoster
{
    public sealed record Command(Roster Roster);

    public sealed class Handler(IRosterRepository rosters, AgentSync sync)
    {
        public async Task<Roster> HandleAsync(Command command)
        {
            var roster = command.Roster.Validated();
            await rosters.SaveAsync(roster);
            await sync.PushAllAsync();
            return roster;
        }
    }
}
