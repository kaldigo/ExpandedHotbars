using System.Text.Json;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Conditions;
using ExpandedHotbars.Configuration;

internal static class HotbarVisibilityChecks {
    public static void Run() {
        var pvp = new DutyTypeCondition { ContentType = 6 };
        Check(pvp.Matches(true, null) && pvp.Matches(true, 0) && pvp.Matches(true, 2),
            "PvP matches the client state even without a matching duty record");
        Check(pvp.Matches(false, 6) && !pvp.Matches(false, 2) && !pvp.Matches(false, null),
            "Outside client PvP, only a PvP duty record matches");
        var dungeon = new DutyTypeCondition { ContentType = 2 };
        Check(!dungeon.Matches(true, null) && !dungeon.Matches(true, 6) && dungeon.Matches(false, 2),
            "Other duty types still require their matching duty record");
        var dance = new HotbarConfig { HotbarName = "Dance Menu", IsEnabled = false, CloseAfterUse = true };
        var plugins = new HotbarConfig { HotbarName = "Plugins", IsEnabled = true };
        var duplicate = new HotbarConfig { HotbarName = "Dance Menu", IsEnabled = true };
        var bars = new[] { dance, plugins, duplicate };
        var options = new JsonSerializerOptions { IncludeFields = true };
        var snapshot = JsonSerializer.Serialize(bars, options);

        Check(!HotbarVisibilityCommands.ShowOnly(bars, "Missing")
            && !HotbarVisibilityCommands.ToggleOnly(bars, "Missing")
            && JsonSerializer.Serialize(bars, options) == snapshot,
            "Unknown targets leave every bar and setting unchanged");
        Check(HotbarVisibilityCommands.ShowOnly(bars, "dAnCe MeNu")
            && dance.IsEnabled && !plugins.IsEnabled && !duplicate.IsEnabled,
            "Showonly matches names with spaces case-insensitively and opens exactly one duplicate");
        plugins.IsEnabled = true;
        Check(HotbarVisibilityCommands.ToggleOnly(bars, "Dance Menu") && bars.All(b => !b.IsEnabled),
            "Toggleonly closes an open target and every other bar");
        plugins.IsEnabled = true;
        Check(HotbarVisibilityCommands.ToggleOnly(bars, "Dance Menu")
            && dance.IsEnabled && !plugins.IsEnabled && !duplicate.IsEnabled,
            "Toggleonly opens a closed target and closes other bars");
        HotbarVisibilityCommands.HideAll(bars);
        Check(bars.All(b => !b.IsEnabled), "Hideall closes enabled and already-disabled bars");
        HotbarVisibilityCommands.HideAll(Array.Empty<HotbarConfig>());
        Check(!HotbarVisibilityCommands.ShowOnly(Array.Empty<HotbarConfig>(), "Dance Menu")
            && !HotbarVisibilityCommands.ToggleOnly(Array.Empty<HotbarConfig>(), "Dance Menu"),
            "Empty configurations are safe");
        var saved = JsonSerializer.Deserialize<HotbarConfig[]>(JsonSerializer.Serialize(bars, options), options)!;
        Check(saved.All(b => !b.IsEnabled) && saved[0].CloseAfterUse && saved[0].Guid == dance.Guid,
            "Visibility persists without changing other bar settings");
    }

    private static void Check(bool condition, string description) {
        if (!condition) throw new InvalidOperationException(description);
        Console.WriteLine("PASS: " + description);
    }
}
