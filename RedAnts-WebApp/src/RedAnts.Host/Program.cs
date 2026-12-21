extern alias AzureId;
using System.Globalization;
using System.Runtime.Loader;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.StaticFiles;
using RedAnts.Domain;
using RedAnts.Infrastructure.Shared;
using RedAnts.Show.Infrastructure;
using RedAnts.Ticketing.Infrastructure;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.StorageProviders.AzureBlob.IO;

AssemblyLoadContext.Default.Resolving += (ctx, name) =>
{
    if (name.Name is not { } n || !n.StartsWith("PdfSharp", StringComparison.Ordinal)) return null;
    var f = Path.Combine(AppContext.BaseDirectory, n + ".dll");
    return File.Exists(f) ? ctx.LoadFromAssemblyPath(f) : null;
};

var swissCulture = new CultureInfo("de-CH");
CultureInfo.DefaultThreadCurrentCulture = swissCulture;
CultureInfo.DefaultThreadCurrentUICulture = swissCulture;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

var migrateOnly = args.Contains("--migrate", StringComparer.OrdinalIgnoreCase);
if (migrateOnly)
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Migrations:RunNow"] = "true" });

var kvUri = builder.Configuration["Azure:KeyVaultUri"];
if (!string.IsNullOrEmpty(kvUri))
    builder.Configuration.AddAzureKeyVault(new Uri(kvUri), new AzureId::Azure.Identity.DefaultAzureCredential());

var dataProtectionBlobUri = builder.Configuration["DataProtection:BlobUri"];
if (!string.IsNullOrWhiteSpace(dataProtectionBlobUri))
    builder.Services.AddDataProtection()
        .PersistKeysToAzureBlobStorage(new Uri(dataProtectionBlobUri), new AzureId::Azure.Identity.DefaultAzureCredential());

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.Configure<HostOptions>(options =>
{
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddServerSideBlazor().AddHubOptions(o => o.MaximumReceiveMessageSize = 4 * 1024 * 1024);
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();

var staticFileContentTypes = new FileExtensionContentTypeProvider();
staticFileContentTypes.Mappings[".webmanifest"] = "application/manifest+json";
builder.Services.Configure<StaticFileOptions>(options => options.ContentTypeProvider = staticFileContentTypes);
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options => options.Filters.Add<RedAnts.Infrastructure.Shared.DomainErrorFilter>());

builder.Services.AddTicketing(builder.Configuration);
builder.Services.AddShow(builder.Configuration);

var umbracoBuilder = builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers();

umbracoBuilder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, UmbracoStartupSignal>();

var mediaAccountUrl = builder.Configuration["Umbraco:Storage:AzureBlob:Media:AccountUrl"];
if (!string.IsNullOrWhiteSpace(mediaAccountUrl))
{
    umbracoBuilder.AddAzureBlobMediaFileSystem(options =>
    {
        options.ConnectionString = mediaAccountUrl;
        options.TryCreateBlobContainerClientUsingUri(uri =>
            new Azure.Storage.Blobs.BlobContainerClient(uri, new AzureId::Azure.Identity.DefaultAzureCredential()));
    });
}
else if (!string.IsNullOrWhiteSpace(builder.Configuration["Umbraco:Storage:AzureBlob:Media:ConnectionString"]))
{
    umbracoBuilder.AddAzureBlobMediaFileSystem();
}

if (builder.Environment.IsDevelopment())
{
    builder.Services.PostConfigure<OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreOptions>(options =>
        options.DisableTransportSecurityRequirement = true);
}

umbracoBuilder.Build();

WebApplication app = builder.Build();

await app.BootUmbracoAsync();

if (migrateOnly)
{
    await CompleteUmbracoStartupAsync(app);
    app.Logger.LogInformation("Database migrations finished; exiting because --migrate was given.");
    Environment.Exit(0);
}

app.UseForwardedHeaders();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/health")
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("ok");
        return;
    }
    await next();
});

