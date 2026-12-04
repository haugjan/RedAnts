using Microsoft.AspNetCore.Mvc;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Animations;

namespace RedAnts.Show.Features.Agents;

[Route("api/halle")]
public sealed class AgentDownloadController(CheckAgentKey.Handler check, GetAnimationTemplates.Handler templates) : ControllerBase
{
    public const string AnimationTemplatesPath = "/api/halle/animation/templates";

    [HttpGet("animation/templates")]
    public async Task<IActionResult> AnimationTemplates(string? hall, string? key)
    {
        if (hall is not { Length: > 0 } || !await check.HandleAsync(new CheckAgentKey.Check(hall, key))) return Unauthorized();
        var view = await templates.HandleAsync(new GetAnimationTemplates.Query());
        var bundle = new AnimationTemplatesBundle(view.Version, view.Files.Select(f => new AnimationTemplateFile(f.Name, f.Content)).ToList());
        Response.Headers.CacheControl = "no-store";
        return new JsonResult(bundle, ShowJson.Options);
    }
}
