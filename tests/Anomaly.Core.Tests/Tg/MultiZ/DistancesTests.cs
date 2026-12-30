using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>DV2028, DV2029: tg's distances in the metres of the 3D world, and what is seen and heard from level to level (docs/ai/specs/real-3d-distances.md).</summary>
public class DistancesTests(ITestOutputHelper output)
{
    private static AudioRoom Room(int width, int height, int levels, Action extras = null)
    {
        var r = new AudioRoom(width, height, levels: levels);
        r.In(() =>
        {
            if (levels > 1)
                TgToyRoom.LinkLevels(levels);
            LocomotionSeam.Install(r.World);
            extras?.Invoke();
        });
        r.Step(2);
        return r;
    }

    private static mob_living_carbon_human Man(AudioRoom r, int x, int y, int z = 1)
    {
        mob_living_carbon_human man = r.In(() => Dm.@new<mob_living_carbon_human>(locate(x, y, z)));
        r.Step(2);
        return man;
    }

    // Puts somebody at a point of the map, in tiles.
    private static void Put(World world, mob_living who, double x, double y, int z)
    {
        Waiting.NoSleep(who.forceMove(locate((float)Math.Floor(x + 0.5), (float)Math.Floor(y + 0.5), z)));
        ref MotionState state = ref LocomotionSeam.Seam.Of(world).Capsules[who.dm_id].State;
        (state.X, state.Y, state.Z) = ((int)Math.Round(x * MotionMath.SubunitsPerTile), (int)Math.Round(y * MotionMath.SubunitsPerTile), z);
    }

