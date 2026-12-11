using RedAnts.Domain;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.Sounds;
using Xunit;

namespace RedAnts.Show.Tests.Sounds;

public class SoundSliceTests
{
    [Fact]
    public async Task DownloadDJSound_returns_the_stored_bytes()
    {
        var uploader = new RecordingUploader { Stored = { ["sounds/a.mp3"] = [1, 2, 3] } };
        var handler = new DownloadDJSound.Handler(uploader);

        Assert.Equal([1, 2, 3], await handler.HandleAsync(new DownloadDJSound.Query("sounds/a.mp3")));
        Assert.Null(await handler.HandleAsync(new DownloadDJSound.Query(" ")));
    }

    [Fact]
    public async Task RestoreDJSound_uploads_at_the_given_path_and_rejects_blank_paths()
    {
        var uploader = new RecordingUploader();
        var handler = new RestoreDJSound.Handler(uploader);

        await handler.HandleAsync(new RestoreDJSound.Command("sounds/b.mp3", new MemoryStream([9]), "audio/mpeg"));

        Assert.Equal(("sounds/b.mp3", "audio/mpeg"), Assert.Single(uploader.Restored));
        await Assert.ThrowsAsync<DomainException>(() =>
            handler.HandleAsync(new RestoreDJSound.Command(" ", new MemoryStream(), null)));
    }

    [Fact]
    public async Task OpenDJSound_refuses_paths_that_leave_the_container()
    {
        var uploader = new RecordingUploader { Stored = { ["sounds/c.mp3"] = [1] } };
        var handler = new OpenDJSound.Handler(uploader);

        Assert.NotNull(await handler.HandleAsync(new OpenDJSound.Query("sounds/c.mp3")));
        Assert.Null(await handler.HandleAsync(new OpenDJSound.Query("../sounds/c.mp3")));
        Assert.Null(await handler.HandleAsync(new OpenDJSound.Query("/sounds/c.mp3")));
        Assert.Null(await handler.HandleAsync(new OpenDJSound.Query(null)));
    }

    private sealed class RecordingUploader : IDJSoundUploader
    {
        public Dictionary<string, byte[]> Stored { get; } = new();
        public List<(string Path, string? ContentType)> Restored { get; } = [];

        public Task<string> UploadAsync(string fileName, Stream content, string? contentType) => Task.FromResult("sounds/" + fileName);

        public Task UploadAtPathAsync(string blobPath, Stream content, string? contentType)
        {
            Restored.Add((blobPath, contentType));
            return Task.CompletedTask;
        }

        public Task<byte[]?> DownloadAsync(string blobPath) => Task.FromResult(Stored.GetValueOrDefault(blobPath));

        public Task<DJSoundContent?> OpenReadAsync(string blobPath) =>
            Task.FromResult(Stored.TryGetValue(blobPath, out var bytes)
                ? new DJSoundContent(new MemoryStream(bytes), "audio/mpeg", null, null)
                : null);

        public Task<IReadOnlyList<DJBlobInfo>> ListAsync(string prefix) =>
            Task.FromResult<IReadOnlyList<DJBlobInfo>>(Stored.Keys.Where(k => k.StartsWith(prefix)).Select(k => new DJBlobInfo(k, Stored[k].Length, null)).ToList());

        public Task<bool> DeleteAsync(string blobPath) => Task.FromResult(Stored.Remove(blobPath));
    }
}
