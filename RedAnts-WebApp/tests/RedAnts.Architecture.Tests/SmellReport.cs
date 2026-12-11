using Xunit;
using Xunit.Abstractions;

namespace RedAnts.Architecture.Tests;

public class SmellReport(ITestOutputHelper output)
{
    private const int LongFile = 300;
    private const int ManyUsings = 14;
    private const int ManyInjections = 7;
    private const int CapabilityFiles = 25;

    private static readonly Dictionary<string, string> LongFiles = RedAntsArchitecture.ReadBaseline("smell-baseline.txt");
    private static readonly Dictionary<string, string> Capabilities = RedAntsArchitecture.ReadBaseline("capability-sizes.txt");

    [Fact]
    public void Report_large_files_many_usings_and_wide_dependencies()
    {
        var findings = SourceFiles()
            .Select(Inspect)
            .Where(s => s.Smells.Count > 0)
            .OrderByDescending(s => s.Lines)
            .ToList();

        output.WriteLine($"{findings.Count} files with smells (informational, never fails):");
        foreach (var s in findings)
            output.WriteLine($"  {s.Path}: {string.Join(", ", s.Smells)}");
    }

    [Fact]
    public void Long_files_only_shrink()
    {
        var offenders = new List<string>();
        foreach (var smell in SourceFiles().Select(Inspect).Where(s => s.Lines > LongFile))
        {
            if (!LongFiles.TryGetValue(smell.Path, out var allowed))
                offenders.Add($"{smell.Path} is new above {LongFile} lines ({smell.Lines})");
            else if (smell.Lines > int.Parse(allowed))
                offenders.Add($"{smell.Path} grew from {allowed} to {smell.Lines} lines");
        }
        Assert.True(offenders.Count == 0,
            $"A file above {LongFile} lines is listed in smell-baseline.txt with the size it may not exceed; the list is a ratchet that only shrinks. "
            + "Split the file, or raise its line in the baseline together with the reason in the commit message:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void Capabilities_do_not_grow_past_the_split_threshold()
    {
        var offenders = new List<string>();
        foreach (var (capability, files) in CapabilitySizes().Where(c => c.Files > CapabilityFiles))
        {
            if (!Capabilities.TryGetValue(capability, out var allowed))
                offenders.Add($"{capability} is new above {CapabilityFiles} files ({files})");
            else if (files > int.Parse(allowed))
                offenders.Add($"{capability} grew from {allowed} to {files} files");
        }
        Assert.True(offenders.Count == 0,
            $"A capability folder above {CapabilityFiles} files is split into sub-features; the ones that are still above the threshold are listed in capability-sizes.txt "
            + "with the count they may not exceed:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void Size_baselines_are_current()
    {
        var longFiles = SourceFiles().Select(Inspect).Where(s => s.Lines > LongFile).ToDictionary(s => s.Path, s => s.Lines);
        var capabilities = CapabilitySizes().Where(c => c.Files > CapabilityFiles).ToDictionary(c => c.Capability, c => c.Files);
        var stale = LongFiles.Keys.Where(p => !longFiles.ContainsKey(p)).Select(p => $"smell-baseline.txt: {p}")
            .Concat(Capabilities.Keys.Where(c => !capabilities.ContainsKey(c)).Select(c => $"capability-sizes.txt: {c}"))
            .Order()
            .ToList();
        Assert.True(stale.Count == 0,
            "Remove entries whose file or capability is gone or now below the threshold; the baselines only ever shrink:\n" + string.Join("\n", stale));
    }

    private static IEnumerable<string> SourceFiles()
    {
        var src = Path.Combine(RedAntsArchitecture.RepoRoot(), "src");
        return Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".razor") || f.EndsWith(".cshtml"))
            .Where(f => !RedAntsArchitecture.IsBuildOutput(f));
    }

    private static IEnumerable<(string Capability, int Files)> CapabilitySizes()
    {
        var src = Path.Combine(RedAntsArchitecture.RepoRoot(), "src");
        foreach (var module in new[] { "RedAnts.Ticketing", "RedAnts.Show" })
        {
            var features = Path.Combine(src, module, "Features");
            if (!Directory.Exists(features)) continue;
            foreach (var capability in Directory.EnumerateDirectories(features).Order(StringComparer.Ordinal))
                yield return ($"{module}/{Path.GetFileName(capability)}", Directory.EnumerateFiles(capability, "*.*", SearchOption.AllDirectories).Count());
        }
    }

    private static FileSmells Inspect(string path)
    {
        var lines = File.ReadAllLines(path);
        var usings = lines.Count(l => l.StartsWith("using ") || l.StartsWith("@using "));
        var injections = lines.Count(l => l.TrimStart().StartsWith("@inject "));
        var smells = new List<string>();
        if (lines.Length > LongFile) smells.Add($"{lines.Length} lines");
        if (usings > ManyUsings) smells.Add($"{usings} usings");
        if (injections > ManyInjections) smells.Add($"{injections} injections");
        var relative = Path.GetRelativePath(RedAntsArchitecture.RepoRoot(), path).Replace(Path.DirectorySeparatorChar, '/');
        return new FileSmells(relative, lines.Length, smells);
    }

    private sealed record FileSmells(string Path, int Lines, List<string> Smells);
}
