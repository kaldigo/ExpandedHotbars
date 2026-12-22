using System;
using System.Collections.Generic;

namespace ExpandedHotbars.Classes;

// The parent owns attached nodes. Hiding a layout must leave native event targets alive.
internal sealed class RetainedSlots<TKey, TNode>(Action<TNode> hide) where TKey : notnull {
    private readonly Dictionary<TKey, TNode> slots = [];
    public List<TNode> Active { get; } = [];

    public TNode Activate(TKey key, Func<TNode> create) {
        if (!slots.TryGetValue(key, out var node)) slots.Add(key, node = create());
        Active.Add(node);
        return node;
    }

    public void HideAll() {
        foreach (var node in Active) hide(node);
        Active.Clear();
    }
}

// Only count framework ticks after the native overlay has actually gone invisible.
internal sealed class RemovalDelay {
    private int quietTicks;
    public bool Ready(bool hidden, bool inputBusy) {
        if (!hidden || inputBusy) quietTicks = 0;
        else quietTicks++;
        return quietTicks >= 2;
    }
}
