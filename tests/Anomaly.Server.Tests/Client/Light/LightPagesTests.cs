using Anomaly.Client.Shared.Light;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Xunit.Abstractions;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>
/// The corner light round the viewer (<see cref="LightPages"/>): tg's falloff, line of sight, starlight and base light; that the light after any changes is the light made anew; and
/// which pages there are and which a change names.
/// </summary>
public class LightPagesTests
{
    private const uint White = 0xFFFFFFFFu;
    private const byte North = 1, East = 4;
    private static readonly LightState Starlight = new(2f, 1f, 0x8589FAFFu, true, 360f, 0, TgLightMath.LightingHeightSpace, 0f, 0f, TgLightMath.ComplexLight);
    private readonly ITestOutputHelper _output;

    public LightPagesTests(ITestOutputHelper output) => _output = output;

    private static LightState Lamp(float range = 3f, float power = 1f, uint rgba = White) =>
        new(range, power, rgba, true, 360f, 0, TgLightMath.LightingHeight, 0f, 0f, TgLightMath.ComplexLight);

    // The pages of the whole of a small map.
    private static LightPages Whole(ArrayCells cells, Func<int, int, int, byte> doorFace = null)
    {
        var pages = new LightPages(cells, doorFace) { Radius = 15 };
        pages.Look((cells.West + cells.MaxX) / 2, (cells.South + cells.MaxY) / 2, cells.Low, cells.Low, cells.High);
        pages.Update();
        return pages;
    }

    // A corner's light as it is drawn (with that of the other levels of its room), from the page's texels.
    private static float Drawn(LightPages pages, int i, int j, int z)
    {
        var block = new BlockAt(i >> 4, j >> 4, z);
        foreach (int page in pages.All)
            if (pages.BlockOf(page) == block)
                return (float)BitConverter.ToHalf(pages.LightOf(page), ((j & 15) * LightPages.Corners + (i & 15)) * 8);
        return -1f;
    }

    private static byte[] TileTexel(LightPages pages, int x, int y, int z)
    {
        BlockAt block = BlockAt.Of(x, y, z);
        foreach (int page in pages.All)
            if (pages.BlockOf(page) == block)
                return pages.TilesOf(page).AsSpan(((y - block.South + 1) * LightPages.Tiles + x - block.West + 1) * 2, 2).ToArray();
        return null;
    }

    // What the index says of a block: a page's number, or that it has none.
    private static int Indexed(LightPages pages, BlockAt block)
        => (int)(float)BitConverter.ToHalf(pages.IndexOf(block.Z & (LightPages.IndexLevels - 1)),
            ((block.Y & (LightPages.IndexBlocks - 1)) * LightPages.IndexBlocks + (block.X & (LightPages.IndexBlocks - 1))) * 2);

    private static int[] Levels(LightPages pages, IEnumerable<int> changed) => changed.Select(page => pages.BlockOf(page).Z).Distinct().Order().ToArray();

    // ---- tg's light ----

    [Fact]
    public void SpacetimeLinksShareCornerLightAndItsExpiryRestoresTheStationLamp()
    {
        Assert.True(ShadowedLightSelector.UsesCornerLightOnly("/obj/effect/cross_action/spacetime_dist"));
        Assert.False(ShadowedLightSelector.UsesCornerLightOnly("/obj/machinery/light"));
        Assert.False(ShadowedLightSelector.UsesCornerLightOnly("/obj/effect/hotspot"));
        LightPages pages = Whole(new ArrayCells(11, 11));
        pages.SetSource(1, 5, 5, 1, Lamp());
        var station = pages.LightAt(5, 5, 1);
        Assert.InRange(station.G, 0.01f, 0.99f);
        var link = Lamp(range: 4f, power: 30f, rgba: 0xC9FFF5FFu);
        pages.SetSource(2, 5, 5, 1, link);
        var single = pages.RawAt(5, 5, 1);
        pages.SetSource(3, 6, 5, 1, link);
        Assert.True(pages.RawAt(5, 5, 1).G > single.G);
        Assert.Equal(1f, pages.LightAt(5, 5, 1).G);
        Assert.True(pages.RemoveSource(2));
        Assert.Equal(1f, pages.LightAt(5, 5, 1).G);
        Assert.True(pages.RemoveSource(3));
        Assert.False(pages.RemoveSource(3));
        Assert.Equal(station, pages.LightAt(5, 5, 1));
    }

