using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RedAnts.Show.Agent.Animations;

public sealed class DevToolsSession : IAsyncDisposable
{
    readonly ClientWebSocket _socket = new();
    readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _pending = new();
    readonly SemaphoreSlim _send = new(1, 1);
    readonly CancellationTokenSource _closing = new();
    Task _reader = Task.CompletedTask;
    int _id;

    public static async Task<DevToolsSession> ConnectAsync(Uri endpoint, CancellationToken stop)
    {
        var session = new DevToolsSession();
        session._socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
        await session._socket.ConnectAsync(endpoint, stop);
        session._reader = Task.Run(session.ReadAsync);
        return session;
    }

    public async Task<JsonElement> SendAsync(string method, object? parameters, CancellationToken stop)
    {
        var id = Interlocked.Increment(ref _id);
        var answer = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = answer;
        var message = new JsonObject { ["id"] = id, ["method"] = method, ["params"] = JsonSerializer.SerializeToNode(parameters ?? new { }) };
        var bytes = Encoding.UTF8.GetBytes(message.ToJsonString());
        await _send.WaitAsync(stop);
        try { await _socket.SendAsync(bytes, WebSocketMessageType.Text, true, stop); }
        finally { _send.Release(); }
        using var register = stop.Register(() => answer.TrySetCanceled(stop));
        return await answer.Task.WaitAsync(TimeSpan.FromSeconds(60), stop);
    }

    public async Task<JsonElement> EvaluateAsync(string expression, CancellationToken stop)
    {
        var result = await SendAsync("Runtime.evaluate", new { expression, returnByValue = true, awaitPromise = true }, stop);
        if (result.TryGetProperty("exceptionDetails", out var failure))
            throw new InvalidOperationException(failure.GetProperty("text").GetString() ?? "JavaScript-Fehler");
        return result.GetProperty("result").TryGetProperty("value", out var value) ? value : default;
    }

    async Task ReadAsync()
    {
        var buffer = new byte[1 << 20];
        using var message = new MemoryStream();
        try
        {
            while (_socket.State == WebSocketState.Open && !_closing.IsCancellationRequested)
            {
                var part = await _socket.ReceiveAsync(buffer, _closing.Token);
                if (part.MessageType == WebSocketMessageType.Close) break;
                message.Write(buffer, 0, part.Count);
                if (!part.EndOfMessage) continue;
                Dispatch(message.ToArray());
                message.SetLength(0);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException) { }
        foreach (var waiting in _pending.Values) waiting.TrySetException(new IOException("DevTools-Verbindung beendet"));
    }

    void Dispatch(byte[] json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("id", out var idElement) || !_pending.TryRemove(idElement.GetInt32(), out var waiting)) return;
        if (root.TryGetProperty("error", out var error))
            waiting.TrySetException(new InvalidOperationException(error.GetProperty("message").GetString()));
        else
            waiting.TrySetResult(root.GetProperty("result").Clone());
    }

    public async ValueTask DisposeAsync()
    {
        _closing.Cancel();
        try
        {
            if (_socket.State == WebSocketState.Open)
                await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
        }
        catch (WebSocketException) { }
        await _reader;
        _socket.Dispose();
        _send.Dispose();
        _closing.Dispose();
    }
}
