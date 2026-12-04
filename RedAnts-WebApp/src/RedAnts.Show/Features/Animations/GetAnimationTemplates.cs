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
            var effective = set.Effective(defaults.All());
            var files = effective
                .Select(t => new AnimationTemplateRow(t.Name, AnimationTemplateNames.Describe(t.Name), t.Content, t.Bytes, set.Override(t.Name) is not null, t.UpdatedAt))
                .ToList();
            return new AnimationTemplatesView(AnimationTemplateVersion.Of(effective), files);
        }
    }
}

public sealed record AnimationTemplateRow(string Name, string Description, string Content, int Bytes, bool Changed, DateTimeOffset? UpdatedAt);

public sealed record AnimationTemplatesView(string Version, IReadOnlyList<AnimationTemplateRow> Files)
{
    public AnimationTemplateRow? File(string name) => Files.FirstOrDefault(f => f.Name == name);
}
