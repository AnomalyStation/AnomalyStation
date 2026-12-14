using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>D315: the minimap's layout of a level: the picture's rows, the area under a tile, the department labels and the zoom steps.</summary>
public class MinimapLayoutTests
{
    [Theory]
    [InlineData(1920, 1080, 100, 100, 200f)]
    [InlineData(1920, 1080, 100, 200, 400f)]
    [InlineData(1920, 1080, 150, 150, 450f)]
    [InlineData(1280, 720, 150, 100, 200f)]
    [InlineData(3840, 2160, 100, 100, 400f)]
    [InlineData(3840, 2160, 125, 100, 500f)]
    [InlineData(1920, 1080, 300, 300, 1080f)]
    [InlineData(480, 1080, 200, 200, 480f)]
    public void FloatingMapScalesOnceAndFitsTheScreen(int width, int height, int hud, int size, float expected)
    {
        var options = PlayOptions.Parse($"options_version=11\nui_scale={hud}\nminimap_size={size}\nminimap_text=170\nminimap_zoom=300\n");
        Assert.True(options.Sizes.Legacy);
        HudMetrics metrics = options.HudMetricsAt(width, height);
        var canvas = MinimapLayout.Canvas(metrics, options.MinimapSizePercent);
        Assert.Equal(height / 1080f * hud / 100f, canvas.Scale, 5);
        Assert.Equal(expected, canvas.Width * canvas.Scale, 3);
        Assert.Equal(canvas.Width, canvas.Height);
        Assert.Equal(expected, MinimapLayout.FloatingSide(metrics, size), 3);

        PlayOptions saved = PlayOptions.Parse(options.ToText());
        Assert.Equal((hud, size, 170, 300), (saved.UiScalePercent, saved.MinimapSizePercent, saved.MinimapTextPercent, saved.MinimapZoomPercent));
        saved.MinimapTextPercent = 80;
        saved.MinimapZoomPercent = MinimapLayout.Zoom(saved.MinimapZoomPercent, 1);
        Assert.Equal(canvas, MinimapLayout.Canvas(saved.HudMetricsAt(width, height), saved.MinimapSizePercent));
    }

    // 4 x 3 from (10, 20): an L of medbay (area 1, colour 1) in the bottom row and the left column, a hallway with no department (area 2,
    // colour 2) in the rest but the top right cell, which is undrawn
    private static MinimapMessage Map()
    {
        var m = new MinimapMessage { Z = 1, MinX = 10, MinY = 20, Width = 4, Height = 3 };
        m.Colours.Add(0x5B97BCFF);
        m.Colours.Add(0xEBE5E5EE);
        m.AreaNames.Add("Medbay");
        m.AreaCodes.Add("MED");
        m.AreaNames.Add("Hallway");
        m.AreaCodes.Add("");
        int[] areas = { 1, 1, 1, 1, 1, 2, 2, 2, 1, 2, 2, 0 };
        foreach (int a in areas)
        {
            m.PixelRuns.Add(new TurfRun(1, a));
            m.AreaRuns.Add(new TurfRun(1, a));
        }
        return m;
    }

