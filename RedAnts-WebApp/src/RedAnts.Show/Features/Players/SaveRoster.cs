using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.Players;

public static class SaveRoster
{
    public sealed record Command(Roster Roster);

    public sealed class Handler(IRosterRepository rosters, IAgentPush push)
    {
        public async Task<Roster> HandleAsync(Command command)
        {
            var roster = await rosters.SaveAsync(command.Roster.Validated());
            await push.AllAsync();
            return roster;
        }
    }
}
