using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.M4aHands.P2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

/// <summary>What a player throws without gravity flies straight along the crosshair's line, up, down and from level to level, until something stops it (DV2020).</summary>
public class WeightlessThrowTests
{
    private const float Eye = 1.3f * FlightSeam.PixelsPerMetre;

    private static float Level => ShotGeometry.CeilingPixels;

    // Three levels without weight and without wind, a shaft of 3 by 3 tiles through the middle of the upper two.
    private static T2Room Room(ulong seed, out mob_living_carbon_human bob, int x, int y)
    {
        var r = new T2Room(seed, levels: 3);
        r.In(() =>
        {
            for (int z = 2; z <= 3; z++)
                foreach (turf t in Dm.each<turf>(block(locate(7, 7, z), locate(9, 9, z))))
                    Waiting.NoSleep(t.ChangeTurf(typeof(turf_open_openspace)));
            for (int z = 1; z <= 3; z++)
                foreach (turf_open t in Dm.each<turf_open>(block(locate(1, 1, z), locate(world.maxx, world.maxy, z))))
                    t.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
        });
        mob_living_carbon_human who = bob = r.Join(x, y, "bob");
        r.In(() => ADD_TRAIT(who, TRAIT_GODMODE, "test"));
        r.Step(5);
        return r;
    }

    // Throws a wrench from the eye of one who stands in the middle of a tile, and follows it: where it is on every tick (tiles, metres over the lowest floor), and whether it is still thrown.
    private static (obj_item It, List<(double X, double Y, double High, bool Thrown)> Way) Throw(T2Room r, mob_living_carbon_human bob, atom target, double yaw, double pitch, int ticks, bool aimed = true)
    {
        obj_item it = r.In(() =>
        {
            obj_item made = HandsTests.Item(r, (int)bob.x, (int)bob.y, "wrench");
            Waiting.NoSleep(bob.put_in_hands(made));
            bob.throw_mode_on(THROW_MODE_TOGGLE);
            return made;
        });
        r.Command(() =>
        {
            if (aimed)
                FlightSeam.NoteAim(bob, params2list(ClientSeam.AimParam(bob.x * 32, bob.y * 32, Eye, yaw, pitch)));
            Waiting.Detach(bob.throw_item(target));
        });
        var way = new List<(double, double, double, bool)>();
        for (int i = 0; i < ticks; i++)
        {
            r.Step();
            r.In(() =>
            {
                (double x, double y, double lift) = it.dm_flight.IsNone ? FlightSeam.LiesAt(r.World, it) : it.dm_flight.At(r.World.Tick);
                way.Add((x, y, ((it.z - 1) * Level + lift) / FlightSeam.PixelsPerMetre, it.throwing != null));
            });
        }
        r.AssertNoRuntimes();
        return (it, way);
    }

    private static string Trace(IEnumerable<(double X, double Y, double High, bool Thrown)> way)
        => string.Join("\n", way.Select((p, i) => $"{i}: ({p.X:F2}, {p.Y:F2}) {p.High:F2} m{(p.Thrown ? "" : " free")}"));

    [Fact]
    public void ItFliesStraightWhereOneLooksAndEndsAtTheCeiling()
    {
        T2Room r = Room(4470, out mob_living_carbon_human bob, 3, 4);
        var (_, way) = Throw(r, bob, r.In(() => (atom)locate(5, 4, 1)), 90, 2, 60);
        int end = way.FindIndex(p => !p.Thrown);
        Assert.True(end > 3, Trace(way));
        // as far as it is thrown it is on one line, which comes to the crosshair's (it leaves the hand a little under the eye)
        (double x, _, double high, _) = way[end - 1];
        double seen = 1.3 + (x - 3) * 2 * Math.Tan(2 * Math.PI / 180);
        Assert.InRange(high, seen - 0.3, seen + 0.05);
        double pace = way[1].X - way[0].X;
        for (int i = 1; i < end; i++)
            Assert.True(Math.Abs(way[i].X - way[i - 1].X - pace) < 0.01 && Math.Abs(way[i].Y - 4) < 0.01 && way[i].High > way[i - 1].High, Trace(way));
        // at the ceiling it stays, and drifts on much slower
        Assert.InRange(way[^1].High, 1.4, 1.95);
        Assert.Equal(way[end + 1].High, way[^1].High, 3);
        Assert.InRange(way[end + 5].X - way[end + 4].X, 0.001, pace / 2);
    }

