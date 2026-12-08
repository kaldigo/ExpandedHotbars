using System;
using System.Numerics;
using ExpandedHotbars.Extras;

namespace ExpandedHotbars.Classes;

public readonly record struct EncorePopupPage(PluginBarLayout Layout, int Start, int Count, int Page, int PageCount, Vector2 Size, float FooterHeight) {
    public static EncorePopupPage Create(int count, int page, int width, int height, PluginFillDirection direction,
        bool reverse, bool centre, Vector2 step, Vector2 available) {
        step = Vector2.Max(step, Vector2.One);
        var maxColumns = Math.Clamp((int)(available.X / step.X), 1, 50);
        var maxRows = Math.Clamp((int)(available.Y / step.Y), 1, 50);
        var vertical = direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
        width = Math.Clamp(width, 1, maxColumns);
        height = Math.Clamp(height, 1, maxRows);
        var capacity = width * (vertical ? height : maxRows);
        var footer = count > capacity ? 32 : 0;
        if (footer > 0) {
            maxRows = Math.Clamp((int)((available.Y - footer) / step.Y), 1, 50);
            height = Math.Min(height, maxRows);
            capacity = width * (vertical ? height : maxRows);
        }
        var pages = Math.Max(1, (count + capacity - 1) / capacity);
        page = Math.Clamp(page, 0, pages - 1);
        var start = page * capacity;
        var shown = Math.Min(Math.Max(0, count - start), capacity);
        var layout = PluginBarLayout.Create(shown, width, height, direction, reverse, centre);
        layout = layout with { Columns = width };
        var size = new Vector2(layout.Columns, layout.Rows) * step + new Vector2(0, footer);
        return new(layout, start, shown, page, pages, size, footer);
    }
}
