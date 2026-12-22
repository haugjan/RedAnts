using RedAnts.Show.Domain;
using RedAnts.Show.Features.Animations;
using RedAnts.Show.Features.Players;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

public class AnimationPreviewJobTests
{
    private sealed class Rosters(Roster roster) : IRosterRepository, IRosterMedia
    {
        public Task<Roster> GetAsync() => Task.FromResult(roster);
        public Task<Roster> SaveAsync(Roster saved) => Task.FromResult(saved);
        public Task<string> ImportAsync(string clubName, string fileName, Stream content) => Task.FromResult("");
        public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(keys.ToDictionary(key => key, key => "/media/" + key + ".png"));
    }

    // Ein Clip, der eine Spielerin zeigt, nennt ihre Elemente; daran erkennt ihn das Backoffice.
    private const string Player = "<animation><photo></photo><name></name><number></number></animation>";

    private sealed class Templates : IAnimationTemplateRepository, IAnimationTemplateDefaults
    {
        public Task<AnimationTemplateSet> GetAsync() => Task.FromResult(AnimationTemplateSet.Empty);
        public Task<AnimationTemplateSet> SaveAsync(AnimationTemplateSet templates) => Task.FromResult(templates);
        public IReadOnlyList<AnimationTemplate> All() =>
        [
            new("lottie-host.js", "x"),
            new("tor.html", "<title>Tor</title><meta name=\"side\" content=\"home\">" + Player),
            new("assist.html", "<title>Assist</title>" + Player),
            new("strafe-gast.html", "<title>Strafe Gast</title><meta name=\"side\" content=\"away\"><meta name=\"penalty\" content=\"yes\">" + Player),
            new("eigentor.html", "<title>Eigentor</title><animation side=\"home\"><reveal as=\"ownGoal\"></reveal></animation>"),
        ];
    }

    private static readonly Roster Full = new(
    [
        new RosterClub("ra", "Red Ants", "logo-ra", true,
        [
            new RosterPlayer("p1", "Lea", "Ohne", "9"),
            new RosterPlayer("p2", "Mia", "Foto", "17", Portrait: "mia", Sponsors: ["s1", "s2"]),
        ]),
        new RosterClub("pir", "Piranha", "logo-pir", false, [new RosterPlayer("g1", "Gina", "Gast", "4")]),
    ]);

    private static GetAnimationPreviewJob.Handler Handler(Roster roster)
    {
        var rosters = new Rosters(roster);
        var templates = new Templates();
        return new GetAnimationPreviewJob.Handler(templates, templates, rosters, rosters);
    }

    [Fact]
    public async Task A_home_clip_shows_the_first_player_with_a_portrait_and_her_sponsors()
    {
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("tor", ""));

        Assert.NotNull(job);
        Assert.Equal(("Mia", "Foto", "17"), (job.First, job.Last, job.Number));
        Assert.Equal("/media/mia.png", job.Photo);
        Assert.Equal(["/media/s1.png", "/media/s2.png"], job.Sponsors);
        Assert.Equal("Red Ants", job.Club);
        Assert.Null(job.Logo);
    }

    [Fact]
    public async Task Ohne_foto_shows_the_club_logo_for_a_home_player_like_the_real_clip_does()
    {
        // ClipCatalog.Job (the real pipeline) falls back to the club logo for a home player
        // without a portrait; the preview mirrors that exactly, without changing who is shown.
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("tor", "", NoPhoto: true));

        Assert.NotNull(job);
        Assert.Equal(("Mia", "Foto", "17"), (job.First, job.Last, job.Number));
        Assert.Equal("/media/logo-ra.png", job.Photo);
    }

    [Fact]
    public async Task Ohne_foto_falls_back_to_the_club_logo_even_when_every_player_has_one()
    {
        var everyonePhotographed = new Roster(
        [
            new RosterClub("ra", "Red Ants", "logo-ra", true,
            [
                new RosterPlayer("p1", "Mia", "Foto", "17", Portrait: "mia"),
                new RosterPlayer("p2", "Lea", "Auch", "9", Portrait: "lea"),
            ]),
        ]);

        var job = await Handler(everyonePhotographed).HandleAsync(new GetAnimationPreviewJob.Query("tor", "", NoPhoto: true));

        Assert.NotNull(job);
        Assert.Equal("Mia", job.First);
        Assert.Equal("/media/logo-ra.png", job.Photo);
    }

    [Fact]
    public async Task Ohne_foto_leaves_a_guest_clip_without_any_photo_like_the_real_clip_does()
    {
        // ClipCatalog.Job never substitutes a logo for a guest player, so the preview stays empty too.
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("strafe-gast", "10", NoPhoto: true));

        Assert.NotNull(job);
        Assert.Equal("Gina", job.First);
        Assert.Null(job.Photo);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Werbungen_replaces_the_recorded_sponsors_with_that_many_samples(int count)
    {
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("tor", "", SponsorCount: count));

        Assert.NotNull(job);
        Assert.Equal(GetAnimationPreviewJob.SampleSponsors.Take(count), job.Sponsors);
    }

    [Fact]
    public async Task Werbungen_has_no_effect_on_a_guest_clip()
    {
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("strafe-gast", "10", SponsorCount: 3));

        Assert.NotNull(job);
        Assert.Empty(job.Sponsors);
    }

    [Fact]
    public async Task A_guest_clip_takes_the_first_guest_club_and_its_logo()
    {
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("strafe-gast", "10"));

        Assert.NotNull(job);
        Assert.Equal(("Gina", "Gast", "4", "10"), (job.First, job.Last, job.Number, job.Penalty));
        Assert.Equal("/media/logo-pir.png", job.Logo);
        Assert.Null(job.Photo);
        Assert.Empty(job.Sponsors);
    }

    [Fact]
    public async Task A_team_clip_names_the_club_instead_of_a_player()
    {
        var job = await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("eigentor", ""));

        Assert.NotNull(job);
        Assert.Equal(("", "Red Ants", "0"), (job.First, job.Last, job.Number));
        Assert.Equal("/media/logo-ra.png", job.Photo);
    }

    [Fact]
    public async Task Without_a_roster_the_preview_still_has_a_player_and_the_club_logo()
    {
        var job = await Handler(Roster.Empty).HandleAsync(new GetAnimationPreviewJob.Query("assist", ""));

        Assert.NotNull(job);
        Assert.Equal(("Anna", "Muster", "7"), (job.First, job.Last, job.Number));
        Assert.Equal(GetAnimationPreviewJob.HomeLogo, job.Photo);
        Assert.Equal(GetAnimationPreviewJob.HomeClub, job.Club);
    }

    [Fact]
    public async Task A_clip_without_a_template_file_has_no_preview()
    {
        Assert.Null(await Handler(Full).HandleAsync(new GetAnimationPreviewJob.Query("tanz", "")));
    }
}
