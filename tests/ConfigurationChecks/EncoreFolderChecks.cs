using System.Numerics;
using System.Text.Json;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;

internal static class EncoreFolderChecks {
    public static void Run() {
        foreach (var direction in Enum.GetValues<PluginFillDirection>())
        foreach (var reverse in new[] { false, true })
        for (var count = 1; count <= 23; count++) {
            var layout = PluginBarLayout.Create(count, 5, 5, direction, reverse, true);
            var vertical = direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
            var points = Enumerable.Range(0, count).Select(layout.GetPosition).ToArray();
            Check(points.Distinct().Count() == count, "Centred entries overlap");
            Check(points.All(p => p.X >= 0 && p.X < layout.Columns && p.Y >= 0 && p.Y < layout.Rows), "Centred entry outside layout");
            foreach (var group in points.GroupBy(p => vertical ? p.X : p.Y)) {
                var values = group.Select(p => vertical ? p.Y : p.X).ToArray();
                Check(Math.Abs(values.Average() - 2) < .0001f, "Occupied group is not centred");
                for (var i = 1; i < values.Length; i++) Check(values[i - 1] - values[i] == 1, "New entry did not fill left/up");
            }
            var legacy = PluginBarLayout.Create(count, 5, 5, direction, reverse);
            for (var index = 0; index < count; index++) {
                var (row, column) = legacy.GetSlot(index);
                Check(legacy.GetPosition(index) == new Vector2(column, row), "Opt-out moved an existing slot");
            }
        }
        var pair = PluginBarLayout.Create(2, 5, 1, PluginFillDirection.LeftToRight, centerFill: true);
        Check(pair.GetPosition(0).X == 2.5f && pair.GetPosition(1).X == 1.5f, "Even counts must use half slots");
        var options = new JsonSerializerOptions { IncludeFields = true };
        var old = JsonSerializer.Deserialize<EncorePresets>("{\"IncludeSubfolders\":false}", options)!;
        Check(!old.CenterFill && !old.FolderNavigation && !old.IncludeSubfolders, "New options changed legacy behaviour");
        var bar = new HotbarConfig();
        bar.ExtraFeatures.Add(new EncorePresets { CenterFill = true, FolderNavigation = true, FolderId = "dances", IncludeSubfolders = false });
        bar.ExtraFeatures.Add(new FavouritePlugins { CenterFill = true });
        var saved = JsonSerializer.Deserialize<HotbarConfig>(JsonSerializer.Serialize(bar, options), options)!;
        Check(saved.ExtraFeatures[0] is EncorePresets { CenterFill: true, FolderNavigation: true, FolderId: "dances", IncludeSubfolders: false }
            && saved.ExtraFeatures[1] is FavouritePlugins { CenterFill: true }, "Options did not survive export/import");
        var catalog = EncorePresetCatalog.Parse("""
          {"Presets":[{"Id":"r","ChatCommand":"r","FolderId":"dances"},
            {"Id":"s","ChatCommand":"s","FolderId":"solo"},{"Id":"p","ChatCommand":"p","FolderId":"pop"},
            {"Id":"o","ChatCommand":"o","FolderId":"other"},{"Id":"loose","ChatCommand":"loose"},
            {"Id":"stale","ChatCommand":"stale","FolderId":"deleted"}],
           "Folders":[{"Id":"dances","Name":"Dances"},{"Id":"solo","Name":"Solo","ParentFolderId":"dances"},
            {"Id":"duo","Name":"Duo","ParentFolderId":"dances"},{"Id":"pop","Name":"Pop","ParentFolderId":"solo"},
            {"Id":"other","Name":"Other"},{"Id":"routine","Name":"Routine","IsRoutineFolder":true}],
           "FolderOrder":["duo","solo","dances"],"FavoritePresetIds":["p"]}
          """);
        Check(catalog.Children(false, "dances").Select(e => e.Key).SequenceEqual(["folder:duo", "folder:solo", "preset:r"]),
            "Selected folder must expose immediate children only, using Encore order");
        Check(catalog.Children(false, "solo").Select(e => e.Key).SequenceEqual(["folder:pop", "preset:s"]), "Nested level was flattened");
        Check(catalog.Children(true, "dances").Single().Folder?.Id == "solo", "Favourites lost matching preset ancestors");
        Check(catalog.Children(false, null).Where(e => e.Preset is not null).Select(e => e.Preset!.Id).SequenceEqual(["loose", "stale"]),
            "Root lost unfiled presets or exposed another folder's presets");
        var nav = new EncoreFolderNavigation();
        nav.Toggle(0, "solo");nav.Toggle(1, "pop");nav.Toggle(2, "solo");
        Check(nav.Path.SequenceEqual(["solo", "pop"]), "Cycle was allowed");
        nav.Toggle(0, "duo");Check(nav.Path.SequenceEqual(["duo"]), "Sibling selection left stale descendants");
        nav.Toggle(0, "duo");Check(nav.Path.Count == 0, "Folder button did not close its subtree");
        nav.Toggle(0, "solo");nav.Toggle(1, "pop");catalog.Folders.RemoveAll(f => f.Id == "pop");nav.Validate(catalog, "dances", false);
        Check(nav.Path.SequenceEqual(["solo"]), "Removed folder left a stale panel");
        nav.Validate(catalog, "other", false);Check(nav.Path.Count == 0, "Changed root exposed unrelated branch");
        Check(EncoreFolderIcons.Slug("Pop & K-Pop") == "pop-k-pop" && EncoreFolderIcons.Slug("../Scenes\\") == "scenes", "Unsafe folder icon slug");
        Check(EncoreFolderIcons.Find(Path.GetTempPath(), "../../not-present") is null, "Missing icon must use fallback");
        foreach (var scale in new[] { .5f, 1f, 1.5f, 3f })
        foreach (var direction in Enum.GetValues<PluginFillDirection>()) {
            var available = new Vector2(1280, 720) / scale;
            var first = EncorePopupPage.Create(1000, 0, 5, 5, direction, true, true, new Vector2(44, 48), available);
            var visited = new List<int>();
            for (var page = 0; page < first.PageCount; page++) {
                var current = EncorePopupPage.Create(1000, page, 5, 5, direction, true, true, new Vector2(44, 48), available);
                Check(current.Size.X <= available.X && current.Size.Y <= available.Y, "Popup exceeded scaled viewport");
                visited.AddRange(Enumerable.Range(current.Start, current.Count));
                for (var slot = 0; slot < current.Count; slot++) {
                    var pos = new Vector2(8) + current.Layout.GetPosition(slot) * new Vector2(44, 48);
                    Check(pos.X >= 0 && pos.Y >= 0 && pos.X + 44 <= current.Size.X && pos.Y + 44 <= current.Size.Y - 32, "Paged entry overlaps footer");
                }
            }
            Check(visited.SequenceEqual(Enumerable.Range(0, 1000)), "Paging skipped or duplicated presets");
        }
        var screen = new Vector2(1920,1080);var size = new Vector2(250,200);
        var bottom = new PopupBounds(new Vector2(0,1020), new Vector2(250,60));
        var posBottom = EncorePopupPlacement.Place(new PopupBounds(new Vector2(5,1028),new Vector2(44)),bottom,size,screen,false,false);
        Check(posBottom.X == 0 && posBottom.Y + size.Y < bottom.Position.Y, "Bottom-left panel must open above on screen");
        var left = new PopupBounds(Vector2.Zero,new Vector2(60,250));
        var posLeft = EncorePopupPlacement.Place(new PopupBounds(new Vector2(8),new Vector2(44)),left,size,screen,true,false);
        Check(posLeft.X > left.End.X && posLeft.Y >= 0, "Left-mounted bar must open inward");
        var right = new PopupBounds(new Vector2(1860,0),new Vector2(60,250));
        var posRight = EncorePopupPlacement.Place(new PopupBounds(right.Position+new Vector2(8),new Vector2(44)),right,size,screen,true,true);
        Check(posRight.X + size.X < right.Position.X, "Right anchor must extend left");
        Console.WriteLine("PASS: Opt-in centred fill, rooted folder navigation, saved filters, cycle/deletion guards, paged content and scaled screen-edge placement");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
