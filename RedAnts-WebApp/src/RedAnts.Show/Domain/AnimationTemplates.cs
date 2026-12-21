using System.Text.Json.Serialization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RedAnts.Show.Domain;

public static partial class AnimationTemplateNames
{
    public const string Engine = "engine.js";
    public const string Runtime = "runtime.js";
    public const string Elements = "elements.js";
    public const string Kinetik = "kinetik.js";
    public const string Styles = "animation.css";
    public const string BandRuntime = "band.js";
    public const string BandStyles = "band.css";
    public const string Fonts = "fonts.css";

    public static readonly IReadOnlyList<string> Shared = [Engine, Runtime, Elements, Kinetik, Styles, BandRuntime, BandStyles, Fonts];

    public static bool IsShared(string name) => Shared.Contains(name, StringComparer.Ordinal);

    public static bool IsClip(string name) => ClipName().IsMatch(name);

    public static bool IsKnown(string name) => IsShared(name) || IsClip(name);

    public static string ClipId(string name) => Path.GetFileNameWithoutExtension(name);

    public static string ClipFile(string id) => id + ".html";

    public static string Describe(string name) => name switch
    {
        Engine => "Bühne, Spielerinnen-Panel, Übergänge und Effekte (Welle, Konfetti, Tafel) sowie der Katalog der Entwürfe.",
        Runtime => "Start eines Clips: Job laden, Bühne bauen, Dauer melden. Oben drin die Übersicht der Bausteine für die Animationen.",
        Elements => "Liest das <animation>-Markup eines Clips (<reveal>/<confetti>/<jubel>) und übersetzt es in den Aufruf von animation({ … }).",
        Kinetik => "Umschläge für die Wand: Flächen, die schräg hereinwischen, das Wort als Laufband und als Kachelmuster.",
        Styles => "Masse, Farben und Schriften der Bühne, nach Heim- und Gast-Bild gegliedert.",
        BandRuntime => "Start einer Banden-Animation: Masse der Halle lesen, Segmente stapeln, Dauer melden. Oben drin die Übersicht der Bausteine.",
        BandStyles => "Masse, Farben und Schriften der Bande, dazu die Naht, mit der sie an den Wandfuss anschliesst.",
        Fonts => "Die Schriftschnitte von Poppins; die Schriftdateien selbst liegen beim Agenten.",
        _ => "",
    };

    public static string ContentType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        _ => "text/plain; charset=utf-8",
    };

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*\\.html$")]
    private static partial Regex ClipName();
}

public sealed record AnimationTemplate(string Name, string Content, DateTimeOffset? UpdatedAt = null)
{
    public const int MaxBytes = 8 * 1024 * 1024;

    public int Bytes => Encoding.UTF8.GetByteCount(Content);

    public string Normalized => Content.Replace("\r\n", "\n");

    public bool IsClip => AnimationTemplateNames.IsClip(Name);

    public AnimationTemplate Validated()
    {
        if (!AnimationTemplateNames.IsKnown(Name))
            throw new ValidationException(nameof(Name), $"«{Name}» ist keine Vorlage. Erlaubt sind {string.Join(", ", AnimationTemplateNames.Shared)} oder eine Animation «name.html» aus Kleinbuchstaben, Ziffern und Bindestrich.");
        if (Content.Trim().Length == 0)
            throw new ValidationException(nameof(Content), $"«{Name}» darf nicht leer sein. Zum Zurücksetzen gibt es «Standard».");
        if (Bytes > MaxBytes)
            throw new ValidationException(nameof(Content), $"«{Name}» ist grösser als {MaxBytes / 1024 / 1024} MB.");
        return this;
    }
}

public sealed record AnimationTemplateSet(IReadOnlyList<AnimationTemplate>? Overrides = null, [property: JsonIgnore] int Version = 0)
{
    public static readonly AnimationTemplateSet Empty = new();

    public IReadOnlyList<AnimationTemplate> Changed => Overrides ?? [];

    public AnimationTemplate? Override(string name) => Changed.FirstOrDefault(t => t.Name == name);

    public AnimationTemplateSet With(AnimationTemplate template, AnimationTemplate? standard)
    {
        template.Validated();
        if (standard is not null && standard.Normalized == template.Normalized) return Without(template.Name);
        return new(Changed.Where(t => t.Name != template.Name).Append(template).OrderBy(t => t.Name, StringComparer.Ordinal).ToList());
    }

