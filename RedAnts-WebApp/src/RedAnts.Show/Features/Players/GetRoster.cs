using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Players;

public static class GetRoster
{
    public sealed record Query;

    public sealed class Handler(IRosterRepository rosters)
    {
        public Task<Roster> HandleAsync(Query query) => rosters.GetAsync();
    }
}