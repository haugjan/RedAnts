using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;

namespace RedAnts.Show.Features.Admin;

[Route("admin/show")]
[Authorize(AuthenticationSchemes = Constants.Security.BackOfficeAuthenticationType)]
public sealed class ShowAdminController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => RedirectToAction(nameof(Page), new { page = ShowAdminPages.Home.Key });

    [HttpGet("{page}")]
    public IActionResult Page(string page) => View("ShowAdmin", ShowAdminPages.Resolve(page).Key);
}
