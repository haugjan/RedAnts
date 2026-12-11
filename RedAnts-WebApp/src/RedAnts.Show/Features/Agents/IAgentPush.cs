namespace RedAnts.Show.Features.Agents;

public interface IAgentPush
{
    Task AllAsync();

    Task HallAsync(string hallId);

    Task GameAsync(string gameId);
}
