using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV809: the compact container view (<see cref="CompactContainer"/>, <see cref="StorageColumn.Compact"/>) and its option.</summary>
public class CompactContainerTests
{
    private static StoragesModel Hands(params long[] items)
    {
        var model = new StoragesModel();
        var held = items.Select((id, i) => StorageColumnTests.Storage(id, StoragePlace.Hand, "kit", 7, 1, 14,
            new[] { StorageColumnTests.Item(id + 1) }, hand: (byte)(i + 1))).ToArray();
        model.Apply(new StoragesMessage { Storages = held }, 0, 0, 0);
        return model;
    }

    [Fact]
    public void OnlySs14FaithfulWithUseInHandOnTracksHeldWindows()
    {
        var options = new PlayOptions();
        foreach (var preset in new[] { ControlPreset.Ss14, ControlPreset.Default, ControlPreset.ClassicTg })
        {
            options.LoadControlPreset(preset);
            options.UseInHandOnSelf = true;
            Assert.Equal(preset == ControlPreset.Ss14, HeldStorageView.Enabled(options, true));
            Assert.False(HeldStorageView.Enabled(options, false));
            options.UseInHandOnSelf = false;
            Assert.False(HeldStorageView.Enabled(options, true));
        }
        var view = new HeldStorageView();
        Assert.Equal(new StorageWindowChange(Open: 10, Close: 80), view.Update(Hands(10), 10, false, false, 0, 10, 80, 0));
        Assert.Equal(default, view.Update(Hands(10), 10, false, false, 0, 10, 80, 1)); // already sent
        Assert.Equal(default, view.Update(Hands(10), 10, true, false, 0, 0, 81, 2)); // world window
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 10)]
    [InlineData(true, 20)]
    public void APreviouslyOpenViewIsNeverOwnedByTheHeldKey(bool inventory, long compact)
    {
        var model = Hands(10, 20);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, inventory, compact, 0, out _));
        Assert.Equal(default, view.Update(model, 10, true, inventory, compact, 10, 80, 0.1));
        Assert.Equal(0, view.Owned);
        Assert.False(view.TryUse(model, 10, false, inventory, compact, 1, out _));
        Assert.Equal(default, view.Update(model, 10, true, inventory, compact, 10, 81, 1.1));
        Assert.Equal(new StorageWindowChange(Close: 81), view.Update(model, 10, true, false, 0, 10, 81, 2));
    }

    [Fact]
    public void LateAnswersCannotReopenTheFirstHandOrTakeOverTheSecond()
    {
        var model = Hands(10, 20);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.False(view.TryUse(model, 20, false, false, 0, 0.1, out _));
        Assert.Equal(new StorageWindowChange(Close: 80), view.Update(model, 20, true, false, 0, 10, 80, 0.2));
        Assert.Equal(new StorageWindowChange(Open: 20), view.Update(model, 20, true, false, 0, 20, 81, 0.3));
        Assert.Equal(default, view.Update(model, 20, true, false, 20, 20, 82, 0.4)); // new button after refresh
        Assert.True(view.TryUse(model, 20, false, false, 20, 1, out var close));
        Assert.Equal(new StorageWindowChange(Dismiss: 20, Close: 82), close);
        Assert.Equal(default, view.Update(model, 20, true, false, 0, 20, 82, 1.1));
        Assert.False(view.TryUse(model, 10, false, false, 0, 2, out _));
        view.CancelRequest();
        Assert.Equal(new StorageWindowChange(Close: 83), view.Update(model, 10, true, false, 0, 10, 83, 2.1));
        Assert.False(view.TryUse(model, 20, false, false, 0, 3, out _));
        Assert.Equal(new StorageWindowChange(Close: 84), view.Update(model, 20, true, false, 0, 20, 84, 3 + InventoryRules.ActedOnSeconds));
    }

    [Fact]
    public void EarlyRepeatCancelsThePanelAndARealReplacementKeepsItsOwnCloseButton()
    {
        var model = Hands(10, 20);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.False(view.TryUse(model, 10, false, false, 0, 0.1, out _));
        Assert.Equal(new StorageWindowChange(Close: 80), view.Update(model, 10, true, false, 0, 10, 80, 0.2));
        Assert.Equal(new StorageWindowChange(Close: 81), view.Update(model, 10, true, false, 0, 10, 81, 0.3));
        Assert.False(view.TryUse(model, 10, true, false, 0, 1, out _));
        Assert.Equal(new StorageWindowChange(Open: 10), view.Update(model, 10, true, false, 0, 10, 82, 1.1));
        Assert.False(view.TryUse(model, 20, false, true, 0, 2, out _));
        Assert.Equal(new StorageWindowChange(Open: 20, Dismiss: 10), view.Update(model, 20, true, true, 0, 20, 83, 2.1));
        Assert.Equal(new StorageWindowChange(Dismiss: 20), view.Update(model, 20, true, true, 0, 0, 84, 3)); // world storage
    }

    [Fact]
    public void ACompactPanelSurvivesInventoryAndTransfersToFullWhenRoomRunsOut()
    {
        var model = Hands(10);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.Equal(new StorageWindowChange(Open: 10), view.Update(model, 10, true, false, 0, 10, 80, 0.1));
        Assert.Equal(default, view.Update(model, 10, true, true, 10, 10, 80, 1));
        Assert.Equal(default, view.Update(model, 10, true, false, 10, 10, 80, 2));
        Assert.True(view.TransferCompact(10, inventoryShown: false));
        Assert.Equal(default, view.Update(model, 10, true, true, 0, 10, 80, 3));
        Assert.True(view.TryUse(model, 10, false, true, 0, 4, out var change));
        Assert.Equal(new StorageWindowChange(Dismiss: 10, Close: 80), change);
    }

    [Fact]
    public void RemovingCompactUnderAnIndependentInventoryCannotDismissItOnViewerLoss()
    {
        var model = Hands(10);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.Equal(new StorageWindowChange(Open: 10), view.Update(model, 10, true, false, 0, 10, 80, 0.1));
        Assert.Equal(default, view.Update(model, 10, true, true, 10, 10, 80, 1));
        Assert.Equal(10, view.Owned);
        Assert.False(view.TransferCompact(10, inventoryShown: true));
        Assert.Equal(0, view.Owned);
        Assert.Equal(default, view.Update(model, 10, true, true, 0, 0, 0, 2));
    }

    [Fact]
    public void ScrollToTheActiveHandWhenBothHandsHoldStorage()
    {
        var panels = StorageColumn.Panels(Hands(10, 20).Storages);
        var column = new HudRect(0, 0, 200, 140);
        var fits = StorageColumn.Layout(column, 40, 1f, panels, 0);
        Assert.Equal(0f, fits.MaxScroll);
        Assert.Equal(0f, StorageColumn.ScrollTo(fits, panels, StoragePlace.Hand, 10));
        Assert.Equal(0f, StorageColumn.ScrollTo(fits, panels, StoragePlace.Hand, 20));

        // The full inventory reserves a Nearby row even when there are no items on the floor.
        var layout = StorageColumn.Layout(column, 40, 1f, panels, 0, nearby: 0);
        Assert.True(layout.MaxScroll > 0f);
        Assert.True(layout.Panels[1].Backing.Bottom > layout.Column.Bottom);
        Assert.Equal(0f, StorageColumn.ScrollTo(layout, panels, StoragePlace.Hand, 10));
        float? second = StorageColumn.ScrollTo(layout, panels, StoragePlace.Hand, 20);
        Assert.NotNull(second);
        Assert.Equal(layout.MaxScroll, second.Value);
        var scrolled = StorageColumn.Layout(column, 40, 1f, panels, second.Value, nearby: 0);
        Assert.True(scrolled.Panels[1].Backing.Top >= scrolled.Column.Top);
        Assert.Equal(scrolled.Column.Bottom, scrolled.Panels[1].Backing.Bottom);
        Assert.Equal(0f, StorageColumn.ScrollTo(scrolled, panels, StoragePlace.Hand, 10));
    }

    [Fact]
    public void AHandChangeReleasesTheToggleAndDroppingTheBoxClosesOnlyItsOwnWindow()
    {
        var model = Hands(10, 20);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.Equal(new StorageWindowChange(Open: 10), view.Update(model, 10, true, false, 0, 10, 80, 0.1));
        Assert.Equal(default, view.Update(model, 20, true, false, 10, 10, 80, 1)); // still in the other hand
        Assert.False(view.TryUse(model, 10, false, false, 10, 2, out _));
        var dropped = StorageColumnTests.Storage(10, StoragePlace.Other, "kit", 7, 1, 14, new[] { StorageColumnTests.Item(11) });
        model.Apply(new StoragesMessage { Storages = new[] { dropped } }, 0, 0, 2.1);
        Assert.Equal(new StorageWindowChange(Dismiss: 10, Close: 80), view.Update(model, 0, true, false, 10, 0, 80, 2.1));
        Assert.Equal(default, view.Update(model, 0, true, false, 0, 0, 80, 2.2));
        view.Clicked(10); // a subsequent world interaction is independent
        Assert.Equal(default, view.Update(model, 0, true, false, 0, 0, 81, 3));
    }

    [Fact]
    public void ABoxEmptiedWhileOpenStillGetsItsOwnUseInHand()
    {
        var model = Hands(10);
        var view = new HeldStorageView();
        Assert.False(view.TryUse(model, 10, false, false, 0, 0, out _));
        Assert.Equal(new StorageWindowChange(Open: 10), view.Update(model, 10, true, false, 0, 10, 80, 0.1));
        var empty = StorageColumnTests.Storage(10, StoragePlace.Hand, "box", 7, 0, 14, hand: 1);
        model.Apply(new StoragesMessage { Storages = new[] { empty } }, 0, 0, 3);
        Assert.Equal(10, view.EmptyTarget(model, 0));
        Assert.Equal(default, view.Update(model, 10, true, false, 10, 10, 81, 3));
        Assert.False(view.TryUse(model, 10, false, false, 10, 3.1, out _));
        Assert.Equal(new StorageWindowChange(Dismiss: 10), view.Update(Hands(), 0, true, false, 10, 0, 0, 3.2));
    }

    private static bool Overlaps(HudRect a, HudRect b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    private static bool Inside(HudRect inner, HudRect outer) =>
        inner.Left >= outer.Left - 0.01f && inner.Right <= outer.Right + 0.01f && inner.Top >= outer.Top - 0.01f && inner.Bottom <= outer.Bottom + 0.01f;

    public static IEnumerable<object[]> Screens()
    {
        foreach ((int w, int h) in new[] { (1024, 600), (1280, 720), (1920, 1080), (2560, 1440), (3840, 2160) })
            foreach (float scale in new[] { 0.75f, 1f, 1.25f, 2f, 3f })
                foreach (float bar in new[] { 0.5f, 1f, 1.25f, 2f })
                    yield return new object[] { w, h, scale, bar };
    }

    // at every size, with the crosshair at 100 %, the default 200 % and the largest 400 % and with no chips or the whole stack: where the screen has
    // room (a header and one row), the view stands over the hands' row and under that crosshair, clear of the row (each arrangement, with and without
    // the worn storage slots), the hint strip's largest place, the vitals, the chips shown and the worn tab's open block, as tall as it needs up to
    // its bounds and scrolling past that; where it has none, nothing is laid out and an opened container goes to the inventory
    [Theory]
    [MemberData(nameof(Screens))]
    public void TheCompactViewStandsOverTheHandsClearOfEverythingElseOrGivesWayToTheInventory(int width, int height, float scale, float bar)
    {
        var metrics = new HudMetrics(width, height, scale) { BarScale = bar };
        LiveHudLayout column = LiveHud.Layout(metrics, human: true);
        (HudRect wornTab, HudRect wornBlock, _, _, _) = WornBlock.Places(metrics, open: true);
        foreach (float crosshairScale in new[] { 1f, 2f, 4f })
            foreach (int chipCount in new[] { 0, LiveHud.MaxChips })
                foreach (HandsArrangement arrangement in Enum.GetValues<HandsArrangement>())
                    foreach (bool ends in new[] { false, true })
                    {
                        float sight = KeyChips.SightReach(false, 0f, 70f, height, crosshairScale);
                        var crosshair = new HudRect(width / 2f - sight, height / 2f - sight, 2 * sight, 2 * sight);
                        List<HudRect> chips = LiveHud.AlertStack(metrics, chipCount, column);
                        HandsLayout hands = LiveHud.Hands(metrics, true, false, column, tab: true, arrangement: arrangement, storageEnds: ends);
                        HudRect bounds = CompactContainer.Bounds(metrics, hands, sight, chips);
                        float cellSide = LiveHud.BarCell(hands, 1).Width;
                        bool room = StorageColumn.CompactRoom(bounds, cellSide, hands.Unit);
                        var others = new List<HudRect> { hands.Left, hands.Right, hands.Hotbar, LiveHud.HintSpan(metrics, hands), crosshair, column.Doll, column.Health, column.Mood, wornTab, wornBlock };
                        others.AddRange(chips);
                        foreach (int cells in new[] { 1, 7, 21, UiTokens.StorageMaxCells })
                        {
                            string at = $"{width}x{height} at {scale}, bar {bar}, crosshair {crosshairScale}, {chipCount} chips, {arrangement}{(ends ? " with the slots" : "")}, {cells} cells";
                            var panel = new StoragePanel(500, StoragePlace.Back, "backpack", "0 / 21", false, new StorageItem[cells], new int[cells]);
                            StorageColumnLayout layout = StorageColumn.Compact(bounds, cellSide, hands.Unit, panel, 0f);
                            if (!room)
                            {
                                Assert.True(layout.Panels.Length == 0, $"{at}: no room in {bounds}, yet laid out");
                                continue;
                            }
                            Assert.True(layout.Panels.Length == 1 && layout.Pinned == -1 && layout.Panels[0].Cells.Length == cells, $"{at}: bounds {bounds}");
                            HudRect backing = layout.Panels[0].Backing;
                            Assert.True(Inside(layout.Column, bounds) && layout.Column.Bottom == bounds.Bottom, $"{at}: {layout.Column} in {bounds}");
                            // the header and the first row are always in view
                            Assert.True(Inside(layout.Panels[0].Header, layout.Column) && Inside(layout.Panels[0].Cells[0], layout.Column), $"{at}: the first row cut");
                            foreach (HudRect other in others)
                                Assert.False(Overlaps(layout.Column, other), $"{at}: the view {layout.Column} over {other}");
                            bool fits = layout.MaxScroll == 0f;
                            Assert.Equal(fits, layout.Thumb.Width == 0f);
                            foreach (HudRect cell in layout.Panels[0].Cells)
                                Assert.True(!fits || Inside(cell, backing) && Inside(backing, layout.Column), $"{at}: cell {cell} in {backing}");
                        }
                    }
    }

    // the view is measured from what is drawn now: at the default size it has room, and the chips and a larger crosshair take room from it; at the
    // tightest sizes with the largest crosshair there is none, so the container opens in the inventory as without the option
    [Fact]
    public void TheViewFollowsTheCrosshairAndTheChipsAndGivesWayWhereThereIsNoRoom()
    {
        static (HudRect Bounds, bool Room) At(int width, int height, float scale, float bar, float crosshairScale, int chipCount)
        {
            var metrics = new HudMetrics(width, height, scale) { BarScale = bar };
            LiveHudLayout column = LiveHud.Layout(metrics, human: true);
            HandsLayout hands = LiveHud.Hands(metrics, true, false, column, tab: true);
            HudRect bounds = CompactContainer.Bounds(metrics, hands, KeyChips.SightReach(false, 0f, 70f, height, crosshairScale), LiveHud.AlertStack(metrics, chipCount, column));
            return (bounds, StorageColumn.CompactRoom(bounds, LiveHud.BarCell(hands, 1).Width, hands.Unit));
        }
        float defaultScale = PlayOptions.DefaultUiScale / 100f, defaultCrosshair = new PlayOptions().CrosshairScalePercent / 100f;
        (HudRect plain, bool room) = At(1920, 1080, defaultScale, 1.25f, defaultCrosshair, 0);
        Assert.True(room);
        Assert.True(At(1920, 1080, defaultScale, 1.25f, 4f, 0).Bounds.Top > plain.Top, "a larger crosshair pushes the view's top down");
        // the chips beside it take room from its right: at the scales where they stand left of the vitals and reach down beside the view (with the
        // vitals on tg's pull button, ui-overhaul.md section 12, the first such 1920x1080 scale is above 200 %)
        float[] beside = Enumerable.Range(100, 201).Select(p => p / 100f)
            .Where(s => At(1920, 1080, s, 1.25f, defaultCrosshair, LiveHud.MaxChips).Bounds.Right < At(1920, 1080, s, 1.25f, defaultCrosshair, 0).Bounds.Right).ToArray();
        Assert.NotEmpty(beside);
        Assert.All(beside, s => Assert.False(LiveHud.AlertsAbove(new HudMetrics(1920, 1080, s) { BarScale = 1.25f }, LiveHud.Layout(new HudMetrics(1920, 1080, s) { BarScale = 1.25f }, human: true)), s + ": chips over the vitals took room"));
        (List<CarriedStorage> storages, HotbarModel hotbar) = StorageColumnTests.CarriedWithBar();
        foreach ((int w, int h, float scale, float bar) in new[] { (1024, 600, 3f, 2f), (1280, 720, 3f, 2f) })
        {
            bool fits = At(w, h, scale, bar, 4f, 0).Room;
            Assert.False(fits, $"{w}x{h} at {scale}, bar {bar}");
            Assert.False(CompactContainer.Opens(ContainerView.Compact, 100, inventoryShown: false, humanHud: true, fits, storages, hotbar));
        }
    }

    // the view's panel is the column's: the HUD pick names its cells under the one panel's ids and a drag onto one moves the item into that storage,
    // the other container's (from a click in the world) as a carried one's
    [Fact]
    public void ACompactlyOpenedContainerTakesADragFromAHandIntoTheAimedCell()
    {
        CarriedStorage box = StorageColumnTests.Storage(900, StoragePlace.Other, "box", 7, 2, 14, new[] { StorageColumnTests.Item(901), StorageColumnTests.Item(902) });
        List<StoragePanel> panels = StorageColumn.Panels(new[] { box });
        var metrics = new HudMetrics(1920, 1080, 1.25f);
        HandsLayout hands = LiveHud.Hands(metrics, true, false, LiveHud.Layout(metrics, human: true), tab: true);
        StorageColumnLayout layout = StorageColumn.Compact(CompactContainer.Bounds(metrics, hands, KeyChips.SightReach(false, 0f, 70f, 1080, 2f), new List<HudRect>()), LiveHud.BarCell(hands, 1).Width, hands.Unit, panels[0], 0f);
        var drawn = new List<HudDrawn>();
        StorageColumn.Drawn(layout, drawn);
        HudRect aimed = layout.Panels[0].Cells[4];
        // the topmost drawn thing under the middle of the fifth cell is that cell
        HudDrawn hit = drawn.Last(d => d.Rect.Left <= aimed.Left + aimed.Width / 2f && aimed.Left + aimed.Width / 2f < d.Rect.Right
            && d.Rect.Top <= aimed.Top + aimed.Height / 2f && aimed.Top + aimed.Height / 2f < d.Rect.Bottom);
        Assert.Equal(StorageColumn.CellId(0, 4), hit.EntryId);
        InvPlace over = InventoryRules.Resolve(new ClickTarget(TargetKind.Screen, hit.EntryId, 0, 0, 0, 16, 16), new Dictionary<long, ScreenEntry>(), panels);
        Assert.Equal(new InvPlace(InvKind.Cell, 0, 4, 900, 0), over);
        Assert.Equal(InvSend.Move(11, InventoryTarget.Storage, 900, 0), InventoryRules.Drop(new InvPlace(InvKind.Hand, 11, 1), over, 1));
    }

    // the view stays open whatever the cursor does and through the inventory (hidden while it is open, shown again after); it closes when tg's
    // listing drops its storage or off the human HUD
    [Fact]
    public void TheCompactViewStaysOpenThroughTheInventoryAndClosesWhenItsStorageGoes()
    {
        CarriedStorage box = StorageColumnTests.Storage(900, StoragePlace.Other, "box", 7, 2, 14, new[] { StorageColumnTests.Item(901) });
        List<StoragePanel> listed = StorageColumn.Panels(new[] { box });
        List<StoragePanel> gone = StorageColumn.Panels(Array.Empty<CarriedStorage>());
        long kept = CompactContainer.Kept(900, listed, humanHud: true);
        Assert.Equal(900, kept);
        Assert.True(CompactContainer.Shown(kept, inventoryOpen: false));
        // the inventory opens over it: kept, not drawn; the inventory closes: drawn again
        kept = CompactContainer.Kept(kept, listed, humanHud: true);
        Assert.Equal(900, kept);
        Assert.False(CompactContainer.Shown(kept, inventoryOpen: true));
        Assert.True(CompactContainer.Shown(CompactContainer.Kept(kept, listed, humanHud: true), inventoryOpen: false));
        // tg closes the other container (out of reach): no longer listed, closed; another HUD: closed
        Assert.Equal(0, CompactContainer.Kept(kept, gone, humanHud: true));
        Assert.Equal(0, CompactContainer.Kept(kept, listed, humanHud: false));
        Assert.False(CompactContainer.Shown(0, inventoryOpen: false));
    }

    // DV809: the Docked layout has its own "Open containers" choice, the compact panel by default, whatever the Upstream group's says; the game reads
    // HudOptions.ContainersShown when it opens one
    [Fact]
    public void TheDockedLayoutOpensABagInTheCompactPanelByDefaultWhateverTheUpstreamOptionSays()
    {
        (List<CarriedStorage> storages, HotbarModel bar) = StorageColumnTests.CarriedWithBar();
        var upstream = new HudOptions { Containers = ContainerView.Inventory };
        var docked = new HudOptions { Layout = HudLayoutKind.Docked, Containers = ContainerView.Inventory };
        Assert.False(CompactContainer.Opens(upstream.ContainersShown, 100, inventoryShown: false, humanHud: true, room: true, storages, bar));
        Assert.True(CompactContainer.Opens(docked.ContainersShown, 100, inventoryShown: false, humanHud: true, room: true, storages, bar));
        Assert.False(CompactContainer.Opens(docked.ContainersShown, 100, inventoryShown: true, humanHud: true, room: true, storages, bar)); // the inventory open
        Assert.False(CompactContainer.Opens(docked.ContainersShown, 100, inventoryShown: false, humanHud: true, room: false, storages, bar)); // no room: the inventory
    }

    [Fact]
    public void TheDockedLayoutsOwnChoiceOfTheInventoryOpensTheInventoryAndSurvivesTheFile()
    {
        (List<CarriedStorage> storages, HotbarModel bar) = StorageColumnTests.CarriedWithBar();
        var docked = new HudOptions { Layout = HudLayoutKind.Docked, Containers = ContainerView.Compact, DockContainers = ContainerView.Inventory };
        Assert.False(CompactContainer.Opens(docked.ContainersShown, 100, inventoryShown: false, humanHud: true, room: true, storages, bar));
        Assert.True(CompactContainer.Opens(new HudOptions { Containers = ContainerView.Compact }.ContainersShown, 100, inventoryShown: false, humanHud: true, room: true, storages, bar));

        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("hud.layout=docked\nhud.dock_containers=inventory\n", errors);
        Assert.Empty(errors);
        Assert.Equal(ContainerView.Inventory, read.Hud.ContainersShown);
        Assert.Contains("hud.dock_containers=inventory", read.ToText());
        Assert.DoesNotContain("dock_containers", PlayOptions.Parse("hud.layout=docked\n").ToText()); // the compact panel writes no line
    }

    // Both the compact panel and the full inventory always show the entire worn belt.
    [Fact]
    public void AStorageWithoutAPanelOpensTheInventoryInsteadAndABeltOpensInFull()
    {
        (List<CarriedStorage> storages, HotbarModel bar) = StorageColumnTests.CarriedWithBar(beltSlots: 7);
        Assert.True(CompactContainer.HasPanel(storages, bar, 200));
        Assert.Equal(7, StorageColumn.Panels(storages, StorageColumn.BeltOnBar(bar)).Single(p => p.Storage == 200).Cells.Length);
        foreach (long opened in new long[] { 100, 200, 300 })
            Assert.True(CompactContainer.Opens(ContainerView.Compact, opened, inventoryShown: false, humanHud: true, room: true, storages, bar));
        Assert.False(CompactContainer.HasPanel(storages, bar, 400)); // its contents hidden by tg
        Assert.False(CompactContainer.Opens(ContainerView.Compact, 400, inventoryShown: false, humanHud: true, room: true, storages, bar));
        (storages, bar) = StorageColumnTests.CarriedWithBar(beltSlots: 10);
        Assert.True(CompactContainer.HasPanel(storages, bar, 200));
        // ui-overhaul.md section 10: with the slot keys' server the belt has its full panel, so even a belt of seven opens in the view
        (storages, bar) = StorageColumnTests.CarriedWithBar(beltSlots: 7, slotKeys: true);
        Assert.True(CompactContainer.HasPanel(storages, bar, 200));
        Assert.True(CompactContainer.Opens(ContainerView.Compact, 200, inventoryShown: false, humanHud: true, room: true, storages, bar));
    }

    // tg's storage window showing a listed storage names that storage, so the compact view opens on it (InventoryRules.ListedWindow's own rule)
    [Fact]
    public void TheListedStorageIsTheOneTgsWindowShows()
    {
        List<CarriedStorage> storages = StorageColumnTests.Carried();
        Assert.Equal(100, InventoryRules.ListedStorage(new long[] { 103 }, storages, 0));
        // a window holding nothing: the storage last acted on, when it is listed and empty
        var empty = new List<CarriedStorage> { StorageColumnTests.Storage(300, StoragePlace.LeftPocket, "box", 7, 0, 14) };
        Assert.Equal(300, InventoryRules.ListedStorage(Array.Empty<long>(), empty, 300));
        Assert.Equal(0, InventoryRules.ListedStorage(new long[] { 999 }, storages, 100));
    }

    // upstream's default writes no line; compact is saved and read back; a wrong value is reported and leaves the default
    [Fact]
    public void TheContainersOptionDefaultsToTheInventoryAndRoundTrips()
    {
        Assert.Equal(ContainerView.Inventory, new PlayOptions().Hud.Containers);
        Assert.DoesNotContain("hud.containers", new PlayOptions().ToText());
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("hud.containers=compact\n", errors);
        Assert.Empty(errors);
        Assert.Equal(ContainerView.Compact, read.Hud.Containers);
        Assert.Contains("hud.containers=compact\n", read.ToText());
        Assert.Equal(ContainerView.Compact, PlayOptions.Parse(read.ToText(), errors).Hud.Containers);
        PlayOptions wrong = PlayOptions.Parse("hud.containers=window\n", errors);
        Assert.Single(errors);
        Assert.Equal(ContainerView.Inventory, wrong.Hud.Containers);
        Assert.Equal(ContainerView.Inventory, PlayOptions.Parse("hud.containers=compact\nhud.containers=inventory\n", errors).Hud.Containers);
    }
}
