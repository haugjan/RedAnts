namespace RedAnts.Show.Features.Setup;

public static class GetLedPreviews
{
    public sealed record Query(IReadOnlyCollection<string> Keys);

    public sealed class Handler(ILedPreviews previews)
    {
        public Task<IReadOnlyDictionary<string, string>> HandleAsync(Query query) =>
            query.Keys.Count == 0
                ? Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>())
                : previews.UrlsAsync(query.Keys.Distinct().ToList());
    }
}
