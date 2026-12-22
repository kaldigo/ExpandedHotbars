using System.Collections.Generic;
using Dalamud.Plugin.Services;
using ExpandedHotbars.Nodes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace ExpandedHotbars.Classes;

public sealed partial class HotbarController {
    private readonly List<HotbarOverlayNode> pendingRemovals = [];

    // RemoveNode disposes the entire tree. Never run it from a click or addon update.
    private unsafe void ProcessRemovals(IFramework framework) {
        var stage = AtkStage.Instance();
        var input = UIInputData.Instance();
        var busy = stage is null || input is null || stage->DragDropManager.IsDragging ||
                   input->CursorInputs.MouseButtonHeldFlags != 0;
        for (var i = pendingRemovals.Count - 1; i >= 0; i--) {
            var node = pendingRemovals[i];
            if (!node.CanRemove(busy)) continue;
            pendingRemovals.RemoveAt(i);
            overlayController.RemoveNode(node);
        }
        if (pendingRemovals.Count == 0) framework.Update -= ProcessRemovals;
    }
}
