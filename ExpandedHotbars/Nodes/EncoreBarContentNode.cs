using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExpandedHotbars.Classes;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;

namespace ExpandedHotbars.Nodes;

/// <summary>The same native preset/folder buttons in a bar and in its child panels.</summary>
public sealed class EncoreBarContentNode : ResNode {
    private readonly List<NodeBase> slots = [];
    private readonly EncoreNodePool<EncorePresetSlotNode> presets = new(node => {
        node.AllowClicking = false;
        node.IsVisible = false;
    });
    private readonly EncoreNodePool<EncoreFolderSlotNode> folders = new(node => {
        node.AllowClicking = false;
        node.IsVisible = false;
    });
    private uint nextId = 2;

    internal void DisableClicks() {
        foreach (var node in slots) {
            if (node is EncorePresetSlotNode preset) preset.AllowClicking = false;
            if (node is EncoreFolderSlotNode folder) folder.AllowClicking = false;
        }
    }

    private T AttachSlot<T>(T node) where T : NodeBase {
        node.NodeId = nextId++;
        node.AttachNode(this);
        return node;
    }

    private string[] keys = [];

    public void Populate(IReadOnlyList<EncoreBarEntry> entries, PluginBarLayout layout, Vector2 spacing,
        bool clickable, EncorePresetSource source, Action onPreset, Action<string> onFolder, string? openFolder, bool includePadding = true) {
        var next = entries.Select(e => e.Key).ToArray();
        if (!keys.SequenceEqual(next)) {
            var folderCount = 0;
            var presetCount = 0;
            slots.Clear();
            keys = next;
            for (var index = 0; index < entries.Count; index++) {
                var entry = entries[index];
                NodeBase node;
                if (entry.Folder is { } folder) {
                    node = folders.Acquire(folderCount++, () => {
                        var button = new EncoreFolderSlotNode { Folder = folder, Size = new Vector2(44) };
                        button.OnFolderClick = () => onFolder(button.Folder.Id);
                        return AttachSlot(button);
                    });
                }
                else node = presets.Acquire(presetCount++, () => AttachSlot(new EncorePresetSlotNode {
                    Preset = entry.Preset!, Size = new Vector2(44), OnInvoked = onPreset
                }));
                node.IsVisible = true;
                slots.Add(node);
            }
            folders.HideFrom(folderCount);
            presets.HideFrom(presetCount);
        }
        var step = new Vector2(44) + spacing;
        var inset = includePadding ? new Vector2(8) : Vector2.Zero;
        Size = new Vector2(layout.Columns, layout.Rows) * step + 2 * inset;
        for (var index = 0; index < slots.Count; index++) {
            var node = slots[index];
            node.Position = inset + layout.GetPosition(index) * step;
            if (node is EncorePresetSlotNode preset) {
                preset.Preset = entries[index].Preset!;
                preset.AllowClicking = clickable;
                preset.Refresh(source);
            }
            else if (node is EncoreFolderSlotNode folder) {
                folder.Folder = entries[index].Folder!;
                folder.AllowClicking = clickable;
                folder.Refresh(source, openFolder == folder.Folder.Id);
            }
        }
    }

    public PopupBounds? FolderBounds(string id) {
        var index = Array.IndexOf(keys, "folder:" + id);
        return index < 0 ? null : new PopupBounds(Position + slots[index].Position, new Vector2(44));
    }
}