    [Fact]
    public void ALampLightsTheCornersAroundItByTgsFalloff()
    {
        LightPages pages = Whole(new ArrayCells(11, 11));
        pages.SetSource(1, 6, 6, 1, Lamp(range: 3f));
        // The source tile (6,6): its south-west corner is (5,5), its north-east corner (6,6): offsets of (-0.5,-0.5) and (+0.5,+0.5). sqrt(0.5 + 1) / 3 = 0.408248 -> 0.591752 -> rounded
        // to 1/64: 38/64.
        Assert.Equal((38f / 64f, 38f / 64f, 38f / 64f), pages.LightAt(5, 5, 1));
        Assert.Equal(38f / 64f, pages.LightAt(6, 6, 1).R);
        // A corner 1.5 tiles east and 0.5 north of the lamp ((7,6) at x = 7.5 - 6, y = 6.5 - 6): sqrt(2.25 + 0.25 + 1) = 1.870829 / 3 = 0.623610 -> 0.376390 -> 24/64.
        Assert.Equal(24f / 64f, pages.LightAt(7, 6, 1).R);
        // Out of range
        Assert.Equal(0f, pages.LightAt(10, 10, 1).R);
        Assert.Equal(0f, pages.LightAt(0, 0, 1).R);
        // and what is uploaded says the same
        pages.Update();
        Assert.Equal(38f / 64f, Drawn(pages, 5, 5, 1));
        Assert.Equal(0f, Drawn(pages, 0, 0, 1));
    }

    [Fact]
    public void PowerAndColourScaleEachChannelAndTheLargestChannelNormalises()
    {
        LightPages pages = Whole(new ArrayCells(11, 11));
        // power 2, colour (255, 128, 0): raw at (5,5) = 0.591752 * 2 * (1, 0.50196, 0) = (1.1835, 0.5941, 0) -> largest > 1 -> scaled by 1/1.1835: (1, 0.50196, 0)
        pages.SetSource(1, 6, 6, 1, Lamp(range: 3f, power: 2f, rgba: 0xFF8000FFu));
        (float r, float g, float b) = pages.LightAt(5, 5, 1);
        Assert.Equal(1f, r);
        Assert.Equal(Math.Round(0.50196 * 64) / 64, g, 4);
        Assert.Equal(0f, b);
    }

    [Fact]
    public void AWallBlocksTheLightAndADoorOpeningLetsItThrough()
    {
        var cells = new ArrayCells(15, 11);
        cells.Fill(8, 1, 8, 11, true); // a wall column at x = 8, with a closed door at (8, 6)
        LightPages pages = Whole(cells);
        pages.SetSource(1, 6, 6, 1, Lamp(range: 6f));

        // West of the wall: lit. The wall tile (8,6) is skipped: its east corners ((8, 5), (8, 6)) belong to tile (9,6), not visible.
        Assert.True(pages.LightAt(7, 5, 1).R > 0f);
        Assert.Equal(0, pages.RawAt(8, 5, 1).R);
        Assert.Equal(0, pages.RawAt(8, 6, 1).R);
        Assert.Equal(0, pages.RawAt(9, 5, 1).R);

        cells.SetOpaque(8, 6, false);
        pages.CellChanged(8, 6, 1);
        pages.Update();
        // the open door tile (8,6) is now lit: its corners (7,5),(8,5),(7,6),(8,6) and the room behind it through the gap
        Assert.True(pages.RawAt(8, 5, 1).R > 0);
        Assert.True(pages.RawAt(8, 6, 1).R > 0);
        Assert.True(pages.RawAt(9, 5, 1).R > 0);  // tile (9,6) is visible straight through the doorway
        Assert.Equal(0, pages.RawAt(9, 10, 1).R); // still dark behind the wall off the doorway line

        cells.SetOpaque(8, 6, true);
        pages.CellChanged(8, 6, 1);
        pages.Update();
        Assert.Equal(0, pages.RawAt(8, 5, 1).R);
        Assert.Equal(0, pages.RawAt(9, 5, 1).R);
    }

    [Fact]
    public void ALightInsideAWallLightsTheTilesBesideIt()
    {
        // A fixture sitting on a wall tile (the source's own cell is opaque): the eye is always visible, opaque tiles are skipped.
        var cells = new ArrayCells(9, 9);
        cells.Fill(1, 5, 9, 5, true);
        LightPages pages = Whole(cells);
        pages.SetSource(1, 5, 5, 1, Lamp(range: 4f));
        Assert.True(pages.RawAt(4, 3, 1).R > 0);
        Assert.True(pages.RawAt(4, 6, 1).R > 0);
    }