    public AnimationTemplateSet Without(string name) => new(Changed.Where(t => t.Name != name).ToList());

    public IReadOnlyList<AnimationTemplate> Effective(IReadOnlyList<AnimationTemplate> defaults) =>
        defaults.Select(standard => Override(standard.Name) ?? standard)
            .Concat(Changed.Where(changed => defaults.All(standard => standard.Name != changed.Name)))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ToList();

    public AnimationTemplateSet Validated()
    {
        foreach (var template in Changed) template.Validated();
        var twice = Changed.GroupBy(t => t.Name).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) throw new ValidationException(nameof(Overrides), $"Die Vorlage «{twice.Key}» gibt es zweimal.");
        return this;
    }
}

public static class AnimationTemplateVersion
{
    public static string Of(IEnumerable<AnimationTemplate> templates)
    {
        var text = new StringBuilder();
        foreach (var template in templates.OrderBy(t => t.Name, StringComparer.Ordinal))
            text.Append(template.Name).Append('\n').Append(template.Normalized).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16];
    }
}

// Band = die Vorlage gehört auf die Bande und nicht auf die Wand. Die beiden Flächen
// haben verschiedene Masse und verschiedene Laufzeiten, und eine Bandenvorlage bringt
// weder Spielerin noch Banderole mit: sie würde auf der Wand als leerer Streifen stehen.
public sealed partial record AnimationClip(string Id, string Label, string Description, bool Home, bool Penalty, bool Team, bool Band = false)
{
    public string File => AnimationTemplateNames.ClipFile(Id);

    public static AnimationClip Parse(AnimationTemplate template)
    {
        var id = AnimationTemplateNames.ClipId(template.Name);
        var title = Title().Match(template.Content) is { Success: true } found ? WebUtility.HtmlDecode(found.Groups[1].Value).Trim() : "";
        string Meta(string key) =>
            Regex.Match(template.Content, $"<meta\\s+name=\"{key}\"\\s+content=\"([^\"]*)\"", RegexOptions.IgnoreCase) is { Success: true } meta
                ? WebUtility.HtmlDecode(meta.Groups[1].Value).Trim()
                : "";
        return new AnimationClip(
            id,
            title.Length > 0 ? title : id,
            Meta("description"),
            !Meta("side").Equals("away", StringComparison.OrdinalIgnoreCase),
            Yes(Meta("penalty")),
            NamesNoPlayer(template.Content),
            Meta("surface").StartsWith("band", StringComparison.OrdinalIgnoreCase));
    }

    static bool Yes(string value) => value.Length > 0 && value is not ("no" or "nein" or "0" or "false");

    // A clip that places no photo, no name and no number speaks for the club, not for a person,
    // and can therefore go on the wall on its own. The markup already says so, so nobody has to
    // keep a second note about it in step. This also covers a self-contained page such as an
    // advert, which brings its own picture and asks the pipeline for nothing.
    static bool NamesNoPlayer(string content) => !PlayerElement().IsMatch(content);

    [GeneratedRegex("<(photo|name|number)[\\s/>]", RegexOptions.IgnoreCase)]
    private static partial Regex PlayerElement();

    [GeneratedRegex("<title>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Title();
}

public static class AnimationClips
{
    public static readonly IReadOnlyList<(string Id, string Label)> Penalties =
        [("2", "2 Minuten"), ("22", "2+2 Minuten"), ("10", "10 Minuten"), ("match", "Matchstrafe")];

    public const string DefaultPenalty = "2";

    public static IReadOnlyList<AnimationClip> From(IEnumerable<AnimationTemplate> templates) =>
        templates.Where(t => t.IsClip).Select(AnimationClip.Parse).OrderBy(c => c.Label, StringComparer.OrdinalIgnoreCase).ToList();

    public static AnimationClip? Find(IEnumerable<AnimationTemplate> templates, string id) =>
        templates.FirstOrDefault(t => t.IsClip && AnimationTemplateNames.ClipId(t.Name).Equals(id, StringComparison.OrdinalIgnoreCase)) is { } template
            ? AnimationClip.Parse(template)
            : null;

    public static string PenaltyOf(AnimationClip clip, string wanted) =>
        !clip.Penalty ? "" : Penalties.Any(p => p.Id == wanted) ? wanted : DefaultPenalty;
}
