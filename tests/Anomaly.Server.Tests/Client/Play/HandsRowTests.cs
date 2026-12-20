using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// ui-overhaul.md section 10: the hands' row as tg lays its bottom bar out round the hands
/// (__DEFINES/hud.dm:219-226): suit storage, the ID, the belt and the back left of the two hand boxes, the left and the right pocket right of them;
/// DV780's hands option only sizes the other hand's box (<see cref="LiveHud.Hands"/>).
/// </summary>
public class HandsRowTests
{
    private static readonly (int W, int H)[] Screens = { (1280, 720), (1366, 768), (1600, 900), (1920, 1080), (2560, 1080), (2560, 1440), (3840, 2160) };
    private static readonly float[] HudScales = { 1f, 1.5f, 2f, 3f };
    private static readonly float[] BarScales = { 0.5f, 1f, 1.25f, 2f };

    private static IEnumerable<HudMetrics> AllMetrics()
        => from s in Screens from u in HudScales from b in BarScales select new HudMetrics(s.W, s.H, u) { BarScale = b };

    private static List<HudRect> Pieces(in HandsLayout row)
    {
        var pieces = new List<HudRect> { row.Left, row.Right };
        for (int cell = 1; cell <= LiveHud.BarCells; cell++)
            pieces.Add(LiveHud.BarCell(row, cell));
        return pieces;
    }

    private static bool Over(HudRect a, HudRect b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(3840, 2160)]
    public void CalibratedRowsStayInsideTheWorldAtDefaultAndExtremeSizes(int width, int height)
    {
        foreach (var layout in new[] { HudLayoutKind.Upstream, HudLayoutKind.Docked })
        foreach (var (overall, fine) in new[] { (60, 60), (100, 100), (150, 160) })
        {
            var options = new PlayOptions();
            options.Hud.Layout = layout;
            options.Bindings.SlotKeysLive = true;
            options.Sizes.Overall = overall;
            options.Sizes.Inventory = options.Sizes.Actions = options.Sizes.Minimap = fine;
            var metrics = options.HudMetricsAt(width, height);
            float map = MinimapLayout.FloatingSide(metrics, options.MinimapSizePercent);
            var dock = layout == HudLayoutKind.Docked
                ? HudFrame.Docked(metrics, 0, options.Hud.DockedChatMinimumWidth, map, keys: true, beltCells: true)
                : null;
            if (layout == HudLayoutKind.Docked && overall == 100)
                Assert.NotNull(dock);
            HudRect world = dock?.World ?? new HudRect(0, 0, width, height);
            var row = LiveHud.Hands(metrics, true, false, within: dock?.HandsRoom ?? default, wornTab: dock?.WornTab);
            var pieces = Pieces(row);
            Assert.Equal(default, row.BeltItems);
            var actions = dock?.ActionCells ?? ActionsMenu.TopBar(metrics, true, map).Slots;
            Assert.Equal(dock != null ? ActionSlots.Count : 2 * ActionSlots.Count, actions.Length); // the floating bar has two rows of ten
            pieces.AddRange(actions);
            for (int i = 0; i < pieces.Count; i++)
            {
                var r = pieces[i];
                Assert.True(r.Width > 0 && r.Height > 0 && r.Left >= world.Left && r.Right <= world.Right && r.Top >= 0 && r.Bottom <= height);
                Assert.DoesNotContain(pieces.Skip(i + 1), other => Over(r, other));
            }
        }
    }

    [Theory]
    [InlineData(HandsArrangement.Together)]
    [InlineData(HandsArrangement.Split)]
    public void NarrowMixedRowsKeepHitBoxesInOrder(HandsArrangement placement)
    {
        var options = new PlayOptions();
        options.Hud.Hands = placement;
        options.Sizes.Inventory = 135;
        options.Sizes.Overall = 125;
        options.Sizes.SetIconPercent("left", 75);
        options.Sizes.SetIconPercent("right", 125);
        options.Sizes.SetIconPercent("g0", 125);
        HudMetrics metrics = options.HudMetricsAt(960, 540);
        var room = new HudRect(140, 0, 480, 540);
        HandsLayout row = LiveHud.Hands(metrics, true, false, within: room, thirdHand: true, fourthHand: true);
        Assert.Equal(default, row.BeltItems);
        Assert.True(row.Top > row.ExtraLeft.Bottom && row.Top > row.ExtraRight.Bottom);
        Assert.True(LiveHud.BarCell(row, 1).Width > LiveHud.BarCell(row, 2).Width);
        var pieces = Pieces(row);
        pieces.Add(row.ExtraLeft);
        pieces.Add(row.ExtraRight);
        for (int i = 0; i < pieces.Count; i++)
        {
            HudRect r = pieces[i];
            Assert.True(r.Left >= room.Left && r.Right <= room.Right && r.Top >= 0f && r.Bottom <= room.Bottom);
            Assert.DoesNotContain(pieces.Skip(i + 1), other => Over(r, other));
        }
    }

