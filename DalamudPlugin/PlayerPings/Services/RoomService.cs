using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Penumbra.Api.IpcSubscribers;
using Pictomancy;
using PlayerPings.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace PlayerPings.Services;


public class RoomService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new() { IncludeFields = true };
    private readonly WebSocketService webSocketService;
    private readonly PlayerPingsUtils ppUtils;
    private long lastPartyId = 0;

    public RoomService(WebSocketService webSocketService, PlayerPingsUtils ppUtils)
    {
        this.webSocketService = webSocketService;
        this.ppUtils = ppUtils;

        webSocketService.On("connectionSuccess", OnConnectionSuccess);
        Plugin.Framework.Update += OnFrameworkUpdate;
    }

    private bool JoinRoom()
    {
        if (!webSocketService.IsConnected)
        {
            Plugin.Log.Warning("[RoomService] Cannot join room, not connected to server.");
            return false;
        }

        var partyId = ppUtils.GetPartyID(Plugin.PartyList);
        if (partyId == 0)
        {
            Plugin.Log.Information($"[RoomService] Cannot join room, not in a party.");
            return false;
        }

        var data = new
        {
            roomType = "public",
            roomId = partyId,
            forceLeaveroom = true
        };
        var json = JsonSerializer.Serialize(data, JsonOptions);
        webSocketService.Emit("joinRoom", json);
        return true;
    }

    private bool LeaveRoom(bool forceLeave = false)
    {
        if (!webSocketService.IsConnected)
        {
            Plugin.Log.Warning("[RoomService] Cannot leave room, not connected to server.");
            return false;
        }
        var partyId = ppUtils.GetPartyID(Plugin.PartyList);
        if (partyId == 0 && forceLeave != true)
        {
            Plugin.Log.Information($"[RoomService] Cannot leave room, not in a party.");
            return false;
        }
        var data = new
        {
            roomType = "public",
            roomId = partyId
        };
        var json = JsonSerializer.Serialize(data, JsonOptions);
        webSocketService.Emit("leaveRoom", json);
        return true;
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var currentPartyId = ppUtils.GetPartyID(Plugin.PartyList);
        if (currentPartyId == lastPartyId) return;

        Plugin.Log.Information($"[RoomService] Party ID changed: {lastPartyId} -> {currentPartyId}");
        lastPartyId = currentPartyId;

        if(currentPartyId == 0)
        {
            LeaveRoom(true);
            return;
        }

        JoinRoom();
    }

    private void OnConnectionSuccess(string data)
    {
        Plugin.Log.Information($"[RoomService] Successfully connected to server.");
        JoinRoom();
    }

    public void Draw()
    {

    }
     
    public void Dispose()
    {
        Plugin.Framework.Update -= OnFrameworkUpdate;
    }
}
