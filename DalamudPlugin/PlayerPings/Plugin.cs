using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using PlayerPings.Services;
using PlayerPings.Utils;
using PlayerPings.Windows;
using System.IO;
using System.Numerics;

namespace PlayerPings;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; }
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static IKeyState KeyState {  get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static INotificationManager NotificationManager { get; private set; } = null!;

    public InputService InputService { get; init; }
    public PingService PingService { get; init; }
    public WebSocketService WebSocketService { get; init; }

    public RoomService RoomService { get; init; }

    public PlayerPingsUtils ppUtils { get; init; }

    private const string CommandName = "/playerpings";

    public Configuration Configuration { get; init; }

    public readonly WindowSystem WindowSystem = new("PlayerPings");
    private MainWindow MainWindow { get; init; }
    private ConfigWindow ConfigWindow { get; init; }

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        WebSocketService = new WebSocketService();
        InputService = new InputService(Framework, KeyState);
        PingService = new PingService(PluginInterface, WebSocketService);

        ppUtils = new PlayerPingsUtils();
        RoomService = new RoomService(WebSocketService, ppUtils);

        if (Configuration.IsServerEnabled && !string.IsNullOrWhiteSpace(Configuration.ServerUrl))
            WebSocketService.Connect(Configuration.ServerUrl, ppUtils.GetIdentifier(PlayerState));

        MainWindow = new MainWindow(this);
        ConfigWindow = new ConfigWindow(this);

        WindowSystem.AddWindow(MainWindow);
        WindowSystem.AddWindow(ConfigWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Opens the Player Pings menu.\n" +
            "/playerpings settings - Opens the Player Pings settings menu."
        });

        // Tell the UI system that we want our windows to be drawn through the window system
        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;

        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;

        InputService.RegisterKeybind(VirtualKey.F1, OnF1Pressed);
        InputService.RegisterKeybind(VirtualKey.F2, OnF2Pressed);
        InputService.RegisterKeybind(VirtualKey.F3, OnF3Pressed);
        InputService.RegisterKeybind(VirtualKey.F4, OnF4Pressed);

        // Use /xllog to open the log window in-game
        Log.Information($"===A cool log message from {PluginInterface.Manifest.Name}===");
    }

    public void Dispose()
    {
        // Unregister all actions to not leak anything during disposal of plugin
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;

        WindowSystem.RemoveAllWindows();

        ConfigWindow.Dispose();
        MainWindow.Dispose();

        CommandManager.RemoveHandler(CommandName);

        InputService.Dispose();
        PingService.Dispose();
        WebSocketService.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        var subcommands = args.Split(' ');
        var firstArg = subcommands[0].ToLower();
        switch (firstArg)
        {
            case "settings":
                ToggleConfigUi();
                break;
            default:
                ToggleMainUi();
                break;
        }

    }

    public void ToggleConfigUi() => ConfigWindow.Toggle();
    public void ToggleMainUi() => MainWindow.Toggle();
    private void OnF1Pressed() => PingService.AddPingBasic();
    private void OnF2Pressed() => PingService.AddPingAttack();
    private void OnF3Pressed() => PingService.AddPingDanger();
    private void OnF4Pressed() => PingService.AddPingAssist();
}
