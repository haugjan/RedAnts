using System.Text.Json.Serialization;
namespace RedAnts.Show.Domain;

// Pictures and clips for the LED wall, shown by a button until the next LED action or a reset.
public static class LedMediaKinds
{
    public const string Picture = "bild";
    public const string Clip = "clip";
    public const string Html = "html";

    public static readonly IReadOnlyList<string> All = [Picture, Clip, Html];

    public static string Label(string kind) => kind switch
    {
        Clip => "Clip",
        Html => "HTML",
        _ => "Bild",
    };

    public static readonly string[] PictureExtensions = [".png", ".jpg", ".jpeg"];
    public static readonly string[] ClipExtensions = [".mp4"];
    public static readonly string[] HtmlExtensions = [".html"];

    public static string? Of(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (PictureExtensions.Contains(extension)) return Picture;
        if (ClipExtensions.Contains(extension)) return Clip;
        if (HtmlExtensions.Contains(extension)) return Html;
        return null;
    }
}

public static class LedFormat
{
    // The wall shows the first 996 rows of the 1080p signal; the agent sends the rest black.
    public const int Width = 1920;
    public const int Height = 996;

    public static string Label => $"{Width}×{Height}";

    public static string WideLabel => "16:9";

    // The wall's own format needs no work; 16:9 material the agent scales to the wall's width
    // and the wall shows its upper part. Anything else would have to be stretched, so it is refused.
    public static bool Fits(int width, int height) =>
        (width == Width && height == Height) || IsWide(width, height);

    static bool IsWide(int width, int height) =>
        width > 0 && height > 0 && Math.Abs((double)width / height - 16.0 / 9.0) < 0.02;
}

public sealed record LedMedium(string Id, string Name, string Kind, string File)
{
    public LedMedium Validated()
    {
        ValidationException.ThrowIfBlank(Id, nameof(Id), "Medium: Kennung");
        ValidationException.ThrowIfBlank(Name, nameof(Name), "Medium: Name");
        ValidationException.ThrowIfBlank(File, nameof(File), $"Medium „{Name}“: Datei");
        if (!LedMediaKinds.All.Contains(Kind))
            throw new ValidationException(nameof(Kind), $"Medium „{Name}“: unbekannte Art „{Kind}“.");
        return this;
    }
}

public sealed record LedMediaLibrary(IReadOnlyList<LedMedium> Items, [property: JsonIgnore] int Version = 0)
{
    public static readonly LedMediaLibrary Empty = new([]);

    public LedMedium? Find(string? id) =>
        id is { Length: > 0 } ? Items.FirstOrDefault(m => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) : null;

    public string NewId(string name) => ButtonIds.Next(name, Items.Select(m => m.Id));

    public LedMediaLibrary Validated()
    {
        foreach (var item in Items) item.Validated();
        var twice = Items.GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null)
            throw new ValidationException(nameof(Items), $"Medium: die Kennung „{twice.Key}“ gibt es zweimal.");
        return this;
    }
}
