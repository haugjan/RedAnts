using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Setup;

public static class GetDefaultShowSetup
{
    public sealed record Query;

    public sealed class Handler(IShowSetupDefaults defaults)
    {
        public Task<ShowSetup> HandleAsync(Query query) => Task.FromResult(defaults.All());
    }
}