const string devBadge =
    "<div class=\"ra-dev-badge\" style=\"position:fixed;left:0;right:0;bottom:0;z-index:2147483647;" +
    "background:rgba(200,16,46,0.55);color:#ffffff;text-align:center;" +
    "font:600 12px/26px Verdana,Geneva,Tahoma,sans-serif;letter-spacing:1.5px;" +
    "text-transform:uppercase;pointer-events:none;box-shadow:0 -1px 8px rgba(0,0,0,.2);\">" +
    "Dev-Umgebung &ndash; Testdaten</div>";

app.Use(async (context, next) =>
{
    var host = context.Request.Host.Host;
    var isDev = app.Environment.IsDevelopment()
        || host.Contains("-dev.", StringComparison.OrdinalIgnoreCase)
        || host.StartsWith("app-redants-dev", StringComparison.OrdinalIgnoreCase);
    if (!isDev
        || context.WebSockets.IsWebSocketRequest
        || context.Request.Path.StartsWithSegments("/_blazor")
        || context.Request.Path.StartsWithSegments("/_framework")
        || context.Request.Path.StartsWithSegments("/_content")
        || context.Request.Path.StartsWithSegments("/dj/sound")
        || context.Request.Path.StartsWithSegments("/admin/dj/sound"))
    {
        await next();
        return;
    }

    var original = context.Response.Body;
    await using var buffer = new MemoryStream();
    context.Response.Body = buffer;
    try
    {
        await next();
        context.Response.Body = original;
        var contentType = context.Response.ContentType ?? "";
        var compressed = context.Response.Headers.ContentEncoding.Count > 0;
        buffer.Seek(0, SeekOrigin.Begin);
        if (!context.Response.HasStarted && !compressed
            && contentType.Contains("text/html", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(buffer, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            var idx = body.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            var patched = idx >= 0 ? body.Insert(idx, devBadge) : body + devBadge;
            var bytes = System.Text.Encoding.UTF8.GetBytes(patched);
            context.Response.ContentLength = bytes.Length;
            await original.WriteAsync(bytes);
        }
        else
        {
            await buffer.CopyToAsync(original);
        }
    }
    finally
    {
        context.Response.Body = original;
    }
});

const string publicCsp =
    "default-src 'self'; base-uri 'self'; object-src 'none'; " +
    "img-src 'self' data: https:; " +
    "font-src 'self' https://fonts.gstatic.com data:; " +
    "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdn.jsdelivr.net; " +
    "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://challenges.cloudflare.com https://media.payrexx.com; " +
    "connect-src 'self' https://challenges.cloudflare.com https://*.payrexx.com; " +
    "frame-src 'self' https://www.google.com https://challenges.cloudflare.com https://payrexx.com https://*.payrexx.com; " +
    "form-action 'self' https://payrexx.com https://*.payrexx.com; " +
    "frame-ancestors 'self'";

const string djCsp =
    "default-src 'self'; base-uri 'self'; object-src 'none'; " +
    "img-src 'self' data: https:; " +
    "font-src 'self' data: https://fonts.gstatic.com; " +
    "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
    "script-src 'self' 'unsafe-inline' https://sdk.scdn.co; " +
    "connect-src 'self' https://api.spotify.com https://accounts.spotify.com https://*.spotify.com wss://*.spotify.com https://*.scdn.co; " +
    "media-src 'self' data: blob: https://*.scdn.co; " +
    "frame-src https://sdk.scdn.co https://*.spotify.com; " +
    "frame-ancestors 'self'";

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        var path = context.Request.Path;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers.Remove("X-Powered-By");

        if (context.Request.IsHttps)
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";

        var isEmbed = path.Equals("/next/embed", StringComparison.OrdinalIgnoreCase);
        if (!isEmbed)
            headers["X-Frame-Options"] = "SAMEORIGIN";

        var cspExempt = isEmbed
            || path.StartsWithSegments("/umbraco")
            || path.StartsWithSegments("/App_Plugins")
            || path.StartsWithSegments("/_blazor")
            || path.StartsWithSegments("/_framework")
            || path.StartsWithSegments("/admin")
            || path.StartsWithSegments("/scan")
            || path.StartsWithSegments("/scanner-test");
        if (!headers.ContainsKey("Content-Security-Policy"))
        {
            if (path.StartsWithSegments("/dj") || path.StartsWithSegments("/bord"))
                headers["Content-Security-Policy"] = djCsp;
            else if (!cspExempt)
                headers["Content-Security-Policy"] = publicCsp;
        }

        return Task.CompletedTask;
    });
    await next();
});

