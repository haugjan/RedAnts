using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using Xunit;

namespace RedAnts.Architecture.Tests;

public class HygieneRules
{
    private static readonly string[] Projects = ["RedAnts.Ticketing", "RedAnts.Show", "RedAnts.Host", "RedAnts.Kernel"];

    private static readonly Dictionary<string, string> Exceptions = RedAntsArchitecture.ReadBaseline("hygiene-exceptions.txt");

    private static readonly (string Name, Regex Pattern, string Why)[] SourcePatterns =
    [
        ("async-void", new Regex(@"\basync\s+void\b", RegexOptions.Compiled),
            "an async void method drops its exception and nobody can await it; return a Task and let the caller observe it"),
        ("task-run", new Regex(@"\bTask\.Run\(", RegexOptions.Compiled),
            "Task.Run inside a web request hides a blocking call or a missing async API"),
        ("new-httpclient", new Regex(@"\bnew\s+HttpClient\(", RegexOptions.Compiled),
            "HttpClient comes from IHttpClientFactory in the web modules"),
        ("console", new Regex(@"\bConsole\.(Write|WriteLine|Out|Error)\b", RegexOptions.Compiled),
            "the web modules log through ILogger, never the console"),
    ];

    private static readonly string[] BlockingTypes =
    [
        "System.Threading.Tasks.Task", "System.Threading.Tasks.ValueTask",
        "System.Runtime.CompilerServices.TaskAwaiter", "System.Runtime.CompilerServices.ValueTaskAwaiter",
        "System.Runtime.CompilerServices.ConfiguredTaskAwaitable", "System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable",
    ];

    private static readonly string[] BlockingMembers = ["get_Result", "GetResult", "Wait", "WaitAll", "WaitAny"];

    [Fact]
    public void The_web_modules_keep_their_async_and_logging_hygiene()
    {
        var offenders = SourceFindings()
            .Where(f => !Exceptions.ContainsKey(f.Key))
            .Select(f => $"{f.Key} ({f.Line}): {f.Text}")
            .Order()
            .ToList();
        Assert.True(offenders.Count == 0,
            string.Join("\n", SourcePatterns.Select(p => $"{p.Name}: {p.Why}"))
            + "\nA justified exception goes to hygiene-exceptions.txt as <Project>/<path>:<pattern> with its reason:\n"
            + string.Join("\n", offenders));
    }

    [Fact]
    public void Nobody_blocks_on_a_task()
    {
        var offenders = BlockingCalls()
            .Distinct()
            .Where(key => !Exceptions.ContainsKey(key))
            .Order()
            .ToList();
        Assert.True(offenders.Count == 0,
            "Task.Result, Wait() and GetAwaiter().GetResult() block a thread and deadlock under a synchronisation context; await the task instead:\n"
            + string.Join("\n", offenders));
    }

    [Fact]
    public void No_type_keeps_mutable_static_state()
    {
        var offenders = new[] { RedAntsArchitecture.Kernel, RedAntsArchitecture.Ticketing, RedAntsArchitecture.Show, RedAntsArchitecture.Host }
            .SelectMany(RedAntsArchitecture.ReflectedTypes)
            .Where(t => !t.Name.StartsWith('<') && t.GetCustomAttribute<CompilerGeneratedAttribute>() is null)
            .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(f => !f.IsInitOnly && !f.IsLiteral)
            .Select(f => $"{f.DeclaringType!.FullName}.{Unmangle(f.Name)}")
            .Distinct()
            .Where(key => !Exceptions.ContainsKey(key))
            .Order()
            .ToList();
        Assert.True(offenders.Count == 0,
            "A mutable static is process-wide state that every request, circuit and slot instance shares and no test can reset; "
            + "hold it in a registered singleton or make it readonly:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void Hygiene_exceptions_only_list_findings_that_still_exist()
    {
        var current = SourceFindings().Select(f => f.Key)
            .Concat(BlockingCalls())
            .Concat(new[] { RedAntsArchitecture.Kernel, RedAntsArchitecture.Ticketing, RedAntsArchitecture.Show, RedAntsArchitecture.Host }
                .SelectMany(RedAntsArchitecture.ReflectedTypes)
                .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(f => !f.IsInitOnly && !f.IsLiteral)
                .Select(f => $"{f.DeclaringType!.FullName}.{Unmangle(f.Name)}"))
            .ToHashSet();
        var stale = Exceptions.Keys.Where(k => !current.Contains(k)).Order().ToList();
        Assert.True(stale.Count == 0, "Remove findings that no longer exist from hygiene-exceptions.txt:\n" + string.Join("\n", stale));
    }

    private static IEnumerable<string> BlockingCalls() =>
        RedAntsArchitecture.OwnTypes
            .SelectMany(t => t.Dependencies.OfType<MethodCallDependency>().Select(d => (Type: t, Target: d.TargetMember)))
            .Where(x => Blocks(x.Target))
            .Select(x => $"{x.Type.FullName}:{x.Target.DeclaringType.Name}.{x.Target.Name}");

    private static bool Blocks(IMember member) =>
        BlockingMembers.Contains(member.Name)
        && BlockingTypes.Any(type => member.DeclaringType.FullName == type || member.DeclaringType.FullName.StartsWith(type + "`", StringComparison.Ordinal));

    private static string Unmangle(string field) =>
        field.StartsWith('<') && field.Contains(">k__BackingField") ? field[1..field.IndexOf('>')] : field;

    private static IEnumerable<SourceFinding> SourceFindings()
    {
        foreach (var project in Projects)
        {
            var directory = Path.Combine(RedAntsArchitecture.RepoRoot(), "src", project);
            foreach (var file in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
            {
                if (RedAntsArchitecture.IsBuildOutput(file)) continue;
                if (!file.EndsWith(".cs") && !file.EndsWith(".razor") && !file.EndsWith(".cshtml")) continue;
                var relative = Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '/');
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                    foreach (var (name, pattern, _) in SourcePatterns)
                        if (pattern.IsMatch(lines[i]))
                            yield return new SourceFinding($"{project}/{relative}:{name}", i + 1, lines[i].Trim());
            }
        }
    }

    private sealed record SourceFinding(string Key, int Line, string Text);
}
