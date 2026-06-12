using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using System;
using System.Numerics;
using System.Text.Json.Serialization;

namespace PlayerPings.Models;

public record Ping
{
    // Ping Info

    public required string Id { get; init; }
    public required string Type { get; init; }

    [JsonIgnore] public string VFXFile => $"ping_{Type}.avfx";
    [JsonIgnore] public string VFXLocation => $"vfx/playerpings/{VFXFile}";
    public required Vector3 Position { get; init; }

    // Lifetime Info
    [JsonIgnore] public int DurationSeconds = 6;
    [JsonIgnore] public DateTime SpawnedAt { get; init; } = DateTime.UtcNow;
    [JsonIgnore] public float Age => (float)(DateTime.UtcNow - SpawnedAt).TotalSeconds;
    [JsonIgnore] public bool IsExpired => Age >= DurationSeconds;

}
