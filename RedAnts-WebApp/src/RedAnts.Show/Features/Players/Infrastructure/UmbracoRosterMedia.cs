using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace RedAnts.Show.Features.Players.Infrastructure;

public sealed class UmbracoRosterMedia(IMediaService media, IMediaImportService import) : IRosterMedia
{
    public const string RootFolder = "Spielerinnen";
    public const string LooseFolder = "Ohne Verein";

    private static readonly SemaphoreSlim FolderLock = new(1, 1);

    public async Task<string> ImportAsync(string clubName, string fileName, Stream content)
    {
        var parent = await ClubFolderAsync(string.IsNullOrWhiteSpace(clubName) ? LooseFolder : clubName.Trim());
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        buffer.Position = 0;
        var item = await import.ImportAsync(fileName, buffer, parent.Key, null, Constants.Security.SuperUserKey);
        return item.Key.ToString();
    }

    public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys)
    {
        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in keys)
        {
            if (!Guid.TryParse(key, out var id) || media.GetById(id) is not { } item) continue;
            if (Url(item.GetValue<string>(Constants.Conventions.Media.File)) is { } url) urls[key] = url;
        }
        return Task.FromResult<IReadOnlyDictionary<string, string>>(urls);
    }

    private async Task<IMedia> ClubFolderAsync(string clubName)
    {
        await FolderLock.WaitAsync();
        try
        {
            var root = Folder(RootFolder, media.GetRootMedia(), Constants.System.Root);
            return Folder(clubName, media.GetPagedChildren(root.Id, 0, 1000, out _), root.Id);
        }
        finally { FolderLock.Release(); }
    }

    private IMedia Folder(string name, IEnumerable<IMedia> siblings, int parentId)
    {
        var found = siblings.FirstOrDefault(item =>
            item.ContentType.Alias == Constants.Conventions.MediaTypes.Folder
            && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        if (found is not null) return found;
        var folder = media.CreateMedia(name, parentId, Constants.Conventions.MediaTypes.Folder);
        media.Save(folder);
        return folder;
    }

    private static string? Url(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!value.TrimStart().StartsWith('{')) return value;
        try
        {
            using var document = JsonDocument.Parse(value);
            return document.RootElement.TryGetProperty("src", out var src) ? src.GetString() : null;
        }
        catch (JsonException) { return null; }
    }
}