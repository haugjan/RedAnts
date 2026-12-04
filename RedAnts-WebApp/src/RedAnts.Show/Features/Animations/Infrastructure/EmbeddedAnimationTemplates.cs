using System.Text;
using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Animations.Infrastructure;

public sealed class EmbeddedAnimationTemplates : IAnimationTemplateDefaults
{
    static readonly Lazy<IReadOnlyList<AnimationTemplate>> Templates = new(Read);

    public IReadOnlyList<AnimationTemplate> All() => Templates.Value;

    static IReadOnlyList<AnimationTemplate> Read()
    {
        var assembly = typeof(EmbeddedAnimationTemplates).Assembly;
        var templates = new List<AnimationTemplate>();
        foreach (var name in AnimationTemplateNames.All)
        {
            using var stream = assembly.GetManifestResourceStream("animation/" + name)
                ?? throw new InvalidOperationException($"Die Vorlage {name} fehlt im Paket");
            using var reader = new StreamReader(stream, Encoding.UTF8);
            templates.Add(new AnimationTemplate(name, reader.ReadToEnd().Replace("\r\n", "\n")));
        }
        return templates;
    }
}
