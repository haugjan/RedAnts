using System.Text;
using RedAnts.Domain;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.LedMedia;
using Xunit;

namespace RedAnts.Show.Tests.LedMedia;

public class UploadLedMediumTests
{
    private sealed class Library : ILedMediaRepository
    {
        public LedMediaLibrary Stored { get; private set; } = LedMediaLibrary.Empty;
        public Task<LedMediaLibrary> GetAsync() => Task.FromResult(Stored);
        public Task<LedMediaLibrary> SaveAsync(LedMediaLibrary library) { Stored = library; return Task.FromResult(Stored); }
    }

    private sealed class Files((int Width, int Height)? size) : ILedMediaFiles
    {
        public string? Imported { get; private set; }
        public int Measured { get; private set; }

        public Task<string> ImportAsync(string fileName, Stream content)
        {
            Imported = fileName;
            return Task.FromResult("key-" + fileName);
        }

        public (int Width, int Height)? SizeOf(Stream picture) { Measured++; return size; }

        public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
    }

    private sealed class Silent : IAgentPush
    {
        public Task AllAsync() => Task.CompletedTask;
        public Task HallAsync(string hallId) => Task.CompletedTask;
        public Task GameAsync(string gameId) => Task.CompletedTask;
    }

    private static (UploadLedMedium.Handler Handler, Library Media, Files Files) Build((int Width, int Height)? size)
    {
        var media = new Library();
        var files = new Files(size);
        return (new UploadLedMedium.Handler(media, files, new Silent()), media, files);
    }

    private static UploadLedMedium.Command Upload(string file, string content = "x", string name = "") =>
        new(name, file, content.Length, new MemoryStream(Encoding.UTF8.GetBytes(content)));

    [Fact]
    public async Task A_page_lands_as_html_without_being_measured()
    {
        var (handler, media, files) = Build(null);

        var medium = await handler.HandleAsync(Upload("gastro.html", "<!DOCTYPE html><html><body></body></html>"));

        Assert.Equal(LedMediaKinds.Html, medium.Kind);
        Assert.Equal("gastro", medium.Name);
        Assert.Equal(0, files.Measured);
        Assert.Equal("gastro.html", files.Imported);
        Assert.Equal([medium], media.Stored.Items);
    }

    [Theory]
    [InlineData(1920, 996)]
    [InlineData(1920, 1080)]
    [InlineData(1024, 576)]
    [InlineData(1280, 720)]
    // Die Dreifachturnhalle, die AXA Arena und beide Banden haben verschiedene Masse, darum
    // wird keines mehr abgewiesen; was zu welcher Fläche passt, entscheidet die Zuordnung.
    [InlineData(1280, 628)]
    [InlineData(2304, 768)]
    [InlineData(960, 540)]
    public async Task Every_surface_has_its_own_shape_and_all_of_them_are_taken(int width, int height)
    {
        var (handler, media, _) = Build((width, height));

        await handler.HandleAsync(Upload("cup.png"));

        var stored = Assert.Single(media.Stored.Items);
        Assert.Equal((width, height), (stored.Width, stored.Height));
        Assert.Equal($"{width} × {height}", stored.Size);
    }

    [Fact]
    public async Task A_page_carries_no_pixels_and_keeps_no_size()
    {
        var (handler, media, _) = Build(null);

        await handler.HandleAsync(Upload("gastro.html"));

        Assert.Null(Assert.Single(media.Stored.Items).Size);
    }

    [Fact]
    public async Task Another_kind_of_file_is_refused()
    {
        var (handler, _, _) = Build(null);

        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(Upload("gastro.htm")));
    }

    [Fact]
    public async Task A_page_beyond_the_limit_is_refused()
    {
        var (handler, _, _) = Build(null);

        var command = new UploadLedMedium.Command("Gastro", "gastro.html", UploadLedMedium.MaxHtmlBytes + 1, new MemoryStream());

        await Assert.ThrowsAsync<DomainException>(() => handler.HandleAsync(command));
    }
}
