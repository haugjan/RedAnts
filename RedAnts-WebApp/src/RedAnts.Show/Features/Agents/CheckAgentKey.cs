using RedAnts.Show.Features.Halls;

namespace RedAnts.Show.Features.Agents;

public static class CheckAgentKey
{
    public sealed record Check(string HallId, string? Key);

    public sealed class Handler(IHallRepository halls)
    {
        public async Task<bool> HandleAsync(Check check)
        {
            var hall = await halls.GetByIdAsync(check.HallId.Trim().ToLowerInvariant());
            return hall is not null && hall.AcceptsKey(check.Key);
        }
    }
}
