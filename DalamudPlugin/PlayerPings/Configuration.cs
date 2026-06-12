using Dalamud.Configuration;
using System;

namespace PlayerPings;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;
    public bool IsServerEnabled { get; set; } = false;
    public string ServerUrl { get; set; } = "https://playerpings.itsanobrainer.dev/";

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