    [Fact]
    public void StarlitTilesLightTheHullNextToThem()
    {
        // A 7x7 map: space everywhere but a hull 3x3 in the middle (tiles 3..5); the space tiles touching the hull are starlit.
        var cells = new ArrayCells(7, 7);
        cells.Fill(3, 3, 5, 5, true); // opaque hull walls (a lit wall is skipped as a turf, its neighbours' corners light up)
        for (int x = 2; x <= 6; x++)
            for (int y = 2; y <= 6; y++)
                if (!(x >= 3 && x <= 5 && y >= 3 && y <= 5))
                {
                    cells.SetSpace(x, y, true);
                    cells.SetStar(x, y, true);
                }
        LightPages pages = Whole(cells);
        Assert.Equal(default, pages.LightAt(2, 2, 1));
        pages.Star = Starlight;

        // The corner shared by the hull tile (3,3) and space tile (2,2) is (2,2) (NE of tile (2,2)): lit by (2,2) at offset (+0.5, +0.5): sqrt(0.25 + 0.25 - 0.5) = 0 -> multiplier 1 ->
        // 1 * power 1 * colour; and by the neighbours too, so the sum is above the single source's value and normalises to the colour.
        (float r, float g, float b) = pages.LightAt(2, 2, 1);
        Assert.True(b > g && g > r, "starlight is bluish: " + (r, g, b));
        Assert.True(b > 0.9f);
        // A corner far from every source stays dark: (0,0) is two tiles from (2,2)'s corner at offsets (-1.5,-1.5): sqrt(4.5 - 0.5) = 2 / 2 -> 0.
        Assert.Equal(0f, pages.LightAt(0, 0, 1).R);
        Assert.Equal(0, pages.SourceCount); // (they are the map's)

        // a wall built over one of them takes its light away, and gives it back when it goes
        var before = pages.RawAt(1, 1, 1);
        cells.SetStar(2, 2, false);
        pages.CellChanged(2, 2, 1);
        pages.Update();
        Assert.True(pages.RawAt(1, 1, 1).B < before.B);
        cells.SetStar(2, 2, true);
        pages.CellChanged(2, 2, 1);
        pages.Update();
        Assert.Equal(before, pages.RawAt(1, 1, 1));
        pages.Star = LightState.None;
        Assert.Equal(default, pages.RawAt(1, 1, 1));
    }

    [Fact]
    public void TheAreasBaseLightIsAddedPerCellAndNeverOnSpaceTurfs()
    {
        var cells = new ArrayCells(6, 6);
        const uint half = 0xFFFFFF80u; // white at alpha 128
        for (int x = 1; x <= 6; x++)
        {
            for (int y = 1; y <= 6; y++)
            {
                cells.SetBaseLight(x, y, half);
                if (x >= 5)
                    cells.SetSpace(x, y, true); // tg's /area/space base light sits on space turfs: DV22 skips them
            }
        }

        LightPages pages = Whole(cells);
        // inside the area ((2,2): tiles 2..3 around it): full base 128/255 on each channel
        (float r, float g, float b) = pages.LightAt(2, 2, 1);
        Assert.Equal(128f / 255f, r, 5);
        Assert.Equal(128f / 255f, g, 5);
        Assert.Equal(128f / 255f, b, 5);
        // on the border to the space turfs ((4,2): tiles 4 and 5 around it, 5 is space): half
        Assert.Equal(64f / 255f, pages.LightAt(4, 2, 1).R, 5);
        // among the space turfs: none
        Assert.Equal(0f, pages.LightAt(5, 2, 1).R);

        // the base light adds to the corner light
        pages.SetSource(1, 2, 2, 1, Lamp(range: 3f));
        Assert.True(pages.LightAt(2, 2, 1).R > 128f / 255f);
        pages.RemoveSource(1);
        // and a power cut takes it away
        cells.SetBaseLight(5, 3, 0);
        cells.SetBaseLight(4, 3, 0);
        pages.CellChanged(4, 3, 1);
        pages.Update();
        Assert.Equal(32f / 255f, pages.LightAt(4, 2, 1).R, 5);
    }

    [Fact]
    public void ASwitchedOffOrEmptyOrUnknownSystemSourceLightsNothingAndAnOverlaySourceLights()
    {
        LightPages pages = Whole(new ArrayCells(9, 9));
        LightState on = Lamp();
        pages.SetSource(1, 5, 5, 1, on);
        Assert.Equal(1, pages.SourceCount);
        Assert.True(pages.RawAt(4, 4, 1).R > 0);
        pages.SetSource(1, 5, 5, 1, on with { On = false });
        Assert.Equal(0, pages.SourceCount);
        Assert.Equal(0, pages.RawAt(4, 4, 1).R);
        pages.SetSource(1, 5, 5, 1, on with { System = 0 }); // NO_LIGHT_SUPPORT
        Assert.Equal(0, pages.SourceCount);
        pages.SetSource(1, 5, 5, 1, on with { System = 3 }); // OVERLAY_LIGHT_DIRECTIONAL, a flashlight (DV61)
        Assert.Equal(1, pages.SourceCount);
        Assert.True(pages.RawAt(4, 4, 1).R > 0);
        pages.SetSource(1, 5, 5, 1, LightState.None);
        Assert.Equal(0, pages.RawAt(4, 4, 1).R);
    }

