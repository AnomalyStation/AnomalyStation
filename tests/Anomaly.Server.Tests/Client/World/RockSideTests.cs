using Anomaly.Client.Render;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;
using Anomaly.Server.Tests.Integration;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// The sides of tg's rocks (<see cref="StraightRun.TryGetSide"/>). A rock's picture is larger than its tile and its transform moves it there; its overlays are a copy of the
/// tile's size on WALL_PLANE and, when it stands at an edge, an emissive blocker: the rock's own picture in black, for the glow mask only.
/// </summary>
public sealed class RockSideTests
{
    private const uint Rock = 0x532828FF, Copy = 0x00FF00FF, Ore = 0x4076D4FF;
    private const int Side = 32;

    private static readonly Type[] RealRocks =
    {
        typeof(turf_closed_mineral_iron), typeof(turf_closed_mineral_asteroid), typeof(turf_closed_mineral_gibtonite_volcanic_shale),
        typeof(turf_closed_mineral_iron_ice), typeof(turf_closed_mineral_snowmountain), typeof(turf_closed_mineral_ash_rock),
    };

    private readonly TestTables _tables = new();
    private readonly IconLibrary _library = new(new MemoryIconFiles());

    // A rock joined to the east and west: its picture reaches the tile's sides there and goes over the tile's edge to the north and south.
    private TableRef MakeRock(int size, params TableRef[] overlays)
    {
        int margin = (size - Side) / 2;
        var picture = new Raster(size, size);
        for (int y = 1; y < size - 1; y++)
            for (int x = margin; x < size - margin; x++)
                picture.Set(x, y, Rock);
        _library.Register("rock.dmi", new FakeIcon().State("rock-12", 1, 1, picture).State("rock-5", 1, 1, picture));
        _library.Register("mining.dmi", new FakeIcon().Solid("rock", Copy));
        return _tables.Add("rock.dmi", "rock-5", e =>
        {
            e.Plane = GAME_PLANE;
            e.Layer = 4.3f;
            e.Transform = new float[] { 1, 0, -margin, 0, 1, -margin };
            e.Overlays.AddRange(overlays);
        });
    }

    private TableRef WallCopy() => _tables.Add("mining.dmi", "rock", e =>
    {
        e.Plane = WALL_PLANE;
        e.Layer = -1;
        e.AppearanceFlags = AppearanceFlag.ResetTransform;
    });

    private TableRef Blocker() => _tables.Add("rock.dmi", "rock-5", e =>
    {
        e.Plane = EMISSIVE_PLANE;
        e.Layer = -1;
        e.AppearanceFlags = AppearanceFlag.KeepTogether | AppearanceFlag.KeepApart | AppearanceFlag.ResetColor;
        e.ColorMatrix = new float[20];
        e.ColorMatrix[15] = 1f;
    });

    private static Raster SideOf(IAppearanceSource tables, TableRef rock, AppearanceCompositor compositor, int junction = Smoothing.EastWest)
    {
        Assert.True(tables.TryGetAppearance(rock, out AppearanceEntry look));
        Assert.True(StraightRun.TryGetSide(tables, rock, look, compositor, Side, out Raster square, junction), "no side picture of junction " + junction);
        Assert.Equal((Side, Side), (square.Width, square.Height));
        return square;
    }

    // What the rock's top shows: its own picture, composed, on its tile.
    private static Raster TopOf(IAppearanceSource tables, TableRef rock, AppearanceCompositor compositor)
    {
        Assert.True(compositor.TryCompose(tables, rock, ByondDir.South, 0, out ComposedRaster drawn));
        return drawn.Image.Crop(drawn.OriginX, drawn.Image.Height - drawn.OriginY - Side, Side, Side);
    }

    private static int Count(Raster picture, Func<uint, bool> which)
    {
        int count = 0;
        for (int y = 0; y < picture.Height; y++)
            for (int x = 0; x < picture.Width; x++)
                if (which(picture.Get(x, y)))
                    count++;
        return count;
    }

    private static bool IsClear(uint rgba) => (rgba & 0xFF) < 255;

    private static bool IsBlack(uint rgba) => (rgba >> 24) < 12 && ((rgba >> 16) & 0xFF) < 12 && ((rgba >> 8) & 0xFF) < 12;

