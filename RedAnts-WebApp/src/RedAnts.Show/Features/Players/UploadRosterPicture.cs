namespace RedAnts.Show.Features.Players;

public static class UploadRosterPicture
{
    public const long MaxBytes = 20 * 1024 * 1024;

    public static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".webp", ".svg", ".gif"];

    public sealed record Command(string ClubName, string FileName, long Size, Stream Content);

    public sealed class Handler(IRosterMedia media)
    {
        public Task<string> HandleAsync(Command command)
        {
            var extension = Path.GetExtension(command.FileName).ToLowerInvariant();
            if (!Extensions.Contains(extension))
                throw new DomainException($"«{command.FileName}» ist kein Bild. Erlaubt sind {string.Join(", ", Extensions)}.");
            if (command.Size > MaxBytes)
                throw new DomainException($"«{command.FileName}» ist grösser als {MaxBytes / 1024 / 1024} MB.");
            return media.ImportAsync(command.ClubName, Path.GetFileName(command.FileName), command.Content);
        }
    }
}