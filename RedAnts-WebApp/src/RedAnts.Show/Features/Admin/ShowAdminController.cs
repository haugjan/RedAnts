using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;

namespace RedAnts.Show.Features.Admin;

[Route("admin/show")]
[Authorize(AuthenticationSchemes = Constants.Security.BackOfficeAuthenticationType)]
public sealed class ShowAdminController : Controller
{
    public static readonly IReadOnlyList<string> Pages = ["hallen", "musik", "decks", "buttons", "bord-tabs", "bedienung", "vmix", "led", "spielerinnen"];

    [HttpGet("")]
    public IActionResult Index() => RedirectToAction(nameof(Page), new { page = Pages[0] });

    [HttpGet("{page}")]
    public IActionResult Page(string page)
    {
        var wanted = page.ToLowerInvariant();
        return View("ShowAdmin", Pages.Contains(wanted) ? wanted : Pages[0]);
    }
}
