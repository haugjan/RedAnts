using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Animations;

public interface IAnimationTemplateDefaults
{
    IReadOnlyList<AnimationTemplate> All();
}
