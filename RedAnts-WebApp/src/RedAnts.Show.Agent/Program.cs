using RedAnts.Show.Agent;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Clock;
using RedAnts.Show.Agent.Components;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Deck;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Music;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Vmix;
using RedAnts.Show.Agent.Web;
using Microsoft.Extensions.FileProviders;

Console.OutputEncoding = System.Text.Encoding.UTF8;
var stored = AgentConfig.Load();
var config = stored.WithArgs(args);
if (config != stored) config.Save();
var hostArgs = args.Where(arg => arg != AgentConfig.ChooseHall).ToArray();
var hallChosen = args.Contains(AgentConfig.ChooseHall) || !config.IsComplete;
if (hallChosen)
{
    if (await HallChooser.RunAsync(config, hostArgs) is not { } chosen) return 0;
    config = chosen;
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = hostArgs, ContentRootPath = AppContext.BaseDirectory });
var clockUrls = config.WantsClockPort ? ClockListener.FreeUrls(config.Host, config.ClockPort) : [];
var clockOnOwnPort = clockUrls.Length > 0;
builder.WebHost.UseUrls([$"http://{config.Host}:{config.DeckPort}", .. clockUrls]);
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss ";
});
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.WebHost.UseStaticWebAssets();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton(config);
builder.Services.AddSingleton<PayloadStore>();
builder.Services.AddSingleton<LiveGame>();
builder.Services.AddSingleton<ShowStates>();
builder.Services.AddSingleton<SednaLink>();
builder.Services.AddSingleton<RedAnts.Show.Agent.Light.Ma3Link>();
builder.Services.AddSingleton<MediaPairs>();
builder.Services.AddSingleton<RedAnts.Show.Agent.Music.MusicWatch>();
builder.Services.AddSingleton<VmixLink>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<VmixLink>());
builder.Services.AddSingleton<ClockFeed>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ClockFeed>());
builder.Services.AddSingleton<KeyRunner>();
builder.Services.AddSingleton<TabSession>();
builder.Services.AddSingleton<Deck>();
builder.Services.AddSingleton<GameOutbox>();
builder.Services.AddSingleton<CloudLink>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<CloudLink>());
builder.Services.AddHostedService<GameUpload>();
builder.Services.AddSingleton<MusicCache>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MusicCache>());
builder.Services.AddSingleton<RosterPictures>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RosterPictures>());
builder.Services.AddSingleton<LedMediaFiles>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<LedMediaFiles>());
builder.Services.AddSingleton<AnimationTemplates>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<AnimationTemplates>());
builder.Services.AddSingleton<ClipLibrary>();
builder.Services.AddSingleton<ClipCatalog>();
builder.Services.AddSingleton<ClipRenderer>();
builder.Services.AddHostedService<MediaPairWarmup>();
builder.Services.AddSingleton<MediaClips>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MediaClips>());
builder.Services.AddSingleton<LedAnimator>();
builder.Services.AddSingleton<LedCalibration>();
builder.Services.AddSingleton<BandClips>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<BandClips>());
builder.Services.AddSingleton<LedBand>();
builder.Services.AddSingleton<ClipBuilder>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ClipBuilder>());
builder.Services.AddHostedService<BreakMusic>();
builder.Services.AddSingleton<StatusReporter>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<StatusReporter>());

var app = builder.Build();
if (hallChosen) app.Services.GetRequiredService<TabSession>().Stop();
if (clockOnOwnPort) app.UseClockRoot(config.ClockPort);
app.UseAntiforgery();
app.UseBoardGate(config.BoardPassword, $"Halle {config.HallId}");
Directory.CreateDirectory(AnimationTemplates.Folder);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(AnimationTemplates.Folder),
    RequestPath = "/animation",
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-store",
});
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
var deck = app.Services.GetRequiredService<Deck>();
var reporter = app.Services.GetRequiredService<StatusReporter>();
var runner = app.Services.GetRequiredService<KeyRunner>();
var states = app.Services.GetRequiredService<ShowStates>();
var vmixLink = app.Services.GetRequiredService<VmixLink>();
var live = app.Services.GetRequiredService<LiveGame>();
live.Changed += () => states.Set(ShowStates.ClockRunning, live.ClockRunning ? "läuft" : "steht", "Matchuhr");
runner.MusicRequested += (music, _) => reporter.ReportMusic(music);
vmixLink.InputsRead += inputs => reporter.ReportInputs(inputs);
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();

app.MapGet("/info", () => Results.Text(
    $"Red Ants Board {AgentConfig.Version}\nHalle: {config.HallId}\nCloud: {config.Cloud}\nBord: http://localhost:{config.DeckPort}/bord\nMatchuhr: http://localhost:{config.DeckPort}/uhr\nStatus: /status\n"));

var switchHall = false;
app.MapGet(HallChooser.SwitchPath, () =>
{
    switchHall = true;
    _ = Task.Delay(TimeSpan.FromMilliseconds(500)).ContinueWith(_ => lifetime.StopApplication());
    return Results.Content(HallChooser.SwitchingPage(), "text/html; charset=utf-8");
});

app.MapGet("/favicon.ico", () => Results.File(Path.Combine(AppContext.BaseDirectory, "board.ico"), "image/x-icon"));

app.MapGet("/status", () => Results.Json(reporter.Status(), PayloadJson.Options));

app.MapCompanionDownload();

var animator = app.Services.GetRequiredService<LedAnimator>();
animator.Open();
app.Services.GetRequiredService<PayloadStore>().Changed += animator.Open;
var clips = app.Services.GetRequiredService<ClipLibrary>();
var clipBuilder = app.Services.GetRequiredService<ClipBuilder>();

