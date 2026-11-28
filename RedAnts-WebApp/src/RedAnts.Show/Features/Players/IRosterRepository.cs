using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Players;

public interface IRosterRepository
{
    Task<Roster> GetAsync();

    Task SaveAsync(Roster roster);
}