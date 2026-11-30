using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Extras;

namespace ExpandedHotbars.Nodes;

public sealed partial class HotbarOverlayNode {
    private readonly List<EncorePresetSlotNode> encoreNodes = [];
    private bool showingEncore;
    private string[] encoreIds = [];

    private void UpdateEncorePresets(EncorePresets feature) {
        var source = System.HotbarController.EncorePresets;
        source.Refresh();
        var presets = source.Catalog.Select(feature.FavouritesOnly, feature.FolderId, feature.IncludeSubfolders);
        var ids = presets.Select(p => p.Id).ToArray();
        if (!showingEncore || !encoreIds.SequenceEqual(ids)) {
            foreach (var node in hotbarNodes) node.Dispose();
            hotbarNodes.Clear();
            ClearPluginNodes();
            ClearEncoreNodes();
            encoreIds = ids;
            showingEncore = true;
            for (var index = 0; index < presets.Count; index++) {
                var node = new EncorePresetSlotNode {
                    NodeId = (uint)index + 2,
                    Preset = presets[index],
                    Size = new Vector2(44, 44),
                    OnInvoked = OnActionInvoked,
                };
                node.AttachNode(this);
                encoreNodes.Add(node);
            }
        }
        var layout = PluginBarLayout.Create(presets.Count, (int)Config.Size.X, (int)Config.Size.Y, feature.Direction, feature.ReverseWrap);
        var step = new Vector2(44, 44) + Config.Spacing;
        Size = new Vector2(layout.Columns, layout.Rows) * step + new Vector2(16, 16);
        Origin = Size / 2;
        UpdateAnchor();
        padlockNode.Position = Size + new Vector2(8, -42);
        padlockNode.IsVisible = Config.ShowPadlockButton;
        EnableMoving = Config.IsMovingEnabled;
        for (var index = 0; index < encoreNodes.Count; index++) {
            var node = encoreNodes[index];
            var (row, column) = layout.GetSlot(index);
            node.Position = new Vector2(8, 8) + new Vector2(column, row) * step;
            node.Preset = presets[index];
            node.AllowClicking = Config.EnableClicking;
            node.Refresh(source);
        }
    }

    private void ClearEncoreNodes() {
        foreach (var node in encoreNodes) node.Dispose();
        encoreNodes.Clear();
        encoreIds = [];
        showingEncore = false;
    }
}
