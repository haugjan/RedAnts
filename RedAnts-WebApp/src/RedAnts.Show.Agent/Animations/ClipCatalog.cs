using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Deck;
using RedAnts.Show.Agent.Led;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipCatalog(PayloadStore payload, RosterPictures pictures)
{
    static readonly Lazy<string> TemplateVersion = new(ReadTemplateVersion);

    public IReadOnlyList<ClipJob> All()
    {
        var game = payload.Game;
        var own = game.OwnSide(payload.Hall.TeamId);
        var jobs = new List<ClipJob>();
        foreach (var side in new[] { "home", "away" })
        {
            var team = game.Side(side);
            var home = side == own;
            foreach (var player in team.Players.Where(p => p.Number > 0))
                foreach (var (clip, penalty) in ClipKinds.For(home, team.Goalies.Count == 0 || team.Goalies.Contains(player.Number)))
                    jobs.Add(Job(side, home, team, player, clip, penalty));
            if (team.Players.Count > 0)
                foreach (var clip in ClipKinds.ForTeam(home))
                    jobs.Add(TeamJob(side, home, team, clip));
        }
        return jobs;
    }

    public ClipJob? For(string side, Player player, string occasion, string penalty)
    {
        if (player.Number <= 0) return null;
        var game = payload.Game;
        var home = side.Equals(game.OwnSide(payload.Hall.TeamId), StringComparison.OrdinalIgnoreCase);
        if (ClipKinds.Of(occasion, home, penalty) is not { } kind) return null;
        return Job(side, home, game.Side(side), player, kind.Clip, kind.Penalty);
    }

    // A clip of the whole team, such as the opponent's own goal: no player, the club's logo instead of a photo.
    public ClipJob? ForTeam(string side, string occasion)
    {
        var game = payload.Game;
        var home = side.Equals(game.OwnSide(payload.Hall.TeamId), StringComparison.OrdinalIgnoreCase);
        if (ClipKinds.Of(occasion, home, "") is not { } kind || !ClipKinds.ForTeam(home).Contains(kind.Clip)) return null;
        return TeamJob(side, home, game.Side(side), kind.Clip);
    }

    ClipJob TeamJob(string side, bool home, GameTeam team, string clip)
    {
        var logo = ClubIcon(team, home);
        var job = new ClipJob("", clip, "", side, 0, "", team.ShortName.Length > 0 ? team.ShortName : team.LongName, logo, [], team.LongName, home ? null : logo);
        return job with { Key = KeyOf(job) };
    }

    ClipJob Job(string side, bool home, GameTeam team, Player player, string clip, string penalty)
    {
        var match = RosterLookup.Find(payload.Current.Roster, team, player, home);
        var rostered = match?.Player;
        var (first, last) = rostered is { } r ? (r.FirstName, r.LastName) : Split(player.Name);
        var sponsors = home && rostered is { } sponsored
            ? sponsored.Sponsors.Select(File).OfType<string>().Take(3).ToList()
            : [];
        var club = match?.Club.Name is { Length: > 0 } name ? name : team.LongName;
        var logo = File(match?.Club.Logo) ?? ClubIcon(team, home);
        var photo = File(rostered?.Portrait) ?? (home ? logo : null);
        var job = new ClipJob("", clip, penalty, side, player.Number, first, last, photo, sponsors, club, home ? null : logo);
        return job with { Key = KeyOf(job) };
    }

    string? File(string? url) => pictures.LocalPath(url) is { } path ? Path.GetFileName(path) : null;

    public const string HomeIcon = "team-redants.png";

    static string? ClubIcon(GameTeam team, bool home)
    {
        var icon = home ? HomeIcon : GuestTeams.EventOf(team) is { } guest ? GuestTeams.IconOf(guest) + ".png" : null;
        return icon is not null && System.IO.File.Exists(Path.Combine(DeckIcons.Dir, icon)) ? icon : null;
    }

    static (string First, string Last) Split(string name)
    {
        var trimmed = name.Trim();
        var space = trimmed.IndexOf(' ');
        return space < 1 ? ("", trimmed) : (trimmed[..space], trimmed[(space + 1)..].Trim());
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Contents = new();

    static string? ContentOf(string? name)
    {
        if (name is null) return null;
        var file = new FileInfo(Path.Combine(RosterPictures.Folder, name));
        if (!file.Exists) return name;
        return Contents.GetOrAdd($"{file.FullName}|{file.Length}|{file.LastWriteTimeUtc.Ticks}",
            _ => Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(file.FullName)))[..24]);
    }

    static string KeyOf(ClipJob job)
    {
        var content = job with
        {
            Key = "",
            Photo = ContentOf(job.Photo),
            Sponsors = job.Sponsors.Select(ContentOf).OfType<string>().ToList(),
            Logo = ContentOf(job.Logo),
        };
        var text = TemplateVersion.Value + $"{ClipRenderer.Width}x{ClipRenderer.Height}@{ClipRenderer.MinimumLength}" + JsonSerializer.Serialize(content);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return $"{job.Clip}-{job.Penalty}-{job.Number}-{Convert.ToHexString(hash)[..16]}".Replace("--", "-").ToLowerInvariant();
    }

    static readonly string[] TemplateTypes = [".html", ".js", ".css"];

    static string ReadTemplateVersion()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "wwwroot", "animation");
        return Directory.Exists(folder) ? TemplateVersionOf(folder) : AgentConfig.Version;
    }

    public static string TemplateVersionOf(string folder)
    {
        var text = new StringBuilder();
        foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                     .Where(file => TemplateTypes.Contains(Path.GetExtension(file).ToLowerInvariant()))
                     .Order(StringComparer.Ordinal))
            text.Append(Path.GetFileName(file)).Append('\n').Append(System.IO.File.ReadAllText(file).Replace("\r\n", "\n")).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16];
    }
}
