using System;
using System.Net.Sockets;
using Dalamud.Configuration;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace RelicTracker;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public const int DefaultPort = 37984;
    public int Version { get; set; } = 1;
    public int Port { get; set; } = DefaultPort;
    public string Token { get; set; } = "";
}

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/relictracker";
    private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(2);

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly IFramework framework;
    private readonly IPluginLog log;
    private readonly GameReader reader;
    private readonly WindowSystem windows = new("RelicTracker");
    private readonly MainWindow window;
    private SyncServer? server;
    private DateTime nextRead;
    private bool readFailed;
    private volatile string? json;

    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands, IFramework framework, IPluginLog log,
        IPlayerState player, IGameInventory inventory, IUnlockState unlocks, IDataManager excel)
    {
        this.pluginInterface = pluginInterface;
        this.commands = commands;
        this.framework = framework;
        this.log = log;
        reader = new GameReader(RelicData.Load(), player, inventory, unlocks, excel);

        Config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (Config.Token.Length != 32) Config.Token = SyncServer.NewToken();
        RestartServer();

        window = new MainWindow(this);
        windows.AddWindow(window);
        pluginInterface.UiBuilder.Draw += windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += window.Toggle;
        pluginInterface.UiBuilder.OpenConfigUi += window.Toggle;
        commands.AddHandler(Command, new CommandInfo((_, _) => window.Toggle()) { HelpMessage = "Connect the Relic Tracker web page." });
        framework.Update += OnUpdate;
    }

    public Configuration Config { get; }
    public string? ServerError { get; private set; }
    public Snapshot? Current { get; private set; }
    public string? Json => json;
    public string PairingCode => $"{Config.Port}:{Config.Token}";

    public void RestartServer()
    {
        pluginInterface.SavePluginConfig(Config);
        server?.Dispose();
        server = null;
        ServerError = null;
        try
        {
            server = new SyncServer(Config.Port, Config.Token, () => json);
        }
        catch (SocketException e)
        {
            log.Warning(e, "Could not listen on port {Port}", Config.Port);
            ServerError = $"Port {Config.Port} is not available. Choose another one below.";
        }
    }

    public void Dispose()
    {
        framework.Update -= OnUpdate;
        commands.RemoveHandler(Command);
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= window.Toggle;
        pluginInterface.UiBuilder.OpenConfigUi -= window.Toggle;
        windows.RemoveAllWindows();
        server?.Dispose();
    }

    private void OnUpdate(IFramework _)
    {
        if (DateTime.UtcNow < nextRead) return;
        nextRead = DateTime.UtcNow + ReadInterval;
        try
        {
            Current = reader.Read();
            json = Current?.ToJson();
            readFailed = false;
        }
        catch (Exception e)
        {
            Current = null;
            json = null;
            if (!readFailed) log.Error(e, "Could not read relic data");
            readFailed = true;
        }
    }
}
