namespace RedAnts.Show.Features.Spotify;

public interface IDJSettings
{
    string? Get(string key);
    Task SetAsync(string key, string? value);
    Task LoadAsync();
}