    [Fact]
    public void AVisualOffsetShiftsTheLightLikeTgsSheet()
    {
        LightPages plain = Whole(new ArrayCells(11, 11)), shifted = Whole(new ArrayCells(11, 11));
        plain.SetSource(1, 6, 6, 1, Lamp(range: 3f));
        // tg shifts the sheet's coordinates by +offset (generate_sheet x_offset): a wall lamp with offset_x 1 sees the corners as if they were one tile further east of it, i.e. the light
        // pools to the west.
        shifted.SetSource(1, 6, 6, 1, Lamp(range: 3f) with { OffsetX = 1f });
        Assert.True(plain.RawAt(7, 5, 1).R > shifted.RawAt(7, 5, 1).R);
        Assert.True(shifted.RawAt(4, 5, 1).R > plain.RawAt(4, 5, 1).R);
    }

    // ---- changes ----

    [Fact]
    public void EveryChangeGivesThePagesMadeAnew()
    {
        // a map that goes on past 0 and over several blocks and levels, seen from a viewer that wanders about in it
        const int west = -40, east = 45, low = 3, high = 9;
        var rng = new Random(7);
        var cells = new ArrayCells(east, east, high, west, west, low);
        var faces = new Dictionary<(int, int, int), byte>();
        byte FaceAt(int x, int y, int z) => faces.GetValueOrDefault((x, y, z));
        (int X, int Y, int Z) Somewhere() => (rng.Next(west, east + 1), rng.Next(west, east + 1), rng.Next(low, high + 1));
        for (int i = 0; i < 4000; i++)
        {
            (int x, int y, int z) = Somewhere();
            cells.SetOpaque(x, y, true, z);
        }

        LightState RandomLight() => new(
            Range: 1 + rng.Next(0, 7) + rng.Next(0, 2) * 0.5f,
            Power: 0.5f + rng.Next(0, 4) * 0.5f,
            Rgba: (uint)rng.Next() | 0xFFu,
            On: true,
            Angle: rng.Next(0, 3) == 0 ? 90f + rng.Next(0, 4) * 30f : 360f,
            Dir: (byte)new[] { 1, 2, 4, 8, 5, 6, 9, 10 }[rng.Next(0, 8)],
            Height: rng.Next(0, 4) == 0 ? TgLightMath.LightingHeightSpace : TgLightMath.LightingHeight,
            OffsetX: rng.Next(0, 5) == 0 ? rng.Next(-3, 4) * 0.5f : 0f,
            OffsetY: rng.Next(0, 5) == 0 ? rng.Next(-3, 4) * 0.5f : 0f,
            System: TgLightMath.ComplexLight);

        var live = new Dictionary<long, (int X, int Y, int Z, LightState S)>();
        var pages = new LightPages(cells, FaceAt) { Radius = 2, Star = Starlight };
        (int X, int Y, int Z) eye = (0, 0, 5);
        // what the graphics card holds: only what an update names is replaced
        var light = new Dictionary<int, byte[]>();
        var tiles = new Dictionary<int, byte[]>();
        var index = new Dictionary<int, byte[]>();

        for (int step = 1; step <= 1200; step++)
        {
            (int x, int y, int z) = Somewhere();
            long key = rng.Next(1, 150);
            switch (rng.Next(0, 9))
            {
                case 0 or 1 or 2:
                    live[key] = (x, y, z, RandomLight());
                    pages.SetSource(key, x, y, z, live[key].S);
                    break;
                case 3:
                    Assert.Equal(live.Remove(key), pages.RemoveSource(key));
                    break;
                case 4:
                    if (rng.Next(2) == 0)
                        cells.SetOpaque(x, y, !cells.IsOpaque(x, y, z), z);
                    else
                        cells.SetOpaqueThing(x, y, !cells.IsOpaque(x, y, z), z);
                    faces[(x, y, z)] = new byte[] { 0, North, East }[rng.Next(3)];
                    pages.CellChanged(x, y, z);
                    break;
                case 5 when z > low:
                    cells.SetOpen(x, y, z, !cells.OpensBelow(x, y, z));
                    pages.CellChanged(x, y, z);
                    break;
                case 6:
                    cells.SetStar(x, y, !cells.IsStarlit(x, y, z), z);
                    cells.SetSky(x, y, (Sky)rng.Next(3), z);
                    pages.CellChanged(x, y, z);
                    break;
                case 7:
                    cells.SetBaseLight(x, y, rng.Next(2) == 0 ? 0 : (uint)rng.Next(), z);
                    pages.CellChanged(x, y, z);
                    break;
                default:
                    eye = (Math.Clamp(eye.X + rng.Next(-20, 21), west, east), Math.Clamp(eye.Y + rng.Next(-20, 21), west, east), Math.Clamp(eye.Z + rng.Next(-1, 2), low, high));
                    break;
            }
            pages.Look(eye.X, eye.Y, eye.Z, low, high);
            bool check = step % 60 == 0;
            if (check || rng.Next(3) == 0)
            {
                // (a change waits when there are too many for one frame)
                pages.Update(check ? int.MaxValue : rng.Next(4), check ? int.MaxValue : rng.Next(4));
                foreach (int page in pages.LightChanged)
                    light[page] = pages.LightOf(page).ToArray();
                foreach (int page in pages.TilesChanged)
                    tiles[page] = pages.TilesOf(page).ToArray();
                foreach (int layer in pages.IndexChanged)
                    index[layer] = pages.IndexOf(layer).ToArray();
            }
            if (!check)
                continue;

            var anew = new LightPages(cells, FaceAt) { Radius = 2, Star = Starlight };
            foreach ((long k, (int sx, int sy, int sz, LightState s)) in live)
                anew.SetSource(k, sx, sy, sz, s);
            anew.Look(eye.X, eye.Y, eye.Z, low, high);
            anew.Update();
            Dictionary<BlockAt, int> expected = anew.All.ToDictionary(anew.BlockOf), have = pages.All.ToDictionary(pages.BlockOf);
            Assert.Equal(live.Count, pages.SourceCount);
            Assert.Equal((anew.Count.Made, 0), pages.Count);
            Assert.Equal(expected.Keys.ToHashSet(), have.Keys.ToHashSet());
            foreach ((BlockAt block, int page) in have)
            {
                Assert.Equal(anew.LightOf(expected[block]), light[page]);
                Assert.Equal(anew.TilesOf(expected[block]), tiles[page]);
                Assert.Equal(page + 1, Indexed(pages, block));
            }
            for (int layer = 0; layer < LightPages.IndexLevels; layer++)
            {
                byte[] now = pages.IndexOf(layer);
                Assert.Equal(have.Keys.Count(block => (block.Z & (LightPages.IndexLevels - 1)) == layer), Enumerable.Range(0, now.Length / 2).Count(n => BitConverter.ToHalf(now, n * 2) != (Half)0));
                if (index.TryGetValue(layer, out byte[] sent))
                    Assert.Equal(now, sent);
                else
                    Assert.All(now, b => Assert.Equal(0, b));
            }
        }
    }

