using Umbraco.Cms.Core.IO;

namespace RedAnts.Ticketing.Features.Tickets.Infrastructure;

public sealed class TeamLogos(MediaFileManager mediaFiles, IWebHostEnvironment env) : ITeamLogos
{
    public byte[]? ClubLogo()
    {
        try
        {
            var path = Path.Combine(env.WebRootPath ?? "wwwroot", "img", "logo-redants.png");
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (IOException) { return null; }
    }

    public byte[]? FromMedia(string? url)
    {
        var path = MediaPath(url);
        if (path is null) return null;
        try
        {
            if (!mediaFiles.FileSystem.FileExists(path)) return null;
            using var stream = mediaFiles.FileSystem.OpenFile(path);
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static string? MediaPath(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var value = url.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute)) value = absolute.AbsolutePath;
        var query = value.IndexOf('?');
        if (query >= 0) value = value[..query];
        return value.Length == 0 ? null : Uri.UnescapeDataString(value);
    }
}
