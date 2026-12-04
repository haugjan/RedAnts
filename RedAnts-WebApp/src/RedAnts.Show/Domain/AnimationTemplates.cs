using System.Security.Cryptography;
using System.Text;

namespace RedAnts.Show.Domain;

public static class AnimationTemplateNames
{
    public const string Render = "render.html";
    public const string Engine = "engine.js";
    public const string Clips = "clips.js";
    public const string Styles = "animation.css";
    public const string Fonts = "fonts.css";

    public static readonly IReadOnlyList<string> All = [Render, Engine, Clips, Styles, Fonts];

    public static bool IsKnown(string name) => All.Contains(name, StringComparer.Ordinal);

    public static string Describe(string name) => name switch
    {
        Render => "Die Seite, die der Agent im Browser öffnet; sie lädt die anderen Dateien.",
        Engine => "Bühne, Spielerinnen-Panel, Übergänge und Effekte (Wellen, Konfetti, Tafel).",
        Clips => "Die einzelnen Situationen (Tor, Assist, Strafe …): Aufbau und Ablauf pro Clip.",
        Styles => "Masse, Farben und Schriften der Bühne.",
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
}

public sealed record AnimationTemplate(string Name, string Content, DateTimeOffset? UpdatedAt = null)
{
    public const int MaxBytes = 2 * 1024 * 1024;

    public int Bytes => Encoding.UTF8.GetByteCount(Content);

    public string Normalized => Content.Replace("\r\n", "\n");

    public AnimationTemplate Validated()
    {
        if (!AnimationTemplateNames.IsKnown(Name))
            throw new ValidationException(nameof(Name), $"«{Name}» ist keine Vorlage. Es gibt {string.Join(", ", AnimationTemplateNames.All)}.");
        if (Content.Trim().Length == 0)
            throw new ValidationException(nameof(Content), $"«{Name}» darf nicht leer sein. Zum Zurücksetzen gibt es «Standard».");
        if (Bytes > MaxBytes)
            throw new ValidationException(nameof(Content), $"«{Name}» ist grösser als {MaxBytes / 1024 / 1024} MB.");
        return this;
    }
}

public sealed record AnimationTemplateSet(IReadOnlyList<AnimationTemplate>? Overrides = null)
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
        defaults.Select(standard => Override(standard.Name) ?? standard).OrderBy(t => t.Name, StringComparer.Ordinal).ToList();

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

public sealed record AnimationClip(string Id, string Label, bool Home, bool Penalty = false, bool Team = false);

public static class AnimationClips
{
    public static readonly IReadOnlyList<AnimationClip> All =
    [
        new("tor", "Tor", true),
        new("assist", "Assist", true),
        new("gegentor", "Gegentor", false),
        new("strafe-heim", "Strafe Heim", true, Penalty: true),
        new("strafe-gast", "Strafe Gast", false, Penalty: true),
        new("six-heim", "Starting Six Heim", true),
        new("six-gast", "Starting Six Gast", false),
        new("bp-heim", "Best Player Heim", true),
        new("bp-gast", "Best Player Gast", false),
        new("kader-heim", "Kader Heim", true),
        new("kader-gast", "Kader Gast", false),
        new("bigsave", "Big Save", true),
        new("eigentor", "Eigentor des Gegners", true, Team: true),
    ];

    public static readonly IReadOnlyList<(string Id, string Label)> Penalties =
        [("2", "2 Minuten"), ("22", "2+2 Minuten"), ("10", "10 Minuten"), ("match", "Matchstrafe")];

    public const string DefaultPenalty = "2";

    public static AnimationClip? Find(string id) => All.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static string PenaltyOf(AnimationClip clip, string wanted) =>
        !clip.Penalty ? "" : Penalties.Any(p => p.Id == wanted) ? wanted : DefaultPenalty;
}
