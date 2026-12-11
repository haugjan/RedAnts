using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Spotify;

public static class ImportSpotifyContext
{
    public sealed record Query(string Ref, int Max = 200);

    public sealed class Handler(IDJSpotifySearch spotify)
    {
        public Task<IReadOnlyList<SpotifyTrack>> HandleAsync(Query query) => spotify.GetContextTracksAsync(query.Ref, query.Max);
    }
}
