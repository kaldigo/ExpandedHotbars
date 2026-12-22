using System;
using System.Linq;
using System.Numerics;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;

namespace ExpandedHotbars.Nodes;

public sealed class EncoreFolderPanelNode : ResNode {
    public string FolderId { get; private set; }
    public EncoreBarContentNode Content { get; } = new();
    private readonly TextButtonNode next;
    private readonly Action pageChanged;
    private readonly TextNode emptyLabel;
    private int page;

    public EncoreFolderPanelNode(string folderId, Action onPageChanged) {
        FolderId = folderId;
        pageChanged = onPageChanged;
        Content.AttachNode(this);
        emptyLabel = new TextNode { String = "Empty folder", Position = new Vector2(0, 12), Size = new Vector2(180, 24) };
        emptyLabel.AttachNode(this);
        next = new TextButtonNode { String = ">", Size = new Vector2(44, 28) };
        next.AttachNode(this);
    }

    internal void HidePanel() {
        IsVisible = false;
        next.OnClick = null;
        Content.DisableClicks();
    }

    internal void ShowFolder(string id) {
        if (!IsVisible || FolderId != id) page = 0;
        FolderId = id;
        IsVisible = true;
    }

    public void Populate(EncorePresets feature, HotbarConfig config, EncorePresetSource source, Vector2 available,
        Action onPreset, Action<string> onFolder, string? openFolder) {
        var entries = source.Catalog.Children(feature.FavouritesOnly, FolderId);
        var shape = EncorePopupPage.Create(entries.Count, page, (int)config.Size.X, (int)config.Size.Y,
            feature.Direction, feature.ReverseWrap, feature.CenterFill, new Vector2(44) + config.Spacing, available);
        page = shape.Page;
        Content.Populate(entries.Skip(shape.Start).Take(shape.Count).ToArray(), shape.Layout, config.Spacing,
            config.EnableClicking, source, onPreset, onFolder, openFolder, includePadding: false);
        Size = shape.Size;
        emptyLabel.IsVisible = entries.Count == 0;
        emptyLabel.Size = new Vector2(Size.X, 24);
        next.IsVisible = shape.PageCount > 1;
        next.Position = new Vector2((Size.X - 44) / 2, Size.Y - 28);
        next.OnClick = () => { if (config.EnableClicking) { page = (page + 1) % shape.PageCount; pageChanged(); } };
        next.TextTooltip = "Next page (" + (page + 1) + "/" + shape.PageCount + "). Cycles back to the first page.";
    }

}
