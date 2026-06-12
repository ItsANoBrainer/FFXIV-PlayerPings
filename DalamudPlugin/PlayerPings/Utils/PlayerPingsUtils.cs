using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlayerPings.Utils;

// TODO: Consider refactoring to dedicated utils for everything.
public class PlayerPingsUtils
{

    //public PlayerPingsUtils() { };

    // Player Info
    public string GetHomeWorld(IPlayerState PlayerState) => PlayerState.HomeWorld.Value.Name.ExtractText();
    public string GetCurrentWorld(IPlayerState PlayerState) => PlayerState.CurrentWorld.Value.Name.ExtractText();
    public string GetName(IPlayerState PlayerState) => PlayerState.CharacterName;
    public string GetIdentifier(IPlayerState PlayerState) => $"{GetName(PlayerState)}@{GetHomeWorld(PlayerState)}";

    // Party Info
    public long GetPartyID(IPartyList PartyList) => PartyList.PartyId;

    // Duty Info
    public bool isInDuty(IDutyState DutyState) => !(DutyState.ContentFinderCondition.Value.RowId == 0);


}
