namespace RedAnts.Show.Features.Spotify;

public static class StartSpotifyConnect
{
    public sealed record Query(string RedirectUri, string State);

    public sealed class Handler(IDJSpotifyAccount account)
    {
        public Task<string> HandleAsync(Query query) =>
            Task.FromResult(account.BuildAuthorizeUrl(query.RedirectUri, query.State));
    }
}
