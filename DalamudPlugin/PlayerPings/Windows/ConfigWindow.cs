using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using PlayerPings.Services;
using PlayerPings.Utils;

namespace PlayerPings.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration configuration;
    private readonly WebSocketService webSocketService;
    private readonly PingService pingService;


    private readonly PlayerPingsUtils ppUtils;
    private string serverUrlInput;

    public ConfigWindow(Plugin plugin) : base("Player Pings Settings##Settings")
    {
        Flags = ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar |
                ImGuiWindowFlags.NoScrollWithMouse;

        Size = new Vector2(360, 150);
        SizeCondition = ImGuiCond.Always;

        configuration = plugin.Configuration;
        webSocketService = plugin.WebSocketService;
        pingService = plugin.PingService;
        ppUtils = plugin.ppUtils;
        serverUrlInput = configuration.ServerUrl;
    }

    public void Dispose() { }

    public override void PreDraw() { }

    public override void Draw()
    {
        var enabled = configuration.IsServerEnabled;
        var playerIdentifier = ppUtils.GetIdentifier(Plugin.PlayerState);
        if (ImGui.Checkbox("Enable Server##enabled", ref enabled))
        {
            configuration.IsServerEnabled = enabled; 
            configuration.Save();
            if (enabled)
                webSocketService.Connect(configuration.ServerUrl, playerIdentifier);
            else
                webSocketService.Disconnect();
        }

        ImGui.InputText("Server URL##serverurl", ref serverUrlInput, 256);
        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            configuration.ServerUrl = serverUrlInput;
            configuration.Save();
            if (configuration.IsServerEnabled)
                webSocketService.Reconnect(serverUrlInput, playerIdentifier);
        }

        var isConnected = webSocketService.IsConnected;
        var statusColor = isConnected ? new Vector4(0.2f, 0.9f, 0.2f, 1f) : new Vector4(0.9f, 0.5f, 0.1f, 1f);
        ImGui.TextColored(statusColor, $"Server: {webSocketService.ConnectionState}");

        var penumbraColor = pingService.PenumbraAvailable ? new Vector4(0.2f, 0.9f, 0.2f, 1f) : new Vector4(0.9f, 0.3f, 0.3f, 1f);
        ImGui.TextColored(penumbraColor, pingService.PenumbraAvailable ? "Penumbra: Available" : "Penumbra: Unavailable - VFX disabled");
    }
}
