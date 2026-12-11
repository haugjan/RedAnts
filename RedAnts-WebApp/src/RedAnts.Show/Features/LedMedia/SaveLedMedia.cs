using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.LedMedia;

public static class SaveLedMedia
{
    public sealed record Command(LedMediaLibrary Library);

    public sealed class Handler(ILedMediaRepository media, IAgentPush push)
    {
        public async Task<LedMediaLibrary> HandleAsync(Command command)
        {
            var library = await media.SaveAsync(command.Library.Validated());
            await push.AllAsync();
            return library;
        }
    }
}