var notFoundPage = Path.Combine(app.Environment.WebRootPath, "404.html");
var notFoundHtml = File.Exists(notFoundPage) ? await File.ReadAllTextAsync(notFoundPage) : "<h1>404</h1>";

app.Use(async (context, next) =>
{
    var request = context.Request;
    var handle404 = HttpMethods.IsGet(request.Method)
        && request.Path.HasValue
        && !Path.HasExtension(request.Path.Value)
        && !request.Path.StartsWithSegments("/umbraco")
        && !request.Path.StartsWithSegments("/App_Plugins")
        && !request.Path.StartsWithSegments("/_blazor")
        && !request.Path.StartsWithSegments("/_framework")
        && !request.Path.StartsWithSegments("/api")
        && !request.Path.StartsWithSegments("/warmup");

    if (!handle404)
    {
        await next();
        return;
    }

    var originalBody = context.Response.Body;
    await using var buffer = new MemoryStream();
    context.Response.Body = buffer;
    try
    {
        await next();
        context.Response.Body = originalBody;
        if (context.Response.StatusCode == 404 && !context.Response.HasStarted)
        {
            context.Response.Headers.ContentLength = null;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(notFoundHtml);
        }
        else
        {
            buffer.Seek(0, SeekOrigin.Begin);
            await buffer.CopyToAsync(originalBody);
        }
    }
    finally
    {
        context.Response.Body = originalBody;
    }
});

app.UseTicketingShortHostRedirect();

// Keep each surface on its own host: backoffice on admin[-dev].redants.ch, scanner on
// scan[-dev].redants.ch, soundboard on show[-dev].redants.ch, everything else on the public
// tickets host. A path that belongs to another surface is not served here; a GET lands on a
// short interstitial that forwards to the canonical host after 5 seconds (or on click), so an
// old wrong-host link visibly moves to the one correct URL. Shared plumbing (assets, Blazor,
// API, health) stays reachable everywhere; localhost / *.azurewebsites.net are left alone.
app.Use(async (context, next) =>
{
    var host = context.Request.Host.Host;
    if (SiteHosts.IsSiteHost(host)
        && SiteHosts.SurfaceOfPath(context.Request.Path.Value) is { } pathSurface
        && !SiteHosts.HostServes(host, pathSurface))
    {
        var dev = SiteHosts.IsDevHost(host);
        var target = SiteHosts.BaseUrlFor(pathSurface, dev) + context.Request.Path + context.Request.QueryString;
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
        {
            context.Response.Redirect(target);
            return;
        }
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsync(
            RedAnts.Infrastructure.Shared.SurfaceRedirectPage.Html(target, SiteHosts.HostFor(pathSurface, dev)));
        return;
    }
    await next();
});

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/")
    {
        context.Response.Redirect(SiteHosts.RootPathFor(SiteHosts.SurfaceOfHost(context.Request.Host.Host)));
        return;
    }
    await next();
});

RedAnts.Infrastructure.Shared.BackofficeBrandingExtensions.UseBackofficeBranding(app);

app.UseTicketingAnalytics();

app.UseTicketingScanAuth();

app.UseShow();

app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/dj", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/bord");
        return;
    }
    await next();
});

