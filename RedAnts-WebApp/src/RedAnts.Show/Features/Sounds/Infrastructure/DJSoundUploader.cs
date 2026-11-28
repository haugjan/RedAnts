extern alias AzureId;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace RedAnts.Show.Features.Sounds.Infrastructure;

public sealed partial class DJSoundUploader(IOptions<DJStorageOptions> options) : IDJSoundUploader
{
    private const string CachePolicy = "private, max-age=31536000, immutable";

    private const int ReadBuffer = 256 * 1024;

    private readonly Lazy<BlobContainerClient> _container = new(() => Connect(options.Value));

    private readonly ConcurrentDictionary<string, BlobProperties> _properties = new();

    private BlobContainerClient Container() => _container.Value;

    private static BlobContainerClient Connect(DJStorageOptions opts)
    {
        if (!string.IsNullOrWhiteSpace(opts.AccountUrl))
            return new BlobContainerClient(new Uri($"{opts.AccountUrl.TrimEnd('/')}/{opts.Container}"), new AzureId::Azure.Identity.DefaultAzureCredential());
        if (!string.IsNullOrWhiteSpace(opts.ConnectionString))
            return new BlobContainerClient(opts.ConnectionString, opts.Container);
        throw new InvalidOperationException("Weder Show:Storage:AccountUrl noch Show:Storage:ConnectionString konfiguriert. Datei-Upload ist nicht möglich.");
    }

    public async Task<string> UploadAsync(string fileName, Stream content, string? contentType)
    {
        var safe = Sanitize(Path.GetFileName(fileName));
        var stem = Path.GetFileNameWithoutExtension(safe);
        var ext = Path.GetExtension(safe);
        if (string.IsNullOrEmpty(ext)) ext = ".mp3";
        var blobPath = $"sounds/{stem}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
        await UploadAtPathAsync(blobPath, content, contentType);
        return blobPath;
    }

    public async Task UploadAtPathAsync(string blobPath, Stream content, string? contentType)
    {
        _properties.TryRemove(blobPath, out _);
        var container = Container();
        await container.CreateIfNotExistsAsync(PublicAccessType.None);
        var blob = container.GetBlobClient(blobPath);

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        buffer.Position = 0;

        await blob.UploadAsync(buffer, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "audio/mpeg" : contentType,
                CacheControl = CachePolicy,
            }
        });
    }

    public async Task<DJSoundContent?> OpenReadAsync(string blobPath)
    {
        var blob = Container().GetBlobClient(blobPath);
        if (!_properties.TryGetValue(blobPath, out var properties))
        {
            try { properties = (await blob.GetPropertiesAsync()).Value; }
            catch (RequestFailedException ex) when (ex.Status == 404) { return null; }
            _properties[blobPath] = properties;
        }

        Stream stream;
        try { stream = await blob.OpenReadAsync(new BlobOpenReadOptions(allowModifications: false) { BufferSize = ReadBuffer }); }
        catch (RequestFailedException ex) when (ex.Status is 404 or 412)
        {
            _properties.TryRemove(blobPath, out _);
            return null;
        }
        var contentType = string.IsNullOrWhiteSpace(properties.ContentType) ? "audio/mpeg" : properties.ContentType;
        return new DJSoundContent(stream, contentType, properties.LastModified, properties.ETag.ToString());
    }

    public async Task<byte[]?> DownloadAsync(string blobPath)
    {
        var blob = Container().GetBlobClient(blobPath);
        if (!await blob.ExistsAsync()) return null;
        using var ms = new MemoryStream();
        await blob.DownloadToAsync(ms);
        return ms.ToArray();
    }

    public async Task<IReadOnlyList<DJBlobInfo>> ListAsync(string prefix)
    {
        var container = Container();
        if (!await container.ExistsAsync()) return [];
        var list = new List<DJBlobInfo>();
        await foreach (var b in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None))
            list.Add(new DJBlobInfo(b.Name, b.Properties.ContentLength ?? 0, b.Properties.LastModified));
        return list;
    }

    public async Task<bool> DeleteAsync(string blobPath)
    {
        _properties.TryRemove(blobPath, out _);
        var container = Container();
        var response = await container.DeleteBlobIfExistsAsync(blobPath, DeleteSnapshotsOption.IncludeSnapshots);
        return response.Value;
    }

    private static string Sanitize(string name)
    {
        var cleaned = Whitespace().Replace(name.Trim(), "-");
        cleaned = Invalid().Replace(cleaned, "");
        return string.IsNullOrWhiteSpace(cleaned) ? $"sound-{Guid.NewGuid():N}.mp3" : cleaned;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[^A-Za-z0-9._-]")]
    private static partial Regex Invalid();
}
