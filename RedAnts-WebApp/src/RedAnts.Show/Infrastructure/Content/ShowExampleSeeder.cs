using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.Halls;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.Setup;
using RedAnts.Show.Features.Setup.Infrastructure;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Show.Infrastructure.Content;

public sealed class ShowExampleSeeder(
    IHallRepository halls,
    IMusicLibrary music,
    IDJProfiles profiles,
    IShowSetup setup,
    IDJSettings settings,
    AgentSync sync,
    ILogger<ShowExampleSeeder> log) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public const string HallId = "win4";
    public const string HallName = "WIN4 Stratos";
    public const string SoundHallId = "win4-sound";
    public const string StreamHallId = "win4-livestream";
    public const string SoundLedHallId = "win4-sound-led";
    public const string MusicHallId = "oberseen";
    public const string MusicHallName = "Oberseen iPad";
    public const string NotebookHallId = "oberseen-notebook";
    public const string RennwegHallId = "rennweg-ipad";

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken stop)
    {
        try
        {
            await CarryTitlesOverAsync();
            await FlattenLibraryAsync();
            var library = await music.AllAsync();
            await TopUpTitleLogosAsync();
            await TopUpTitleSponsorsAsync();
            await TopUpTitleTopScorerAsync();
            await TopUpClockPortAsync();
            await TopUpOverlayAsync();
            if (await halls.GetByIdAsync(HallId) is not { } known)
            {
                var hall = Example(library);
                await halls.SaveAsync(hall);
                log.LogInformation("Beispielhalle {Hall} angelegt", hall.Name);
            }
            else if (Refreshed(known, library) is { } updated)
            {
                await halls.SaveAsync(updated);
                await sync.PushAsync(updated.Id);
                log.LogInformation("Halle {Hall} nachgeführt", updated.Name);
            }
            foreach (var (id, build) in Others)
            {
                if (await halls.GetByIdAsync(id) is { } other)
                {
                    if (Refreshed(other, library) is not { } fresh) continue;
                    await halls.SaveAsync(fresh);
                    await sync.PushAsync(fresh.Id);
                    log.LogInformation("Halle {Hall} nachgeführt", fresh.Name);
                    continue;
                }
                var hall = build(library);
                await halls.SaveAsync(hall);
                log.LogInformation("Halle {Hall} angelegt", hall.Name);
            }
        }
        catch (Exception e)
        {
            log.LogWarning("Beispielhalle konnte nicht angelegt werden: {Message}", e.Message);
        }
    }

    public static Hall? Refreshed(Hall hall, IReadOnlyList<MusicItem> library)
    {
        var name = hall.Id == MusicHallId && hall.Name == "Oberseen" ? MusicHallName : hall.Name;
        return name != hall.Name ? hall with { Name = name } : null;
    }

    private async Task FlattenLibraryAsync()
    {
        var stored = await profiles.GetAllAsync();
        if (stored.Count == 1 && stored[0].Id == GetMusicLibrary.LibraryId
            && stored[0].Root.All(button => !button.IsFolder && !button.IsControl && !button.Panic))
            return;
        var flat = GetMusicLibrary.Flatten(stored);
        await profiles.SaveAllAsync([MusicLibraryWriter.Library(flat)]);
        log.LogInformation("Musik ist neu eine Liste: {Count} Einträge", flat.Count);
    }

    private async Task TopUpOverlayAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(OverlayTopUp.SettingKey) == OverlayTopUp.Version) return;

        var show = await setup.GetAsync();
        if (OverlayTopUp.Fill(show) is { } filled)
        {
            await setup.SaveAsync(filled);
            await sync.PushAllAsync();
            log.LogInformation("LED-Vorlagen {Events} laufen neu als Overlay", string.Join(", ", OverlayTopUp.Events));
        }
        await settings.SetAsync(OverlayTopUp.SettingKey, OverlayTopUp.Version);
    }

    private async Task TopUpClockPortAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(ClockPortTopUp.SettingKey) == ClockPortTopUp.Version) return;

        foreach (var id in new[] { HallId, StreamHallId, SoundLedHallId })
        {
            if (await halls.GetByIdAsync(id) is not { } hall) continue;
            if (ClockPortTopUp.Fill(hall) is not { } corrected) continue;
            await halls.SaveAsync(corrected);
            await sync.PushAsync(corrected.Id);
            log.LogInformation("Matchuhr der Halle {Hall} hört neu auf {Port}", corrected.Name, ClockPortTopUp.Right);
        }
        await settings.SetAsync(ClockPortTopUp.SettingKey, ClockPortTopUp.Version);
    }

    private async Task TopUpTitleLogosAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(TitleLogoTopUp.SettingKey) == TitleLogoTopUp.Version) return;

        var show = await setup.GetAsync();
        if (TitleLogoTopUp.Fill(show) is { } filled)
        {
            await setup.SaveAsync(filled);
            await sync.PushAllAsync();
            log.LogInformation("Teamlogos in den vMix-Titeln ergänzt");
        }
        await settings.SetAsync(TitleLogoTopUp.SettingKey, TitleLogoTopUp.Version);
    }

    private async Task TopUpTitleSponsorsAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(TitleSponsorTopUp.SettingKey) == TitleSponsorTopUp.Version) return;

        var show = await setup.GetAsync();
        if (TitleSponsorTopUp.Fill(show) is { } filled)
        {
            await setup.SaveAsync(filled);
            await sync.PushAllAsync();
            log.LogInformation("Persönliche Sponsoren in den vMix-Titeln ergänzt");
        }
        await settings.SetAsync(TitleSponsorTopUp.SettingKey, TitleSponsorTopUp.Version);
    }

    private async Task TopUpTitleTopScorerAsync()
    {
        await settings.LoadAsync();
        if (settings.Get(TitleTopScorerTopUp.SettingKey) == TitleTopScorerTopUp.Version) return;

        var show = await setup.GetAsync();
        if (TitleTopScorerTopUp.Fill(show) is { } filled)
        {
            await setup.SaveAsync(filled);
            await sync.PushAllAsync();
            log.LogInformation("Topscorer-Icon in den vMix-Titeln ergänzt");
        }
        await settings.SetAsync(TitleTopScorerTopUp.SettingKey, TitleTopScorerTopUp.Version);
    }

    private async Task CarryTitlesOverAsync()
    {
        var stored = await setup.GetAsync();
        if (stored.IsEmpty)
        {
            var configured = await halls.GetByIdAsync(HallId);
            var titles = configured?.OverlayTitles is { Count: > 0 } known ? known : ShowSetup.Default.Titles;
            var led = configured?.LedTemplates is { Count: > 0 } templates ? templates : ShowSetup.Default.Led;
            await setup.SaveAsync(new ShowSetup(titles, led));
            log.LogInformation("vMix-Titel und LED-Vorlagen gelten neu für alle Hallen: {Titles} Titel, {Led} Vorlagen",
                titles.Count, led.Count);
            return;
        }

        var complete = stored.Titles.ToList();
        var added = 0;
        foreach (var title in ShowSetup.Default.Titles)
        {
            if (complete.Any(known => known.Kind.Equals(title.Kind, StringComparison.OrdinalIgnoreCase))) continue;
            complete.Add(title);
            added++;
        }
        if (added == 0) return;
        await setup.SaveAsync(stored with { Titles = complete });
        log.LogInformation("{Count} fehlende vMix-Titel ergänzt", added);
    }

    public static Hall Example(IReadOnlyList<MusicItem> library)
    {
        return Hall.Create(HallId, HallName) with
        {
            Devices = new HallDevices(VmixHost: "127.0.0.1", SednaHost: "127.0.0.1", ClockType: "iCast"),
            Offered = new HallCapabilities(Sound: true, Clock: true, Vmix: true, Led: true),
            BreakMusicId = Find(library, "Spielunterbruch")?.Id ?? "",
        };
    }

    private static readonly IReadOnlyList<(string Id, Func<IReadOnlyList<MusicItem>, Hall> Build)> Others =
    [
        (SoundHallId, library => SoundOnly(SoundHallId, "WIN4 nur Sound", library)),
        (StreamHallId, StreamOnly),
        (SoundLedHallId, SoundAndLed),
        (MusicHallId, library => SoundOnly(MusicHallId, MusicHallName, library)),
        (NotebookHallId, Notebook),
        (RennwegHallId, library => SoundOnly(RennwegHallId, "Rennweg iPad", library)),
    ];

    public static Hall MusicHall(IReadOnlyList<MusicItem> library) => SoundOnly(MusicHallId, MusicHallName, library);

    public static Hall SoundOnly(string id, string name, IReadOnlyList<MusicItem> library)
    {
        return Hall.Create(id, name) with
        {
            Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: false),
            BreakMusicId = Find(library, "Spielunterbruch")?.Id ?? "",
        };
    }

    public static Hall Notebook(IReadOnlyList<MusicItem> library)
    {
        return Hall.Create(NotebookHallId, "Oberseen Notebook") with
        {
            Devices = new HallDevices(ClockType: "Bodet", ClockPort: 4001),
            Offered = new HallCapabilities(Sound: true, Clock: true, Vmix: false, Led: false),
            BreakMusicId = Find(library, "Spielunterbruch")?.Id ?? "",
        };
    }

    public static Hall SoundAndLed(IReadOnlyList<MusicItem> library)
    {
        return Hall.Create(SoundLedHallId, "WIN4 Sound + LED (U17, U21)") with
        {
            Devices = new HallDevices(SednaHost: "172.20.1.49", ClockType: "iCast"),
            Offered = new HallCapabilities(Sound: true, Clock: true, Vmix: false, Led: true, Players: false),
            DefaultScreen = "spiel-u21",
            BreakMusicId = Find(library, "Spielunterbruch")?.Id ?? "",
        };
    }

    public static Hall StreamOnly(IReadOnlyList<MusicItem> library)
    {
        return Hall.Create(StreamHallId, "WIN4 nur Livestream") with
        {
            Devices = new HallDevices(VmixHost: "127.0.0.1", ClockType: "iCast"),
            Offered = new HallCapabilities(Sound: false, Clock: true, Vmix: true, Led: false),
        };
    }

    private static bool Clipped(OverlayTitle title) =>
        title.Fields.TryGetValue("TxtBottom.Text", out var bottom)
        && (bottom.Contains("referee2", StringComparison.OrdinalIgnoreCase)
            || bottom.Contains("commentator2", StringComparison.OrdinalIgnoreCase));

    private static MusicItem? Find(IReadOnlyList<MusicItem> library, string label) =>
        library.FirstOrDefault(item => item.Name.Equals(label, StringComparison.OrdinalIgnoreCase))
        ?? library.FirstOrDefault(item => Last(item.Name).Equals(label, StringComparison.OrdinalIgnoreCase))
        ?? library.FirstOrDefault(item => item.Name.Contains(label, StringComparison.OrdinalIgnoreCase));

    private static string Last(string name)
    {
        var cut = name.LastIndexOf('·');
        return cut >= 0 ? name[(cut + 1)..].Trim() : name;
    }
}
