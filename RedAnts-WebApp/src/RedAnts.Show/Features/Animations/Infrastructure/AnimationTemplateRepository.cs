using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure;

namespace RedAnts.Show.Features.Animations.Infrastructure;

public sealed class AnimationTemplateRepository(ShowDocuments documents) : IAnimationTemplateRepository
{
    public const string Key = "Show:AnimationTemplates";

    public async Task<AnimationTemplateSet> GetAsync()
    {
        if (await documents.ReadAsync(Key) is not { } json) return AnimationTemplateSet.Empty;
        try { return JsonSerializer.Deserialize<AnimationTemplateSet>(json, ShowJson.Options) ?? AnimationTemplateSet.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Animationsvorlagen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(AnimationTemplateSet templates) =>
        documents.WriteAsync(Key, JsonSerializer.Serialize(templates.Validated(), ShowJson.Options));
}
