using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Web.Common.Security;

namespace RedAnts.Infrastructure.Shared;

[AllowAnonymous]
[Route(BasePath)]
public sealed class BackOfficeLoginController(
    IBackOfficeSignInManager signInManager,
    IAuthenticationSchemeProvider schemes,
    IOptions<SecuritySettings> securitySettings) : Controller
{
    internal const string BasePath = "admin/login";
    internal const string JustSignedInCookie = "RedAnts.SignedIn";
    private const string BackOffice = "/umbraco";

    internal static string PathFor(string returnUrl) =>
        $"/{BasePath}?returnUrl={Uri.EscapeDataString(returnUrl)}";

    [HttpGet("")]
    public async Task<IActionResult> Index(string? returnUrl)
    {
        var target = Local(returnUrl);

        if (await schemes.GetSchemeAsync(BackOfficeAuthComposer.Scheme) is null)
            return Redirect(BackOffice);

        var signedIn = await HttpContext.AuthenticateAsync(Constants.Security.BackOfficeAuthenticationType);
        if (signedIn.Succeeded)
            return Redirect(target);

        var properties = signInManager.ConfigureExternalAuthenticationProperties(
            BackOfficeAuthComposer.Scheme,
            $"/{BasePath}/callback?returnUrl={Uri.EscapeDataString(target)}");

        return Challenge(properties, BackOfficeAuthComposer.Scheme);
    }

    [HttpGet("callback")]
    public async Task<IActionResult> Callback(string? returnUrl)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
            return Redirect(BackOffice);

        var result = await signInManager.ExternalLoginSignInAsync(
            info,
            isPersistent: false,
            securitySettings.Value.UserBypassTwoFactorForExternalLogins);

        if (!result.Succeeded)
            return Redirect(BackOffice);

        await signInManager.UpdateExternalAuthenticationTokensAsync(info);

        Response.Cookies.Append(JustSignedInCookie, "1", new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddMinutes(1),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        return Redirect(Local(returnUrl));
    }

    private static string Local(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl)
        && returnUrl.StartsWith('/')
        && !returnUrl.StartsWith("//")
        && !returnUrl.StartsWith("/\\")
            ? returnUrl
            : BackOffice;
}
