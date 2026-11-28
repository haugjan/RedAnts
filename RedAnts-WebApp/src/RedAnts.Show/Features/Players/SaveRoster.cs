using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Players;

public static class SaveRoster
{
    public sealed record Command(Roster Roster);

    public sealed class Handler(IRosterRepository rosters)
    {
        public async Task<Roster> HandleAsync(Command command)
        {
            var roster = command.Roster.Validated();
            await rosters.SaveAsync(roster);
            return roster;
        }
    }
}