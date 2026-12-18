using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Utility;
using ExpandedHotbars.Configuration;

namespace ExpandedHotbars.Classes;

/// <summary>Versioned, append-only layout sharing. No source actions are invoked by importing.</summary>
public sealed class SharingBridge : IDisposable {
    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true, MaxDepth = 32 };
    private readonly ICallGateProvider<int> version;
    private readonly ICallGateProvider<string> export;
    private readonly ICallGateProvider<string, bool> validate;
    private readonly ICallGateProvider<string, string> import;

    public SharingBridge(IDalamudPluginInterface pi) {
        version = pi.GetIpcProvider<int>("ExpandedHotbarsPlus.Sharing.Version");
        export = pi.GetIpcProvider<string>("ExpandedHotbarsPlus.Sharing.Export.v1");
        validate = pi.GetIpcProvider<string, bool>("ExpandedHotbarsPlus.Sharing.Validate.v1");
        import = pi.GetIpcProvider<string, string>("ExpandedHotbarsPlus.Sharing.Import.v1");
        version.RegisterFunc(() => 1);
        export.RegisterFunc(() => {
            ThreadSafety.AssertMainThread();
            return JsonSerializer.Serialize(System.Config.Hotbars, Options);
        });
        validate.RegisterFunc(json => { ThreadSafety.AssertMainThread(); ParsePayload(json); return true; });
        import.RegisterFunc(Import);
    }

    /// <summary>Validate shared configuration as managed data, without starting UI or resolving runtime types.</summary>
    public static List<HotbarConfig> ParsePayload(string json) {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 1_000_000) throw new InvalidDataException("Invalid expanded-hotbar payload size.");
        var bars = JsonSerializer.Deserialize<List<HotbarConfig>>(json, Options) ?? throw new InvalidDataException("No expanded hotbars.");
        if (bars.Count > 64) throw new InvalidDataException("Share at most 64 expanded hotbars at once.");
        var totalSlots = 0f;
        foreach (var b in bars) {
            if (b is null || string.IsNullOrWhiteSpace(b.HotbarName) || b.HotbarName.Length > 128 ||
                !Finite(b.Scale) || b.Scale < .5f || b.Scale > 5 ||
                !Finite(b.Size.X) || !Finite(b.Size.Y) || b.Size.X < 1 || b.Size.Y < 1 || b.Size.X > 50 || b.Size.Y > 50 ||
                b.Size.X != MathF.Truncate(b.Size.X) || b.Size.Y != MathF.Truncate(b.Size.Y) ||
                !Finite(b.Position.X) || !Finite(b.Position.Y) || Math.Abs(b.Position.X) > 100000 || Math.Abs(b.Position.Y) > 100000 ||
                !Finite(b.Spacing.X) || !Finite(b.Spacing.Y) || Math.Abs(b.Spacing.X) > 200 || Math.Abs(b.Spacing.Y) > 200 ||
                b.Actions is null || b.Keybinds is null || b.ShowConditions is null || b.ExtraFeatures is null ||
                b.Actions.Count > 2500 || b.Keybinds.Count > 2500 || b.ShowConditions.Count > 64 || b.ExtraFeatures.Count > 32 ||
                b.ShowConditions.Any(x => x is null || !x.IsValid) || b.ExtraFeatures.Any(x => x is null || !x.IsValid) ||
                b.Actions.Keys.Concat(b.Keybinds.Keys).Any(k => k.Row < 0 || k.Column < 0 || k.Row >= b.Size.Y || k.Column >= b.Size.X))
                throw new InvalidDataException("Invalid or unsupported expanded hotbar. Check dimensions, conditions and extras.");
            totalSlots += b.Size.X * b.Size.Y;
            if (totalSlots > 4096) throw new InvalidDataException("Import at most 4096 expanded hotbar slots at once.");
        }
        return bars;
    }

    private static bool Finite(float value) => float.IsFinite(value);

    private static string Import(string json) {
        ThreadSafety.AssertMainThread();
        var bars = ParsePayload(json);
        // Imported bars are fresh copies, initially disabled so existing keybinds/conditions can be reviewed.
        var added = new List<HotbarConfig>();
        try {
            foreach (var bar in bars) {
                bar.Guid = Guid.NewGuid();
                bar.HotbarName = UniqueName(bar.HotbarName);
                bar.IsEnabled = false;
                bar.IsMovingEnabled = false;
                bar.HasCustomPosition = true;
                System.HotbarController.AddHotbar(bar);
                System.Config.Hotbars.Add(bar);
                added.Add(bar);
            }
            System.Config.SaveSharingImport();
            return JsonSerializer.Serialize(added.Select(b => new { Id = b.Guid, Name = b.HotbarName }));
        }
        catch {
            foreach (var bar in added) {
                System.HotbarController.RemoveHotbar(bar);
                System.Config.Hotbars.Remove(bar);
            }
            throw;
        }
    }

    private static string UniqueName(string name) {
        var original = name;
        for (var n = 2; System.Config.Hotbars.Any(b => b.HotbarName == name); n++) name = original + " (" + n + ")";
        return name;
    }

    public void Dispose() {
        import.UnregisterFunc(); validate.UnregisterFunc(); export.UnregisterFunc(); version.UnregisterFunc();
    }
}
