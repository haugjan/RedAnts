using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.LedMedia;

public static class UploadLedMedium
{
    public const long MaxPictureBytes = 30L * 1024 * 1024;
    public const long MaxClipBytes = 2L * 1024 * 1024 * 1024;
    public const long MaxHtmlBytes = 8L * 1024 * 1024;

    public static long MaxBytesOf(string kind) => kind switch
    {
        LedMediaKinds.Clip => MaxClipBytes,
        LedMediaKinds.Html => MaxHtmlBytes,
        _ => MaxPictureBytes,
    };

    public sealed record Command(string Name, string FileName, long Size, Stream Content);

    public sealed class Handler(ILedMediaRepository media, ILedMediaFiles files, IAgentPush push)
    {
        public async Task<LedMedium> HandleAsync(Command command)
        {
            var kind = LedMediaKinds.Of(command.FileName)
                ?? throw new DomainException($"«{command.FileName}» geht nicht. Erlaubt sind Bilder ({string.Join(", ", LedMediaKinds.PictureExtensions)}), Clips ({string.Join(", ", LedMediaKinds.ClipExtensions)}) und eigenständige Seiten ({string.Join(", ", LedMediaKinds.HtmlExtensions)}).");
            var max = MaxBytesOf(kind);
            if (command.Size > max)
                throw new DomainException($"«{command.FileName}» ist grösser als {Limit(max)}.");

            await using var spool = Spool(command.FileName);
            await command.Content.CopyToAsync(spool);

            // A page carries no pixels to measure; the agent renders it at the wall's own size.
            if (kind != LedMediaKinds.Html)
            {
                spool.Position = 0;
                var size = files.SizeOf(spool)
                    ?? throw new DomainException($"Bei «{command.FileName}» lässt sich die Grösse nicht lesen. Ist es ein {(kind == LedMediaKinds.Clip ? "MP4-Clip" : "PNG oder JPG")}?");
                if (!LedFormat.Fits(size.Width, size.Height))
                    throw new DomainException($"«{command.FileName}» ist {size.Width}×{size.Height}. Die Wand nimmt {LedFormat.Label} oder {LedFormat.WideLabel}; alles andere müsste sie verzerren.");
            }

            spool.Position = 0;
            var key = await files.ImportAsync(Path.GetFileName(command.FileName), spool);
            var library = await media.GetAsync();
            var name = string.IsNullOrWhiteSpace(command.Name) ? Path.GetFileNameWithoutExtension(command.FileName) : command.Name.Trim();
            var medium = new LedMedium(library.NewId(name), name, kind, key).Validated();
            await media.SaveAsync(library with { Items = library.Items.Append(medium).ToList() });
            await push.AllAsync();
            return medium;
        }

        public static string Limit(long bytes) =>
            bytes >= 1024L * 1024 * 1024 ? $"{bytes / (1024L * 1024 * 1024)} GB" : $"{bytes / (1024 * 1024)} MB";

        private static FileStream Spool(string fileName) => new(
            Path.Combine(Path.GetTempPath(), "led-" + Guid.NewGuid().ToString("N") + Path.GetExtension(fileName)),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 16, FileOptions.DeleteOnClose);
    }
}