    [Fact]
    public void EveryRadiusOfTgIsTwoMetresATileAndOneMore()
    {
        const int middle = 17;
        AudioRoom r = Room(33, 33, 1);
        mob_living_carbon_human man = Man(r, 5, 5);
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(middle, middle, 1)));
        var ways = new (string Name, Func<int, bool> Reaches)[]
        {
            ("get_dist", n => get_dist(wrench, man) <= n),
            ("range", n => Dm.@in(man, range(n, wrench))),
            ("urange", n => Dm.@in(man, urange(n, wrench))),
            ("view", n => Dm.@in(man, view(n, wrench))),
            ("oview", n => Dm.@in(man, oview(n, wrench))),
            ("hearers", n => Dm.@in(man, hearers(n, wrench))),
            ("get_hearers_in_view", n => Dm.@in(man, get_hearers_in_view(n, wrench))),
            ("get_hearers_in_range", n => Dm.@in(man, get_hearers_in_range(n, wrench))),
            ("get_hearers_in_LOS", n => Dm.@in(man, get_hearers_in_LOS(n, wrench))),
            ("can_see", n => Dm.truthy(can_see(man, wrench, (float)n))),
        };
        int[] radii = [1, 2, 3, 5, 7, 9, 13];
        r.In(() =>
        {
            foreach ((string name, Func<int, bool> reaches) in ways)
            {
                var line = new List<string>();
                foreach (int n in radii)
                {
                    double least = double.PositiveInfinity, most = 0;
                    for (int heading = 0; heading < 360; heading += 24)
                    {
                        (double sin, double cos) = Math.SinCos(heading * Math.PI / 180);
                        double inside = 0, outside = n + 1.5; // tiles
                        while (outside - inside > 0.01)
                        {
                            double at = (inside + outside) / 2;
                            Put(r.World, man, middle + at * sin, middle + at * cos, 1);
                            if (reaches(n))
                                inside = at;
                            else
                                outside = at;
                        }
                        (least, most) = (Math.Min(least, 2 * inside), Math.Max(most, 2 * inside));
                    }
                    line.Add($"{n}: {least:0.00}-{most:0.00}");
                    if (least < 2 * n + 0.95 || most > 2 * n + 1.05)
                        Assert.Fail($"{name}({n}) reaches {least:0.00} to {most:0.00} m, it should be {2 * n + 1} m");
                }
                output.WriteLine($"{name}, metres by radius  {string.Join("  ", line)}");
            }
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALevelIsAsFarAsItIsHigh()
    {
        AudioRoom r = Room(20, 12, 3);
        mob_living_carbon_human man = Man(r, 10, 6);
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(10, 6, 1)));
        r.In(() =>
        {
            foreach ((double east, int z, float tiles) in new[] { (0d, 2, 1f), (0d, 3, 2f), (1.2, 2, 2f), (3d, 2, 3f), (3d, 3, 4f), (7.4, 2, 7f), (7.4, 3, 8f) })
            {
                Put(r.World, man, 10 + east, 6, z);
                Assert.Equal(tiles, get_dist(wrench, man));
                Assert.Equal(tiles, get_dist(man, wrench));
                Assert.False(Dm.@in(man, range(9, wrench))); // what builds or changes the ground keeps to its level
                Assert.True(Dm.@in(man, range_through_floors(tiles, wrench)));
                Assert.False(Dm.@in(man, range_through_floors(tiles - 1, wrench)));
                Assert.True(Dm.@in(man, get_hearers_in_range(tiles, wrench)));
                Assert.False(Dm.@in(man, get_hearers_in_range(tiles - 1, wrench)));
                Assert.False(Dm.@in(man, hearers(9, wrench))); // solid floors
                Assert.False(Dm.@in(man, view(9, wrench)));
                Assert.False(Dm.truthy(can_see(wrench, man, 9f)));
            }
        });
        r.AssertNoRuntimes();
    }

    // The floor of the upper level has a hole of one tile at (10, 6). One stands on the lower level so many tiles south of its middle, the other on the upper one so many east of the first.
    [Theory]
    [InlineData(0, 1, true, true)]
    [InlineData(0, 1.6, false, true)] // the edge of the floor is between them
    [InlineData(0, 7.3, false, true)] // 7.37 tiles
    [InlineData(0, 7.5, false, false)] // 7.57 tiles
    [InlineData(3, 6, false, false)] // 6.08 tiles, but 8.6 round the edge
    public void OneSeesStraightThroughAHoleAndHearsRoundItsEdge(double south, double east, bool seen, bool heard)
    {
        AudioRoom r = Room(24, 12, 2, () => Waiting.NoSleep(((turf)locate(10, 6, 2)).ChangeTurf(typeof(turf_open_openspace))));
        mob_living_carbon_human below = Man(r, 10, 6), above = Man(r, 14, 6, 2);
        void check(bool open) => r.In(() =>
        {
            Put(r.World, below, 10, 6 - south, 1);
            Put(r.World, above, 10 + east, 6 - south, 2);
            foreach ((mob_living one, mob_living other) in new[] { (below, above), (above, below) })
            {
                Assert.Equal(open && seen, Dm.truthy(can_see(one, other, 7f)));
                Assert.Equal(open && heard, Dm.@in(one, hearers(7, other)));
                Assert.Equal(open && heard, Dm.@in(one, get_hearers_in_view(7, other)));
                Assert.Equal(open && heard, Dm.@in(one, viewers(7, other)));
            }
        });
        check(open: true);
        r.In(() => Waiting.NoSleep(((turf)locate(10, 6, 2)).ChangeTurf(typeof(turf_open_floor_iron))));
        check(open: false);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWallOnEitherLevelStopsWhatGoesThroughAHole()
    {
        AudioRoom r = Room(24, 12, 2, () =>
        {
            Waiting.NoSleep(((turf)locate(10, 6, 2)).ChangeTurf(typeof(turf_open_openspace)));
            for (int y = 1; y <= 12; y++)
            {
                Waiting.NoSleep(((turf)locate(12, y, 2)).ChangeTurf(typeof(turf_closed_wall)));
                Waiting.NoSleep(((turf)locate(8, y, 1)).ChangeTurf(typeof(turf_closed_wall)));
            }
        });
        mob_living_carbon_human below = Man(r, 10, 6), behindBelow = Man(r, 7, 6), above = Man(r, 11, 6, 2), behindAbove = Man(r, 13, 6, 2);
        r.In(() =>
        {
            Assert.True(Dm.@in(above, hearers(7, below)));
            Assert.False(Dm.@in(behindAbove, hearers(7, below)));
            Assert.False(Dm.@in(above, hearers(7, behindBelow)));
            Assert.True(Dm.@in(above, view(7, below)));
            Assert.False(Dm.@in(behindAbove, view(7, below)));
            Assert.False(Dm.truthy(can_see(below, behindAbove, 7f)));
            Assert.False(Dm.truthy(can_see(behindBelow, above, 7f)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void SmokeGoesUpThroughAHole()
    {
        AudioRoom r = Room(24, 12, 2, () => Waiting.NoSleep(((turf)locate(10, 6, 2)).ChangeTurf(typeof(turf_open_openspace))));
        r.Step(40); // (until the air of the two levels is joined)
        r.In(() => Waiting.NoSleep(do_smoke(4, null, locate(10, 6, 1))));
        r.Step(60);
        (float X, float Y, float Z)[] clouds = r.In(() => Dm.each<obj_effect_particle_effect_fluid_smoke>().Select(s => (Dm.num(s.x), Dm.num(s.y), Dm.num(s.z))).ToArray());
        if (clouds.Count(c => c.Z == 2) < 2)
            Assert.Fail(string.Join(" ", clouds));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TelekinesisTakesHoldFifteenTilesAwayWhateverTheLevel()
    {
        AudioRoom r = Room(24, 12, 2);
        mob_living_carbon_human man = Man(r, 4, 6);
        r.In(() =>
        {
            foreach ((int x, int z, bool holds) in new[] { (19, 1, true), (20, 1, false), (19, 2, true), (20, 2, false) })
                Assert.Equal(holds, Dm.truthy(tkMaxRangeCheck(man, Dm.@new<obj_item_wrench>(locate(x, 6, z)))));
        });
        r.AssertNoRuntimes();
    }

    // tg's loudness falls steeply at the start (a third in the first tile), so where on the tile one stands must not count for the sounds one makes oneself.
    [Fact]
    public void OnesOwnSoundsAreAsLoudAnywhereOnTheTile()
    {
        const string bang = "sound/machines/airlock/airlock.ogg";
        AudioRoom r = Room(20, 12, 1);
        mob_living_carbon_human man = r.Join(6, 6, "Man");
        foreach ((double x, double from, double loud) in new[] { (6.0, 6, 60), (6.4, 6, 60), (6.4, 9, 60 - Math.Pow(2.6 / 15, 1 / 2.5) * 55) })
            r.In(() =>
            {
                Put(r.World, man, x, 6, 1);
                r.Sounds.Heard.Clear();
                playsound(locate((float)from, 6, 1), Dm.resource(bang), 60, FALSE);
                Assert.Equal(loud, Assert.Single(r.Sounds.Of(man, bang)).Volume, 0.2);
            });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void SoundsThatGoThroughWallsGoThroughFloorsAndTheOthersThroughWhatIsOpen()
    {
        const string bang = "sound/machines/airlock/airlock.ogg";
        AudioRoom r = Room(30, 12, 2, () => Waiting.NoSleep(((turf)locate(5, 6, 2)).ChangeTurf(typeof(turf_open_openspace))));
        mob_living_carbon_human near = r.Join(6, 6, "Near"), far = r.Join(20, 6, "Far");
        r.In(() =>
        {
            Waiting.NoSleep(near.forceMove(locate(7, 6, 2)));
            Waiting.NoSleep(far.forceMove(locate(20, 6, 2)));
            r.Sounds.Heard.Clear();
            playsound(locate(5, 6, 1), Dm.resource(bang), 60, FALSE);
            Assert.Single(r.Sounds.Of(near, bang));
            Assert.Single(r.Sounds.Of(far, bang)); // 15 tiles
            r.Sounds.Heard.Clear();
            playsound(locate(20, 6, 1), Dm.resource(bang), 60, FALSE, ignore_walls: FALSE);
            Assert.Empty(r.Sounds.Of(far, bang)); // right over it, behind a floor
            playsound(locate(5, 6, 1), Dm.resource(bang), 60, FALSE, ignore_walls: FALSE);
            Assert.Single(r.Sounds.Of(near, bang));
            Assert.Single(r.Sounds.Of(far, bang)); // round the edge of the hole
        });
        r.AssertNoRuntimes();
    }
}
