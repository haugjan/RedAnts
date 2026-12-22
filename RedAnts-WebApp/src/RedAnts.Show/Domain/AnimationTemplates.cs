using System.Text.Json.Serialization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RedAnts.Show.Domain;

public static partial class AnimationTemplateNames
{
    public const string Lottie = "lottie.js";
    public const string LottieHost = "lottie-host.js";
    public const string Styles = "lottie.css";
    public const string Fonts = "fonts.css";

    public static readonly IReadOnlyList<string> Shared = [Lottie, LottieHost, Styles, Fonts];

    public static bool IsShared(string name) => Shared.Contains(name, StringComparer.Ordinal);

    public static bool IsClip(string name) => ClipName().IsMatch(name);

    // Eine Lottie-Datei gehört zu einer Animation, ist aber selbst keine: die
    // Liste im Backoffice zeigt die Clips, und ein Clip ist weiterhin die HTML.
    public static bool IsLottie(string name) => LottieName().IsMatch(name);

    public static bool IsKnown(string name) => IsShared(name) || IsClip(name) || IsLottie(name);

    public static string ClipId(string name) => Path.GetFileNameWithoutExtension(name);

    public static string ClipFile(string id) => id + ".html";

    public static string Describe(string name) => name switch
    {
        Lottie => "Der Abspieler für Lottie-Dateien (lottie-web 5.12.2). Hier ändert man nichts.",
        LottieHost => "Lädt die Lottie-Datei einer Animation, setzt Namen, Nummer und Bilder der Spielerin ein und meldet dem Agenten Dauer und Zeitsprung. Oben drin stehen die Namen der Platzhalter.",
        Styles => "Die Bühne: Masse von Wand und Bande, schwarzer Grund, Poppins. Das Aussehen einer Animation steht in ihrer Lottie-Datei, nicht hier.",
        Fonts => "Die Schriftschnitte von Poppins; die Schriftdateien selbst liegen beim Agenten.",
        _ => IsLottie(name) ? "Eine Lottie-Datei: die Bewegung einer oder mehrerer Animationen, gestaltet ausserhalb und hier nur abgespielt." : "",
    };

    public static string ContentType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        _ => "text/plain; charset=utf-8",
    };

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*\\.html$")]
    private static partial Regex ClipName();

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*\\.json$")]
    private static partial Regex LottieName();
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
            throw new ValidationException(nameof(Name), $"«{Name}» ist keine Vorlage. Erlaubt sind {string.Join(", ", AnimationTemplateNames.Shared)}, eine Animation «name.html» oder eine Lottie-Datei «name.json», beide aus Kleinbuchstaben, Ziffern und Bindestrich.");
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
            NamesNoPlayer(template.Content, Meta("player")),
            Meta("surface").StartsWith("band", StringComparison.OrdinalIgnoreCase));
    }

    static bool Yes(string value) => value.Length > 0 && value is not ("no" or "nein" or "0" or "false");

    // A clip that shows no photo, no name and no number speaks for the club, not for a person,
    // and can therefore go on the wall on its own. That also covers a self-contained page such as
    // an advert, which brings its own picture and asks the pipeline for nothing.
    //
    // A page whose movement sits in a Lottie file carries no markup to read, so there
    // <meta name="player"> says it, and where it is missing the markup still answers.
    static bool NamesNoPlayer(string content, string player) =>
        player.Length > 0 ? !Yes(player) : !PlayerElement().IsMatch(content);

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
