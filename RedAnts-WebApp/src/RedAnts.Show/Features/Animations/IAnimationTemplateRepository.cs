using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Animations;

public interface IAnimationTemplateRepository
{
    Task<AnimationTemplateSet> GetAsync();

    Task SaveAsync(AnimationTemplateSet templates);
}
