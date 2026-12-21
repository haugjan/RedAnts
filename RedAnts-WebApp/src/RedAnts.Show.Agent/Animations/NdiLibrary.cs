using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;

namespace RedAnts.Show.Agent.Animations;

[SupportedOSPlatform("windows")]
internal static unsafe class NdiLibrary
{
    const string FileName = "Processing.NDI.Lib.x64.dll";
    const string ConfigFile = "ndi-config.v1.json";
    public const int FourCCNv12 = 'N' | ('V' << 8) | ('1' << 16) | ('2' << 24);

    static readonly Lock Gate = new();
    static string? loadedMachine;
    static delegate* unmanaged[Cdecl]<NdiSendCreate*, IntPtr> sendCreate;
    static delegate* unmanaged[Cdecl]<IntPtr, void> sendDestroy;
    static delegate* unmanaged[Cdecl]<IntPtr, NdiVideoFrame*, void> sendVideo;

    public static string? Machine => loadedMachine;

    public static string? Load(string machine, ILogger log)
    {
        lock (Gate)
        {
            if (loadedMachine is not null)
            {
                if (loadedMachine != machine) log.LogWarning("NDI: Rechnername bleibt {Loaded}, {Machine} wirkt erst nach einem Neustart", loadedMachine, machine);
                return null;
            }
            var searched = RuntimeDirectories().ToArray();
            if (searched.Select(d => Path.Combine(d, FileName)).FirstOrDefault(File.Exists) is not { } path)
                return $"NDI-Runtime fehlt, gesucht in: {string.Join(" | ", searched)}";
            OverrideMachine(machine);
            if (!NativeLibrary.TryLoad(path, out var handle)) return $"NDI-Runtime lässt sich nicht laden ({path})";
            var initialize = (delegate* unmanaged[Cdecl]<byte>)NativeLibrary.GetExport(handle, "NDIlib_initialize");
            if (initialize() == 0) return "NDI lässt sich auf diesem Rechner nicht starten (CPU ohne SSE4.2?)";
            sendCreate = (delegate* unmanaged[Cdecl]<NdiSendCreate*, IntPtr>)NativeLibrary.GetExport(handle, "NDIlib_send_create");
            sendDestroy = (delegate* unmanaged[Cdecl]<IntPtr, void>)NativeLibrary.GetExport(handle, "NDIlib_send_destroy");
            sendVideo = (delegate* unmanaged[Cdecl]<IntPtr, NdiVideoFrame*, void>)NativeLibrary.GetExport(handle, "NDIlib_send_send_video_v2");
            loadedMachine = machine;
            return null;
        }
    }

    // The runtime lands in a different folder depending on what was installed: the bare runtime
    // puts it under «NDI 6 Runtime\v6», the Tools package under «NDI 6 Tools\Runtime». Looking in
    // one place only meant a machine with the Tools installed reported no NDI at all.
    internal static readonly string[] Layouts =
        [@"NDI 6 Runtime\v6", @"NDI 6 Tools\Runtime", @"NDI 5 Runtime\v5", @"NDI 5 Tools\Runtime"];

    internal static IEnumerable<string> RuntimeDirectories() => RuntimeDirectories(Roots());

    internal static IEnumerable<string> RuntimeDirectories(IEnumerable<string> roots)
    {
        foreach (var variable in (string[])["NDI_RUNTIME_DIR_V6", "NDI_RUNTIME_DIR_V5"])
            if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } set) yield return set;
        foreach (var root in roots)
            foreach (var folder in Layouts)
                yield return Path.Combine(root, "NDI", folder);
    }

    static IEnumerable<string> Roots() =>
        new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
            .Select(Environment.GetFolderPath)
            .Where(path => path.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    static void OverrideMachine(string machine)
    {
        var existing = Environment.GetEnvironmentVariable("NDI_CONFIG_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "NDI");
        var config = ReadConfig(Path.Combine(existing, ConfigFile));
        if (config["ndi"] is not JsonObject ndi) config["ndi"] = ndi = new JsonObject();
        ndi["machinename"] = machine;
        var directory = Path.Combine(Path.GetTempPath(), "RedAnts.Show.Agent-ndi");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, ConfigFile), config.ToJsonString());
        Environment.SetEnvironmentVariable("NDI_CONFIG_DIR", directory);
    }

    static JsonObject ReadConfig(string path)
    {
        try
        {
            return File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject config ? config : new JsonObject();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new JsonObject();
        }
    }

    public static IntPtr CreateSender(IntPtr name)
    {
        var create = new NdiSendCreate { Name = name, ClockVideo = 1 };
        return sendCreate(&create);
    }

    public static void DestroySender(IntPtr sender) => sendDestroy(sender);

    public static void Send(IntPtr sender, NdiFrame frame, int rateN, int rateD)
    {
        fixed (byte* data = frame.Data)
        {
            var video = new NdiVideoFrame
            {
                Width = frame.Width,
                Height = frame.Height,
                FourCC = FourCCNv12,
                RateN = rateN,
                RateD = rateD,
                AspectRatio = frame.Width / (float)frame.Height,
                FormatType = 1,
                Timecode = long.MaxValue,
                Data = (IntPtr)data,
                Stride = frame.Width,
            };
            sendVideo(sender, &video);
        }
    }
}