app.MapGet("/animation/job/{key}", (string key) => clips.Job(key) is { } job
    ? Results.Json(new
    {
        clip = job.Clip,
        penalty = job.Penalty,
        first = job.FirstName,
        last = job.LastName,
        number = job.Number.ToString(),
        photo = Picture(job.Photo),
        sponsors = job.Sponsors.Select(Picture).ToList(),
        club = job.Club,
        logo = Picture(job.Logo),
    })
    : Results.NotFound());

app.MapGet("/animation/file/{name}", (string name) =>
{
    if (name.IndexOfAny(['/', '\\']) >= 0 || name.Contains("..")) return Results.NotFound();
    var file = Path.Combine(RosterPictures.Folder, name);
    if (!File.Exists(file)) file = Path.Combine(DeckIcons.Dir, name);
    return File.Exists(file) ? Results.File(file, ImageType(file)) : Results.NotFound();
});

app.MapGet("/media/{name}", (string name) =>
{
    if (name.IndexOfAny(['/', '\\']) >= 0 || name.Contains("..")) return Results.NotFound();
    if (!Path.GetExtension(name).Equals(".html", StringComparison.OrdinalIgnoreCase)) return Results.NotFound();
    var file = Path.Combine(LedMediaFiles.Folder, name);
    return File.Exists(file) ? Results.File(file, "text/html; charset=utf-8") : Results.NotFound();
});

app.MapGet("/animation/wall/{since:long}", (long since) => animator.OnWall is { } wall && File.Exists(wall.File)
    ? Results.File(wall.File, wall.Clip ? "video/mp4" : ImageType(wall.File), enableRangeProcessing: true)
    : Results.NotFound());

app.MapGet("/animation/status", () => Results.Json(new
{
    enabled = animator.Enabled,
    source = animator.Source,
    sending = animator.Sending,
    clips = clipBuilder.Status,
    running = clipBuilder.Running,
}));

app.MapPost("/animation/build", (string? mode) =>
{
    clipBuilder.Request(mode ?? AgentConfig.BuildMissing);
    return Results.Json(new { ok = true });
});

// The same picture the wall gets, so the page beside the hall shows what is being sent.
app.MapGet("/kalibrierung/bild", (int? sw, int? sh, int? cw, int? ch, int? x, int? y, bool? band, int? n) =>
    Results.Bytes(LedTestPattern.Png(new LedTest(
        sw ?? LedTest.Wall.SignalWidth, sh ?? LedTest.Wall.SignalHeight,
        cw ?? LedTest.Wall.ContentWidth, ch ?? LedTest.Wall.ContentHeight,
        x ?? 0, y ?? 0, band ?? false, Slices: n ?? LedTest.Wall.Slices)), "image/png"));

app.MapClipPreview();

static string ImageType(string file) => Path.GetExtension(file).ToLowerInvariant() switch
{
    ".jpg" or ".jpeg" => "image/jpeg",
    ".webp" => "image/webp",
    ".svg" => "image/svg+xml",
    ".gif" => "image/gif",
    _ => "image/png",
};

static string? Picture(string? name) => name is { Length: > 0 } ? "/animation/file/" + Uri.EscapeDataString(name) : null;

var music = app.Services.GetRequiredService<MusicCache>();

app.MapGet("/dj/sound/{**reference}", async (string reference, CancellationToken stop) =>
{
    var file = await music.EnsureAsync(reference, stop);
    return file is null ? Results.NotFound() : Results.File(file, MusicTypes.Of(file), enableRangeProcessing: true);
});

app.MapGet("/deck/view", async (string? deckId, long? since) =>
{
    var id = deck.Resolve(deckId);
    await deck.WaitAsync(since ?? 0, TimeSpan.FromSeconds(25), lifetime.ApplicationStopping);
    return Results.Json(deck.View(id), PayloadJson.Options);
});

app.MapPost("/deck/music/{what}", async (string what) =>
{
    await deck.MusicControlAsync(what);
    return Results.Json(new { ok = true });
});

app.MapPost("/deck/home", (string? deckId) =>
{
    var id = deck.Resolve(deckId);
    deck.GoHome(id);
    return Results.Json(new { ok = true });
});

app.MapGet("/deck/image", (string? key) => Results.Json(new { image = DeckIcons.FromKey(key ?? "") }));

app.MapGet("/icons/{name}.png", (string name) =>
{
    if (!DeckIcons.IsName(name)) return Results.NotFound();
    var file = Path.Combine(DeckIcons.Dir, name + ".png");
    return File.Exists(file) ? Results.File(file, "image/png") : Results.NotFound();
});

app.MapPost("/deck/press/{number:int}", async (int number, string? deckId) =>
{
    var id = deck.Resolve(deckId);
    var note = await deck.PressAsync(id, number);
    return Results.Json(new { ok = note is null, note });
});

Console.WriteLine($"Red Ants Board {AgentConfig.Version}: Halle {config.HallId}, Cloud {config.Cloud}");
if (config.Warning is { } warning) Console.WriteLine(warning);
Console.WriteLine($"Bord {config.BoardUrl}/bord, Matchuhr {config.BoardUrl}/uhr{(config.BoardPassword.Length > 0 ? " (Bord mit Passwort)" : "")}");
if (clockOnOwnPort) Console.WriteLine($"Matchuhr auch unter {config.ClockUrl}");
else if (config.WantsClockPort) Console.WriteLine($"Port {config.ClockPort} ist belegt, die Matchuhr läuft nur unter {config.BoardUrl}/uhr");
await app.RunAsync();
return switchHall ? HallChooser.SwitchExitCode : 0;
