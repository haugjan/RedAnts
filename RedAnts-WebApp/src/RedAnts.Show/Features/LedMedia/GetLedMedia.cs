using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.LedMedia;

public static class GetLedMedia
{
    public sealed record Query;

    public sealed record Result(LedMediaLibrary Library, IReadOnlyDictionary<string, string> Urls);

    public sealed class Handler(ILedMediaRepository media, ILedMediaFiles files)
    {
        public async Task<Result> HandleAsync(Query query)
        {
            var library = await media.GetAsync();
            var keys = library.Items.Select(m => m.File).Distinct().ToList();
            var urls = keys.Count == 0 ? new Dictionary<string, string>() : await files.UrlsAsync(keys);
            return new Result(library, urls);
        }
    }
}