    [Fact]
    public void TheBoxesStandTogetherOnTheScreensMiddleWithTgsFourSlotsLeftAndThePocketsRight()
    {
        foreach (HudMetrics metrics in AllMetrics())
        {
            foreach (HandsArrangement arrangement in Enum.GetValues<HandsArrangement>())
            {
                HandsLayout row = LiveHud.Hands(metrics, true, false, arrangement: arrangement);
                Assert.True(row.Left.Right < row.Right.Left);
                Assert.InRange((row.Left.Right + row.Right.Left) / 2f, metrics.Width / 2f - 1f, metrics.Width / 2f + 1f);
                Assert.Equal(LiveHud.BarLeftCells, row.SplitAt);
                for (int cell = 1; cell <= LiveHud.BarCells; cell++)
                {
                    HudRect rect = LiveHud.BarCell(row, cell);
                    if (cell <= LiveHud.BarLeftCells)
                        Assert.True(rect.Right <= row.Left.Left, $"{metrics}: cell {cell} {rect} not left of {row.Left}");
                    else
                        Assert.True(rect.Left >= row.Right.Right, $"{metrics}: cell {cell} {rect} not right of {row.Right}");
                    if (cell > 1)
                        Assert.True(rect.Left >= LiveHud.BarCell(row, cell - 1).Right);
                    Assert.Equal(row.Hotbar.Bottom, rect.Bottom); // on the bar's bottom line
                }
                Assert.Equal(row.Hotbar.Left, LiveHud.BarCell(row, 1).Left);
                Assert.Equal(row.Hotbar.Right, LiveHud.BarCell(row, LiveHud.BarCells).Right);
            }
        }
    }

    [Fact]
    public void TheCellsAreTgsSlotsInTgsOrderLeftToRight()
    {
        // suit storage (ui_sstore1), ID (ui_id), belt (ui_belt), back (ui_back), left pocket (ui_storage1), right pocket (ui_storage2)
        uint[] order = { 1u << 14, 1u << 8, 1u << 9, 1u << 10, 1u << 15, 1u << 16 };
        HandsLayout row = LiveHud.Hands(new HudMetrics(1920, 1080, 1f), true, false);
        float last = float.NegativeInfinity;
        foreach (uint slot in order)
        {
            HudRect cell = LiveHud.BarCell(row, LiveHud.BarCellOfSlot(slot));
            Assert.True(cell.Left > last);
            last = cell.Left;
        }
        Assert.Equal(6, LiveHud.BarCells);
        Assert.Equal(4, LiveHud.BarLeftCells);
    }

    [Fact]
    public void NoPieceOfTheRowCoversAnotherAndItStaysOnTheScreen()
    {
        foreach (HudMetrics metrics in AllMetrics())
        {
            foreach (HandsArrangement arrangement in Enum.GetValues<HandsArrangement>())
            {
                List<HudRect> pieces = Pieces(LiveHud.Hands(metrics, true, false, arrangement: arrangement));
                Assert.Equal(2 + LiveHud.BarCells, pieces.Count);
                for (int i = 0; i < pieces.Count; i++)
                {
                    Assert.True(pieces[i].Left >= 0f && pieces[i].Right <= metrics.Width && pieces[i].Bottom <= metrics.Height, $"{metrics}: {pieces[i]} off the screen");
                    for (int j = i + 1; j < pieces.Count; j++)
                        Assert.False(Over(pieces[i], pieces[j]), $"{metrics} {arrangement}: {pieces[i]} over {pieces[j]}");
                }
            }
        }
    }