    [Fact]
    public void AnUpdateNamesOnlyThePagesAChangeReaches()
    {
        var cells = new ArrayCells(48, 48);
        LightPages pages = Whole(cells);
        Assert.Equal(9, pages.LightChanged.Count); // the first time all of them
        Assert.Equal(9, pages.TilesChanged.Count);
        pages.Update();
        Assert.Empty(pages.LightChanged);
        Assert.Empty(pages.TilesChanged);
        Assert.Empty(pages.IndexChanged);

        pages.SetSource(1, 24, 24, 1, Lamp(range: 3f)); // in the middle of the middle block
        pages.Update();
        Assert.Equal([new BlockAt(1, 1, 1)], pages.LightChanged.Select(pages.BlockOf));
        Assert.Empty(pages.TilesChanged);
        pages.SetSource(1, 16, 24, 1, Lamp(range: 3f)); // at its border
        pages.Update();
        Assert.Equal(2, pages.LightChanged.Count);

        cells.Reads = 0;
        cells.SetOpaque(40, 40, true); // out of every light's reach
        pages.CellChanged(40, 40, 1);
        pages.Update();
        Assert.Empty(pages.LightChanged);
        Assert.InRange(cells.Reads, 1, 2 * LightPages.Tiles * LightPages.Tiles); // (only its page is read)
        pages.CellChanged(40, 40, 1); // and as it was
        pages.Update();
        Assert.Empty(pages.TilesChanged);
    }

    // ---- tall rooms ----

    [Fact]
    public void ALightIsCarriedUpAndDownAShaftOfAnyHeight()
    {
        const int low = 3, foot = 8, top = 38;
        var cells = new ArrayCells(7, 7, high: 42, low: low);
        for (int z = foot + 1; z <= top; z++)
            cells.SetOpen(4, 4, z, true);
        LightPages pages = Whole(cells);
        foreach ((int lamp, float range) in new[] { (foot, 3f), (top, 4f), (20, 5f) })
        {
            pages.SetSource(1, 4, 4, lamp, Lamp(range));
            pages.Update();
            float lit = pages.LightAt(3, 3, lamp).R;
            Assert.True(lit > 0.5f);
            for (int z = low; z <= 42; z++)
                Assert.Equal(z is >= foot and <= top ? lit : 0f, Drawn(pages, 3, 3, z));
            // a corner that no opening touches keeps its own level's light
            Assert.Equal(0f, Drawn(pages, 5, 5, lamp + (lamp == top ? -1 : 1)));

            pages.RemoveSource(1);
            pages.Update();
            Assert.Equal(Enumerable.Range(foot, top - foot + 1), Levels(pages, pages.LightChanged)); // nothing else is touched
            Assert.Equal(0f, Drawn(pages, 3, 3, foot));
        }
    }

