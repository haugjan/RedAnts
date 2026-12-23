using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RedAnts.Show.Domain;
using Umbraco.Cms.Core;

namespace RedAnts.Show.Features.Animations;

[Route("admin/show/animation")]
[Authorize(AuthenticationSchemes = Constants.Security.BackOfficeAuthenticationType)]
public sealed class AnimationPreviewController(GetAnimationTemplates.Handler templates, GetAnimationPreviewJob.Handler jobs) : Controller
{
    public const string Files = "/admin/show/animation/files/";
    const string FontFiles = "/_content/RedAnts.Show/animation/fonts/";

    public static string JobKey(AnimationClip clip, string penalty, bool noPhoto, int? sponsorCount) =>
        $"{clip.Id}:{(clip.Penalty ? penalty : "")}:{(noPhoto ? "1" : "")}:{sponsorCount?.ToString() ?? ""}";

    public static string PreviewUrl(AnimationClip clip, string penalty, string version, bool noPhoto = false, int? sponsorCount = null, string surface = "") =>
        $"{Files}{clip.File}?job={Uri.EscapeDataString(JobKey(clip, penalty, noPhoto, sponsorCount))}&preview=1&v={version}"
        + (surface is { Length: > 0 } and not AnimationSurfaces.Wall ? $"&flaeche={surface}" : "")
        + $"&t={DateTimeOffset.UtcNow.Ticks}";

    [HttpGet("files/{name}")]
    public async Task<IActionResult> Template(string name)
    {
        if (!AnimationTemplateNames.IsKnown(name)) return NotFound();
        var view = await templates.HandleAsync(new GetAnimationTemplates.Query());
        if (view.File(name) is not { } file) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return Content(file.Content, AnimationTemplateNames.ContentType(name));
    }

    [HttpGet("files/fonts/{name}")]
    public IActionResult Font(string name) =>
        name.IndexOfAny(['/', '\\']) >= 0 || name.Contains("..")
            ? NotFound()
            : LocalRedirect(FontFiles + Uri.EscapeDataString(name));

    [HttpGet("files/job/{key}")]
    public async Task<IActionResult> Job(string key)
    {
        var parts = key.Split(':', 4);
        var job = await jobs.HandleAsync(new GetAnimationPreviewJob.Query(
            parts[0],
            parts.Length > 1 ? parts[1] : "",
            parts.Length > 2 && parts[2] == "1",
            parts.Length > 3 && int.TryParse(parts[3], out var count) ? count : null));
        Response.Headers.CacheControl = "no-store";
        return job is null ? NotFound() : Json(job, ShowJson.Options);
    }
}
