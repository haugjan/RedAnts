namespace RedAnts.Show.Features.Players;

public interface IRosterMedia
{
    Task<string> ImportAsync(string clubName, string fileName, Stream content);

    Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys);
}