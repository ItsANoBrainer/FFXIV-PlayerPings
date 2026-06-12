using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using Serilog;
using System;
using System.Collections.Generic;
using System.Text;

namespace PlayerPings.Services;

public class InputService : IDisposable
{
    private readonly IFramework framework;
    private readonly IKeyState keyState;

    private readonly Dictionary<VirtualKey, Action> keybinds = new();
    private readonly Dictionary<VirtualKey, bool> previousStates = new();

    public InputService(IFramework framework, IKeyState keyState)
    {
        this.framework = framework;
        this.keyState = keyState;
        framework.Update += OnFrameworkUpdate;
    }
    public void Dispose()
    {
        framework.Update -= OnFrameworkUpdate;
        keybinds.Clear();
        previousStates.Clear();
    }

    public void RegisterKeybind(VirtualKey key, Action onPressed)
    {
        keybinds[key] = onPressed;
        previousStates[key] = false; // Initialize previous state
    }

    public void UnregisterKeybind(VirtualKey key)
    {
        keybinds.Remove(key);
        previousStates.Remove(key);
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        foreach (var (key, action) in keybinds)
        {
            bool isPressed = keyState[key];
            if (isPressed && !previousStates[key])
            {
                action();
            }

            previousStates[key] = isPressed;
        }
    }
}
