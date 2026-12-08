using System;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;

namespace ExpandedHotbars.Classes;

public readonly record struct PopupBounds(Vector2 Position, Vector2 Size) {
    public Vector2 End => Position + Size;
    public bool Contains(Vector2 point) => point.X >= Position.X && point.Y >= Position.Y && point.X <= End.X && point.Y <= End.Y;
}

public static class EncorePopupPlacement {
    /// <summary>Open above horizontal bars or inward from vertical screen-edge bars; flip before clamping.</summary>
    public static Vector2 Place(PopupBounds button, PopupBounds parent, Vector2 size, Vector2 screen, bool vertical, bool rightAnchor,
        IReadOnlyList<PopupBounds>? ancestors = null) {
        const float gap = 6;
        var above = new Vector2(button.Position.X + button.Size.X / 2 - size.X / 2, parent.Position.Y - gap - size.Y);
        var below = new Vector2(above.X, parent.End.Y + gap);
        var right = new Vector2(parent.End.X + gap, button.Position.Y + button.Size.Y / 2 - size.Y / 2);
        var left = new Vector2(parent.Position.X - gap - size.X, right.Y);
        Vector2[] candidates = vertical
            ? rightAnchor ? [left, right, above, below] : [right, left, above, below]
            : [above, below, right, left];
        // Clamp only along the edge-parallel axis first, keeping the new panel clear of its parent.
        foreach (var candidate in candidates) {
            var placed = Clamp(candidate, size, screen);
            var disjoint = placed.X + size.X <= parent.Position.X || placed.X >= parent.End.X ||
                placed.Y + size.Y <= parent.Position.Y || placed.Y >= parent.End.Y;
            if (disjoint && (ancestors is null || ancestors.All(b => Overlap(new PopupBounds(placed, size), b) == 0))) return placed;
        }
        return candidates.Select(c => Clamp(c, size, screen))
            .OrderBy(c => (ancestors ?? [parent]).Sum(b => Overlap(new PopupBounds(c, size), b))).First();
    }

    private static float Overlap(PopupBounds a, PopupBounds b) =>
        Math.Max(0, Math.Min(a.End.X, b.End.X) - Math.Max(a.Position.X, b.Position.X)) *
        Math.Max(0, Math.Min(a.End.Y, b.End.Y) - Math.Max(a.Position.Y, b.Position.Y));

    public static Vector2 Clamp(Vector2 position, Vector2 size, Vector2 screen) => new(
        Math.Clamp(position.X, 0, Math.Max(0, screen.X - size.X)),
        Math.Clamp(position.Y, 0, Math.Max(0, screen.Y - size.Y)));
}