    [Theory]
    [InlineData(40)]
    [InlineData(48)]
    public void ARocksSideIsTheRockWithAndWithoutItsOverlays(int size)
    {
        var compositor = new AppearanceCompositor(_library);
        TableRef[] none = { }, blocker = { Blocker() }, copy = { WallCopy() }, both = { WallCopy(), Blocker() };
        foreach (TableRef[] overlays in new[] { none, blocker, copy, both })
        {
            Raster side = SideOf(_tables, MakeRock(size, overlays), compositor);
            Assert.Equal(Side * Side, Count(side, p => p == Rock)); // no black, no hole and nothing of the copy under it
        }
    }

    [Theory]
    [InlineData(40)]
    [InlineData(48)]
    public void AnOverlayIsOnTheSideWhereItIsOnTheTop(int size)
    {
        // gibtonite's glow is as large as the smaller rocks' picture and moved by pixel_x and pixel_y (minerals.dm:1101); it moves with the rock too
        var glow = new Raster(40, 40);
        for (int y = 8; y < 32; y++)
            for (int x = 7; x < 32; x++)
                if ((x + 2 * y) % 5 == 0)
                    glow.Set(x, y, Ore);
        _library.Register("glow.dmi", new FakeIcon().State("glow", 1, 1, glow));
        TableRef ore = _tables.Add("glow.dmi", "glow", e =>
        {
            e.Layer = 4.35f;
            e.PixelX = e.PixelY = 2;
        });
        TableRef rock = MakeRock(size, WallCopy(), Blocker(), ore);
        var compositor = new AppearanceCompositor(_library);
        Raster top = TopOf(_tables, rock, compositor), side = SideOf(_tables, rock, compositor);
        Assert.InRange(Count(side, p => p == Ore), 1, Side * Side / 2);
        Assert.Equal(top.Pixels, side.Pixels); // both runs have the same picture here
    }

    [RealIconsFact]
    public void TheSidesOfRealRocksAreWholeAndShowTheirOverlays()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 71, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(10);
        int x, y, z;
        using (w.World.Enter())
        {
            mob_living me = w.MobOf(alice);
            turf open = new[] { Dm.EAST, Dm.WEST, Dm.NORTH, Dm.SOUTH }.Select(dir => get_step(me, dir)).OfType<turf_open>()
                .First(t => !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density)));
            (x, y, z) = ((int)open.x, (int)open.y, (int)open.z);
        }
        ReplicaWorld replica = alice.Session.Replica;
        var tables = new ReplicaTables(replica);
        var compositor = new AppearanceCompositor(RealIcons.NewLibrary());
        foreach (Type type in RealRocks)
        {
            using (w.World.Enter())
            {
                Waiting.NoSleep(((turf)locate(x, y, z)).ChangeTurf(type));
                ((turf)locate(x, y, z)).set_smoothed_icon_state(EAST_JUNCTION | WEST_JUNCTION);
            }
            w.Run(10);
            TableRef plain = replica.TurfAppearance(x, y, z);
            Assert.True(replica.TryGetAppearance(plain, out AppearanceEntry entry));
            Assert.NotNull(entry.Transform);
            Assert.Contains(entry.Overlays, o => replica.TryGetAppearance(o, out AppearanceEntry e) && FloorLayers.IsEmissive(e.Plane)); // else this shows nothing
            using (w.World.Enter())
            {
                var glow = (mutable_appearance)GlobalProcs.mutable_appearance(Dm.resource("icons/turf/smoothrocks_overlays.dmi"), "rock_Gibtonite_inactive", ON_EDGED_TURF_LAYER);
                glow.pixel_x = 2;
                glow.pixel_y = 2;
                ((turf)locate(x, y, z)).add_overlay(glow);
            }
            w.Run(10);
            TableRef withOre = replica.TurfAppearance(x, y, z);
            Assert.NotEqual(plain, withOre);
            foreach (int junction in new[] { 0, 3, 5, 10, 12, 15, 255 })
            {
                Raster side = SideOf(tables, plain, compositor, junction), ore = SideOf(tables, withOre, compositor, junction);
                Assert.Equal((0, 0), (Count(side, IsClear), Count(side, IsBlack)));
                Assert.Equal((0, 0), (Count(ore, IsClear), Count(ore, IsBlack)));
                Assert.NotEqual(side.Pixels, ore.Pixels);
            }
            foreach (TableRef look in new[] { plain, withOre })
            {
                Assert.True(replica.TryGetAppearance(look, out entry));
                Assert.True(WindowJunction.TryParse(replica.ResolveString(entry.IconState), out int own), "the rock is not smoothed: " + replica.ResolveString(entry.IconState));
                Assert.Equal(TopOf(tables, look, compositor).Pixels, SideOf(tables, look, compositor, own).Pixels);
            }
        }
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