{
    var djPassword = app.Configuration["Show:BoardPassword"];
    if (!string.IsNullOrEmpty(djPassword))
    {
        const string djGateCookie = "RedAnts.DJGate";
        const string djGatePath = "/dj/__gate";
        const string djGateHtml =
            "<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Red Ants Soundboard</title>" +
            "<style>" +
            "body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;background:#141418;color:#fff;font-family:Verdana,sans-serif}" +
            "form{background:#1d1d24;padding:2rem;border-radius:14px;width:min(90vw,340px);text-align:center;box-shadow:0 20px 60px rgba(0,0,0,.5)}" +
            "h1{font-size:1.15rem;margin:0 0 1.2rem}" +
            "input{width:100%;padding:.7rem;border:1px solid #444;border-radius:6px;background:#0f0f13;color:#fff;font-size:1rem;box-sizing:border-box}" +
            "button{margin-top:1rem;width:100%;padding:.7rem;border:0;border-radius:6px;background:#E11330;color:#fff;font-weight:700;font-size:1rem;cursor:pointer}" +
            ".err{color:#ff8080;font-size:.9rem;margin:.7rem 0 0}" +
            "</style></head><body>" +
            "<form method=\"post\" action=\"{ACTION}\">" +
            "<h1>Red Ants Soundboard</h1>" +
            "<input type=\"password\" name=\"password\" placeholder=\"Passwort\" autofocus autocomplete=\"current-password\">" +
            "<input type=\"hidden\" name=\"returnUrl\" value=\"{RETURN}\">" +
            "<button type=\"submit\">Weiter</button>{ERROR}" +
            "</form></body></html>";

        var djCookieDomain = app.Configuration["BasicAuth:CookieDomain"];
        var djProtector = app.Services
            .GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("RedAnts.DJGate.v1");

        static string SafeReturnDJ(string? value) =>
            !string.IsNullOrEmpty(value) && value.StartsWith('/') && !value.StartsWith("//") ? value : "/dj";

        bool HasDJGate(HttpContext ctx)
        {
            var value = ctx.Request.Cookies[djGateCookie];
            if (string.IsNullOrEmpty(value)) return false;
            try { return djProtector.Unprotect(value) == "ok"; }
            catch { return false; }
        }

        void SetDJGateCookie(HttpContext ctx) =>
            ctx.Response.Cookies.Append(djGateCookie, djProtector.Protect("ok"), new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                MaxAge = TimeSpan.FromDays(30),
                Domain = string.IsNullOrWhiteSpace(djCookieDomain) ? null : djCookieDomain,
            });

        async Task WriteDJGate(HttpContext ctx, string returnUrl, bool failed)
        {
            ctx.Response.StatusCode = failed ? StatusCodes.Status401Unauthorized : StatusCodes.Status200OK;
            ctx.Response.ContentType = "text/html; charset=utf-8";
            var action = System.Net.WebUtility.HtmlEncode($"{djGatePath}?returnUrl={Uri.EscapeDataString(returnUrl)}");
            await ctx.Response.WriteAsync(djGateHtml
                .Replace("{ACTION}", action)
                .Replace("{RETURN}", System.Net.WebUtility.HtmlEncode(returnUrl))
                .Replace("{ERROR}", failed ? "<p class=\"err\">Falsches Passwort.</p>" : ""));
        }

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/dj/sound"))
            {
                await next();
                return;
            }

            if (!context.Request.Path.StartsWithSegments("/dj")
                && !context.Request.Path.StartsWithSegments("/bord"))
            {
                await next();
                return;
            }

            if (context.Request.Path.StartsWithSegments(djGatePath))
            {
                if (HttpMethods.IsPost(context.Request.Method))
                {
                    var form = await context.Request.ReadFormAsync();
                    var returnUrl = SafeReturnDJ(form["returnUrl"].ToString());
                    if (form["password"].ToString() == djPassword)
                    {
                        SetDJGateCookie(context);
                        context.Response.Redirect(returnUrl);
                        return;
                    }
                    await WriteDJGate(context, returnUrl, true);
                    return;
                }
                await WriteDJGate(context, SafeReturnDJ(context.Request.Query["returnUrl"].ToString()), false);
                return;
            }

            if (context.Request.Query["key"].ToString() == djPassword)
            {
                SetDJGateCookie(context);
                await next();
                return;
            }

            if (HasDJGate(context))
            {
                await next();
                return;
            }

            var target = context.Request.Path + context.Request.QueryString;
            context.Response.Redirect($"{djGatePath}?returnUrl={Uri.EscapeDataString(target)}");
        });
    }
    else if (!app.Environment.IsDevelopment())
    {
        const string djMissingHtml =
            "<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\">" +
            "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Red Ants Bord</title>" +
            "<style>" +
            "body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;background:#141418;color:#fff;font-family:Verdana,sans-serif}" +
            "div{background:#1d1d24;padding:2rem;border-radius:14px;width:min(90vw,420px);text-align:center;box-shadow:0 20px 60px rgba(0,0,0,.5)}" +
            "h1{font-size:1.15rem;margin:0 0 .8rem}" +
            "p{color:#c9c9d2;font-size:.92rem;margin:0;line-height:1.5}" +
            "</style></head><body><div>" +
            "<h1>Bord ohne Passwort</h1>" +
            "<p>Die App-Einstellung <code>Show__BoardPassword</code> fehlt, deshalb bleibt das Bord zu.</p>" +
            "</div></body></html>";

        app.Use(async (context, next) =>
        {
            var path = context.Request.Path;
            if (path.StartsWithSegments("/dj/sound")
                || (!path.StartsWithSegments("/dj") && !path.StartsWithSegments("/bord")))
            {
                await next();
                return;
            }
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(djMissingHtml);
        });
    }
}

