namespace RedAnts.Show.Features.LedMedia;

public interface ILedMediaFiles
{
    // Stores the file in the Umbraco media folder for LED media and returns its media key.
    Task<string> ImportAsync(string fileName, Stream content);

    // Width and height of a picture (PNG, JPG) or clip (MP4), or null when the size can't be read.
    (int Width, int Height)? SizeOf(Stream file);

    Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys);
}