    [Fact]
    public void ALightThatDoesNotReachTheOpeningStaysOnItsLevel()
    {
        var cells = new ArrayCells(9, 9, high: 9);
        cells.SetOpen(2, 2, 5, true);
        LightPages pages = Whole(cells);
        pages.SetSource(1, 8, 8, 4, Lamp(range: 2f)); // away from the opening over it
        pages.Update();
        Assert.Equal([4], Levels(pages, pages.LightChanged));
        pages.SetSource(2, 2, 2, 5, Lamp(range: 3f));
        pages.Update();
        Assert.Equal([4, 5], Levels(pages, pages.LightChanged));
        pages.SetSource(3, 2, 2, 4, Lamp(range: 1.5f, power: 0.2f)); // under the opening, but dimmer than the light above: nothing drawn changes
        pages.Update();
        Assert.Empty(pages.LightChanged);
    }

    [Fact]
    public void AnOpeningMadeOrClosedIsFollowed()
    {
        var cells = new ArrayCells(9, 9, high: 9);
        LightPages pages = Whole(cells);
        pages.SetSource(1, 3, 3, 2, Lamp());
        pages.Update();
        Assert.Equal(0f, Drawn(pages, 3, 3, 3));
        foreach (bool open in new[] { true, false, true })
        {
            cells.SetOpen(3, 3, 3, open);
            pages.CellChanged(3, 3, 3);
            pages.CellChanged(1, 1, 6); // touched and as it was
            pages.Update();
            Assert.Equal([3], Levels(pages, pages.LightChanged));
            Assert.Equal(open ? 38f / 64f : 0f, Drawn(pages, 3, 3, 3));
        }
    }

    // ---- doors ----

    [Fact]
    public void ADoorBuiltTurnedOrTakenDownIsFollowed()
    {
        var cells = new ArrayCells(20, 20, high: 4);
        byte face = 0;
        LightPages pages = Whole(cells, (x, y, z) => (x, y, z) == (17, 6, 2) ? face : (byte)0);
        Assert.Equal(0, TileTexel(pages, 17, 6, 2)[0]);

        // the cell turns opaque in one message and the door's face is known in a later frame
        cells.SetOpaque(17, 6, true, 2);
        pages.CellChanged(17, 6, 2);
        pages.Update();
        Assert.Empty(pages.TilesChanged);
        face = North;
        pages.CellChanged(17, 6, 2);
        pages.Update();
        Assert.Equal([new BlockAt(0, 0, 2), new BlockAt(1, 0, 2)], pages.TilesChanged.Select(pages.BlockOf).OrderBy(b => b.X)); // (the first tile of a block is also the last of the page beside it)
        Assert.Equal(DoorCellLight.SnapY * 127, TileTexel(pages, 17, 6, 2)[0]);

        face = East;
        pages.CellChanged(17, 6, 2);
        pages.Update();
        Assert.Equal(DoorCellLight.SnapX * 127, TileTexel(pages, 17, 6, 2)[0]);

        // taken down behind a wall: the cell stays opaque and holds no door
        face = 0;
        pages.CellChanged(17, 6, 2);
        pages.Update();
        Assert.Equal(0, TileTexel(pages, 17, 6, 2)[0]);
    }

    [Fact]
    public void ACurtainsPlaneFollowsTheCellsBesideIt()
    {
        var cells = new ArrayCells(20, 20, high: 4);
        cells.SetOpaqueThing(16, 5, z: 4); // opaque by a thing in it, between walls to the west and the east
        cells.SetOpaque(15, 5, true, 4);
        cells.SetOpaque(17, 5, true, 4);
        LightPages pages = Whole(cells);
        Assert.Equal(DoorCellLight.SnapY * 127, TileTexel(pages, 16, 5, 4)[0]);

        foreach ((int x, int y, bool wall) in new[] { (15, 5, false), (17, 5, false), (16, 4, true), (16, 6, true) }) // now to the south and the north
        {
            cells.SetOpaque(x, y, wall, 4);
            pages.CellChanged(x, y, 4);
        }
        pages.Update();
        Assert.Equal(DoorCellLight.SnapX * 127, TileTexel(pages, 16, 5, 4)[0]);

        cells.SetOpaque(16, 5, true, 4); // a wall is built in its place: opaque as before, and without a plane
        pages.CellChanged(16, 5, 4);
        pages.Update();
        Assert.Equal(0, TileTexel(pages, 16, 5, 4)[0]);
    }

    // ---- the sky ----

    [Fact]
    public void ATileSaysWhatIsBetweenItAndTheSky()
    {
        var cells = new ArrayCells(20, 20, high: 2);
        cells.SetSky(3, 3, Sky.Open);
        cells.SetSky(4, 3, Sky.Glass);
        cells.SetSky(18, 18, Sky.Glass, 2);
        LightPages pages = Whole(cells);
        Assert.Equal(255, TileTexel(pages, 3, 3, 1)[1]);
        Assert.Equal(128, TileTexel(pages, 4, 3, 1)[1]);
        Assert.Equal(0, TileTexel(pages, 5, 3, 1)[1]);

        Assert.True(pages.SeesSky(8, 3, 1, 4));
        Assert.False(pages.SeesSky(9, 3, 1, 4));
        Assert.True(pages.SeesSky(15, 15, 2, 3)); // (in the block beside its own)
        Assert.False(pages.SeesSky(15, 15, 1, 3));

        cells.SetSky(3, 3, Sky.None);
        cells.SetSky(4, 3, Sky.None);
        pages.CellChanged(3, 3, 1);
        pages.CellChanged(4, 3, 2); // (what lies over a tile may have changed what it has of the sky)
        pages.Update();
        Assert.False(pages.SeesSky(8, 3, 1, 5));
    }