    [Fact]
    public void TheAreaUnderATileAndThePictureRowsNorthFirst()
    {
        var layout = new MinimapLayout(Map());
        Assert.Equal("Medbay", layout.AreaNameAt(10, 20));
        Assert.Equal("Hallway", layout.AreaNameAt(11, 21));
        Assert.Null(layout.AreaNameAt(13, 22)); // undrawn
        Assert.Null(layout.AreaNameAt(14, 20)); // off the picture

        byte[] rgba = layout.Rgba();
        Assert.Equal(new byte[] { 0x5B, 0x97, 0xBC, 0xFF }, rgba[..4]); // the top left is the top row's (y 22) first cell, medbay
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, rgba[12..16]); // the top right, undrawn
        Assert.Equal(new byte[] { 0x5B, 0x97, 0xBC, 0xFF }, rgba[^4..]); // the bottom right, medbay's row y 20
    }

    [Fact]
    public void ADepartmentsLabelSitsOnItsAreaAndShowsWhenItFits()
    {
        var layout = new MinimapLayout(Map());
        MinimapLayout.Label med = Assert.Single(layout.Labels); // the hallway has no department
        Assert.Equal("MED", med.Code);
        Assert.Equal(6, med.Cells);
        Assert.Equal((4, 3), (med.Width, med.Height));
        Assert.Equal("Medbay", layout.AreaNameAt(med.X, med.Y)); // on a medbay cell, not the L's empty middle

        Assert.Single(layout.Visible(10f, _ => 30f, 10f)); // 3 x 1 tiles: fits the 4 x 3 bounds
        Assert.Empty(layout.Visible(5f, _ => 30f, 10f)); // 6 x 2 tiles: wider than the area
    }

    [Theory]
    [InlineData(200, 1, 300)]
    [InlineData(200, -1, 150)]
    [InlineData(800, 1, 800)]
    [InlineData(100, -1, 100)]
    public void TheWheelStepsThroughTheZoomsAndStopsAtTheEnds(int from, int direction, int to)
        => Assert.Equal(to, MinimapLayout.Zoom(from, direction));

    [Fact]
    public void TheHoverNamesTheNearestMobWithinATileAsTgsBlipHover()
    {
        var mobs = new MinimapMobsMessage { Z = 1 };
        mobs.Mobs.Add(new MinimapMob(10, 10, true, "Alice"));
        mobs.Mobs.Add(new MinimapMob(11, 11, false, "the mouse"));
        mobs.Mobs.Add(new MinimapMob(12, 10, false, ""));
        Assert.Equal("Alice", MinimapLayout.MobAt(mobs, 10, 10));
        Assert.Equal("the mouse", MinimapLayout.MobAt(mobs, 11, 12)); // Alice is two tiles off on y
        Assert.Equal("Alice", MinimapLayout.MobAt(mobs, 11, 10)); // a tie of 1 and 1: the first
        Assert.Null(MinimapLayout.MobAt(mobs, 13, 10)); // only the nameless one within a tile
        Assert.Null(MinimapLayout.MobAt(null, 10, 10));
    }

    [Fact]
    public void TgsBlipHoverNamesTheNearestBlipWithinItsRange()
    {
        var blips = new MinimapBlipsMessage { Z = 1 };
        blips.Blips.Add(new MinimapBlip(10, 10, "icons/ui_icons/minimap/map_blips.dmi", "syndicate", false, "Operative"));
        blips.Blips.Add(new MinimapBlip(20, 20, "icons/ui_icons/minimap/map_blips_large.dmi", "nuke_off", true, "nuke"));
        Assert.Equal("Operative", MinimapLayout.BlipAt(blips, 11, 9));
        Assert.Null(MinimapLayout.BlipAt(blips, 12, 10)); // a small blip answers a tile away
        Assert.Equal("nuke", MinimapLayout.BlipAt(blips, 22, 18)); // a large one two
        Assert.Null(MinimapLayout.BlipAt(blips, 23, 20));
        Assert.Null(MinimapLayout.BlipAt(null, 10, 10));
    }

    [Fact]
    public void MaintenanceHasNoLabel()
    {
        MinimapMessage map = Map();
        map.AreaCodes[0] = "MNT";
        Assert.Empty(new MinimapLayout(map).Labels);
        Assert.Equal("Medbay", new MinimapLayout(map).AreaNameAt(10, 20)); // its name still shows under the cursor
    }

    [Theory]
    [InlineData(1080, 100, 100, 200f)]
    [InlineData(1080, 125, 120, 300f)]
    [InlineData(720, 75, 75, 75f)]
    [InlineData(2160, 100, 135, 540f)]
    public void FreshMapUsesOneTransformForPanelTilesAndWheelDrag(int height, int overall, int fine, float side)
    {
        var options = new PlayOptions();
        options.Sizes.Overall = overall;
        options.Sizes.Minimap = fine;
        var metrics = options.HudMetricsAt(height * 16f / 9f, height);
        Assert.Equal(side, MinimapLayout.FloatingSide(metrics, options.MinimapSizePercent), 3);
        var pane = new HudRect(10, 24, 345, 127);
        foreach (HudRect? place in new HudRect?[] { null, pane })
        {
            var canvas = MinimapLayout.Canvas(metrics, options.MinimapSizePercent, place);
            Assert.Equal(side / 200f, canvas.Scale, 5);
            Assert.Equal(place?.Width ?? side, canvas.Width * canvas.Scale, 3);
            Assert.Equal(place?.Height ?? side, canvas.Height * canvas.Scale, 3);
            var view = new MinimapView();
            float step = MinimapLayout.Zoom(200, 1) / 100f;
            float delta = step * side / 200f / canvas.Scale;
            view.Drag(delta, -delta, step, 11f, 21f);
            var centre = view.Centre(11f, 21f, Map());
            Assert.Equal(10f, centre.X, 4);
            Assert.Equal(20f, centre.Y, 4);
        }
    }

    [Theory]
    [InlineData(DockSide.Left)]
    [InlineData(DockSide.Right)]
    public void OnlyTheMapPaneSuppliesAFrameAndRedockingRestoresTheFullPointerArea(DockSide side)
    {
        var options = new PlayOptions();
        options.Sizes.Minimap = 125;
        var metrics = options.HudMetricsAt(1920, 1080);
        var arrangement = options.Hud.Arrangement;
        float floating = MinimapLayout.FloatingSide(metrics, 100);
        DockedLayout Layout(HudArrangement modules) => HudFrame.Docked(metrics, 868, 180, floating, side, arrangement: modules);
        var before = Layout(arrangement);
        Assert.True(MinimapLayout.NeedsFrame(null, arrangement)); // Upstream or fallback with the map still saved in the dock
        Assert.False(MinimapLayout.NeedsFrame(before.Minimap, arrangement));
        Assert.True(arrangement.PopOut(HudModule.Map, (130, 150)));
        var detached = Layout(arrangement);
        Assert.True(MinimapLayout.NeedsFrame(detached.Minimap, arrangement));
        Assert.Equal(new HudRect(side == DockSide.Left ? 1540f : 130f, 150, 250, 250), detached.Minimap);
        Assert.Equal(detached.Of(HudModule.Map).Body, detached.Minimap);
        Assert.DoesNotContain(HudFrame.Sections(detached), section => section.Frame == detached.Minimap);

        var restored = arrangement.WithDocked(HudModule.Map);
        var dock = Layout(restored);
        Assert.Null(HudFrame.DockRefusal(dock, HudModule.Map));
        Assert.Equal(before.Minimap, dock.Minimap);
        Assert.False(MinimapLayout.NeedsFrame(dock.Minimap, restored));
        HudRect body = dock.Of(HudModule.Pane).Body;
        Assert.Single(HudFrame.Sections(dock), section => section.Frame == body);
        var canvas = MinimapLayout.Canvas(metrics, 100, dock.Minimap);
        Assert.Equal(808f, canvas.Width * canvas.Scale, 3);
        Assert.Equal(dock.Minimap.Height, canvas.Height * canvas.Scale, 3);
        Assert.Equal(1.25f, canvas.Scale);
        // The pointer crosses the whole inner width, with the same distance per tile in either axis.
        float right = dock.Minimap.Left + canvas.Width * canvas.Scale;
        Assert.Equal(body.Right - 6f, right, 3);
        Assert.Equal(body.Left + body.Width / 2f, dock.Minimap.Left + canvas.Width / 2f * canvas.Scale, 3);
        float step = MinimapLayout.Zoom(200, 1) / 100f;
        var view = new MinimapView();
        view.Drag(3.75f / canvas.Scale, -3.75f / canvas.Scale, step, 11f, 21f);
        Assert.Equal((10f, 20f), view.Centre(11f, 21f, Map()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ScaledPointerMovesOneTileAtTheNextWheelStep(bool docked)
    {
        var metrics = new HudMetrics(1920, 1080, 1.5f);
        HudRect? pane = docked ? new HudRect(1530, 45, 370, 224) : null;
        var canvas = MinimapLayout.Canvas(metrics, 200, pane);
        var view = new MinimapView();
        float pixelsPerTile = MinimapLayout.Zoom(200, 1) / 100f;
        // Godot supplies motion in local pixels. A tile at 300% zoom and 150% HUD scale takes 4.5 screen pixels.
        view.Drag(4.5f / canvas.Scale, -4.5f / canvas.Scale, pixelsPerTile, 11f, 21f);
        Assert.Equal((10f, 20f), view.Centre(11f, 21f, Map()));
    }

    [Fact]
    public void ADragMovesTheViewWithThePointerUntilTheMobMoves()
    {
        MinimapMessage map = Map(); // 4 x 3 from (10, 20): tiles 10 to 13, 20 to 22
        var view = new MinimapView();
        Assert.Equal((11f, 21f), view.Centre(11f, 21f, map)); // on the mob

        view.Drag(10f, -10f, 10f, 11f, 21f); // the pointer right and up a tile at 10 pixels a tile: the view a tile west and south
        Assert.True(view.Panned);
        (float x, float y) = view.Centre(11.1f, 21f, map); // a tenth of a tile is no move: the view keeps its offset from the mob
        Assert.Equal((10.1f, 20f), (MathF.Round(x, 3), MathF.Round(y, 3)));

        view.Drag(100f, -100f, 10f, 11.1f, 21f); // far past the picture: kept over its edge, and coming back needs no extra drag
        Assert.Equal((9.5f, 19.5f), view.Centre(11.1f, 21f, map));
        view.Drag(-10f, 10f, 10f, 11.1f, 21f);
        Assert.Equal((10.5f, 20.5f), view.Centre(11.1f, 21f, map));

        Assert.Equal((11.3f, 21f), view.Centre(11.3f, 21f, map)); // the mob walked a quarter tile and more: back on it
        Assert.False(view.Panned);
    }
}
