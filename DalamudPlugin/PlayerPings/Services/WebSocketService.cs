using SocketIOClient;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PlayerPings.Services;

public class WebSocketService : IDisposable
{
    private SocketIO? socket;
    private CancellationTokenSource? cts;
    private string serverUrl = string.Empty;
    private string playerIdentifier = string.Empty;
    //private bool isInRoom = false;

    private bool disposed;

    private readonly Dictionary<string, List<Action<string>>> eventHandlers = new();

    public bool IsConnected => socket?.Connected ?? false;
    public string ConnectionState { get; private set; } = "Disconnected";

    private bool setConnectionValues(string serverUrl, string playerIdentifier)
    {
        if (string.IsNullOrWhiteSpace(serverUrl) || string.IsNullOrWhiteSpace(playerIdentifier)) 
            return false;

        this.serverUrl = serverUrl;
        this.playerIdentifier = playerIdentifier;
        return true;
    }
    public void Connect(string serverUrl, string playerIdentifier)
    {
        var validConnectionValues = setConnectionValues(serverUrl, playerIdentifier);
        if (!validConnectionValues)
        {
            Plugin.Log.Warning("[SocketIO] Invalid connection values. Connection aborted.");
            return;
        }

        _ = ConnectAsync();
    }

    public void Reconnect(string serverUrl, string playerIdentifier)
    {
        var validConnectionValues = setConnectionValues(serverUrl, playerIdentifier);
        if (!validConnectionValues)
        {
            Plugin.Log.Warning("[SocketIO] Invalid connection values. Connection aborted.");
            return;
        }

        _ = ReconnectAsync();
    }

    public void Disconnect() => _ = DisconnectAsync();

    private async Task ReconnectAsync()
    {
        await DisconnectAsync();
        await ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        socket = new SocketIO(new Uri(serverUrl), new SocketIOOptions
        {
            Reconnection = true,
            ReconnectionAttempts = 1000,
            ReconnectionDelayMax = 30000,
            Auth = new
            {
                identifier = playerIdentifier
            }
        });

        socket.OnConnected += (_, _) =>
        {
            ConnectionState = "Connected";
            Plugin.Log.Information("[SocketIO] Connected.");
        };

        socket.OnDisconnected += (_, reason) =>
        {
            ConnectionState = "Disconnected";
            Plugin.Log.Information($"[SocketIO] Disconnected: {reason}");
        };

        socket.On("heartbeatPing", ctx =>
        {
            Plugin.Log.Information($"Received Ping. Responding with Pong.");
            _ = EmitAsync("heartbeatPong", string.Empty);
            return Task.CompletedTask;
        });

        foreach (var (eventName, handlers) in eventHandlers)
        {
            foreach (var handler in handlers)
                RegisterHandlerOnSocket(eventName, handler);
        }

        try
        {
            cts = new CancellationTokenSource();
            ConnectionState = "Connecting";
            Plugin.Log.Information($"[SocketIO] Connecting to {serverUrl}...");
            await socket.ConnectAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            ConnectionState = "Disconnected";
        }
        catch (Exception ex)
        {
            ConnectionState = "Failed";
            Plugin.Log.Warning($"[SocketIO] Connection failed: {ex.Message}");
        }
    }

    private async Task DisconnectAsync()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;

        if (socket != null)
        {
            try { await socket.DisconnectAsync(); }
            catch { }
            socket.Dispose();
            socket = null;
        }
        ConnectionState = "Disconnected";
    }

    // Subscribe to a named Socket.IO event. Handlers persist across reconnects.
    public void On(string eventName, Action<string> handler)
    {
        if (!eventHandlers.TryGetValue(eventName, out var handlers))
        {
            handlers = [];
            eventHandlers[eventName] = handlers;
        }
        handlers.Add(handler);

        if (socket != null)
            RegisterHandlerOnSocket(eventName, handler);
    }

    private void RegisterHandlerOnSocket(string eventName, Action<string> handler)
    {
        socket!.On(eventName, ctx =>
        {
            try { handler(ctx.GetValue<string>(0)!); }
            catch (Exception ex)
            {
                Plugin.Log.Warning($"[SocketIO] Error in handler for '{eventName}': {ex.Message}");
            }
            return Task.CompletedTask;
        });
    }

    public void Emit(string eventName, string data) => _ = EmitAsync(eventName, data);

    public async Task EmitAsync(string eventName, string data)
    {
        if (!IsConnected)
        { 
            Plugin.Log.Warning("[SocketIO] Cannot emit: not connected.");
            return;
        }
        try { await socket!.EmitAsync(eventName, new object[] { data }); }
        catch (Exception ex)
        {
            Plugin.Log.Warning($"[SocketIO] Emit failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        _ = DisconnectAsync();
    }
}
