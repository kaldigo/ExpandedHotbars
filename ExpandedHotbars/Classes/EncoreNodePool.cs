using System;
using System.Collections.Generic;

namespace ExpandedHotbars.Classes;

// Native input can still reference a button after its click closes a folder.
// Keep nodes attached to their owner and reuse them by depth or slot, never by visited folder count.
internal sealed class EncoreNodePool<T>(Action<T> hide) {
    private readonly List<T> nodes = [];
    private int active;

    public T Acquire(int index, Func<T> create) {
        if (index == nodes.Count) nodes.Add(create());
        active = Math.Max(active, index + 1);
        return nodes[index];
    }

    public void HideFrom(int count) {
        while (active > count) hide(nodes[--active]);
    }

    public void Clear(Action<T> dispose) {
        HideFrom(0);
        foreach (var node in nodes) dispose(node);
        nodes.Clear();
    }
}
