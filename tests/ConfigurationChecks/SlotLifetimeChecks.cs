using ExpandedHotbars.Classes;

internal static class SlotLifetimeChecks {
    public static void Run() {
        var hidden = new List<object>();
        var grid = new RetainedSlots<(int, int), object>(hidden.Add);
        var favourites = new RetainedSlots<string, object>(hidden.Add);
        var first = grid.Activate((0, 0), () => new());
        var secondRow = grid.Activate((1, 0), () => new());
        grid.HideAll();
        grid.HideAll();
        Check(hidden.SequenceEqual(new[] { first, secondRow }), "Hide each active slot once");
        Check(grid.Activate((0, 0), Fail) == first, "Preserve unchanged coordinates");
        var secondColumn = grid.Activate((0, 1), () => new());
        Check(secondColumn != secondRow, "A changed row stride must not redirect a callback");
        grid.HideAll();
        var launcher = favourites.Activate("", () => new());
        var a = favourites.Activate("A", () => new());
        var b = favourites.Activate("B", () => new());
        for (var i = 0; i < 100; i++) {
            favourites.HideAll();
            Check(favourites.Active.Count == 0, "No favourites active after feature switch");
            Check(grid.Activate((1, 0), Fail) == secondRow, "Restore hidden row");
            grid.HideAll();
            favourites.Activate("", Fail);
            favourites.Activate("B", Fail);
            favourites.Activate("A", Fail);
            Check(favourites.Active.SequenceEqual(new[] { launcher, b, a }), "Reorder favourites by plugin ID");
        }
        var removal = new RemovalDelay();
        Check(!removal.Ready(false, false), "Wait for native hide");
        Check(!removal.Ready(true, false), "Do not free during the first hidden tick");
        Check(!removal.Ready(true, true), "Mouse input interrupts the delay");
        Check(!removal.Ready(true, false) && removal.Ready(true, false), "Require consecutive quiet ticks");
        Console.WriteLine("PASS: Grid resizing, feature switches, favourite reordering and deferred removal");
    }

    private static object Fail() => throw new Exception("Unexpected slot recreation");
    private static void Check(bool ok, string message) {
        if (!ok) throw new InvalidOperationException(message);
    }
}
