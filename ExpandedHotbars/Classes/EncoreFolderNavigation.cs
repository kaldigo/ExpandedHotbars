using System.Collections.Generic;
using System.Linq;

namespace ExpandedHotbars.Classes;

/// <summary>Transient navigation, never written to Encore or to a saved hotbar layout.</summary>
public sealed class EncoreFolderNavigation {
    private readonly List<string> path = [];
    public IReadOnlyList<string> Path => path;
    public void Close() => path.Clear();
    public void Truncate(int count) {
        if (count >= 0 && count < path.Count) path.RemoveRange(count, path.Count - count);
    }

    public void Toggle(int depth, string folderId) {
        if (depth < 0 || depth > path.Count || path.Take(depth).Contains(folderId) || depth >= 64) return;
        var closing = depth < path.Count && path[depth] == folderId;
        path.RemoveRange(depth, path.Count - depth);
        if (!closing) path.Add(folderId);
    }

    public void Validate(EncorePresetCatalog catalog, string? root, bool favouritesOnly) {
        var seen = new HashSet<string>();
        if (root is not null) seen.Add(root);
        for (var depth = 0; depth < path.Count; depth++) {
            var id = path[depth];
            if (!seen.Add(id) || !catalog.Children(favouritesOnly, root).Any(e => e.Folder?.Id == id)) {
                path.RemoveRange(depth, path.Count - depth);
                return;
            }
            root = id;
        }
    }
}
