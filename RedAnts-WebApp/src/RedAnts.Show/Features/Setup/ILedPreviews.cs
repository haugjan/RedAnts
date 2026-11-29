namespace RedAnts.Show.Features.Setup;

public interface ILedPreviews
{
    Task<string> ImportAsync(string fileName, Stream content);

    Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys);
}
