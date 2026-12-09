using System;
using System.IO;
using System.Linq;
using Dalamud.Plugin.Services;

namespace ExpandedHotbars.Classes;

public sealed class EncorePresetSource : IDisposable {
    private long nextRefresh;
    private DateTime lastWrite;
    private long lastLength = -1;
    private readonly string configPath;

    public EncorePresetSource() : this(Path.Combine(ExpandedHotbars.PluginInterface.ConfigFile.DirectoryName!, "Encore.json")) { }

    public EncorePresetSource(string configPath) => this.configPath = configPath;

    public EncorePresetCatalog Catalog { get; private set; } = new();
    public EncoreIconCache Icons { get; } = new();
    public string? Error { get; private set; }
    public bool IsLoaded => ExpandedHotbars.PluginInterface.InstalledPlugins.Any(p => p.InternalName == "Encore" && p.IsLoaded);

    public void Refresh() {
        if (Environment.TickCount64 < nextRefresh) return;
        nextRefresh = Environment.TickCount64 + 1000;
        try {
            var info = new FileInfo(configPath);
            if (!info.Exists) throw new FileNotFoundException("Create and save a preset in Encore first.");
            if (Error is null && info.LastWriteTimeUtc == lastWrite && info.Length == lastLength) return;
            var catalog = EncorePresetCatalog.Parse(File.ReadAllText(configPath));
            Catalog = catalog;
            lastWrite = info.LastWriteTimeUtc;
            lastLength = info.Length;
            Error = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or global::System.Text.Json.JsonException) {
            Catalog = new();
            Error = "Encore presets could not be read. " + exception.Message;
        }
    }

    public bool CanRun(EncorePreset preset) => IsLoaded && preset.Command is { } command &&
        ICommandManager.Get().Commands.TryGetValue(command, out var handler) &&
        handler.HelpMessage == "Encore: " + preset.Name;

    public bool Run(string presetId) {
        Refresh();
        return Error is null && Catalog.TryRun(presetId, CanRun, command => ICommandManager.Get().ProcessCommand(command));
    }

    public string? GetCustomIcon(EncorePreset preset) {
        if (string.IsNullOrWhiteSpace(preset.CustomIconPath)) return null;
        try {
            var path = Path.IsPathRooted(preset.CustomIconPath) ? preset.CustomIconPath :
                Path.Combine(Path.GetDirectoryName(configPath)!, "Encore", preset.CustomIconPath);
            return File.Exists(path) ? path : null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or IOException) { return null; }
    }

    public void Dispose() => Icons.Dispose();
}
