using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace RedAnts.Show.Features.Players.Infrastructure;

public sealed class UmbracoRosterMedia(
    IMediaService media,
    MediaFileManager files,
    MediaUrlGeneratorCollection urlGenerators,
    IShortStringHelper strings,
    IContentTypeBaseServiceProvider contentTypes) : IRosterMedia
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

        var type = Path.GetExtension(fileName).Equals(".svg", StringComparison.OrdinalIgnoreCase)
            ? Constants.Conventions.MediaTypes.VectorGraphicsAlias
            : Constants.Conventions.MediaTypes.Image;
        // Umbraco writes to the blob storage synchronously; inside the Blazor circuit's
        // synchronization context that blocks forever, so the write runs on the thread pool.
        return await Detached(() =>
        {
            var item = media.CreateMedia(Path.GetFileNameWithoutExtension(fileName), parent.Id, type);
            item.SetValue(files, urlGenerators, strings, contentTypes, Constants.Conventions.Media.File, fileName, buffer);
            media.Save(item);
            return item.Key.ToString();
        });
    }

    public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys) => Detached<IReadOnlyDictionary<string, string>>(() =>
    {
        // One query for all pictures: a roster holds a few hundred of them, one lookup each took seconds.
        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var ids = keys.Select(key => Guid.TryParse(key, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Distinct().ToList();
        foreach (var item in media.GetByIds(ids))
            if (Url(item.GetValue<string>(Constants.Conventions.Media.File)) is { } url) urls[item.Key.ToString()] = url;
        return urls;
    });

    private async Task<IMedia> ClubFolderAsync(string clubName)
    {
        await FolderLock.WaitAsync();
        try
        {
            return await Detached(() =>
            {
                var root = Folder(RootFolder, media.GetRootMedia(), Constants.System.Root);
                return Folder(clubName, media.GetPagedChildren(root.Id, 0, 1000, out _), root.Id);
            });
        }
        finally { FolderLock.Release(); }
    }

    // Runs Umbraco work on the thread pool without the circuit's execution context: the
    // circuit carries the ambient Umbraco scope of the connection it came from, and media
    // calls nested in that scope blocked each other until the SQL timeout.
    private static Task<T> Detached<T>(Func<T> work)
    {
        using (ExecutionContext.SuppressFlow())
            return Task.Run(work);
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
