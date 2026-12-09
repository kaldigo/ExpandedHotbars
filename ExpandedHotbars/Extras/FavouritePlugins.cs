using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ExpandedHotbars.Extras;

public enum PluginFillDirection {
    LeftToRight,
    RightToLeft,
    TopToBottom,
    BottomToTop,
}

public class FavouritePlugins : ExtrasBase {
    public PluginFillDirection Direction = PluginFillDirection.LeftToRight;
    public bool ReverseWrap;
    public bool CenterFill;

    public override string Name => "Favourite Plugins";
    public override string Label => "Populate with favourite Dalamud plugins";
    public override bool HasConfiguration => true;
    public override Vector2 ConfigSize => new(400, 420);

    public override void DrawConfig() {
        string[] labels = ["Left -> Right", "Right -> Left", "Top -> Bottom", "Bottom -> Top"];
        ImGui.Text("Fill direction");
        foreach (var direction in Enum.GetValues<PluginFillDirection>()) {
            if (ImGui.RadioButton(labels[(int)direction], Direction == direction)) {
                Direction = direction;
                System.Config.Save();
            }
        }
        var vertical = Direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
        if (ImGui.Checkbox(vertical ? "Add columns right to left" : "Add rows bottom to top", ref ReverseWrap)) {
            System.Config.Save();
        }
        ImGui.TextWrapped("Reverses the order of rows or columns, keeping the selected fill direction inside each one.");
        if (ImGui.Checkbox("Fill from centre", ref CenterFill)) System.Config.Save();
        if (CenterFill) ImGui.TextWrapped("Keeps centred groups on whole slots. Fill direction controls growth and any bias: left/right for horizontal rows, up/down for columns. Five-wide right-to-left: slot 3, then slots 2-3, then 2-4.");
        ImGui.Separator();
        ImGui.TextWrapped("Dalamud is the first slot: left-click opens the plugin list; right-click opens Dalamud settings.");
        ImGui.TextWrapped("Horizontal directions keep the configured width and add rows. Vertical directions keep the configured height and add columns. The default repository comes first, then custom repositories alphabetically, with plugins alphabetical inside each group.");
        ImGui.TextWrapped("Left-click: Open. Right-click: Settings. If only one is available, both clicks use it. Saved actions return when this feature is disabled.");
        if (System.HotbarController.FavouritePlugins.Error is { } error) {
            ImGui.TextWrapped(error);
        }
    }

    // Population belongs to the owning hotbar, rather than modifying saved action data.
    public override void Update() { }
}
