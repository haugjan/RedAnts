using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.LedMedia;

public interface ILedMediaRepository
{
    Task<LedMediaLibrary> GetAsync();

    Task SaveAsync(LedMediaLibrary library);
}
