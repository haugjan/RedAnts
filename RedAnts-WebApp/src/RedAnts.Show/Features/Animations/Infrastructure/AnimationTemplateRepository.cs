using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Animations.Infrastructure;

public sealed class AnimationTemplateRepository(ShowDocuments documents) : IAnimationTemplateRepository
{
    public const string Key = "Show:AnimationTemplates";

    public async Task<AnimationTemplateSet> GetAsync()
    {
        if (await documents.LoadAsync(Key) is not { } stored) return AnimationTemplateSet.Empty;
        try { return (JsonSerializer.Deserialize<AnimationTemplateSet>(stored.Value, ShowJson.Options) ?? AnimationTemplateSet.Empty) with { Version = stored.Version }; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Animationsvorlagen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public async Task<AnimationTemplateSet> SaveAsync(AnimationTemplateSet templates) =>
        templates with { Version = await documents.SaveAsync(Key, JsonSerializer.Serialize(templates.Validated(), ShowJson.Options), templates.Version) };
}
