using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.Animations;

public static class ResetAnimationTemplate
{
    public sealed record Command(string Name);

    public sealed class Handler(IAnimationTemplateRepository templates, AgentSync sync)
    {
        public async Task HandleAsync(Command command)
        {
            var set = await templates.GetAsync();
            if (set.Override(command.Name) is null) return;
            await templates.SaveAsync(set.Without(command.Name));
            await sync.PushAllAsync();
        }
    }
}
