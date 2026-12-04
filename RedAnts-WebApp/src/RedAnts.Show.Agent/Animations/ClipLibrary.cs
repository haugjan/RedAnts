using System.Collections.Concurrent;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipLibrary
{
    readonly ConcurrentDictionary<string, ClipJob> _jobs = new();

    public static string Folder => Path.Combine(AgentConfig.DataDir, "clips");

    public string PathOf(ClipJob job) => Path.Combine(Folder, job.Key + ".mp4");

    public string StillPathOf(ClipJob job) => Path.Combine(Folder, job.Key + ".png");

    public bool Has(ClipJob job) => File.Exists(PathOf(job));

    public void Announce(ClipJob job) => _jobs[job.Key] = job;

    public ClipJob? Job(string key) => _jobs.TryGetValue(key, out var job) ? job : null;

    public void Clear()
    {
        if (!Directory.Exists(Folder)) return;
        foreach (var file in Directory.GetFiles(Folder, "*.mp4").Concat(Directory.GetFiles(Folder, "*.png")))
        {
            try { File.Delete(file); }
            catch (IOException) { }
        }
    }
}
