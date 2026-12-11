using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.LedMedia;

// Saves names and removals; new files come in through UploadLedMedium.
public static class SaveLedMedia
{
    public sealed record Command(LedMediaLibrary Library);

    public sealed class Handler(ILedMediaRepository media, IAgentPush push)
    {
        public async Task<LedMediaLibrary> HandleAsync(Command command)
        {
            var library = command.Library.Validated();
            await media.SaveAsync(library);
            await push.AllAsync();
            return library;
        }
    }
}
