using System.Text;
using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Animations.Infrastructure;

public sealed class EmbeddedAnimationTemplates : IAnimationTemplateDefaults
{
    const string Prefix = "animation/";

    static readonly Lazy<IReadOnlyList<AnimationTemplate>> Templates = new(Read);

    public IReadOnlyList<AnimationTemplate> All() => Templates.Value;

    static IReadOnlyList<AnimationTemplate> Read()
    {
        var assembly = typeof(EmbeddedAnimationTemplates).Assembly;
        var templates = new List<AnimationTemplate>();
        foreach (var resource in assembly.GetManifestResourceNames().Where(r => r.StartsWith(Prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            var name = resource[Prefix.Length..];
            if (!AnimationTemplateNames.IsKnown(name)) continue;
            using var stream = assembly.GetManifestResourceStream(resource) ?? throw new InvalidOperationException($"Die Vorlage {name} fehlt im Paket");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            templates.Add(new AnimationTemplate(name, reader.ReadToEnd().Replace("\r\n", "\n")));
        }
        if (templates.Count == 0) throw new InvalidOperationException("Im Paket liegen keine Animationsvorlagen");
        return templates;
    }
}
