using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.Animations;

public static class SaveAnimationTemplate
{
    public sealed record Command(string Name, string Content);

    public sealed class Handler(IAnimationTemplateRepository templates, IAnimationTemplateDefaults defaults, AgentSync sync)
    {
        public async Task HandleAsync(Command command)
        {
            var template = new AnimationTemplate(command.Name.Trim().ToLowerInvariant(), command.Content.Replace("\r\n", "\n"), SwissTime.Timestamp);
            var set = await templates.GetAsync();
            var standard = defaults.All().FirstOrDefault(d => d.Name == template.Name);
            await templates.SaveAsync(set.With(template, standard));
            await sync.PushAllAsync();
        }
    }
}
