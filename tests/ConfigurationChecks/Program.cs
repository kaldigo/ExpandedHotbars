using System.Reflection;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using ExpandedHotbars.Configuration;

// Load the real plugin's managed data types without starting Dalamud or native UI.
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var references = Environment.GetEnvironmentVariable("DALAMUD_HOME")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher/addon/Hooks/dev");
AssemblyLoadContext.Default.Resolving += (_, name) => {
    foreach (var folder in new[] { Path.Combine(root, "ExpandedHotbars/bin/Release"), references }) {
        var path = Path.Combine(folder, name.Name + ".dll");
        if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
    }
    return null;
};
RunChecks();

[MethodImpl(MethodImplOptions.NoInlining)]
static void RunChecks() {
    if (Environment.GetEnvironmentVariable("EXPECTED_PLUGIN_VERSION") is { } expectedVersion) {
        Check(typeof(HotbarConfig).Assembly.GetName().Version?.ToString() == expectedVersion, "DLL assembly version matches the planned update version");
    }
    var options = new JsonSerializerOptions { IncludeFields = true };
    var sharedBar = new HotbarConfig { HotbarName = "Shared", Position = new Vector2(1280, 720), Scale = 1.2f };
    var sharingText = JsonSerializer.Serialize(new[] { sharedBar }, options);
    var parsedSharing = ExpandedHotbars.Classes.SharingBridge.ParsePayload(sharingText).Single();
    Check(parsedSharing.Position == sharedBar.Position && parsedSharing.Scale == sharedBar.Scale && parsedSharing.Guid == sharedBar.Guid,
        "Sharing payload preserves existing bar identity and geometry before append-only import assigns a new ID");
    foreach (var invalidSharing in new[] {
        "[{\"HotbarName\":\"Bad\",\"Scale\":0}]",
        "[{\"HotbarName\":\"Bad\",\"Size\":{\"X\":500,\"Y\":1}}]",
        "[{\"HotbarName\":\"Bad\",\"Size\":{\"X\":1.5,\"Y\":1}}]",
        "[{\"HotbarName\":\"Bad\",\"ShowConditions\":null}]",
    }) {
        try { ExpandedHotbars.Classes.SharingBridge.ParsePayload(invalidSharing); throw new Exception("Invalid sharing payload accepted"); }
        catch (InvalidDataException) { }
    }
    Check(true, "Sharing rejects invalid scale, oversized/fractional grids and missing conditions before creating native nodes");
    var legacy = JsonSerializer.Deserialize<HotbarConfig>("{\"HotbarName\":\"Legacy\",\"IsEnabled\":true}", options)!;
    Check(!legacy.CloseAfterUse && !legacy.TryCloseAfterUse() && legacy.IsEnabled, "Legacy settings keep the bar open");
    Check(!legacy.AllowInPvP && !new HotbarConfig().AllowInPvP, "Legacy and new bars keep PvP hidden by default");
    var pvpBar = new HotbarConfig { AllowInPvP = true };
    var restoredPvP = JsonSerializer.Deserialize<HotbarConfig>(JsonSerializer.Serialize(pvpBar, options), options)!;
    Check(restoredPvP.AllowInPvP && restoredPvP.Guid == pvpBar.Guid && !legacy.AllowInPvP,
        "PvP opt-in survives saving and affects only the selected bar");
    var legacyPosition = JsonSerializer.Deserialize<HotbarConfig>("""{"Position":{"X":2462,"Y":547},"ShowPadlockButton":true}""", options)!;
    Check(legacyPosition.Position == new Vector2(2462, 547), "Existing export coordinates load without migration");
    var positioned = new HotbarConfig { Position = Vector2.Zero, HasCustomPosition = true };
    var restoredPosition = JsonSerializer.Deserialize<HotbarConfig>(JsonSerializer.Serialize(positioned, options), options)!;
    Check(restoredPosition.HasCustomPosition && restoredPosition.Position == Vector2.Zero, "Explicit top-left position survives export and reload");
    var first = new HotbarConfig { CloseAfterUse = true };
    var other = new HotbarConfig { CloseAfterUse = true };
    Check(first.TryCloseAfterUse() && !first.IsEnabled && other.IsEnabled, "Closing affects only the chosen bar");
    Check(!first.TryCloseAfterUse(), "Already-closed bars do not close or save again");
    var saved = JsonSerializer.Serialize(first, options);
    var loaded = JsonSerializer.Deserialize<HotbarConfig>(saved, options)!;
    Check(loaded.CloseAfterUse && !loaded.IsEnabled && loaded.Guid == first.Guid, "Option, closed state and identity survive saving");
    loaded.IsEnabled = true; // The existing show/toggle/config controls reopen the bar.
    Check(loaded.TryCloseAfterUse() && !loaded.IsEnabled, "Reopened bars close on their next activation");
    var ordinary = new HotbarConfig();
    Check(!ordinary.TryCloseAfterUse() && ordinary.IsEnabled, "New bars default to leaving actions open");
    PluginBarChecks.Run();
    EncorePresetChecks.Run();
    HotbarAnchorChecks.Run();
    HotbarVisibilityChecks.Run();
    EncoreFolderChecks.Run();
    EncoreBrowsingChecks.Run();
    SlotLifetimeChecks.Run();
}

static void Check(bool condition, string description) {
    if (!condition) throw new InvalidOperationException(description);
    Console.WriteLine("PASS: " + description);
}
