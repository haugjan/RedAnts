using RedAnts.Show.Domain;
using RedAnts.Show.Features.Players;

namespace RedAnts.Show.Features.Animations;

public static class GetAnimationPreviewJob
{
    public const string HomeLogo = "/_content/RedAnts.Show/show/icons/team-redants.png";
    public const string HomeClub = "Red Ants Rychenberg Winterthur";
    public const string GuestClub = "Gastteam";

    public static readonly IReadOnlyList<string> SampleSponsors =
    [
        "/_content/RedAnts.Show/show/icons/sponsor-gold.png",
        "/_content/RedAnts.Show/show/icons/sponsor-silber.png",
        "/_content/RedAnts.Show/show/icons/sponsor-bronze.png",
    ];

    public sealed record Query(string Clip, string Penalty, bool NoPhoto = false, int? SponsorCount = null);

    public sealed class Handler(IAnimationTemplateRepository templates, IAnimationTemplateDefaults defaults, IRosterRepository rosters, IRosterMedia media)
    {
        public async Task<AnimationPreviewJob?> HandleAsync(Query query)
        {
            var effective = (await templates.GetAsync()).Effective(defaults.All());
            if (AnimationClips.Find(effective, query.Clip) is not { } clip) return null;
            var roster = await rosters.GetAsync();
            var club = clip.Home
                ? roster.Teams.FirstOrDefault(c => c.IsHome) ?? roster.Teams.FirstOrDefault()
                : roster.Teams.FirstOrDefault(c => !c.IsHome);
            var player = club?.Members.FirstOrDefault(p => p.Portrait is { Length: > 0 }) ?? club?.Members.FirstOrDefault();
            var keys = new[] { club?.Logo, query.NoPhoto ? null : player?.Portrait }.Concat(player?.SponsorLogos ?? [])
                .OfType<string>().Where(key => key.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var urls = keys.Count == 0 ? new Dictionary<string, string>() : await media.UrlsAsync(keys);
            string? Url(string? key) => key is { Length: > 0 } && urls.TryGetValue(key, out var url) && url.Length > 0 ? url : null;
            var portrait = query.NoPhoto ? null : Url(player?.Portrait);

            var logo = Url(club?.Logo) ?? (clip.Home ? HomeLogo : null);
            var clubName = club?.Name ?? (clip.Home ? HomeClub : GuestClub);
            var penalty = AnimationClips.PenaltyOf(clip, query.Penalty);
            if (clip.Team)
                return new AnimationPreviewJob(clip.Id, penalty, "", clubName, "0", logo, [], clubName, clip.Home ? null : logo);
            return new AnimationPreviewJob(
                clip.Id,
                penalty,
                player?.FirstName ?? "Anna",
                player?.LastName ?? "Muster",
                player?.Number is { Length: > 0 } number ? number : "7",
                portrait ?? (clip.Home ? logo : null),
                clip.Home
                    ? query.SponsorCount is { } count
                        ? SampleSponsors.Take(Math.Clamp(count, 0, SampleSponsors.Count)).ToList()
                        : (player?.SponsorLogos ?? []).Select(Url).OfType<string>().Take(RosterPlayer.MaxSponsors).ToList()
                    : [],
                clubName,
                clip.Home ? null : logo);
        }
    }
}

public sealed record AnimationPreviewJob(
    string Clip,
    string Penalty,
    string First,
    string Last,
    string Number,
    string? Photo,
    IReadOnlyList<string> Sponsors,
    string Club,
    string? Logo);