    [Fact]
    public void ThrownStraightUpAShaftItComesToTheHighestCeiling()
    {
        T2Room r = Room(4471, out mob_living_carbon_human bob, 8, 8);
        var (it, way) = Throw(r, bob, r.In(() => (atom)locate(8, 8, 1)), 0, 90, 40);
        Assert.Equal((8f, 8f, 3f), r.In(() => (it.x, it.y, it.z)));
        Assert.All(way, p => Assert.True(Math.Abs(p.X - 8) < 0.2 && Math.Abs(p.Y - 8) < 0.3, Trace(way)));
        Assert.InRange(way[^1].High, 5.4, 5.95);
        Assert.False(way[^1].Thrown);
        for (int i = 1; i < way.Count; i++)
            Assert.True(way[i].High - way[i - 1].High is >= -0.001 and < 1, Trace(way));
    }

    [Fact]
    public void ThrownDownItEndsOnTheFloorItComesTo()
    {
        T2Room r = Room(4472, out mob_living_carbon_human bob, 6, 8);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 8, 3))));
        r.Step(3);
        // from the third floor past the shaft's edge down to the first
        var (it, way) = Throw(r, bob, r.In(() => (atom)locate(9, 8, 1)), 90, -Math.Atan2(5.3, 5) * 180 / Math.PI, 60);
        Assert.True(r.In(() => it.z) == 1f, Trace(way));
        Assert.True(Math.Abs(way[^1].High) < 0.05 && !way[^1].Thrown, Trace(way));
        int down = way.FindIndex(p => p.High < 0.05);
        Assert.True(Math.Abs(way[down].X - 8.5) < 0.4, Trace(way));
    }

    [Fact]
    public void WhoHangsAboveIsHit()
    {
        T2Room r = Room(4473, out mob_living_carbon_human bob, 8, 8);
        mob_living_carbon_human carl = r.In(() => Dm.@new<mob_living_carbon_human>(locate(8, 8, 3)));
        r.Step(3);
        Assert.Equal(3, r.In(() => (int)carl.z));
        Throw(r, bob, carl, 0, 90, 20);
        Assert.True(r.In(() => Dm.num(carl.get_brute_loss())) > 0);
    }

    [Fact]
    public void WithoutAnAimItFliesOnLevelAsBefore()
    {
        T2Room r = Room(4474, out mob_living_carbon_human bob, 3, 4);
        var (_, way) = Throw(r, bob, r.In(() => (atom)locate(5, 4, 1)), 0, 0, 40, aimed: false);
        Assert.All(way, p => Assert.Equal(way[0].High, p.High, 3));
        Assert.True(way[^1].X > 14, Trace(way));
    }

    [Fact]
    public void OverSpaceItFliesOnBesideTheLowestLevel()
    {
        T2Room r = Room(4475, out mob_living_carbon_human bob, 3, 4);
        r.In(() =>
        {
            foreach (turf t in Dm.each<turf>(block(locate(4, 2, 1), locate(15, 6, 1))))
                Waiting.NoSleep(t.ChangeTurf(typeof(turf_open_space_basic)));
        });
        r.Step(3);
        var (_, way) = Throw(r, bob, r.In(() => (atom)locate(5, 4, 1)), 90, -20, 25);
        int low = way.FindIndex(p => p.High < 0.05);
        Assert.True(low > 0 && way[low + 3].Thrown && Math.Abs(way[low + 3].High) < 0.05, Trace(way));
        Assert.Equal(way[2].X - way[1].X, way[low + 3].X - way[low + 2].X, 2);
    }
}
