using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;

namespace RedAnts.Show.Features.LedMedia;

public static class UploadLedMedium
{
    public const long MaxPictureBytes = 30L * 1024 * 1024;
    public const long MaxClipBytes = 300L * 1024 * 1024;

    public sealed record Command(string Name, string FileName, long Size, Stream Content);

    public sealed class Handler(ILedMediaRepository media, ILedMediaFiles files, AgentSync sync)
    {
        public async Task<LedMedium> HandleAsync(Command command)
        {
            var kind = LedMediaKinds.Of(command.FileName)
                ?? throw new DomainException($"«{command.FileName}» geht nicht. Erlaubt sind Bilder ({string.Join(", ", LedMediaKinds.PictureExtensions)}) und Clips ({string.Join(", ", LedMediaKinds.ClipExtensions)}).");
            var max = kind == LedMediaKinds.Clip ? MaxClipBytes : MaxPictureBytes;
            if (command.Size > max)
                throw new DomainException($"«{command.FileName}» ist grösser als {max / 1024 / 1024} MB.");

            using var buffer = new MemoryStream();
            await command.Content.CopyToAsync(buffer);
            buffer.Position = 0;
            var size = files.SizeOf(buffer)
                ?? throw new DomainException($"Bei «{command.FileName}» lässt sich die Grösse nicht lesen. Ist es ein {(kind == LedMediaKinds.Clip ? "MP4-Clip" : "PNG oder JPG")}?");
            if (size != (LedFormat.Width, LedFormat.Height))
                throw new DomainException($"«{command.FileName}» ist {size.Width}×{size.Height}, die LED-Wand braucht genau {LedFormat.Label}.");

            buffer.Position = 0;
            var key = await files.ImportAsync(Path.GetFileName(command.FileName), buffer);
            var library = await media.GetAsync();
            var name = string.IsNullOrWhiteSpace(command.Name) ? Path.GetFileNameWithoutExtension(command.FileName) : command.Name.Trim();
            var medium = new LedMedium(library.NewId(name), name, kind, key).Validated();
            await media.SaveAsync(library with { Items = library.Items.Append(medium).ToList() });
            await sync.PushAllAsync();
            return medium;
        }
    }
}
