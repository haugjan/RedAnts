namespace RedAnts.Show.Features.Setup;

public static class UploadLedPreview
{
    public const long MaxBytes = 120 * 1024 * 1024;

    public static readonly string[] Pictures = [".png", ".jpg", ".jpeg", ".webp", ".gif"];

    public static readonly string[] Videos = [".mp4", ".webm"];

    public static bool IsVideo(string fileOrUrl) =>
        Videos.Contains(Path.GetExtension(fileOrUrl.Split('?')[0]).ToLowerInvariant());

    public sealed record Command(string FileName, long Size, Stream Content);

    public sealed class Handler(ILedPreviews previews)
    {
        public Task<string> HandleAsync(Command command)
        {
            var extension = Path.GetExtension(command.FileName).ToLowerInvariant();
            if (!Pictures.Contains(extension) && !Videos.Contains(extension))
                throw new DomainException($"«{command.FileName}» ist weder Bild noch Video. Erlaubt sind {string.Join(", ", Pictures.Concat(Videos))}.");
            if (command.Size > MaxBytes)
                throw new DomainException($"«{command.FileName}» ist grösser als {MaxBytes / 1024 / 1024} MB.");
            return previews.ImportAsync(Path.GetFileName(command.FileName), command.Content);
        }
    }
}
