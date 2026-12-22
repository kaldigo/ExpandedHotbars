using System;
using KamiToolKit.UI.Nodes.Components;

namespace ExpandedHotbars.Nodes;

/// <summary>
/// Reports slot activation after KamiToolKit has invoked the original action.
/// </summary>
public sealed class HotbarSlotNode : HotbarNode {
    public Action? OnActionInvoked { get; init; }

    public HotbarSlotNode() {
        // Mouse clicks use this delegate, while keybinds call the toolkit's
        // private action handler directly. Preserve both native execution paths.
        var executeSlot = OnClicked;
        OnClicked = node => {
            if (!IsVisible || !IsClickable || IsEmpty || executeSlot is null) return;

            executeSlot(node);
            OnActionInvoked?.Invoke();
        };
    }

    protected override void OnKeybindPressed() {
        if (!IsVisible || IsEmpty) return;

        base.OnKeybindPressed();
        OnActionInvoked?.Invoke();
    }
}
