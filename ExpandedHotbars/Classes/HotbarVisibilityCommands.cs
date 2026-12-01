using System;
using System.Collections.Generic;
using System.Linq;
using ExpandedHotbars.Configuration;

namespace ExpandedHotbars.Classes;

public static class HotbarVisibilityCommands {
    public static void HideAll(IEnumerable<HotbarConfig> hotbars) {
        foreach (var hotbar in hotbars) hotbar.IsEnabled = false;
    }

    public static bool ShowOnly(IReadOnlyList<HotbarConfig> hotbars, string name) => SetOnly(hotbars, name, false);

    public static bool ToggleOnly(IReadOnlyList<HotbarConfig> hotbars, string name) => SetOnly(hotbars, name, true);

    private static bool SetOnly(IReadOnlyList<HotbarConfig> hotbars, string name, bool toggle) {
        var selected = hotbars.FirstOrDefault(hotbar =>
            string.Equals(name, hotbar.HotbarName, StringComparison.InvariantCultureIgnoreCase));
        if (selected is null) return false;

        var enableSelected = !toggle || !selected.IsEnabled;
        foreach (var hotbar in hotbars) hotbar.IsEnabled = ReferenceEquals(hotbar, selected) && enableSelected;
        return true;
    }
}