    // ---- which pages there are ----

    [Fact]
    public void TheNearestBlocksGetTheirPagesFirst()
    {
        var cells = new ArrayCells(80, 80);
        var pages = new LightPages(cells) { Radius = 2 };
        pages.SetSource(1, 40, 40, 1, Lamp());
        Assert.True(pages.Look(40, 40, 1, 1, 1));
        Assert.Equal((0, 25), pages.Count);
        Assert.Equal(LightPages.NoPage, Indexed(pages, new BlockAt(2, 2, 1)));
        pages.Update(made: 1);
        Assert.Equal((1, 24), pages.Count);
        int first = Assert.Single(pages.All);
        Assert.Equal(new BlockAt(2, 2, 1), pages.BlockOf(first));
        Assert.Equal(first + 1, Indexed(pages, new BlockAt(2, 2, 1)));
        Assert.Equal(38f / 64f, Drawn(pages, 39, 39, 1));
        pages.Update(made: 4);
        Assert.Equal([new(1, 2, 1), new(2, 1, 1), new(2, 2, 1), new(2, 3, 1), new BlockAt(3, 2, 1)], pages.All.Select(pages.BlockOf).OrderBy(b => (b.X, b.Y)));
        pages.Update();
        Assert.Equal((25, 0), pages.Count);

        // a step on: one column of blocks goes and none comes (the map ends); the numbers are used again
        Assert.False(pages.Look(41, 40, 1, 1, 1));
        Assert.False(pages.Look(50, 40, 1, 1, 1));
        pages.Update();
        Assert.Equal((20, 0), pages.Count);
        Assert.Equal(LightPages.NothingThere, Indexed(pages, new BlockAt(0, 2, 1)));
        Assert.True(pages.Look(10, 10, 1, 1, 1)); // no step: a jump
        pages.Update();
        Assert.Equal((9, 0), pages.Count);
        Assert.All(pages.All, page => Assert.InRange(page, 0, 24));
        Assert.True(pages.Look(10, 10, 1, 1, 2)); // another stack
        pages.SetSource(2, 4, 4, 1, Lamp());
        pages.Update();
        Assert.Equal(38f / 64f, Drawn(pages, 3, 3, 1));
    }

    [Fact]
    public void WhereNothingStandsThereIsNoPageUntilSomethingIsBuilt()
    {
        var cells = new ArrayCells(96, 96, west: -95, south: -95);
        for (int x = -6; x <= 5; x++)
            for (int y = -6; y <= 5; y++)
                if ((x, y) != (-1, -1))
                    cells.Empty.Add(new BlockAt(x, y, 1));
        var pages = new LightPages(cells);
        pages.SetSource(1, 20, 20, 1, Lamp()); // a flare in the emptiness
        pages.Look(1, 1, 1, 1, 1);
        pages.Update();
        Assert.Equal((1, 0), pages.Count);
        Assert.Equal(new BlockAt(-1, -1, 1), pages.BlockOf(Assert.Single(pages.All)));
        Assert.Equal(LightPages.NothingThere, Indexed(pages, new BlockAt(1, 1, 1)));
        Assert.True(pages.SeesSky(20, 20, 1, 2)); // open space
        Assert.False(pages.SeesSky(-8, -8, 1, 2));

        cells.Empty.Remove(new BlockAt(1, 1, 1));
        pages.CellChanged(20, 21, 1);
        pages.Update();
        Assert.Equal((2, 0), pages.Count);
        Assert.Equal(38f / 64f, Drawn(pages, 19, 19, 1)); // lit by what shone there already
        pages.CellChanged(20, 22, 1);
        pages.Update();
        Assert.Equal((2, 0), pages.Count);
    }

    [Fact]
    public void WithMoreBlocksThanPagesTheFarOnesHaveNone()
    {
        var cells = new ArrayCells(112, 16);
        var pages = new LightPages(cells, pages: 3) { Radius = 6 };
        pages.Look(1, 1, 1, 1, 1);
        pages.Update();
        Assert.Equal((3, 4), pages.Count);
        Assert.Equal([0, 1, 2], pages.All.Select(page => pages.BlockOf(page).X).Order());
        Assert.Equal(LightPages.NoPage, Indexed(pages, new BlockAt(3, 0, 1)));
        for (int x = 1; x <= 112; x++)
        {
            Assert.False(pages.Look(x, 1, 1, 1, 1));
            pages.Update(made: 1);
        }
        Assert.Equal([4, 5, 6], pages.All.Select(page => pages.BlockOf(page).X).Order());
        Assert.Equal(LightPages.NoPage, Indexed(pages, new BlockAt(3, 0, 1)));
    }

