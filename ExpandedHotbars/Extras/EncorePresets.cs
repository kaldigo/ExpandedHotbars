using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ExpandedHotbars.Extras;

public class EncorePresets : ExtrasBase {
    public bool FavouritesOnly;
    public string? FolderId;
    public bool IncludeSubfolders = true;

    public override string Name => "Encore Presets";
    public override string Label => "Populate with Encore presets";
    public override bool HasConfiguration => true;
    public override Vector2 ConfigSize => new(420, 340);

    public override void DrawConfig() {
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
        if (ImGui.Checkbox("Include subfolders", ref IncludeSubfolders)) System.Config.Save();
        ImGui.Separator();
        ImGui.TextWrapped("Uses preset icons and saved order from Encore. Click a preset to run its Encore command. Only enabled presets with custom commands are listed. Save changes in Encore to refresh this bar.");
        ImGui.TextWrapped("The bar fills left to right and adds rows using its configured width. Encore Presets takes priority over Favourite Plugins on the same bar. Saved hotbar actions return when this option is disabled.");
        if (!source.IsLoaded) ImGui.TextWrapped("Enable Encore to use preset buttons.");
        if (source.Error is { } error) ImGui.TextWrapped(error);
        else if (source.Catalog.Select(FavouritesOnly, FolderId, IncludeSubfolders).Count == 0)
            ImGui.TextWrapped("No presets match these filters. Presets need an enabled custom command in Encore.");
    }

    public override void Update() { }
}
