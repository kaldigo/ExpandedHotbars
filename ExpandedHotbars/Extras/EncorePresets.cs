using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ExpandedHotbars.Extras;

public class EncorePresets : ExtrasBase {
    public PluginFillDirection Direction = PluginFillDirection.LeftToRight;
    public bool ReverseWrap;
    public bool CenterFill;
    public bool FolderNavigation;
    public bool FavouritesOnly;
    public string? FolderId;
    public bool IncludeSubfolders = true;

    public override string Name => "Encore Presets";
    public override string Label => "Populate with Encore presets";
    public override bool HasConfiguration => true;
    public override Vector2 ConfigSize => new(440, 650);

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
        var source = System.HotbarController.EncorePresets;
        source.Refresh();
        if (ImGui.Checkbox("Favourites only", ref FavouritesOnly)) System.Config.Save();
        var folders = source.Catalog.Folders.Where(f => !f.IsRoutineFolder).ToArray();
        var selected = FolderId is null ? "All folders" : folders.FirstOrDefault(f => f.Id == FolderId)?.Name ?? "Missing folder";
        if (ImGui.BeginCombo("Folder", selected)) {
            if (ImGui.Selectable("All folders", FolderId is null)) { FolderId = null; System.Config.Save(); }
            foreach (var folder in folders) {
                if (ImGui.Selectable(folder.Name + "##" + folder.Id, FolderId == folder.Id)) {
                    FolderId = folder.Id;
                    System.Config.Save();
                }
            }
            ImGui.EndCombo();
        }
        if (ImGui.Checkbox("Browse folders in anchored panels", ref FolderNavigation)) System.Config.Save();
        if (FolderNavigation) {
            ImGui.TextWrapped("Shows direct presets and child folders. Child rows keep the width; child columns keep the height and grow sideways. Pages are used only if the contents exceed screen space. Escape or clicking outside closes the tree.");
        }
        else if (ImGui.Checkbox("Include subfolders", ref IncludeSubfolders)) System.Config.Save();
        ImGui.Separator();
        ImGui.TextWrapped("Uses preset icons and saved order from Encore. Click a preset to run its Encore command. Only enabled presets with custom commands are listed. Save changes in Encore to refresh this bar.");
        ImGui.TextWrapped("Horizontal directions keep the configured width and add rows. Vertical directions keep the configured height and add columns. Encore Presets takes priority over Favourite Plugins on the same bar. Saved hotbar actions return when this option is disabled.");
        if (!source.IsLoaded) ImGui.TextWrapped("Enable Encore to use preset buttons.");
        if (source.Error is { } error) ImGui.TextWrapped(error);
        else if (source.Catalog.Select(FavouritesOnly, FolderId, IncludeSubfolders).Count == 0)
            ImGui.TextWrapped("No presets match these filters. Presets need an enabled custom command in Encore.");
    }

    public override void Update() { }
}
