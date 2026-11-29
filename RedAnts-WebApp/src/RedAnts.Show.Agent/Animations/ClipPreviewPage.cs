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

        app.MapGet(Path, () =>
        {
            var jobs = catalog.All();
            foreach (var job in jobs) library.Announce(job);
            return Results.Content(Page(jobs, library, animator, builder), "text/html; charset=utf-8", Encoding.UTF8);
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

    static string Page(IReadOnlyList<ClipJob> jobs, ClipLibrary library, LedAnimator animator, ClipBuilder builder)
    {
        var body = new StringBuilder()
            .Append("<h1>LED-Animationen</h1>")
            .Append($"<p>NDI-Quelle: <b>{E(animator.Source)}</b> {(animator.Sending ? "sendet" : "<span class=\"bad\">sendet nicht</span>")} · {E(builder.Status)}</p>")
            .Append("<p>Ein Klick spielt den Clip nur auf dem NDI-Signal ab. Die LED-Wand schaltet dabei nicht um.</p>")
            .Append("<p><button onclick=\"send('/animation/schwarz')\">Schwarz</button> ")
            .Append("<button onclick=\"send('/animation/build?mode=fehlende')\">Fehlende Clips erzeugen</button></p><table>");
        foreach (var job in jobs)
        {
            var ready = library.Has(job);
            body.Append("<tr>")
                .Append($"<td>{(job.Side == "away" ? "Gast" : "Heim")}</td><td>#{job.Number}</td><td>{E(job.FirstName)} {E(job.LastName)}</td><td>{E(job.Clip)} {E(job.Penalty)}</td>")
                .Append(ready
                    ? $"<td><button onclick=\"send('/animation/play/{E(Uri.EscapeDataString(job.Key))}')\">▶ Abspielen</button></td>"
                    : "<td class=\"bad\">fehlt</td>")
                .Append("</tr>");
        }
        body.Append("</table>");
        const string style = "body{font-family:'Segoe UI',sans-serif;background:#0f0f13;color:#e9edf1;margin:24px}table{border-collapse:collapse}td{padding:4px 12px;border-bottom:1px solid #272730}button{padding:6px 12px;border:0;border-radius:6px;background:#d62d38;color:#fff;font-weight:700;cursor:pointer}.bad{color:#ff9b9b}";
        const string script = "<script>function send(u){fetch(u,{method:'POST'}).then(function(){if(u.indexOf('build')>0)setTimeout(function(){location.reload()},1500)})}</script>";
        return $"<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\"><title>LED-Animationen</title><style>{style}</style></head><body>{body}{script}</body></html>";
    }

    static string E(string text) => WebUtility.HtmlEncode(text);
}
