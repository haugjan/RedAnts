using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace RedAnts.Show.Features.Setup.Infrastructure;

public sealed class UmbracoLedPreviews(
    IMediaService media,
    MediaFileManager files,
    MediaUrlGeneratorCollection urlGenerators,
    IShortStringHelper strings,
    IContentTypeBaseServiceProvider contentTypes) : ILedPreviews
{
    public const string Folder = "LED-Vorlagen";

    private static readonly SemaphoreSlim FolderLock = new(1, 1);

    public async Task<string> ImportAsync(string fileName, Stream content)
    {
        var parent = await FolderAsync();
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        buffer.Position = 0;
        var type = UploadLedPreview.IsVideo(fileName) ? Constants.Conventions.MediaTypes.Video : Constants.Conventions.MediaTypes.Image;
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
            {
                var found = media.GetRootMedia().FirstOrDefault(item =>
                    item.ContentType.Alias == Constants.Conventions.MediaTypes.Folder
                    && string.Equals(item.Name, Folder, StringComparison.OrdinalIgnoreCase));
                if (found is not null) return found;
                var folder = media.CreateMedia(Folder, Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
                media.Save(folder);
                return folder;
            });
        }
        finally { FolderLock.Release(); }
    }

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
