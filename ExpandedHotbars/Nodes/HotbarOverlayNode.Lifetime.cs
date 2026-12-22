using System.Numerics;
using ExpandedHotbars.Classes;
using KamiToolKit.Core.Extensions;
using KamiToolKit.UI.Nodes.Components;

namespace ExpandedHotbars.Nodes;

public sealed partial class HotbarOverlayNode {
    private readonly RetainedSlots<(int Row, int Column), HotbarNode> manualSlots = new(node => {
        node.KeyBind = null;
        node.IsClickable = false;
        node.IsDraggable = false;
        node.IsVisible = false;
    });
    private readonly RetainedSlots<string, FavouritePluginSlotNode> favouriteSlots = new(node => {
        node.AllowClicking = false;
        node.IsVisible = false;
        node.Plugin = null;
    });
    private uint nextFavouriteId = 30000;
    private bool retiring;
    private readonly RemovalDelay removal = new();

    private HotbarSlotNode CreateManualSlot(int row, int column) {
        // A fixed stride preserves IDs and callback coordinates across grid changes.
        var node = new HotbarSlotNode {
            NodeId = (uint)(2 + row * 50 + column),
            Size = new Vector2(44),
            OnActionInvoked = OnActionInvoked,
        };
        node.OnPayloadAccepted += (_, _) => {
            if (!retiring && node.IsVisible) OnPayloadAccepted(node, row, column);
        };
        node.OnDiscard += _ => {
            if (!retiring && node.IsVisible) OnPayloadDiscard(row, column);
        };
        node.AttachNode(this);
        return node;
    }

    internal void Retire() {
        retiring = true;
        IsVisible = false;
        manualSlots.HideAll();
        ClearPluginNodes();
        ClearEncoreNodes();
        padlockNode.IsVisible = false;
    }

    internal unsafe bool CanRemove(bool inputBusy)
        => removal.Ready(!IsDisposed && !Node->Visible, inputBusy);
}
