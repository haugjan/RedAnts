using System.Net;
using System.Text;

namespace RedAnts.Show.Agent.Animations;

public static class ClipPreviewPage
{
    public const string Path = "/animation";

    public static void MapClipPreview(this WebApplication app)
    {
        var catalog = app.Services.GetRequiredService<ClipCatalog>();
        var library = app.Services.GetRequiredService<ClipLibrary>();
        var animator = app.Services.GetRequiredService<LedAnimator>();
        var builder = app.Services.GetRequiredService<ClipBuilder>();
        var templates = app.Services.GetRequiredService<AnimationTemplates>();

        app.MapGet(Path, () =>
        {
            var jobs = catalog.All();
            foreach (var job in jobs) library.Announce(job);
            return Results.Content(Page(jobs, library, animator, builder, templates), "text/html; charset=utf-8", Encoding.UTF8);
        });

        app.MapPost(Path + "/play/{key}", async (string key, CancellationToken stop) =>
            library.Job(key) is { } job && await animator.PreviewAsync(job, stop)
                ? Results.Json(new { ok = true })
                : Results.Json(new { ok = false }));

        app.MapPost(Path + "/schwarz", () =>
        {
            animator.Black();
            return Results.Json(new { ok = true });
        });
    }

    static string Label(string clip, string penalty) => (clip, penalty) switch
    {
        (ClipKinds.Goal, _) => "Tor",
        (ClipKinds.GoalHome, _) => "Tor Spielerin",
        (ClipKinds.Assist or ClipKinds.AssistAway, _) => "Assist",
        (ClipKinds.GoalAgainst, _) => "Gegentor",
        (ClipKinds.PenaltyHome or ClipKinds.PenaltyAway, "2") => "Strafe 2'",
        (ClipKinds.PenaltyHome or ClipKinds.PenaltyAway, "22") => "Strafe 2'+2'",
        (ClipKinds.PenaltyHome or ClipKinds.PenaltyAway, "10") => "Strafe 10'",
        (ClipKinds.PenaltyHome or ClipKinds.PenaltyAway, "match") => "Matchstrafe",
        (ClipKinds.SixHome or ClipKinds.SixAway, _) => "Starting Six",
        (ClipKinds.BestHome or ClipKinds.BestAway, _) => "Best Player",
        (ClipKinds.SquadHome or ClipKinds.SquadAway, _) => "Kader",
        (ClipKinds.BigSave, _) => "Big Save",
        (ClipKinds.OwnGoal, _) => "Eigentor",
        (ClipKinds.Boxplay, _) => "Strafe Heim Vollbild",
        (ClipKinds.Powerplay, _) => "Strafe Gast Vollbild",
        _ => $"{clip} {penalty}".Trim(),
    };

    // One table per team: a row per player, a column per situation, each cell either plays the clip or says it is missing.
    static string Page(IReadOnlyList<ClipJob> jobs, ClipLibrary library, LedAnimator animator, ClipBuilder builder, AnimationTemplates templates)
    {
        var ready = jobs.Count(library.Has);
        var body = new StringBuilder()
            .Append("<h1>LED-Animationen</h1>")
            .Append($"<p>NDI-Quelle: <b>{E(animator.Source)}</b> {(animator.Sending ? "sendet" : "<span class=\"bad\">sendet nicht</span>")} · Vorlagen {(templates.Synced ? "vom Backoffice" : "eingebaut")}, Stand <code>{E(templates.Version)}</code></p>")
            .Append($"<p class=\"sum\"><b>{ready} von {jobs.Count}</b> Clips vorhanden{(ready < jobs.Count ? $", <span class=\"bad\">{jobs.Count - ready} fehlen</span>" : " ✓")} · {E(builder.Status)}</p>")
            .Append("<p><button onclick=\"send('/animation/build?mode=fehlende')\">Fehlende Clips erzeugen</button> ")
            .Append("<button class=\"quiet\" onclick=\"send('/animation/build?mode=alle')\">Alle neu erzeugen</button> ")
            .Append("<button class=\"quiet\" onclick=\"send('/animation/schwarz')\">Schwarz</button></p>")
            .Append("<p class=\"hint\">«Fehlende» erzeugt nur, was neu ist oder sich geändert hat (Foto, Sponsor, Vorlage). Fehlt ein Clip im Spiel, zeigt die Wand sofort sein Endbild und der Clip wird im Hintergrund nachgeholt. Ein Klick auf ▶ spielt den Clip auf dem NDI-Signal ab, die LED-Wand schaltet dabei nicht um.</p>");
        foreach (var side in jobs.GroupBy(j => j.Side))
        {
            var columns = side.Select(j => (j.Clip, j.Penalty)).Distinct().ToList();
            var rows = side.GroupBy(j => j.Number).OrderBy(g => g.Key == 0 ? int.MaxValue : g.Key).ToList();
            var club = side.First().Club;
            body.Append($"<h2>{(side.Key == "away" ? "Gast" : "Heim")} · {E(club)} <small>{side.Count(library.Has)} / {side.Count()}</small></h2><table><tr><th></th>");
            foreach (var (clip, penalty) in columns) body.Append($"<th>{E(Label(clip, penalty))}</th>");
            body.Append("</tr>");
            foreach (var row in rows)
            {
                var first = row.First();
                var name = row.Key == 0 ? "ganzes Team" : $"#{row.Key} {first.FirstName} {first.LastName}";
                body.Append($"<tr><td class=\"who\">{E(name.Trim())}</td>");
                foreach (var (clip, penalty) in columns)
                {
                    var job = row.FirstOrDefault(j => j.Clip == clip && j.Penalty == penalty);
                    body.Append(job is null ? "<td></td>"
                        : library.Has(job) ? $"<td><button class=\"play\" title=\"{E(job.Label)}\" onclick=\"send('/animation/play/{E(Uri.EscapeDataString(job.Key))}')\">▶</button></td>"
                        : "<td class=\"bad\">fehlt</td>");
                }
                body.Append("</tr>");
            }
            body.Append("</table>");
        }
        const string style = "body{font-family:'Segoe UI',sans-serif;background:#0f0f13;color:#e9edf1;margin:24px}h2{margin-top:28px;font-size:18px}h2 small{color:#8b909a;font-weight:400}table{border-collapse:collapse}th{font-size:12px;color:#8b909a;font-weight:600;padding:4px 6px;text-align:center}td{padding:3px 6px;border-bottom:1px solid #272730;text-align:center}td.who{text-align:left;white-space:nowrap;padding-right:16px}button{padding:6px 12px;border:0;border-radius:6px;background:#7a0b0f;color:#fff;font-weight:700;cursor:pointer}button.quiet{background:#2b3038}button.play{padding:3px 10px}.bad{color:#ff9b9b}.sum{font-size:18px}.hint{color:#8b909a;max-width:900px}";
        var refresh = builder.Running ? "setTimeout(function(){location.reload()},10000);" : "";
        var script = $"<script>function send(u){{fetch(u,{{method:'POST'}}).then(function(){{if(u.indexOf('build')>0)setTimeout(function(){{location.reload()}},1500)}})}}{refresh}</script>";
        return $"<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\"><title>LED-Animationen</title><style>{style}</style></head><body>{body}{script}</body></html>";
    }

    static string E(string text) => WebUtility.HtmlEncode(text);
}
