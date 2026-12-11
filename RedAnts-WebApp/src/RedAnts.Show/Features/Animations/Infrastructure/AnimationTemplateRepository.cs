using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;

namespace RedAnts.Show.Features.Animations.Infrastructure;

public sealed class AnimationTemplateRepository(IDJSettings settings) : IAnimationTemplateRepository
{
    public const string Key = "Show:AnimationTemplates";

    public async Task<AnimationTemplateSet> GetAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(Key) is not { Length: > 0 } json) return AnimationTemplateSet.Empty;
        try { return JsonSerializer.Deserialize<AnimationTemplateSet>(json, ShowJson.Options) ?? AnimationTemplateSet.Empty; }
        catch (JsonException e) { throw new DomainException($"Die gespeicherten Animationsvorlagen ({Key}) sind nicht lesbar und werden nicht überschrieben: {e.Message}"); }
    }

    public Task SaveAsync(AnimationTemplateSet templates) =>
        settings.SetAsync(Key, JsonSerializer.Serialize(templates.Validated(), ShowJson.Options));
}
