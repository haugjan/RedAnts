using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Animations;

public static class GetAnimationTemplates
{
    public sealed record Query;

    public sealed class Handler(IAnimationTemplateRepository templates, IAnimationTemplateDefaults defaults)
    {
        public async Task<AnimationTemplatesView> HandleAsync(Query query)
        {
            var set = await templates.GetAsync();
            var standard = defaults.All();
            var effective = set.Effective(standard);
            var clips = AnimationClips.From(effective);
            var files = effective
                .Select(t => new AnimationTemplateRow(
                    t.Name,
                    t.IsClip ? clips.First(c => c.File == t.Name).Label : AnimationTemplateNames.Describe(t.Name),
                    t.IsClip ? clips.First(c => c.File == t.Name).Description : AnimationTemplateNames.Describe(t.Name),
                    t.Content,
                    t.Bytes,
                    t.IsClip,
                    set.Override(t.Name) is not null,
                    standard.Any(s => s.Name == t.Name),
                    t.UpdatedAt))
                .ToList();
            return new AnimationTemplatesView(AnimationTemplateVersion.Of(effective), files, clips);
        }
    }
}

public sealed record AnimationTemplateRow(
    string Name,
    string Label,
    string Description,
    string Content,
    int Bytes,
    bool IsClip,
    bool Changed,
    bool HasStandard,
    DateTimeOffset? UpdatedAt);

public sealed record AnimationTemplatesView(string Version, IReadOnlyList<AnimationTemplateRow> Files, IReadOnlyList<AnimationClip> Clips)
{
    public AnimationTemplateRow? File(string name) => Files.FirstOrDefault(f => f.Name == name);

    public AnimationClip? Clip(string id) => Clips.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}
