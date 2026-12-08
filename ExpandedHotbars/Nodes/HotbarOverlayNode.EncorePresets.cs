using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Extras;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Extensions;

namespace ExpandedHotbars.Nodes;

public sealed partial class HotbarOverlayNode {
    private EncoreBarContentNode? encoreContent;
    private readonly EncoreFolderNavigation encoreNavigation = new();
    private readonly List<EncoreFolderPanelNode> encorePanels = [];
    private readonly List<PopupBounds> encoreScreenBounds = [];
    private bool showingEncore;
    private (bool Tree, string? Folder, bool Favourites, bool Descendants)? encoreFilter;

    private void InitializeEncoreNavigation() => ExpandedHotbars.PluginInterface.UiBuilder.Draw += DismissEncorePanels;

    private void UpdateEncorePresets(EncorePresets feature) {
        var source = System.HotbarController.EncorePresets;
        source.Refresh();
        var filter = (feature.FolderNavigation, feature.FolderId, feature.FavouritesOnly, feature.IncludeSubfolders);
        if (encoreFilter != filter) CloseEncorePanels();
        encoreFilter = filter;
        if (!showingEncore) {
            foreach (var node in hotbarNodes) node.Dispose();
            hotbarNodes.Clear();
            ClearPluginNodes();
            encoreContent = new EncoreBarContentNode { NodeId = 10000 };
            encoreContent.AttachNode(this);
            showingEncore = true;
        }
        var entries = feature.FolderNavigation ? source.Catalog.Children(feature.FavouritesOnly, feature.FolderId)
            : source.Catalog.Select(feature.FavouritesOnly, feature.FolderId, feature.IncludeSubfolders)
                .Select(p => new EncoreBarEntry(p, null)).ToArray();
        encoreNavigation.Validate(source.Catalog, feature.FolderId, feature.FavouritesOnly);
        var layout = PluginBarLayout.Create(entries.Count, (int)Config.Size.X, (int)Config.Size.Y,
            feature.Direction, feature.ReverseWrap, feature.CenterFill);
        var step = new Vector2(44) + Config.Spacing;
        encoreContent!.Populate(entries, layout, Config.Spacing, Config.EnableClicking, source,
            OnEncorePresetInvoked, id => encoreNavigation.Toggle(0, id), encoreNavigation.Path.FirstOrDefault());
        Size = new Vector2(layout.Columns, layout.Rows) * step + new Vector2(16);
        Origin = Size / 2;
        UpdateAnchor();
        padlockNode.Position = Size + new Vector2(8, -42);
        padlockNode.IsVisible = Config.ShowPadlockButton;
        EnableMoving = Config.IsMovingEnabled;
        UpdateEncorePanels(feature, source);
    }

    private unsafe void UpdateEncorePanels(EncorePresets feature, EncorePresetSource source) {
        encoreScreenBounds.Clear();
        if (!feature.FolderNavigation) { CloseEncorePanels(); return; }
        var screen = (Vector2)AtkStage.Instance()->ScreenSize;
        var scale = Vector2.One;
        for (var node = Node; node is not null; node = node->ParentNode) scale *= new Vector2(node->GetScaleX(), node->GetScaleY());
        scale = Vector2.Max(scale, new Vector2(0.01f));
        var origin = ScreenPosition;
        var parent = new PopupBounds(origin, Size * scale);
        var ancestors = new List<PopupBounds> { parent };
        var vertical = feature.Direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
        var content = encoreContent!;
        var offset = Vector2.Zero;
        for (var depth = 0; depth < encoreNavigation.Path.Count; depth++) {
            var id = encoreNavigation.Path[depth];
            if (content.FolderBounds(id) is not { } button) { encoreNavigation.Truncate(depth); break; }
            if (depth < encorePanels.Count && encorePanels[depth].FolderId != id) TrimEncorePanels(depth);
            var level = depth;
            if (depth == encorePanels.Count) {
                var panel = new EncoreFolderPanelNode(id, () => encoreNavigation.Truncate(level + 1)) { NodeId = (uint)(20000 + depth) };
                panel.AttachNode(this);
                encorePanels.Add(panel);
            }
            var current = encorePanels[depth];
            var next = depth + 1 < encoreNavigation.Path.Count ? encoreNavigation.Path[depth + 1] : null;
            current.Populate(feature, Config, source, screen / scale, OnEncorePresetInvoked,
                folder => encoreNavigation.Toggle(level + 1, folder), next);
            var anchor = new PopupBounds(origin + (offset + button.Position) * scale, button.Size * scale);
            var placed = EncorePopupPlacement.Place(anchor, parent, current.Size * scale, screen, vertical, Config.AnchorRight, ancestors);
            current.Position = (placed - origin) / scale;
            parent = new PopupBounds(placed, current.Size * scale);
            encoreScreenBounds.Add(parent);
            ancestors.Add(parent);
            content = current.Content;
            offset = current.Position;
        }
        TrimEncorePanels(encoreNavigation.Path.Count);
    }

    private void OnEncorePresetInvoked() {
        encoreNavigation.Close();
        OnActionInvoked();
    }

    private unsafe void DismissEncorePanels() {
        if (IsDisposed || encoreNavigation.Path.Count == 0) return;
        if (!Node->Visible || ImGui.IsKeyPressed(ImGuiKey.Escape, false)) {
            encoreNavigation.Close();
            return;
        }
        if (!ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !ImGui.IsMouseClicked(ImGuiMouseButton.Right)) return;
        var mouse = ImGui.GetMousePos();
        var bounds = Bounds;
        if (new PopupBounds(bounds.TopLeft, bounds.Size).Contains(mouse) || encoreScreenBounds.Any(b => b.Contains(mouse))) return;
        encoreNavigation.Close();
    }

    private void TrimEncorePanels(int count) {
        for (var index = encorePanels.Count - 1; index >= count; index--) {
            encorePanels[index].Dispose();
            encorePanels.RemoveAt(index);
        }
    }

    private void CloseEncorePanels() {
        encoreNavigation.Close();
        TrimEncorePanels(0);
        encoreScreenBounds.Clear();
    }

    private void ClearEncoreNodes() {
        CloseEncorePanels();
        encoreContent?.Dispose();
        encoreContent = null;
        encoreFilter = null;
        showingEncore = false;
    }

    protected override void Dispose(bool isNativeDestructor) {
        ExpandedHotbars.PluginInterface.UiBuilder.Draw -= DismissEncorePanels;
        base.Dispose(isNativeDestructor);
    }
}
