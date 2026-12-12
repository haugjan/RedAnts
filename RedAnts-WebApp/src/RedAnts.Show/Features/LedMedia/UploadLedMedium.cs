using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.LedMedia;

public static class UploadLedMedium
{
    public const long MaxPictureBytes = 30L * 1024 * 1024;
    public const long MaxClipBytes = 2L * 1024 * 1024 * 1024;

    public sealed record Command(string Name, string FileName, long Size, Stream Content);

    public sealed class Handler(ILedMediaRepository media, ILedMediaFiles files, IAgentPush push)
    {
        public async Task<LedMedium> HandleAsync(Command command)
        {
            var kind = LedMediaKinds.Of(command.FileName)
                ?? throw new DomainException($"«{command.FileName}» geht nicht. Erlaubt sind Bilder ({string.Join(", ", LedMediaKinds.PictureExtensions)}) und Clips ({string.Join(", ", LedMediaKinds.ClipExtensions)}).");
            var max = kind == LedMediaKinds.Clip ? MaxClipBytes : MaxPictureBytes;
            if (command.Size > max)
                throw new DomainException($"«{command.FileName}» ist grösser als {Limit(max)}.");

            await using var spool = Spool(command.FileName);
            await command.Content.CopyToAsync(spool);
            spool.Position = 0;
            var size = files.SizeOf(spool)
                ?? throw new DomainException($"Bei «{command.FileName}» lässt sich die Grösse nicht lesen. Ist es ein {(kind == LedMediaKinds.Clip ? "MP4-Clip" : "PNG oder JPG")}?");
            if (size != (LedFormat.Width, LedFormat.Height))
                throw new DomainException($"«{command.FileName}» ist {size.Width}×{size.Height}, die LED-Wand braucht genau {LedFormat.Label}.");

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
