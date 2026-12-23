using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Windowing;

namespace RelicTracker;

public sealed class MainWindow : Window
{
    private readonly Plugin plugin;
    private int port;

    public MainWindow(Plugin plugin) : base("Relic Tracker###RelicTrackerMain", ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.plugin = plugin;
        port = plugin.Config.Port;
    }

    public override void Draw()
    {
        if (plugin.ServerError is { } error) ImGui.TextColored(ImGuiColors.DalamudRed, error);
        if (plugin.Current is not { } current)
        {
            ImGui.Text("Log in to a character to share relic data.");
        }
        else
        {
            ImGui.Text($"{current.Character}: {current.Weapons.Count} relic weapons found.");
            ImGui.Spacing();
            ImGui.Text("Places checked. Open a missing one once to include it:");
            Source("Bags, armoury chest and equipped weapon", true);
            Source("Achievements (open the Achievements window)", current.Sources.Achievements);
            Source("Chocobo saddlebag", current.Sources.Saddlebag);
            Source("Glamour dresser", current.Sources.Dresser);
            Source($"Retainers ({current.Sources.Retainers} known)", current.Sources.Retainers > 0);
        }

        ImGui.Separator();
        if (ImGui.Button("Copy pairing code")) ImGui.SetClipboardText(plugin.PairingCode);
        Tooltip("Paste this into the web page once. It then stays up to date while the game runs.");
        ImGui.SameLine();
        ImGui.BeginDisabled(plugin.Json == null);
        if (ImGui.Button("Copy sync data")) ImGui.SetClipboardText(plugin.Json ?? "");
        ImGui.EndDisabled();
        Tooltip("For a web page on another computer. Paste it there each time you want to update.");

        if (!ImGui.CollapsingHeader("Connection settings")) return;
        ImGui.SetNextItemWidth(120);
        ImGui.InputInt("Port", ref port);
        ImGui.BeginDisabled(port is < 1024 or > 65535 || (port == plugin.Config.Port && plugin.ServerError == null));
        if (ImGui.Button("Use this port"))
        {
            plugin.Config.Port = port;
            plugin.RestartServer();
        }

        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Make a new pairing code"))
        {
            plugin.Config.Token = SyncServer.NewToken();
            plugin.RestartServer();
        }

        Tooltip("Pages connected with the old code stop working.");
        ImGui.Text("Pair the web page again after changing either of these.");
    }

    private static void Source(string name, bool known) =>
        ImGui.TextColored(known ? ImGuiColors.HealerGreen : ImGuiColors.DalamudGrey, $"{(known ? "[x]" : "[  ]")} {name}");

    private static void Tooltip(string text)
    {
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(text);
    }
}