    // a swap moves neither the cells nor the boxes' facing edges
    [Fact]
    public void ASwapMovesNothingButTheBoxSizes()
    {
        foreach (HudMetrics metrics in AllMetrics())
        {
            foreach (HandsArrangement arrangement in Enum.GetValues<HandsArrangement>())
            {
                HandsLayout a = LiveHud.Hands(metrics, true, false, arrangement: arrangement);
                HandsLayout b = LiveHud.Hands(metrics, false, true, arrangement: arrangement);
                for (int cell = 1; cell <= LiveHud.BarCells; cell++)
                    Assert.Equal(LiveHud.BarCell(a, cell), LiveHud.BarCell(b, cell));
                Assert.Equal(a.Left.Right, b.Left.Right);
                Assert.Equal(a.Right.Left, b.Right.Left);
                Assert.Equal(a.Hotbar, b.Hotbar);
            }
        }
    }

    // the hands option sizes the other hand's box: upstream's step split, TogetherEmphasis of it together
    [Fact]
    public void TheHandsOptionOnlySizesTheOtherBox()
    {
        foreach (HudMetrics metrics in AllMetrics())
        {
            HandsLayout split = LiveHud.Hands(metrics, true, false, arrangement: HandsArrangement.Split);
            HandsLayout together = LiveHud.Hands(metrics, true, false, arrangement: HandsArrangement.Together);
            float k = split.Unit;
            Assert.Equal(MathF.Round(UiTokens.HandActive * k), split.Left.Width);
            Assert.Equal(MathF.Round(UiTokens.HandInactive * k), split.Right.Width);
            Assert.Equal(MathF.Round((UiTokens.HandActive - (UiTokens.HandActive - UiTokens.HandInactive) * LiveHud.TogetherEmphasis) * k), together.Right.Width);
            Assert.Equal(split.Left, together.Left);
            Assert.Equal(split.Hotbar, together.Hotbar);
            Assert.Equal(split, LiveHud.Hands(metrics, true, false));
        }
    }

