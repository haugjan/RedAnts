using System.Diagnostics;
using System.Text.Json;

namespace RedAnts.Show.Agent.Animations;

public sealed class HeadlessBrowser : IAsyncDisposable
{
    readonly Process _process;
    readonly string _profile;

    public DevToolsSession Session { get; }

    HeadlessBrowser(Process process, string profile, DevToolsSession session)
    {
        _process = process;
        _profile = profile;
        Session = session;
    }

    public static string? Find()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programsX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string[] candidates =
        [
            Path.Combine(programs, "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(programsX86, "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(local, "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(programsX86, "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(programs, "Microsoft", "Edge", "Application", "msedge.exe"),
            "/usr/bin/chromium",
            "/usr/bin/chromium-browser",
            "/usr/bin/google-chrome",
        ];
        return candidates.FirstOrDefault(File.Exists);
    }

    public static async Task<HeadlessBrowser> StartAsync(string executable, CancellationToken stop)
    {
        var profile = Path.Combine(Path.GetTempPath(), "redants-clips-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(profile);
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[]
                 {
                     "--headless=new", "--disable-gpu", "--hide-scrollbars", "--mute-audio", "--no-first-run",
                     "--no-default-browser-check", "--disable-extensions", "--remote-debugging-port=0",
                     $"--user-data-dir={profile}", "about:blank",
                 })
            start.ArgumentList.Add(argument);
        var process = Process.Start(start) ?? throw new InvalidOperationException("Browser startet nicht");
        try
        {
            var port = await PortAsync(profile, stop);
            using var http = new HttpClient();
            var targets = JsonDocument.Parse(await http.GetStringAsync($"http://127.0.0.1:{port}/json/list", stop)).RootElement;
            var page = targets.EnumerateArray().First(t => t.GetProperty("type").GetString() == "page");
            var session = await DevToolsSession.ConnectAsync(new Uri(page.GetProperty("webSocketDebuggerUrl").GetString()!), stop);
            return new HeadlessBrowser(process, profile, session);
        }
        catch
        {
            Kill(process);
            throw;
        }
    }

    static async Task<int> PortAsync(string profile, CancellationToken stop)
    {
        var file = Path.Combine(profile, "DevToolsActivePort");
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (File.Exists(file))
            {
                try
                {
                    var first = (await File.ReadAllLinesAsync(file, stop)).FirstOrDefault();
                    if (int.TryParse(first, out var port) && port > 0) return port;
                }
                catch (IOException) { }
            }
            await Task.Delay(100, stop);
        }
        throw new TimeoutException("Der Browser meldet keinen DevTools-Port");
    }

    static void Kill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
    }

    public async ValueTask DisposeAsync()
    {
        await Session.DisposeAsync();
        Kill(_process);
        _process.Dispose();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (Directory.Exists(_profile)) Directory.Delete(_profile, true);
                return;
            }
            catch (IOException) { await Task.Delay(300); }
            catch (UnauthorizedAccessException) { await Task.Delay(300); }
        }
    }
}
