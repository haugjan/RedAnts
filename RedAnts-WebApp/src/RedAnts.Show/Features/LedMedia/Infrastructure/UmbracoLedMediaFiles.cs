using System.Text.Json;
using RedAnts.Show.Domain;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

public sealed class UmbracoLedMediaFiles(
    IMediaService media,
    MediaFileManager files,
    MediaUrlGeneratorCollection urlGenerators,
    IShortStringHelper strings,
    IContentTypeBaseServiceProvider contentTypes) : ILedMediaFiles
{
    public const string RootFolder = "LED-Medien";

    private static readonly SemaphoreSlim FolderLock = new(1, 1);

    public async Task<string> ImportAsync(string fileName, Stream content)
    {
        var folder = await FolderAsync();
        // Pictures become Umbraco images; clips and pages are plain files, which every installation knows.
        var type = LedMediaKinds.Of(fileName) == LedMediaKinds.Picture
            ? Constants.Conventions.MediaTypes.Image
            : Constants.Conventions.MediaTypes.File;
        // Same reason as for the roster pictures: Umbraco writes to the blob storage synchronously,
        // which blocks inside the Blazor circuit, so the write runs on the thread pool.
        return await Detached(() =>
        {
            var item = media.CreateMedia(Path.GetFileNameWithoutExtension(fileName), folder.Id, type);
            item.SetValue(files, urlGenerators, strings, contentTypes, Constants.Conventions.Media.File, fileName, content);
            media.Save(item);
            return item.Key.ToString();
        });
    }

    public (int Width, int Height)? SizeOf(Stream picture) => MediaSize.Of(picture);


    public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys) => Detached<IReadOnlyDictionary<string, string>>(() =>
    {
        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var ids = keys.Select(key => Guid.TryParse(key, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Distinct().ToList();
        foreach (var item in media.GetByIds(ids))
            if (Url(item.GetValue<string>(Constants.Conventions.Media.File)) is { } url) urls[item.Key.ToString()] = url;
        return urls;
    });

    private async Task<IMedia> FolderAsync()
    {
        await FolderLock.WaitAsync();
        try
        {
            return await Detached(() =>
                media.GetRootMedia().FirstOrDefault(item =>
                    item.ContentType.Alias == Constants.Conventions.MediaTypes.Folder
                    && string.Equals(item.Name, RootFolder, StringComparison.OrdinalIgnoreCase))
                ?? Created());
        }
        finally { FolderLock.Release(); }
    }

    private IMedia Created()
    {
        var folder = media.CreateMedia(RootFolder, Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
        media.Save(folder);
        return folder;
    }

    // Runs Umbraco work without the circuit's execution context (see UmbracoRosterMedia).
    private static Task<T> Detached<T>(Func<T> work)
    {
        using (ExecutionContext.SuppressFlow())
            return Task.Run(work);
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
