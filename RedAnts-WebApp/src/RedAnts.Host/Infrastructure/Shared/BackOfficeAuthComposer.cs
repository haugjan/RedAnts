using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Api.Management.Security;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Manifest;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Manifest;
using Umbraco.Extensions;

namespace RedAnts.Infrastructure.Shared;

public sealed class BackOfficeAuthComposer : IComposer
{
    internal const string Scheme = "Umbraco.MicrosoftEntra";
    private const string EmailDomain = "@redants.ch";
    private const string PickAccountCookie = "umb_pick_account";

    private static readonly CookieOptions PickAccountOptions = new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        MaxAge = TimeSpan.FromMinutes(30),
    };

    public void Compose(IUmbracoBuilder builder)
    {
        var tenantId = builder.Config["BackOfficeAuth:TenantId"];
        var clientId = builder.Config["BackOfficeAuth:ClientId"];
        var clientSecret = builder.Config["BackOfficeAuth:ClientSecret"];

        if (string.IsNullOrWhiteSpace(tenantId)
            || string.IsNullOrWhiteSpace(clientId)
            || string.IsNullOrWhiteSpace(clientSecret))
        {
            return;
        }

        var scheme = Scheme;

        builder.Services.AddSingleton<IPackageManifestReader, MicrosoftEntraAuthProviderManifestReader>();

        builder.Services.PostConfigure<CookieAuthenticationOptions>(
            Constants.Security.BackOfficeAuthenticationType,
            options =>
            {
                var redirectToLogin = options.Events.OnRedirectToLogin;
                options.Events.OnRedirectToLogin = context =>
                {
                    if (!WantsLoginPage(context.Request)) return redirectToLogin(context);

                    var target = context.Request.Path + context.Request.QueryString;
                    context.Response.Redirect(BackOfficeLoginController.PathFor(target));
                    return Task.CompletedTask;
                };

                var signingIn = options.Events.OnSigningIn;
                options.Events.OnSigningIn = async context =>
                {
                    await signingIn(context);
                    context.Properties.IsPersistent = true;
                };
            });

        builder.AddBackOfficeExternalLogins(logins =>
            logins.AddBackOfficeLogin(
                auth => auth.AddOpenIdConnect(scheme, "Microsoft (@redants.ch)", options =>
                {
                    options.Authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;
                    options.ResponseType = "code";
                    options.UsePkce = true;
                    options.CallbackPath = "/umbraco-entra-signin";
                    options.SignedOutCallbackPath = "/umbraco-entra-signout";
                    options.Scope.Add("openid");
                    options.Scope.Add("profile");
                    options.Scope.Add("email");
                    options.GetClaimsFromUserInfoEndpoint = true;
                    options.SaveTokens = true;
                    options.TokenValidationParameters.NameClaimType = "preferred_username";
                    options.Events = new OpenIdConnectEvents
                    {
                        OnRedirectToIdentityProvider = context =>
                        {
                            context.ProtocolMessage.DomainHint = "redants.ch";
                            if (context.Request.Cookies.ContainsKey(PickAccountCookie))
                            {
                                context.ProtocolMessage.Prompt = "select_account";
                                context.Response.Cookies.Delete(PickAccountCookie, PickAccountOptions);
                            }
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = context =>
                        {
                            var address = AddressOf(context.Principal);
                            if (context.Principal?.Identity is ClaimsIdentity identity
                                && identity.FindFirst(ClaimTypes.Email) is null
                                && address is { Length: > 0 } && address.Contains('@'))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Email, address));
                            }
                            if (!IsRedAntsAddress(address))
                                context.Response.Cookies.Append(PickAccountCookie, "1", PickAccountOptions);
                            return Task.CompletedTask;
                        }
                    };
                }),
                providerOptions =>
                {
                    providerOptions.DenyLocalLogin = true;
                    providerOptions.AutoLinkOptions = new ExternalSignInAutoLinkOptions(
                        autoLinkExternalAccount: true,
                        defaultUserGroups: [],
                        allowManualLinking: false)
                    {
                        OnAutoLinking = (user, _) =>
                        {
                            if (!user.HasIdentity)
                            {
                                throw new InvalidOperationException(
                                    "Kein bestehender Umbraco-Benutzer mit dieser Adresse; automatische Anlage ist deaktiviert.");
                            }
                        },
                        OnExternalLogin = (_, loginInfo) => IsRedAntsAddress(loginInfo),
                    };
                }));
    }

    private static bool WantsLoginPage(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && !request.Path.StartsWithSegments("/umbraco")
        && !request.Path.StartsWithSegments($"/{BackOfficeLoginController.BasePath}")
        && !request.Cookies.ContainsKey(BackOfficeLoginController.JustSignedInCookie)
        && request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

    private static string? AddressOf(ClaimsPrincipal? principal) =>
        principal?.FindFirstValue(ClaimTypes.Email)
        ?? principal?.FindFirstValue("email")
        ?? principal?.FindFirstValue("preferred_username")
        ?? principal?.FindFirstValue(ClaimTypes.Upn)
        ?? principal?.FindFirstValue("upn");

    private static bool IsRedAntsAddress(ExternalLoginInfo loginInfo) => IsRedAntsAddress(AddressOf(loginInfo.Principal));

    private static bool IsRedAntsAddress(string? address) =>
        address is not null && address.Trim().EndsWith(EmailDomain, StringComparison.OrdinalIgnoreCase);
}

public sealed class MicrosoftEntraAuthProviderManifestReader : IPackageManifestReader
{
    public Task<IEnumerable<PackageManifest>> ReadPackageManifestsAsync()
    {
        var manifest = new PackageManifest
        {
            Name = "RedAnts.BackOfficeAuth",
            AllowPublicAccess = true,
            Extensions =
            [
                new
                {
                    type = "authProvider",
                    alias = "RedAnts.AuthProviders.MicrosoftEntra",
                    name = "Microsoft Entra login provider",
                    forProviderName = BackOfficeAuthComposer.Scheme,
                    meta = new
                    {
                        label = "Microsoft",
                        defaultView = new
                        {
                            icon = "icon-cloud",
                            look = "primary",
                            color = "default"
                        },
                        behavior = new
                        {
                            autoRedirect = true
                        },
                        linking = new
                        {
                            allowManualLinking = false
                        }
                    }
                }
            ]
        };

        return Task.FromResult<IEnumerable<PackageManifest>>(new[] { manifest });
    }
}
