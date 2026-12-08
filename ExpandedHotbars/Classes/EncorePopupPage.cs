using System;
using System.Numerics;
using ExpandedHotbars.Extras;

namespace ExpandedHotbars.Classes;

public readonly record struct EncorePopupPage(PluginBarLayout Layout, int Start, int Count, int Page, int PageCount, Vector2 Size) {
    public static EncorePopupPage Create(int count, int page, int width, int height, PluginFillDirection direction,
        bool reverse, bool centre, Vector2 step, Vector2 available) {
        // Reserve a footer even on a one-page panel so future growth never pushes it off screen.
        step = Vector2.Max(step, Vector2.One);
        var maxColumns = Math.Clamp((int)((available.X - 16) / step.X), 1, 50);
        var maxRows = Math.Clamp((int)((available.Y - 48) / step.Y), 1, 50);
        var vertical = direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
        width = Math.Clamp(width, Math.Min(2, maxColumns), maxColumns);
        height = Math.Clamp(height, 1, maxRows);
        var capacity = vertical ? height * maxColumns : width * maxRows;
        var pages = Math.Max(1, (count + capacity - 1) / capacity);
        page = Math.Clamp(page, 0, pages - 1);
        var start = page * capacity;
        var shown = Math.Min(Math.Max(0, count - start), capacity);
        var layout = PluginBarLayout.Create(shown, width, height, direction, reverse, centre);
        // A vertical, very short final page still needs room for both footer buttons.
        var columns = pages > 1 ? Math.Max(Math.Min(2, maxColumns), layout.Columns) : layout.Columns;
        layout = layout with { Columns = columns };
        var size = new Vector2(layout.Columns, layout.Rows) * step + new Vector2(16, pages > 1 ? 48 : 16);
        return new(layout, start, shown, page, pages, size);
    }
}
