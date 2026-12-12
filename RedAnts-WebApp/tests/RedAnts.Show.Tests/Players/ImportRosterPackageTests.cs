using System.IO.Compression;
using System.Text;
using RedAnts.Domain;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Players;
using Xunit;

namespace RedAnts.Show.Tests.Players;

public class ImportRosterPackageTests
{
    private sealed class Rosters(Roster start) : IRosterRepository
    {
        public Roster Saved { get; private set; } = start;

        public Task<Roster> GetAsync() => Task.FromResult(Saved);

        public Task<Roster> SaveAsync(Roster roster)
        {
            Saved = roster;
            return Task.FromResult(roster);
        }
    }

    private sealed class Media : IRosterMedia
    {
        public List<(string Club, string File)> Imports { get; } = [];

        public Task<string> ImportAsync(string clubName, string fileName, Stream content)
        {
            Imports.Add((clubName, fileName));
            return Task.FromResult($"key-{Imports.Count}");
        }

        public Task<IReadOnlyDictionary<string, string>> UrlsAsync(IReadOnlyCollection<string> keys) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
    }

    private static MemoryStream Zip(string manifest, params string[] files)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open(), Encoding.UTF8))
                writer.Write(manifest);
            foreach (var file in files)
                using (var entry = archive.CreateEntry(file).Open())
                    entry.Write([1, 2, 3]);
        }
        stream.Position = 0;
        return stream;
    }

    private const string Manifest = """
        { "clubs": [ { "name": "Red Ants", "isHome": true, "logo": "logo.png", "players": [
            { "firstName": "Zoe", "lastName": "Kläy", "team": "L-UPL", "number": "17", "portrait": "portraits/zoe.png", "sponsors": [ "sponsors/osp.png", "sponsors/escape.png" ] },
            { "firstName": "Lea", "lastName": "Suter", "team": "L-UPL", "sponsors": [ "sponsors/osp.png" ] },
            { "firstName": "Mia", "lastName": "Muster", "portrait": "portraits/fehlt.png" } ] } ] }
        """;

    private static async Task<(ImportRosterPackage.Result Result, Rosters Rosters, Media Media)> Import(Roster start)
    {
        var rosters = new Rosters(start);
        var media = new Media();
        using var zip = Zip(Manifest, "logo.png", "portraits/zoe.png", "sponsors/osp.png", "sponsors/escape.png");
        var result = await new ImportRosterPackage.Handler(rosters, media).HandleAsync(new ImportRosterPackage.Command("kader.zip", zip.Length, zip));
        return (result, rosters, media);
    }

    [Fact]
    public async Task A_new_club_arrives_with_its_players_and_each_picture_is_imported_once()
    {
        var (result, rosters, media) = await Import(Roster.Empty);

        var club = Assert.Single(rosters.Saved.Teams);
        Assert.True(club.IsHome);
        Assert.Equal(3, club.Members.Count);
        Assert.Equal(4, media.Imports.Count);
        Assert.All(media.Imports, import => Assert.Equal("Red Ants", import.Club));
        Assert.Equal(club.Members[0].SponsorLogos[0], club.Members[1].SponsorLogos[0]);
        Assert.Equal(("L-UPL", "17"), (club.Members[0].Team, club.Members[0].Number));
        Assert.Equal((3, 0, 4), (result.Added, result.Updated, result.Pictures));
        Assert.Equal(["portraits/fehlt.png"], result.Missing);
    }

    [Fact]
    public async Task A_known_player_is_updated_by_name_and_keeps_what_the_package_leaves_out()
    {
        var known = new RosterPlayer("p1", "Zoé", "Kläy", null, "1222015", "old-portrait", ["old-sponsor"]);
        var start = new Roster([new RosterClub("c1", "red ants", "old-logo", false, [known])]);

        var (result, rosters, _) = await Import(start);

        var club = Assert.Single(rosters.Saved.Teams);
        var zoe = club.Members.Single(player => player.LastName == "Kläy");
        Assert.Equal("c1", club.Id);
        Assert.Equal("p1", zoe.Id);
        Assert.Equal("1222015", zoe.SwissUnihockeyId);
        Assert.NotEqual("old-portrait", zoe.Portrait);
        Assert.Equal(2, zoe.SponsorLogos.Count);
        Assert.Equal((2, 1), (result.Added, result.Updated));
    }

    [Fact]
    public async Task A_package_without_a_manifest_is_refused()
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            archive.CreateEntry("logo.png");
        stream.Position = 0;

        await Assert.ThrowsAsync<DomainException>(() =>
            new ImportRosterPackage.Handler(new Rosters(Roster.Empty), new Media()).HandleAsync(new ImportRosterPackage.Command("kader.zip", stream.Length, stream)));
    }

    [Fact]
    public void The_name_key_ignores_accents_case_spaces_and_hyphens() =>
        Assert.Equal(Roster.NameKey("Esther", "Juul-Thomsen"), Roster.NameKey("esther", "Juul Thomsen"));

    [Fact]
    public async Task An_import_keeps_the_version_of_the_stored_roster()
    {
        var (_, rosters, _) = await Import(Roster.Empty with { Version = 4 });

        Assert.Equal(4, rosters.Saved.Version);
    }
}
