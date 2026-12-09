using System.Numerics;
using System.Text.Json;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;

internal static class EncoreFolderChecks {
    public static void Run() {
        foreach (var direction in Enum.GetValues<PluginFillDirection>())
        foreach (var reverse in new[] { false, true })
        foreach (var length in new[] { 4, 5, 7 })
        for (var count = 1; count <= 23; count++) {
            var layout = PluginBarLayout.Create(count, length, length, direction, reverse, true);
            var vertical = direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
            var forward = direction is PluginFillDirection.LeftToRight or PluginFillDirection.TopToBottom;
            var points = Enumerable.Range(0, count).Select(layout.GetPosition).ToArray();
            Check(points.Distinct().Count() == count, "Centred entries overlap");
            Check(points.All(p => p.X >= 0 && p.X < layout.Columns && p.Y >= 0 && p.Y < layout.Rows), "Centred entry outside layout");
            foreach (var group in points.GroupBy(p => vertical ? p.X : p.Y)) {
                var values = group.Select(p => vertical ? p.Y : p.X).ToArray();
                var expectedCentre = (length - values.Length + (forward ? 1 : 0)) / 2 + (values.Length - 1) / 2f;
                Check(Math.Abs(values.Average() - expectedCentre) < .0001f, "Occupied group is not centred on whole slots");
                Check(values.All(p => p == MathF.Floor(p)), "Centre fill moved off the slot grid");
                for (var i = 1; i < values.Length; i++) Check(values[i] - values[i - 1] == (forward ? 1 : -1), "Centre fill ignored the selected direction");
            }
            var legacy = PluginBarLayout.Create(count, length, length, direction, reverse);
            for (var index = 0; index < count; index++) {
                var (row, column) = legacy.GetSlot(index);
                Check(legacy.GetPosition(index) == new Vector2(column, row), "Opt-out moved an existing slot");
            }
        }
        var pair = PluginBarLayout.Create(2, 5, 1, PluginFillDirection.RightToLeft, centerFill: true);
        Check(pair.GetPosition(0).X == 2 && pair.GetPosition(1).X == 1, "Two icons in a five-wide row must use slots 2-3");
        int[][] expected = [[2], [2, 1], [3, 2, 1], [3, 2, 1, 0], [4, 3, 2, 1, 0]];
        for (var count = 1; count <= 5; count++) {
            var horizontal = PluginBarLayout.Create(count, 5, 5, PluginFillDirection.RightToLeft, centerFill: true);
            var vertical = PluginBarLayout.Create(count, 5, 5, PluginFillDirection.BottomToTop, centerFill: true);
            Check(Enumerable.Range(0, count).Select(i => (int)horizontal.GetPosition(i).X).SequenceEqual(expected[count - 1]), "Five-slot horizontal sequence changed");
            Check(Enumerable.Range(0, count).Select(i => (int)vertical.GetPosition(i).Y).SequenceEqual(expected[count - 1]), "Five-slot vertical sequence changed");
        }
        int[][] expectedForward = [[2], [2, 3], [1, 2, 3], [1, 2, 3, 4], [0, 1, 2, 3, 4]];
        for (var count = 1; count <= 5; count++) {
            var horizontal = PluginBarLayout.Create(count, 5, 5, PluginFillDirection.LeftToRight, centerFill: true);
            var vertical = PluginBarLayout.Create(count, 5, 5, PluginFillDirection.TopToBottom, centerFill: true);
            Check(Enumerable.Range(0, count).Select(i => (int)horizontal.GetPosition(i).X).SequenceEqual(expectedForward[count - 1]), "Forward fill must favour right");
            Check(Enumerable.Range(0, count).Select(i => (int)vertical.GetPosition(i).Y).SequenceEqual(expectedForward[count - 1]), "Forward vertical fill must favour down");
        }
        var narrow = EncorePopupPage.Create(3, 0, 1, 5, PluginFillDirection.LeftToRight, false, true, new Vector2(44, 48), new Vector2(800));
        Check(narrow.Layout.Columns == 1 && narrow.FooterHeight == 0 && narrow.Size == new Vector2(44, 144), "One-wide child changed width or added padding");
        var ordinaryRow = EncorePopupPage.Create(3, 0, 5, 1, PluginFillDirection.LeftToRight, false, true, new Vector2(44, 48), new Vector2(800));
        Check(ordinaryRow.Layout.Columns == 5 && ordinaryRow.Size == new Vector2(220, 48) && ordinaryRow.FooterHeight == 0, "Child row must use parent width and ordinary spacing");
        var userRow = EncorePopupPage.Create(5, 0, 7, 1, PluginFillDirection.RightToLeft, true, true, new Vector2(45), new Vector2(1920, 1080));
        Check(userRow.Size == new Vector2(315, 45) && userRow.FooterHeight == 0, "Seven-wide child must have exactly the configured row dimensions");
        var userParent = new PopupBounds(new Vector2(600, 1000), new Vector2(315, 45));
        Check(EncorePopupPlacement.Place(userParent, userRow.Size, new Vector2(1920, 1080), false, false) == new Vector2(600, 955),
            "Seven-wide child did not align directly above the parent grid");
        foreach (var direction in new[] { PluginFillDirection.TopToBottom, PluginFillDirection.BottomToTop })
        foreach (var reverse in new[] { false, true })
        foreach (var centre in new[] { false, true }) {
            var child = EncorePopupPage.Create(12, 0, 1, 3, direction, reverse, centre, new Vector2(44, 48), new Vector2(800, 600));
            var normal = PluginBarLayout.Create(12, 1, 3, direction, reverse, centre);
            Check(child.PageCount == 1 && child.FooterHeight == 0 && child.Layout.Columns == 4 && child.Layout.Rows == 3,
                "Vertical child must ignore configured width and grow columns before paging");
            Check(Enumerable.Range(0, 12).All(i => child.Layout.GetPosition(i) == normal.GetPosition(i)),
                "Vertical child fill must match the normal bar in every centre/wrap mode");
        }
        var wideScreen = EncorePopupPage.Create(60, 0, 1, 1, PluginFillDirection.TopToBottom, false, false, new Vector2(40), new Vector2(3200, 500));
        Check(wideScreen.PageCount == 1 && wideScreen.Layout.Columns == 60 && wideScreen.FooterHeight == 0,
            "Vertical growth must not apply an artificial 50-column limit when the screen has room");
        var tallScreen = EncorePopupPage.Create(60, 0, 1, 1, PluginFillDirection.LeftToRight, false, false, new Vector2(40), new Vector2(500, 3200));
        Check(tallScreen.PageCount == 1 && tallScreen.Layout.Rows == 60 && tallScreen.FooterHeight == 0,
            "Horizontal growth must not apply an artificial 50-row limit when the screen has room");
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
        Check(catalog.Children(false, "dances").Select(e => e.Key).SequenceEqual(["folder:solo", "preset:r"]),
            "Selected folder must expose immediate children only, using Encore order");
        Check(catalog.Children(false, "solo").Select(e => e.Key).SequenceEqual(["folder:pop", "preset:s"]), "Nested level was flattened");
        Check(catalog.Children(true, "dances").Single().Preset?.Id == "p", "Favourite-only single-folder chains must open through to their contents");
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
                    var pos = current.Layout.GetPosition(slot) * new Vector2(44, 48);
                    if (direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop) {
                        var expectedHeight = Math.Min(5, Math.Max(1, (int)((available.Y - current.FooterHeight) / 48)));
                        Check(current.Layout.Rows == expectedHeight, "Vertical child must keep its configured height when space permits");
                    }
                    else Check(current.Layout.Columns == 5, "Horizontal child did not keep configured width");
                    Check(pos.X >= 0 && pos.Y >= 0 && pos.X + 44 <= current.Size.X && pos.Y + 44 <= current.Size.Y - current.FooterHeight, "Paged entry overlaps footer");
                }
            }
            Check(visited.SequenceEqual(Enumerable.Range(0, 1000)), "Paging skipped or duplicated presets");
        }
        var screen = new Vector2(1920,1080);var size = new Vector2(250,200);
        var bottom = new PopupBounds(new Vector2(0,1020), new Vector2(250,60));
        var posBottom = EncorePopupPlacement.Place(bottom,size,screen,false,false);
        Check(posBottom.X == 0 && posBottom.Y + size.Y == bottom.Position.Y, "Bottom-left panel must abut parent with no extra gap");
        var left = new PopupBounds(Vector2.Zero,new Vector2(60,250));
        var posLeft = EncorePopupPlacement.Place(left,size,screen,true,false);
        Check(posLeft.X == left.End.X && posLeft.Y == 25, "Left-mounted child must touch and centre on its parent");
        var right = new PopupBounds(new Vector2(1860,0),new Vector2(60,250));
        var posRight = EncorePopupPlacement.Place(right,size,screen,true,true);
        Check(posRight.X + size.X == right.Position.X, "Right anchor must extend left without extra gap");
        var parentRow = new PopupBounds(new Vector2(400, 900), new Vector2(220, 48));
        var childRow = new Vector2(220, 48);
        var childPos = EncorePopupPlacement.Place(parentRow, childRow, screen, false, false);
        Check(childPos == new Vector2(400, 852), "Child grid must be exactly one ordinary row above its parent");
        var grandchildPos = EncorePopupPlacement.Place(new PopupBounds(childPos, childRow), childRow, screen, false, false);
        Check(grandchildPos == new Vector2(400, 804), "Nested child rows must retain the same width, centre and pitch");
        Console.WriteLine("PASS: Opt-in centred fill, rooted folder navigation, saved filters, cycle/deletion guards, paged content and scaled screen-edge placement");
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
