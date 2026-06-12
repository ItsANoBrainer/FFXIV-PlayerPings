using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Penumbra.Api.IpcSubscribers;
using Pictomancy;
using PlayerPings.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace PlayerPings.Services;

public class PingService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { IncludeFields = true };
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly WebSocketService webSocketService;
    private readonly PctContext pctContext;
    private readonly List<Ping> activePings = new();

    private const string PenumbraTag = "PlayerPings";
    private readonly string pluginDir;

    private bool penumbraAvailable;
    private readonly IDisposable penumbraInitSubscriber;
    private readonly IDisposable penumbraDisposedSubscriber;

    public bool PenumbraAvailable => penumbraAvailable;

    public PingService(IDalamudPluginInterface pluginInterface, WebSocketService webSocketService)
    {
        this.pluginInterface = pluginInterface;
        this.webSocketService = webSocketService;

        pctContext = PctService.Initialize(pluginInterface);
        pluginDir = pluginInterface.AssemblyLocation.DirectoryName!;

        penumbraInitSubscriber = Initialized.Subscriber(pluginInterface, OnPenumbraInitialized);
        penumbraDisposedSubscriber = Disposed.Subscriber(pluginInterface, OnPenumbraDisposed);

        webSocketService.On("pingReceive", OnPingReceived);
        TryRegisterPenumbraRedirects();

        pluginInterface.UiBuilder.Draw += Draw;
    }

    private void OnPenumbraInitialized()
    {
        Plugin.Log.Information("[PingService] Penumbra initialized, registering redirects...");
        TryRegisterPenumbraRedirects();
    }

    private void OnPenumbraDisposed()
    {
        penumbraAvailable = false;
        Plugin.Log.Information("[PingService] Penumbra disposed.");
        Plugin.NotificationManager.AddNotification(new Notification
        {
            Title = "Player Pings",
            Content = "Penumbra was disabled. VFX effects will not display until it is re-enabled.",
            Type = NotificationType.Error,
        });
    }

    private void TryRegisterPenumbraRedirects()
    {
        try
        {
            var addMod = new AddTemporaryModAll(pluginInterface);
            if (!addMod.Valid)
            {
                penumbraAvailable = false;
                Plugin.Log.Warning("[PingService] Penumbra not available. VFX redirects skipped.");
                return;
            }

            var assetsDir = Path.Combine(pluginDir, "Assets");
            var paths = Directory.GetFiles(assetsDir, "*.avfx", SearchOption.AllDirectories)
                .ToDictionary(
                    filePath => $"vfx/playerpings/{Path.GetFileName(filePath)}",
                    filePath => filePath
                );

            addMod.Invoke(PenumbraTag, paths, "", priority: 0);
            penumbraAvailable = true;
            Plugin.Log.Information("[PingService] Penumbra redirects registered.");
        }
        catch (Exception ex)
        {
            penumbraAvailable = false;
            if (ex.Message.Contains("not registered"))
                Plugin.Log.Debug("[PingService] Penumbra IPC not ready yet, will register on Initialized event.");
            else
                Plugin.Log.Error($"[PingService] Failed to register Penumbra redirects: {ex.Message}");
        }
    }

    private void OnPingReceived(string json)
    {
        var ping = JsonSerializer.Deserialize<Ping>(json, JsonOptions);
        if (ping == null) return;

        Plugin.Log.Information($"Adding ping from server: {ping}");
        Plugin.Framework.RunOnTick(() => activePings.Add(ping));
    }

    public void AddPing(Ping ping)
    {
        Plugin.Log.Information($"Adding ping from client: {ping}");
        activePings.Add(ping);

        var json = JsonSerializer.Serialize(ping, JsonOptions);
        webSocketService.Emit("pingServer", json);
    }

    public void CreatePing(string type)
    {
        var mousePos = ImGui.GetMousePos();
        Plugin.GameGui.ScreenToWorld(mousePos, out var worldPos);
        var target = Plugin.TargetManager.MouseOverTarget;
        var position = target != null ? target.Position : worldPos;

        var id = Guid.NewGuid().ToString();

        var ping = new Ping
        {
            Id = id,
            Type = type,
            Position = position
        };

        AddPing(ping);
    }

    public void AddPingBasic() => CreatePing("basic");
    public void AddPingAttack() => CreatePing("attack");
    public void AddPingDanger() => CreatePing("danger");
    public void AddPingAssist() => CreatePing("assist");

    public void RemovePing(string id)
    {
        activePings.RemoveAll(p => p.Id == id);
    }

    public void Draw()
    {
        activePings.RemoveAll(p => p.IsExpired);

        using var drawList = PctService.Draw(hints: new PctDrawHints
        {
            DefaultParams = new PctDxParams
            {
                OccludedAlpha = 0f,
                OcclusionTolerance = 0.5f,
            }
        });
        if (drawList == null) return;

        foreach (var ping in activePings)
            PctService.VfxRenderer.AddCustom(ping.Id, ping.VFXLocation, ping.Position);
    }

    public void Dispose()
    {
        pluginInterface.UiBuilder.Draw -= Draw;
        pctContext.Dispose();

        penumbraInitSubscriber.Dispose();
        penumbraDisposedSubscriber.Dispose();

        if (penumbraAvailable)
        {
            var removeMod = new RemoveTemporaryModAll(pluginInterface);
            if (removeMod.Valid)
                removeMod.Invoke(PenumbraTag, 0);
        }
    }
}
