using System.Text.Json;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;

internal static class EncorePresetChecks {
    public static void Run() {
        Check(!typeof(EncorePresetCatalog).Assembly.GetReferencedAssemblies().Any(a => a.Name == "Encore"),
            "Encore is not a required assembly dependency");
        var missingSource = new EncorePresetSource(Path.Combine(Path.GetTempPath(), "Encore-absent-" + Guid.NewGuid(), "Encore.json"));
        missingSource.Refresh();
        Check(missingSource.Error is not null && missingSource.Catalog.Presets.Count == 0 && !missingSource.Run("missing"),
            "missing Encore configuration is isolated and cannot dispatch a command");
        var catalog = EncorePresetCatalog.Parse("""
            {
              "$type":"Encore.Configuration, Encore",
              "Presets":[
                {"Id":"a","Name":"Dance A","ChatCommand":"dancea","IconId":123,"CustomIconPath":"C:\\icons\\a.png","FolderId":"root"},
                {"Id":"b","Name":"Dance B","ChatCommand":"/DANCEB","FolderId":"child"},
                {"Id":"c","Name":"Other","ChatCommand":"other"},
                {"Id":"d","ChatCommand":"disabled","Enabled":false},
                {"Id":"e","ChatCommand":""},
                {"Id":"f","ChatCommand":"encore"},
                {"Id":"g","ChatCommand":"bad command"}
              ],
              "FavoritePresetIds":["b","c","removed"],
              "Folders":[{"Id":"root","Name":"Dances"},{"Id":"child","Name":"Slow","ParentFolderId":"root"}]
            }
            """);
        Check(catalog.Select(false, null, true).Select(p => p.Id).SequenceEqual(["a", "b", "c"]), "enabled, runnable presets retain saved order");
        Check(catalog.Select(true, null, true).Select(p => p.Id).SequenceEqual(["b", "c"]), "favourites use Encore IDs");
        Check(catalog.Select(true, "root", true).Single().Id == "b", "folder and favourite filters intersect and include descendants");
        Check(catalog.Select(false, "root", false).Single().Id == "a", "exact folder excludes descendants");
        Check(catalog.Select(false, "deleted", true).Count == 0, "missing folder does not expose other presets");
        Check(catalog.Presets[0].IconId == 123 && catalog.Presets[0].CustomIconPath == @"C:\icons\a.png", "game and custom icon metadata survives parsing");
        catalog.Folders[0].ParentFolderId = "child";
        Check(catalog.Select(false, "root", true).Count == 2, "cyclic folders terminate without duplicate presets");
        string? executed = null;
        Check(catalog.TryRun("b", _ => true, command => { executed = command; return true; }) && executed == "/danceb", "click dispatches Encore command instead of base emote");
        catalog.Presets[1].ChatCommand = "renamed";
        Check(catalog.TryRun("b", _ => true, command => { executed = command; return true; }) && executed == "/renamed", "stable ID resolves a renamed command");
        foreach (var id in new[] { "d", "e", "f", "g", "missing" }) {
            Check(!catalog.TryRun(id, _ => true, _ => throw new Exception("Unexpected dispatch")), "unavailable or invalid preset blocked: " + id);
        }
        Check(!catalog.TryRun("a", _ => false, _ => throw new Exception("Unexpected dispatch")), "unloaded or unregistered command does not execute");
        Check(!catalog.TryRun("a", _ => true, _ => false), "rejected command does not report success");
        foreach (var json in new[] { "{", "null", "{}", "{\"Presets\":null}", "{\"Presets\":[null]}" }) {
            try { EncorePresetCatalog.Parse(json); throw new Exception("Invalid config accepted"); }
            catch (JsonException) { }
        }
        var options = new JsonSerializerOptions { IncludeFields = true };
        var legacyFeature = JsonSerializer.Deserialize<EncorePresets>("""{"Enabled":true,"FavouritesOnly":true,"FolderId":"child"}""", options)!;
        Check(legacyFeature.Direction == PluginFillDirection.LeftToRight && !legacyFeature.ReverseWrap && legacyFeature.FavouritesOnly && legacyFeature.FolderId == "child",
            "existing Encore bars retain left-to-right fill and saved filters");
        var bar = new HotbarConfig();
        bar.ExtraFeatures.Add(new EncorePresets { Enabled = true, FavouritesOnly = true, FolderId = "child", IncludeSubfolders = false });
        var restored = JsonSerializer.Deserialize<HotbarConfig>(JsonSerializer.Serialize(bar, options), options)!;
        Check(restored.ExtraFeatures.Single() is EncorePresets { Enabled: true, FavouritesOnly: true, FolderId: "child", IncludeSubfolders: false }, "Encore feature filters survive hotbar export/import");
        foreach (var direction in Enum.GetValues<PluginFillDirection>()) {
            foreach (var reverseWrap in new[] { false, true }) {
                var feature = (EncorePresets)bar.ExtraFeatures.Single();
                feature.Direction = direction;
                feature.ReverseWrap = reverseWrap;
                var roundTrip = JsonSerializer.Deserialize<HotbarConfig>(JsonSerializer.Serialize(bar, options), options)!;
                var savedFeature = (EncorePresets)roundTrip.ExtraFeatures.Single();
                Check(savedFeature.Direction == direction && savedFeature.ReverseWrap == reverseWrap &&
                    savedFeature is { FavouritesOnly: true, FolderId: "child", IncludeSubfolders: false },
                    "all Encore fill/wrap settings and filters survive export/import");
            }
        }
        Console.WriteLine("PASS: Encore fill settings preserve legacy defaults and all eight direction/wrap combinations survive export/import");
        Console.WriteLine("PASS: Encore metadata, filters, command dispatch, malformed configuration, feature persistence and missing optional plugin");
    }

    private static void Check(bool condition, string message) {
        if (!condition) throw new InvalidOperationException(message);
    }
}
