using System.Collections.Concurrent;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipLibrary
{
    readonly ConcurrentDictionary<string, ClipJob> _jobs = new();

    public static string Folder => Path.Combine(AgentConfig.DataDir, "clips");

    public string PathOf(ClipJob job) => Path.Combine(Folder, job.Key + ".mp4");

    public string StillPathOf(ClipJob job) => Path.Combine(Folder, job.Key + ".png");

    // Ein Clip, der da ist, wird gespielt. Die Notiz daneben sagt, welche Playlist die Halle
    // dazu öffnet; fehlt sie, weil ein früherer Agent den Clip gerendert hat, gilt die Annahme
    // aus `ShapeOf`. Den Clip deswegen für fehlend zu halten hiesse, statt der Animation ein
    // Standbild zu zeigen, und das wäre der schlechtere Tausch.
    public bool Has(ClipJob job) => File.Exists(PathOf(job));

    public bool Noted(ClipJob job) => File.Exists(ShapePathOf(PathOf(job)));

    public void Announce(ClipJob job) => _jobs[job.Key] = job;

    // Was der Clip ueber sich sagt, bleibt neben ihm liegen: ob die Bande darin steckt und ob
    // das Scoreboard eingeblendet bleibt. Daran haengt, welche Playlist die Halle oeffnet, und
    // gefragt wird spaeter, wenn die Animation laengst gerendert ist.
    public string ShapePathOf(string clipPath) => Path.ChangeExtension(clipPath, ".json");

    public void Note(string clipPath, bool band, bool scoreboard)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(ShapePathOf(clipPath),
                $"{{\"band\":{(band ? "true" : "false")},\"scoreboard\":{(scoreboard ? "true" : "false")}}}");
        }
        catch (IOException) { }
    }

    public (bool Band, bool Scoreboard) ShapeOf(ClipJob job)
    {
        try
        {
            var file = ShapePathOf(PathOf(job));
            if (!File.Exists(file)) return (true, true);
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
            var root = doc.RootElement;
            return (!root.TryGetProperty("band", out var b) || b.ValueKind != System.Text.Json.JsonValueKind.False,
                    !root.TryGetProperty("scoreboard", out var s) || s.ValueKind != System.Text.Json.JsonValueKind.False);
        }
        catch (Exception) { return (true, true); }
    }

    public ClipJob? Job(string key) => _jobs.TryGetValue(key, out var job) ? job : null;

    public void Clear()
    {
        if (!Directory.Exists(Folder)) return;
        foreach (var file in Directory.GetFiles(Folder, "*.mp4").Concat(Directory.GetFiles(Folder, "*.png")).Concat(Directory.GetFiles(Folder, "*.json")))
        {
            try { File.Delete(file); }
            catch (IOException) { }
        }
    }
}