    [Fact]
    public void TheIndexWrapsRoundManyLevels()
    {
        var cells = new ArrayCells(16, 16, high: 1200);
        var pages = new LightPages(cells);
        foreach (int z in new[] { 600, 616, 632, 900, 5, 1200 })
        {
            pages.Look(8, 8, z, 1, 1200);
            pages.Update();
            (int west, int south, int bottom) = pages.Window;
            Assert.InRange(z, bottom + 100, bottom + LightPages.IndexLevels - 100);
            Assert.InRange(0, west, west + LightPages.IndexBlocks - 1);
            Assert.InRange(0, south, south + LightPages.IndexBlocks - 1);
            Assert.Equal(Enumerable.Range(bottom, LightPages.IndexLevels).Where(l => l is >= 1 and <= 1200), Levels(pages, pages.All));
            foreach (int page in pages.All)
                Assert.Equal(page + 1, Indexed(pages, pages.BlockOf(page)));
        }
    }

    [Fact]
    public void TheWholeStationIsMadeInAMoment()
    {
        // Meta-sized: 255 x 255, a lattice of rooms with walls, 1300 tube-like lamps (range 6..8) and 1700 starlight cells (range 2).
        const int n = 255;
        var cells = new ArrayCells(n, n);
        for (int x = 1; x <= n; x += 7)
            cells.Fill(x, 1, x, n, true);
        for (int y = 1; y <= n; y += 7)
            cells.Fill(1, y, n, y, true);
        for (int x = 4; x <= n; x += 7)
            for (int y = 7; y <= n; y += 7)
                cells.SetOpaque(x, y, false);
        LightState tube = Lamp(range: 6.5f, power: 1.2f, rgba: 0xE6F3FFFFu);
        var rng = new Random(3);
        for (int i = 0; i < 1700; i++)
            cells.SetStar(2 + i * 37 % (n - 2), 2 + i * 11 % (n - 2), true);

        LightPages Fill()
        {
            var pages = new LightPages(cells) { Radius = 15, Star = Starlight };
            for (int i = 0; i < 1300; i++)
                pages.SetSource(i + 1, rng.Next(2, n), rng.Next(2, n), 1, tube);
            pages.Look(128, 128, 1, 1, 1);
            return pages;
        }

        Fill().Update(); // warm the JIT
        LightPages made = Fill();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        made.Update();
        double whole = sw.Elapsed.TotalMilliseconds;
        Assert.Equal((256, 0), made.Count);
        LightPages one = Fill();
        sw.Restart();
        one.Update(made: 4);
        double few = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        for (int i = 0; i < 100; i++)
        {
            made.SetSource(5000, 100 + i % 3, 100, 1, tube);
            made.Update();
        }
        double moved = sw.Elapsed.TotalMilliseconds / 100;
        _output.WriteLine($"256 pages with 1300 lamps and 1700 starlit tiles: {whole:F1} ms; the first 4 of them: {few:F2} ms; a lamp that moves: {moved:F2} ms");
        // A loose guard (a Debug build on a busy machine is several times slower than Release).
        Assert.True(whole < 3000, "the pages took " + whole + " ms");
    }

    [Fact]
    public void ShadowedLightSelectionTakesTheNearestWithLineOfSightWithinBudget()
    {
        var cells = new ArrayCells(30, 12);
        cells.Fill(10, 1, 10, 12, true); // a wall at x = 10
        var candidates = new List<ShadowCandidate>
        {
            new(1, 12, 6, 8f, 1f), // behind the wall from a camera at x = 5
            new(2, 8, 6, 8f, 1f),  // 3 tiles away, open
            new(3, 5, 9, 8f, 1f),  // 3 tiles away, open (ties by key)
            new(4, 3, 6, 8f, 1f),  // 2 tiles away
            new(5, 28, 6, 8f, 1f), // too far
            new(6, 10, 4, 8f, 1f), // in the wall tile itself: the end tile does not block
        };
        var chosen = new List<ShadowCandidate>();
        var scratch = new List<(float, ShadowCandidate)>();
        ShadowedLightSelector.Select(cells, 1, 5f, 6f, candidates, 4, chosen, scratch);
        Assert.Equal(new long[] { 4, 2, 3, 6 }, chosen.Select(c => c.Key).ToArray());
        ShadowedLightSelector.Select(cells, 1, 5f, 6f, candidates, 2, chosen, scratch);
        Assert.Equal(new long[] { 4, 2 }, chosen.Select(c => c.Key).ToArray());
        ShadowedLightSelector.Select(cells, 1, 5f, 6f, candidates, 0, chosen, scratch);
        Assert.Empty(chosen);
    }
}
