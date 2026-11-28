namespace RedAnts.Show.Features.Players;

public static class GetRosterPictures
{
    public sealed record Query(IReadOnlyCollection<string> Keys);

    public sealed class Handler(IRosterMedia media)
    {
        public Task<IReadOnlyDictionary<string, string>> HandleAsync(Query query) =>
            query.Keys.Count == 0
                ? Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>())
                : media.UrlsAsync(query.Keys.Distinct().ToList());
    }
}