    // the row is at the bottom row's unit and as tall as the active box over its margin
    [Fact]
    public void TheRowStandsAtTheBottomAtTheBandUnit()
    {
        foreach (HudMetrics metrics in AllMetrics())
        {
            HandsLayout row = LiveHud.Hands(metrics, true, false);
            float k = LiveHud.BandUnit(metrics);
            Assert.Equal(k, row.Unit);
            Assert.Equal(MathF.Round(metrics.Height - UiTokens.HotbarMargin * k), row.Hotbar.Bottom);
            Assert.Equal(row.Hotbar.Bottom, row.Left.Bottom);
            Assert.Equal(MathF.Round(UiTokens.HotbarSlot * k), LiveHud.BarCell(row, 1).Width);
        }
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void AMaximizedDockKeepsTheRowInViewWhenTheScreenCenterIsBehindTheDock(DockSide side)
    {
        var options = new PlayOptions();
        options.Hud.Layout = HudLayoutKind.Docked;
        HudMetrics metrics = options.HudMetricsAt(1280, 720);
        DockedLayout dock = HudFrame.Docked(metrics, HudFrame.Most(metrics.Width), 210, 0, side, ViewCentring.Screen);
        Assert.NotNull(dock);
        var row = LiveHud.Hands(metrics, true, true, within: dock.HandsRoom);
        foreach (HudRect part in new[] { row.Left, row.Right, row.Hotbar })
        {
            Assert.True(part.Width > 0f && part.Left >= dock.World.Left && part.Right <= dock.World.Right);
            Assert.False(Over(dock.WornTab, part));
        }
    }

    [Theory]
    [InlineData(HandsArrangement.Together)]
    [InlineData(HandsArrangement.Split)]
    public void NarrowRoomKeepsTheThirdAndFourthHandsClear(HandsArrangement placement)
    {
        var options = new PlayOptions();
        options.Hud.Hands = placement;
        HudMetrics metrics = options.HudMetricsAt(1280, 720);
        var room = new HudRect(220f, 0f, 400f, 720f);
        HandsLayout row = LiveHud.Hands(metrics, true, false, within: room, thirdHand: true, fourthHand: true);
        Assert.Equal(default, row.BeltItems);
        var all = Pieces(row);
        all.Add(row.ExtraLeft);
        all.Add(row.ExtraRight);
        for (int i = 0; i < all.Count; i++)
        {
            HudRect part = all[i];
            Assert.True(part.Width > 0f && part.Left >= room.Left && part.Right <= room.Right && part.Top >= 0f && part.Bottom <= room.Bottom);
            Assert.DoesNotContain(all.Skip(i + 1), other => Over(part, other));
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void OnlyVisibleGroupsSupplyDrawnCells(bool contents, bool equipment)
    {
        foreach (bool direct in new[] { true, false })
        {
            var options = new PlayOptions();
            options.Bindings.SlotKeysLive = !direct;
            options.Hud.UpstreamEquipment = equipment;
            options.Hud.UpstreamBeltCells = contents;
            HudMetrics metrics = options.HudMetricsAt(1920, 1080);
            HandsLayout row = LiveHud.Hands(metrics, true, false);
            HandsLayout swapped = LiveHud.Hands(metrics, false, true);
            Assert.Equal(row.Hotbar, swapped.Hotbar);
            Assert.Equal(row.BeltItems, swapped.BeltItems);
            Assert.True(row.Left.Right < row.Right.Left);
            var drawn = new List<HudDrawn>();
            LiveHud.BeltDrawn(row, drawn);
            Assert.Empty(drawn);
            for (int cell = 1; cell <= LiveHud.BarCells; cell++)
                LiveHud.BarSlotDrawn(row, cell, cell, null, drawn);
            Assert.Equal(equipment ? 12 : 0, drawn.Count);
            Assert.Equal(equipment, LiveHud.BarCell(row, 3).Width > 0);
        }
    }

    [Fact]
    public void TheOptionsRoundTripTheRetiredStorageSlotsLineIsReadAndRefuseOtherValues()
    {
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("hud.hands=together\nhud.storage_slots=on\n", errors);
        Assert.Empty(errors);
        Assert.Equal(HandsArrangement.Together, options.Hud.Hands);
        Assert.True(options.Hud.StorageSlots);
        Assert.Contains("hud.storage_slots=on\n", options.ToText());
        Assert.DoesNotContain("storage_slots", PlayOptions.Parse("hud.hands=together\n", errors).ToText());
        PlayOptions back = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(options.ToText(), back.ToText());
        PlayOptions.Parse("hud.hands=both\nhud.storage_slots=yes\n", errors);
        Assert.Equal(2, errors.Count);
    }

    // DV782, DV791: the docked layout's row stands in the room the bar leaves, its hands side by side on the room's middle, whichever the server's mode
    // and with the belt cells shown or hidden
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void TheDockedRowStandsInTheRoomBesideTheBarInBothServerModes(bool beltHotbar, bool cellsShown)
    {
        foreach ((int width, int height) in Screens)
        foreach (float scale in HudScales)
        {
            var metrics = new HudMetrics(width, height, scale) { BeltHotbar = beltHotbar };
            var room = new HudRect(0f, 0f, width - 420f * Math.Min(1f, width / 1920f), height);
            HandsLayout row = LiveHud.Hands(metrics, true, false, arrangement: HandsArrangement.Together, storageEnds: beltHotbar, within: room, beltCells: cellsShown);
            string at = $"{width}x{height} at {scale}, belt hotbar {beltHotbar}, cells {cellsShown}";
            Assert.False(row.Condensed);
            Assert.Equal(default, row.BeltItems);
            Assert.False(Over(row.Left, row.Right), at);
            Assert.InRange((row.Left.Right + row.Right.Left) / 2f - room.Width / 2f, -1f, 1f);
            List<HudRect> pieces = Pieces(row).Where(r => r.Width > 0f).ToList();
            Assert.All(pieces, r => Assert.True(r.Left >= room.Left && r.Right <= room.Right && r.Bottom <= height, $"{at}: {r} outside {room}"));
            for (int i = 0; i < pieces.Count; i++)
            for (int j = i + 1; j < pieces.Count; j++)
                Assert.False(Over(pieces[i], pieces[j]), $"{at}: {pieces[i]} over {pieces[j]}");
            Assert.Equal(8, pieces.Count);
        }
    }
}
