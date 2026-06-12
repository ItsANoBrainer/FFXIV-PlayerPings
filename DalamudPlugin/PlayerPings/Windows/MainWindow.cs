using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Lumina.Excel.Sheets;
using Pictomancy;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Party;

using PlayerPings.Utils;

namespace PlayerPings.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    //private bool wasF1Pressed = false;
    private List<(string Id, Vector3 Position, float Radius)> vfxMarkers = new();
    //private int vfxCounter = 0;

    public MainWindow(Plugin plugin)
        : base("Player Pings Main##Main", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(375, 330),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        this.plugin = plugin;
    }

    public void Dispose() { }

    public override void Draw()
    {
        ImGui.Text($"The random text here config bool is {plugin.Configuration.ServerUrl}");

        if (ImGui.Button("Show Settings"))
        {
            plugin.ToggleConfigUi();
        }

        ImGui.Spacing();

        // Normally a BeginChild() would have to be followed by an unconditional EndChild(),
        // ImRaii takes care of this after the scope ends.
        // This works for all ImGui functions that require specific handling, examples are BeginTable() or Indent().
        using (var child = ImRaii.Child("SomeChildWithAScrollbar", Vector2.Zero, true))
        {
            // Check if this child is drawing
            if (child.Success)
            {

                // Example for other services that Dalamud provides.
                // PlayerState provides a wrapper filled with information about the player character.

                var playerState = Plugin.PlayerState;

                // Example for querying Lumina, getting the name of our current area.
                var territoryId = Plugin.ClientState.TerritoryType;
                if (Plugin.DataManager.GetExcelSheet<TerritoryType>().TryGetRow(territoryId, out var territoryRow))
                {
                    ImGui.Text($"Current location: ");
                    ImGui.SameLine(120 * ImGuiHelpers.GlobalScale);
                    ImGui.Text(territoryRow.PlaceName.Value.Name.ToString());
                    ImGui.Text($"({territoryId} {territoryRow.Name} {territoryRow.PlaceNameRegion.Value.Name.ToString()} {territoryRow.TerritoryIntendedUse.RowId})");
                }
                else
                {
                    ImGui.Text("Invalid territory.");
                }

                ImGui.Text($"Current Content: {playerState.ContentId}");

                var currentWorld = playerState.CurrentWorld.Value.Name.ExtractText();
                var homeWorld = playerState.HomeWorld.Value.Name.ExtractText();
                ImGui.Text($"Current World: {currentWorld} | Home World: {homeWorld}");
                ImGui.Text($"Player Name: {playerState.CharacterName}@{homeWorld}");


                var party = Plugin.PartyList;
                ImGui.Text($"Party Length: {party.Length}");
                ImGui.Text($"Party Members: {(party.Length == 0 ? "None" : "")}");
                ImGui.Text($"Party ID: {party.PartyId}");

                foreach (IPartyMember member in Plugin.PartyList)
                {
                    string name = member.Name.TextValue;
                    string world = member.World.Value.Name.ExtractText();
                    ushort territory = (ushort)member.Territory.RowId;
                    Vector3 position = member.Position;  // may be zero if not in range
                    uint entityId = member.EntityId;
                    var level = member.Level;

                    // Resolve to full IGameObject if they're in your instance
                    var gameObj = member.GameObject; // null if out of range/instance

                    ImGui.Text($"{name}@{world} - {territory} ({position.X},{position.Y},{position.Z}) - {entityId} | {level}");
                }

                var instanceId = Plugin.ClientState.Instance;
                ImGui.Text($"RoomID: {currentWorld}_{territoryId}_{instanceId}");

                var dutyState = Plugin.DutyState.ContentFinderCondition;
                var dutyRow = dutyState.Value;
                ImGui.Text($"Duty State: {dutyState.RowId} | {dutyRow.Name.ExtractText()} | {dutyRow.ContentType.Value.Name.ExtractText()} | {dutyRow.ContentType.RowId}");
                
                ImGui.Text("------------------------------");


            }
        }
    }
}