var gatePassword = app.Configuration["BasicAuth:Password"];
{
    const string gateCookie = "RedAnts.Gate";
    const string gatePath = "/__gate";
    const string gatePageHtml =
        "<!DOCTYPE html><html lang=\"de\"><head><meta charset=\"utf-8\">" +
        "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Red Ants</title>" +
        "<style>" +
        "body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;background:#1b1b1b;color:#fff;font-family:Verdana,sans-serif}" +
        "form{background:#262626;padding:2rem;border-radius:12px;width:min(90vw,340px);text-align:center}" +
        "h1{font-size:1.15rem;margin:0 0 1.2rem}" +
        "input{width:100%;padding:.7rem;border:1px solid #444;border-radius:6px;background:#1b1b1b;color:#fff;font-size:1rem;box-sizing:border-box}" +
        "button{margin-top:1rem;width:100%;padding:.7rem;border:0;border-radius:6px;background:#C8102E;color:#fff;font-weight:700;font-size:1rem;cursor:pointer}" +
        ".err{color:#ff8080;font-size:.9rem;margin:.7rem 0 0}" +
        "</style></head><body>" +
        "<form method=\"post\" action=\"{ACTION}\">" +
        "<h1>Red Ants – Testzugang</h1>" +
        "<input type=\"password\" name=\"password\" placeholder=\"Passwort\" autofocus autocomplete=\"current-password\">" +
        "<input type=\"hidden\" name=\"returnUrl\" value=\"{RETURN}\">" +
        "<button type=\"submit\">Weiter</button>{ERROR}" +
        "</form></body></html>";

    var cookieDomain = app.Configuration["BasicAuth:CookieDomain"];
    var protector = app.Services
        .GetRequiredService<IDataProtectionProvider>()
        .CreateProtector("RedAnts.SiteGate.v1");

    static bool IsExempt(PathString path) =>
        path.StartsWithSegments("/umbraco")
        || path.StartsWithSegments("/umbraco-entra-signin")
        || path.StartsWithSegments("/umbraco-entra-signout")
        || path.StartsWithSegments("/admin/login")
        || path.StartsWithSegments("/admin/ticketing")
        || path.StartsWithSegments("/admin/dj")
        || path.StartsWithSegments("/App_Plugins")
        || path.StartsWithSegments("/_blazor")
        || path.StartsWithSegments("/_content")
        || path.StartsWithSegments("/_framework")
        || path.StartsWithSegments("/ticket")
        || path.StartsWithSegments("/css")
        || path.StartsWithSegments("/js")
        || path.StartsWithSegments("/img")
        || path.StartsWithSegments("/media")
        || path.StartsWithSegments("/favicons")
        || path.StartsWithSegments("/lib")
        || path.StartsWithSegments("/impressum")
        || path.StartsWithSegments("/datenschutz")
        || path.StartsWithSegments("/agb")
        || path.StartsWithSegments("/scanner-test")
        || path.StartsWithSegments("/scan")
        || path.StartsWithSegments("/dj")
        || path.StartsWithSegments("/api/dj")
        || path.StartsWithSegments("/admin/show")
        || path.StartsWithSegments("/admin/halle")
        || path.StartsWithSegments("/matchday")
        || path.StartsWithSegments("/bord")
        || path.StartsWithSegments("/hubs/halle")
        || path.StartsWithSegments("/api/halle")
        || path.StartsWithSegments("/payrexx/webhook")
        || path.StartsWithSegments("/checkout/success")
        || path.StartsWithSegments("/checkout/cancel")
        || path.StartsWithSegments("/checkout/status")
        || path.StartsWithSegments("/warmup")
        || path == "/favicon.ico"
        || path == "/scanner-sw.js"
        || path == "/site.webmanifest";

    static string SafeReturn(string? value) =>
        !string.IsNullOrEmpty(value) && value.StartsWith('/') && !value.StartsWith("//") ? value : "/";

    bool HasGate(HttpContext ctx)
    {
        var value = ctx.Request.Cookies[gateCookie];
        if (string.IsNullOrEmpty(value)) return false;
        try { return protector.Unprotect(value) == "ok"; }
        catch { return false; }
    }

    void SetGateCookie(HttpContext ctx) =>
        ctx.Response.Cookies.Append(gateCookie, protector.Protect("ok"), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(30),
            Domain = string.IsNullOrWhiteSpace(cookieDomain) ? null : cookieDomain,
        });

    async Task WriteGate(HttpContext ctx, string returnUrl, bool failed)
    {
        ctx.Response.StatusCode = failed ? StatusCodes.Status401Unauthorized : StatusCodes.Status200OK;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        var action = System.Net.WebUtility.HtmlEncode($"{gatePath}?returnUrl={Uri.EscapeDataString(returnUrl)}");
        await ctx.Response.WriteAsync(gatePageHtml
            .Replace("{ACTION}", action)
            .Replace("{RETURN}", System.Net.WebUtility.HtmlEncode(returnUrl))
            .Replace("{ERROR}", failed ? "<p class=\"err\">Falsches Passwort.</p>" : ""));
    }

    if (!string.IsNullOrEmpty(gatePassword))
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments(gatePath))
        {
            if (HttpMethods.IsPost(context.Request.Method))
            {
                var form = await context.Request.ReadFormAsync();
                var returnUrl = SafeReturn(form["returnUrl"].ToString());
                if (form["password"].ToString() == gatePassword)
                {
                    SetGateCookie(context);
                    context.Response.Redirect(returnUrl);
                    return;
                }
                await WriteGate(context, returnUrl, true);
                return;
            }
            await WriteGate(context, SafeReturn(context.Request.Query["returnUrl"].ToString()), false);
            return;
        }

        if (context.Request.Query["key"].ToString() == gatePassword)
        {
            SetGateCookie(context);
            await next();
            return;
        }

        if (IsExempt(context.Request.Path) || HasGate(context))
        {
            await next();
            return;
        }

        var target = context.Request.Path + context.Request.QueryString;
        context.Response.Redirect($"{gatePath}?returnUrl={Uri.EscapeDataString(target)}");
    });
}


app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path;
        if (path.StartsWithSegments("/_content/RedAnts.Show/show/icons")
            || path.Value?.Contains("/App_Plugins/", StringComparison.OrdinalIgnoreCase) == true)
            context.Context.Response.Headers.CacheControl = "no-cache, must-revalidate";
    },
});

app.UseSession();

app.MapBlazorHub();
app.MapShow();

app.UseBackOfficeSilentSignIn().UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();

static async Task CompleteUmbracoStartupAsync(WebApplication app)
{
    await app.StartAsync();
    try
    {
        await UmbracoStartupSignal.Started.WaitAsync(TimeSpan.FromMinutes(8));
    }
    catch (TimeoutException)
    {
        app.Logger.LogError("Umbraco did not finish starting within eight minutes.");
    }
    finally
    {
        await app.StopAsync();
    }

    var runtimeState = app.Services.GetRequiredService<IRuntimeState>();
    if (runtimeState.Level == RuntimeLevel.Run) return;

    app.Logger.LogError("Umbraco stopped at {Level} ({Reason}); the database is not fully migrated.", runtimeState.Level, runtimeState.Reason);
    Environment.Exit(1);
}
