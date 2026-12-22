using ExpandedHotbars.Classes;

internal static class EncoreBrowsingChecks {
    public static void Run() {
        CheckPopupLifetime();
        var catalog = EncorePresetCatalog.Parse("""
          {"Presets":[
            {"Id":"disabled","FolderId":"disabled","ChatCommand":"disabled","Enabled":false},
            {"Id":"invalid","FolderId":"invalid","ChatCommand":""},
            {"Id":"leaf-preset","FolderId":"leaf","ChatCommand":"leaf"},
            {"Id":"direct","FolderId":"mixed","ChatCommand":"direct"},
            {"Id":"nested-preset","FolderId":"nested","ChatCommand":"nested"}],
           "Folders":[
            {"Id":"empty","Name":"Empty"},{"Id":"disabled","Name":"Disabled"},{"Id":"invalid","Name":"Invalid"},
            {"Id":"chain","Name":"Chain"},{"Id":"middle","Name":"Middle","ParentFolderId":"chain"},
            {"Id":"leaf","Name":"Leaf","ParentFolderId":"middle"},
            {"Id":"mixed","Name":"Mixed"},{"Id":"nested","Name":"Nested","ParentFolderId":"mixed"},
            {"Id":"empty-parent","Name":"Empty Parent"},{"Id":"empty-child","Name":"Empty Child","ParentFolderId":"empty-parent"}],
           "FavoritePresetIds":["leaf-preset"]}
          """);
        Check(catalog.Children(false, null).Select(e => e.Key).SequenceEqual(["folder:chain", "folder:mixed"]),
            "Empty, disabled-only, invalid-command-only and recursively empty folders must be omitted");
        Check(catalog.Children(false, "chain").Single().Preset?.Id == "leaf-preset", "Single-folder chains must open through to presets");
        Check(catalog.Children(false, "mixed").Select(e => e.Key).SequenceEqual(["folder:nested", "preset:direct"]),
            "A direct preset alongside one folder must prevent collapsing that level");
        Check(catalog.Children(true, null).Single().Preset?.Id == "leaf-preset", "Favourite filtering must apply before pruning and collapsing");
        Check(catalog.Children(false, "empty-parent").Count == 0, "Empty descendant chains must not produce a folder button");
        var cyclic = EncorePresetCatalog.Parse("""
          {"Presets":[{"Id":"p","ChatCommand":"p","FolderId":"b"}],
           "Folders":[{"Id":"a","Name":"A","ParentFolderId":"b"},{"Id":"b","Name":"B","ParentFolderId":"a"}]}
          """);
        Check(cyclic.Children(false, "a").Single().Preset?.Id == "p", "Cycles must terminate without exposing a repeated folder");
        cyclic.Presets.Clear();
        Check(cyclic.Children(false, "a").Count == 0, "Empty cycles must be pruned");
        var branches = EncorePresetCatalog.Parse("""
          {"Presets":[{"Id":"p","ChatCommand":"p","FolderId":"left"},{"Id":"q","ChatCommand":"q","FolderId":"right"}],
           "Folders":[{"Id":"root","Name":"Root"},{"Id":"skip","Name":"Skip","ParentFolderId":"root"},
            {"Id":"left","Name":"Left","ParentFolderId":"skip"},{"Id":"right","Name":"Right","ParentFolderId":"skip"}]}
          """);
        var navigation = new EncoreFolderNavigation();navigation.Toggle(0, "left");navigation.Validate(branches, "root", false);
        Check(navigation.Path.SequenceEqual(["left"]), "Navigation must validate visible branches through collapsed ancestors");
        branches.Presets.RemoveAll(p => p.Id == "q");navigation.Validate(branches, "root", false);
        Check(navigation.Path.Count == 0 && branches.Children(false, "root").Single().Preset?.Id == "p",
            "Emptying a sibling should collapse the root and discard stale open panels");

        var cache = new RetainedResourceCache<SharedResource>();
        var original = new SharedResource();cache.Store("file:Example.png", original);
        var firstButton = cache.Find("FILE:example.png")!.Share();firstButton.Dispose();
        Check(original.Owner.References == 1 && ReferenceEquals(cache.Find("file:example.png"), original),
            "Closing one button must preserve the cached icon for reuse");
        var secondButton = cache.Find("file:Example.png")!.Share();
        var replacement = new SharedResource();cache.Store("file:Example.png", replacement);
        Check(original.Owner.References == 1 && replacement.Owner.References == 1, "Replacing a cached icon must not dispose a live button's reference");
        secondButton.Dispose();Check(original.Owner.References == 0, "Old icon must release once its last view closes");
        cache.Remove("FILE:example.png");Check(replacement.Owner.References == 0 && cache.Find("file:Example.png") is null, "Removed entry must release its ownership");
        var last = new SharedResource();cache.Store("last", last);cache.Dispose();cache.Dispose();
        Check(last.Owner.References == 0 && cache.Find("last") is null, "Plugin unload must release cached resources exactly once");
        var late = new SharedResource();cache.Store("late", late);Check(late.Owner.References == 0, "Late resources must not survive unload");
        Console.WriteLine("PASS: Empty folder pruning, single-folder chain collapse, filtered navigation, cycles and retained icon lifetime across reopening/replacement/unload");
    }

    private static void CheckPopupLifetime() {
        var hidden = new List<object>();
        var disposed = new HashSet<object>();
        var pool = new EncoreNodePool<object>(hidden.Add);
        var parent = pool.Acquire(0, () => new object());
        var child = pool.Acquire(1, () => new object());
        pool.HideFrom(1);
        Check(hidden.SequenceEqual(new[] { child }), "Closing a child must preserve its parent");
        pool.HideFrom(0);
        pool.HideFrom(0);
        Check(hidden.SequenceEqual(new[] { child, parent }), "Repeated hidden updates must be harmless");
        for (var i = 0; i < 100; i++) {
            Check(pool.Acquire(0, () => new object()) == parent, "Reopening must reuse the parent");
            Check(pool.Acquire(1, () => new object()) == child, "Reopening must reuse the child");
            pool.HideFrom(0);
        }
        void Release(object node) => Check(disposed.Add(node), "Double disposal");
        pool.Clear(Release);
        pool.Clear(Release);
        Check(disposed.SetEquals(new[] { parent, child }), "Release all retained nodes only at teardown");
    }

    private sealed class Owner { public int References = 1; }
    private sealed class SharedResource : IDisposable {
        public Owner Owner { get; }
        private bool disposed;
        public SharedResource() { Owner = new(); }
        private SharedResource(Owner owner) { Owner = owner;Owner.References++; }
        public SharedResource Share() => new(Owner);
        public void Dispose() {
            if (disposed) throw new InvalidOperationException("Resource disposed twice");
            disposed = true;Owner.References--;
        }
    }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
