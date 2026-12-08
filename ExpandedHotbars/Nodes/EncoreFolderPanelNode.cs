using System;
using System.Linq;
using System.Numerics;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Extras;
using KamiToolKit.Nodes;
using KamiToolKit.Nodes.Simplified;

namespace ExpandedHotbars.Nodes;

public sealed class EncoreFolderPanelNode : ResNode {
    public string FolderId { get; }
    public EncoreBarContentNode Content { get; } = new();
    private readonly SimpleNineGridNode background;
    private readonly TextButtonNode previous;
    private readonly TextButtonNode next;
    private readonly Action pageChanged;
    private readonly TextNode emptyLabel;
    private int page;

    public EncoreFolderPanelNode(string folderId, Action onPageChanged) {
        FolderId = folderId;
        pageChanged = onPageChanged;
        background = new SimpleNineGridNode {
            TexturePath = "ui/uld/BgParts.tex", TextureSize = new Vector2(32), TextureCoordinates = new Vector2(33, 65),
            TopOffset = 8, LeftOffset = 8, RightOffset = 8, BottomOffset = 8,
        };
        background.AttachNode(this);
        Content.AttachNode(this);
        emptyLabel = new TextNode { String = "Empty folder", Position = new Vector2(8, 16), Size = new Vector2(180, 24) };
        emptyLabel.AttachNode(this);
        previous = new TextButtonNode { String = "<", Size = new Vector2(44, 28) };
        next = new TextButtonNode { String = ">", Size = new Vector2(44, 28) };
        previous.AttachNode(this);
        next.AttachNode(this);
    }

    public void Populate(EncorePresets feature, HotbarConfig config, EncorePresetSource source, Vector2 available,
        Action onPreset, Action<string> onFolder, string? openFolder) {
        var entries = source.Catalog.Children(feature.FavouritesOnly, FolderId);
        var shape = EncorePopupPage.Create(entries.Count, page, (int)config.Size.X, (int)config.Size.Y,
            feature.Direction, feature.ReverseWrap, feature.CenterFill, new Vector2(44) + config.Spacing, available);
        page = shape.Page;
        Content.Populate(entries.Skip(shape.Start).Take(shape.Count).ToArray(), shape.Layout, config.Spacing,
            config.EnableClicking, source, onPreset, onFolder, openFolder);
        Size = shape.Size;
        background.Size = Size;
        emptyLabel.IsVisible = entries.Count == 0;
        emptyLabel.Size = new Vector2(Size.X - 16, 24);
        previous.IsVisible = next.IsVisible = shape.PageCount > 1;
        previous.Position = new Vector2(8, Size.Y - 36);
        next.Position = new Vector2(Size.X - 52, Size.Y - 36);
        previous.OnClick = () => { if (config.EnableClicking && page > 0) { page--; pageChanged(); } };
        next.OnClick = () => { if (config.EnableClicking && page < shape.PageCount - 1) { page++; pageChanged(); } };
        previous.TextTooltip = "Previous page (" + (page + 1) + "/" + shape.PageCount + ")";
        next.TextTooltip = "Next page (" + (page + 1) + "/" + shape.PageCount + ")";
    }

}
