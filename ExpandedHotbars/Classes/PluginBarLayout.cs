using System;
using System.Numerics;
using ExpandedHotbars.Extras;

namespace ExpandedHotbars.Classes;

public readonly record struct PluginBarLayout(int Columns, int Rows, PluginFillDirection Direction, bool ReverseWrap = false, bool CenterFill = false, int Count = 0) {
    public static PluginBarLayout Create(int count, int width, int height, PluginFillDirection direction, bool reverseWrap = false, bool centerFill = false) {
        width = Math.Clamp(width, 1, 50);
        height = Math.Clamp(height, 1, 50);
        count = Math.Max(count, 0);
        return direction switch {
            PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop =>
                new(Math.Max(1, (count + height - 1) / height), height, direction, reverseWrap, centerFill, count),
            _ => new(width, Math.Max(1, (count + width - 1) / width), direction, reverseWrap, centerFill, count),
        };
    }

    /// <summary>Keep groups on the slot grid, using the fill direction when an exact centre falls between slots.</summary>
    public Vector2 GetPosition(int index) {
        if (!CenterFill) {
            var (row, column) = GetSlot(index);
            return new Vector2(column, row);
        }
        var vertical = Direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop;
        var length = vertical ? Rows : Columns;
        var group = index / length;
        var occupied = Math.Min(length, Count - group * length);
        var forward = Direction is PluginFillDirection.LeftToRight or PluginFillDirection.TopToBottom;
        var start = (length - occupied + (forward ? 1 : 0)) / 2;
        var position = start + (forward ? index % length : occupied - 1 - index % length);
        if (ReverseWrap) group = (vertical ? Columns : Rows) - 1 - group;
        return vertical ? new Vector2(group, position) : new Vector2(position, group);
    }

    public (int Row, int Column) GetSlot(int index) {
        var (row, column) = Direction switch {
            PluginFillDirection.RightToLeft => (index / Columns, Columns - 1 - index % Columns),
            PluginFillDirection.TopToBottom => (index % Rows, index / Rows),
            PluginFillDirection.BottomToTop => (Rows - 1 - index % Rows, index / Rows),
            _ => (index / Columns, index % Columns),
        };
        if (ReverseWrap) {
            if (Direction is PluginFillDirection.TopToBottom or PluginFillDirection.BottomToTop) {
                column = Columns - 1 - column;
            }
            else {
                row = Rows - 1 - row;
            }
        }
        return (row, column);
    }
}
