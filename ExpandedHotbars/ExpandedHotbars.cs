using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Conditions;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;
using ExpandedHotbars.Windows;
using KamiToolKit;

namespace ExpandedHotbars;

public sealed class ExpandedHotbars : IAsyncDalamudPlugin {
    private SharingBridge? sharingBridge;
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; set; } = null!;

    public async Task LoadAsync(CancellationToken cancellationToken) {
        System.Config = await SystemConfiguration.Load();

        System.ConditionTypes = [
            .. Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ConditionBase)))
                .Where(type => !type.IsAbstract),
        ];

        System.ExtrasTypes = [
            .. Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ExtrasBase)))
                .Where(type => !type.IsAbstract),
        ];

        await KamiToolKitLibrary.InitializeAsync(PluginInterface, "ExpandedHotbars");

        await IFramework.Get().Run(() => System.HotbarController = new HotbarController(), cancellationToken);

        System.MeidingerMidFont = PluginInterface.UiBuilder.FontAtlas
            .NewGameFontHandle(new GameFontStyle(GameFontFamily.MiedingerMid, 208.0f / 10.0f));

        System.WindowSystem = new WindowSystem("ExpandedHotbars");
        System.WindowSystem.AddWindow(System.ConfigWindow = new ConfigWindow());
        System.WindowSystem.AddWindow(System.KeybindWindow = new KeybindWindow());
         await System.HotbarController.EnableAsync();

        ICommandManager.Get().AddHandler("/expandedhotbars", new CommandInfo(OnCommand) {
            AllowedInMacros = true,
            ShowInHelp = true,
            HelpMessage = "Show/Hide/Toggle hotbars; hideall; showonly/toggleonly <hotbar name>; no arguments opens config",
        });

        ICommandManager.Get().AddHandler("/exhotbar", new CommandInfo(OnCommand) {
            AllowedInMacros = true,
            ShowInHelp = true,
            HelpMessage = "Show/Hide/Toggle hotbars; hideall; showonly/toggleonly <hotbar name>; no arguments opens config",
        });

        ICommandManager.Get().AddHandler("/exhotbars", new CommandInfo(OnCommand) {
            AllowedInMacros = true,
            ShowInHelp = false,
            HelpMessage = "Show/Hide/Toggle hotbars or the config window",
        });

        PluginInterface.UiBuilder.Draw += System.WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += System.ConfigWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += System.ConfigWindow.Toggle;
        sharingBridge = new SharingBridge(PluginInterface);
    }

    public async ValueTask DisposeAsync() {
        sharingBridge?.Dispose();
        PluginInterface.UiBuilder.OpenConfigUi -= System.ConfigWindow.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= System.ConfigWindow.Toggle;
        PluginInterface.UiBuilder.Draw -= System.WindowSystem.Draw;

        ICommandManager.Get().RemoveHandler("/expandedhotbars");
        ICommandManager.Get().RemoveHandler("/exhotbar");
        ICommandManager.Get().RemoveHandler("/exhotbars");

        foreach (var window in System.WindowSystem.Windows) {
            window.IsOpen = false;
        }

        System.WindowSystem.RemoveAllWindows();

        System.MeidingerMidFont.Dispose();

        await System.HotbarController.DisposeAsync();
        await KamiToolKitLibrary.DisposeAsync();
    }

    private static void OnCommand(string command, string arguments) {
        if (command is not ("/expandedhotbars" or "/exhotbar" or "/exhotbars")) return;

        var parts = arguments.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length > 0 && parts[0].Equals("hideall", StringComparison.OrdinalIgnoreCase)) {
            if (parts.Length != 1) {
                IChatGui.Get().PrintError("Usage: /exhotbar hideall", "ExpandedHotbars");
                return;
            }
            HotbarVisibilityCommands.HideAll(System.Config.Hotbars);
            System.Config.Save();
            return;
        }

        if (parts.Length > 0 && (parts[0].Equals("showonly", StringComparison.OrdinalIgnoreCase)
            || parts[0].Equals("toggleonly", StringComparison.OrdinalIgnoreCase))) {
            if (parts.Length != 2) {
                IChatGui.Get().PrintError($"Usage: /exhotbar {parts[0].ToLowerInvariant()} <hotbar name>", "ExpandedHotbars");
                return;
            }
            var found = parts[0].Equals("showonly", StringComparison.OrdinalIgnoreCase)
                ? HotbarVisibilityCommands.ShowOnly(System.Config.Hotbars, parts[1])
                : HotbarVisibilityCommands.ToggleOnly(System.Config.Hotbars, parts[1]);
            if (!found) {
                IChatGui.Get().PrintError($"Unable to find {parts[1]} in config file. No hotbars were changed.", "ExpandedHotbars");
                return;
            }
            System.Config.Save();
            return;
        }

        switch (arguments.Split(' ', 2)) {
            case null or [] or [ "" ] or [ "", "" ]:
                System.ConfigWindow.Toggle();
                break;

            case [ var subCommand, var hotbarName ]:
                if (string.IsNullOrEmpty(hotbarName)) {
                    IChatGui.Get().PrintError("Hotbar name was empty or missing. Usage: /expandedhotbars (show|hide|toggle) (hotbarname)", "ExpandedHotbars");
                    return;
                }

                var hotbarEntry = System.Config.Hotbars
                    .FirstOrDefault(hotbar => string.Equals(hotbarName, hotbar.HotbarName, StringComparison.InvariantCultureIgnoreCase));

                if (hotbarEntry is null) {
                    IChatGui.Get().PrintError($"Unable to find {hotbarName} in config file.", "ExpandedHotbars");
                    return;
                }

                hotbarEntry.IsEnabled = subCommand.ToLowerInvariant() switch {
                    "show" => true,
                    "hide" => false,
                    "toggle" => !hotbarEntry.IsEnabled,
                    _ => hotbarEntry.IsEnabled,
                };

                System.Config.Save();

                break;

            default:
                IChatGui.Get().PrintError($"Unable to parse arguments {arguments}. Usage: /expandedhotbars (show|hide|toggle) (hotbarname)", "ExpandedHotbars");
                return;
        }
    }
}
