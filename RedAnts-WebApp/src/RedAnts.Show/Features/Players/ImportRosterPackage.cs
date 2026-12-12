using System.IO.Compression;
using System.Text.Json;
using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Players;

public static class ImportRosterPackage
{
    public const long MaxBytes = 300L * 1024 * 1024;
    public const string ManifestName = "manifest.json";

    public sealed record Command(string FileName, long Size, Stream Content);

    public sealed record Result(int Clubs, int Added, int Updated, int Pictures, IReadOnlyList<string> Missing);

    public sealed record Package(IReadOnlyList<PackageClub>? Clubs = null);

    public sealed record PackageClub(string Name, bool IsHome = false, string? Logo = null, IReadOnlyList<PackagePlayer>? Players = null);

    public sealed record PackagePlayer(
        string FirstName,
        string LastName,
        string? Team = null,
        string? Number = null,
        string? SwissUnihockeyId = null,
        string? Portrait = null,
        IReadOnlyList<string>? Sponsors = null);

    public sealed class Handler(IRosterRepository rosters, IRosterMedia media)
    {
        public async Task<Result> HandleAsync(Command command)
        {
            if (!command.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                throw new DomainException($"«{command.FileName}» ist kein ZIP-Paket.");
            if (command.Size > MaxBytes)
                throw new DomainException($"Das Paket ist grösser als {MaxBytes / 1024 / 1024} MB.");

            using var buffer = new MemoryStream();
            await command.Content.CopyToAsync(buffer);
            buffer.Position = 0;
            using var archive = new ZipArchive(buffer, ZipArchiveMode.Read);

            var package = Read(archive);
            var stored = await rosters.GetAsync();
            var clubs = stored.Teams.ToList();
            var imported = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var missing = new List<string>();
            int added = 0, updated = 0;

            async Task<string?> PictureAsync(string clubName, string? path)
            {
                if (string.IsNullOrWhiteSpace(path)) return null;
                var name = path.Replace('\\', '/').TrimStart('/');
                if (imported.TryGetValue(name, out var known)) return known;
                if (archive.Entries.FirstOrDefault(entry => string.Equals(entry.FullName.Replace('\\', '/'), name, StringComparison.OrdinalIgnoreCase)) is not { } file)
                {
                    missing.Add(name);
                    return null;
                }
                await using var stream = file.Open();
                var key = await media.ImportAsync(clubName, file.Name, stream);
                imported[name] = key;
                return key;
            }

            foreach (var entry in package.Clubs ?? [])
            {
                if (string.IsNullOrWhiteSpace(entry.Name)) throw new DomainException("Ein Verein im Paket hat keinen Namen.");
                var index = clubs.FindIndex(club => string.Equals(club.Name, entry.Name.Trim(), StringComparison.OrdinalIgnoreCase));
                var club = index >= 0 ? clubs[index] : new RosterClub(Roster.NewId(), entry.Name.Trim());
                var members = club.Members.ToList();

                foreach (var player in entry.Players ?? [])
                {
                    var key = Roster.NameKey(player.FirstName, player.LastName);
                    var at = members.FindIndex(member => Roster.NameKey(member.FirstName, member.LastName) == key);
                    var old = at >= 0 ? members[at] : null;
                    var sponsors = old?.SponsorLogos.ToList() ?? [];
                    if (player.Sponsors is not null)
                    {
                        sponsors = [];
                        foreach (var logo in player.Sponsors.Take(RosterPlayer.MaxSponsors))
                            if (await PictureAsync(club.Name, logo) is { } sponsor) sponsors.Add(sponsor);
                    }
                    var next = new RosterPlayer(
                        old?.Id ?? Roster.NewId(),
                        player.FirstName,
                        player.LastName,
                        player.Number ?? old?.Number,
                        player.SwissUnihockeyId ?? old?.SwissUnihockeyId,
                        await PictureAsync(club.Name, player.Portrait) ?? old?.Portrait,
                        sponsors,
                        player.Team ?? old?.Team);
                    if (old is null) { members.Add(next); added++; }
                    else { members[at] = next; updated++; }
                }

                club = club with
                {
                    Logo = await PictureAsync(club.Name, entry.Logo) ?? club.Logo,
                    IsHome = entry.IsHome || club.IsHome,
                    Players = members,
                };
                if (index >= 0) clubs[index] = club;
                else clubs.Add(club);
                if (club.IsHome)
                    clubs = clubs.Select(other => other.Id == club.Id ? other : other with { IsHome = false }).ToList();
            }

            var roster = (stored with { Clubs = clubs }).Validated();
            await rosters.SaveAsync(roster);
            return new Result(package.Clubs?.Count ?? 0, added, updated, imported.Count, missing);
        }

        private static Package Read(ZipArchive archive)
        {
            var manifest = archive.Entries.FirstOrDefault(entry => string.Equals(entry.Name, ManifestName, StringComparison.OrdinalIgnoreCase))
                ?? throw new DomainException($"Im Paket fehlt die Datei {ManifestName}.");
            using var stream = manifest.Open();
            try
            {
                return JsonSerializer.Deserialize<Package>(stream, ShowJson.Options)
                    ?? throw new DomainException($"{ManifestName} ist leer.");
            }
            catch (JsonException ex)
            {
                throw new DomainException($"{ManifestName} ist nicht lesbar: {ex.Message}");
            }
        }
    }
}
