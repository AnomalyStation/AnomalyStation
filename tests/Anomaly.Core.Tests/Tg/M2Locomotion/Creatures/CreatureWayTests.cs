using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Tg.M2Locomotion.Creatures.CreatureBodyTests;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion.Creatures;

/// <summary>DV2015: creatures find their way between the shapes of things, as wide as they are, through the doors that open for them, and from level to level.</summary>
public class CreatureWayTests
{
    private const int C = MotionMath.SubunitsPerTile;

    // A wall across the room at x, but for the rows of its gaps.
    private static void WallAcross(AudioRoom r, int x, int height, params int[] gaps) => r.In(() =>
    {
        for (int y = 1; y <= height; y++)
            if (!gaps.Contains(y))
                Waiting.NoSleep(((turf)locate(x, y, 1)).ChangeTurf(typeof(turf_closed_wall)));
    });

    // Somebody's body, so many subunits off the middle of its tile.
    private static void Place(AudioRoom r, mob_living who, int east, int north)
    {
        ref MotionState s = ref LocomotionSeam.Seam.Of(r.World).Capsules[who.dm_id].State;
        (s.X, s.Y) = (s.TileX * C + east, s.TileY * C + north);
    }

    // Two levels, the second over the first, joined by a flight of stairs that rises north on (8, 6), a hole in the upper floor at (14, 4), or both.
    private static AudioRoom TwoLevels(bool stairs, bool hole)
    {
        var r = new AudioRoom(18, 12, levels: 2);
        r.In(() =>
        {
            TgToyRoom.LinkLevels(2);
            LocomotionSeam.Install(r.World);
            if (stairs)
            {
                Dm.@new<obj_structure_stairs_north>(locate(8, 6, 1));
                Waiting.NoSleep(((turf)locate(8, 6, 2)).ChangeTurf(typeof(turf_open_openspace)));
            }
            if (hole)
                Waiting.NoSleep(((turf)locate(14, 4, 2)).ChangeTurf(typeof(turf_open_openspace)));
        });
        r.Step(2);
        return r;
    }

    // Three levels of a room without weight, the upper two without floors, or with one hole in each at (8, 6).
    private static AudioRoom Weightless(bool shaft)
    {
        var r = new AudioRoom(18, 12, levels: 3);
        r.In(() =>
        {
            TgToyRoom.LinkLevels(3);
            LocomotionSeam.Install(r.World);
            for (int z = 2; z <= 3; z++)
                for (int x = shaft ? 8 : 2; x <= (shaft ? 8 : 17); x++)
                    for (int y = shaft ? 6 : 2; y <= (shaft ? 6 : 11); y++)
                        Waiting.NoSleep(((turf)locate(x, y, z)).ChangeTurf(typeof(turf_open_openspace)));
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
        });
        r.Step(2);
        return r;
    }

    private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

    // How far (metres) one body's feet are from another's, on whatever level.
    private static double Between(in MotionState a, in MotionState b)
        => Math.Sqrt(Sq(a.X - b.X) + Sq(a.Y - b.Y) + Sq(High(a) - High(b))) / 128;

    private static int High(in MotionState s) => s.Z * WalkTile.Full + s.Height;

    private static mob_living_carbon_human Man(AudioRoom r, int x, int y, int z) => r.In(() => Dm.@new<mob_living_carbon_human>(locate(x, y, z)));

    // Its mind is after him, though it is off.
    private static void Hunts(AudioRoom r, mob_living hunter, mob_living prey)
        => r.In(() => ((datum_ai_controller)hunter.ai_controller).set_blackboard_key(BB_CURRENT_TARGET, prey));

    [Fact]
    public void ItReachesSomebodyWhoStandsBesideALockerOnItsTile()
    {
        AudioRoom r = Room();
        mob_living_carbon_human man = r.Dummy(14, 9);
        WalkBox box = r.In(() =>
        {
            Dm.@new<obj_structure_closet>(locate(14, 9, 1));
            ShapeIndex shapes = ShapeIndex.Of(r.World);
            return shapes.Loose.On(shapes.WalkAt(14, 9, 1).Boxes, 14, 9, 1).Boxes[0];
        });
        Place(r, man, box.East + 47, 0);
        var goat = Make<mob_living_basic_goat>(r, 5, 9); // the locker stands between them
        r.In(() => GLOB.move_manager.move_to(goat, man, 1f, 4f));
        Walk(r, goat, 600, () => There(r, goat), 0.5 / 4);
        double metres = r.In(() => LocomotionSeam.WidthOf(r.World, goat) * 2 + 0.35 + 0.3);
        Assert.InRange(Apart(r, goat, man), metres - 0.15, metres + 0.1);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItTakesTheGapItFitsThroughAndDoesNotTryTheOther(bool mouse)
    {
        AudioRoom r = Room();
        WallAcross(r, 10, 16, 6, 7, 12);
        double free = r.In(() =>
        {
            Dm.@new<obj_structure_safe>(locate(10, 6, 1));
            Dm.@new<obj_structure_statue_petrified>(locate(10, 7, 1)); // it fills its tile
            return (C / 2 - ShapeIndex.Of(r.World).WalkAt(10, 6, 1).Boxes.Boxes[0].North) / 128.0; // metres between them
        });
        mob_living who = mouse ? Make<mob_living_basic_mouse>(r, 5, 6) : Make<mob_living_basic_mining_goliath>(r, 5, 6);
        double width = r.In(() => LocomotionSeam.WidthOf(r.World, who) * 2);
        Assert.True(mouse ? width < free : width > free, $"it is {width:0.00} m wide, the gap {free:0.00} m");
        mob_living_carbon_human man = r.Dummy(15, 6);
        r.In(() => GLOB.move_manager.move_to(who, man, 1f, 4f));
        List<MotionState> way = Walk(r, who, 1200, () => There(r, who), 0.5 / 4);
        int gap = mouse ? 6 : 12;
        Assert.Contains(way, p => p.TileX == 10 && p.TileY == gap);
        Assert.All(way, p => Assert.True(Math.Abs(p.TileX - 10) > 1 || Math.Abs(p.TileY - gap) <= 2, $"it tried the wall at {p.TileX},{p.TileY}"));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ItFollowsUpAndDownTheStairs(int from)
    {
        AudioRoom r = TwoLevels(stairs: true, hole: false);
        var cow = Make<mob_living_basic_cow>(r, 4, 3, from);
        mob_living_carbon_human man = Man(r, 12, 9, 3 - from);
        r.In(() => GLOB.move_manager.move_to(cow, man, 1f, 4f));
        List<MotionState> way = Walk(r, cow, 900, () => There(r, cow), 0.5 / 4);
        Assert.Equal(3 - from, way[^1].Z);
        Assert.InRange(Apart(r, cow, man), 0.35, 1.5);
        // it went along the flight and nowhere else: whenever it was off a floor it was on that tile
        Assert.All(way.Where(p => p.Height != 0), p => Assert.Equal(8, p.TileX));
        Assert.Contains(way, p => p.TileX == 8 && p.TileY == 6 && p.Height > 40);
        r.In(() => Assert.Equal(0f, Dm.num(cow.AmountKnockdown())));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyAHunterJumpsDownAHole(bool hunts)
    {
        AudioRoom r = TwoLevels(stairs: false, hole: true);
        var goliath = Make<mob_living_basic_mining_goliath>(r, 4, 3, 2);
        mob_living_carbon_human man = Man(r, 5, 8, 1);
        if (hunts)
            Hunts(r, goliath, man);
        r.In(() => GLOB.move_manager.move_to(goliath, man, 1f, 4f));
        if (hunts)
        {
            Walk(r, goliath, 1200, () => There(r, goliath), 0.5 / 4);
            Assert.Equal(1, StateOf(r, goliath).Z);
        }
        else
        {
            r.Step(600);
            Assert.Equal(2, StateOf(r, goliath).Z);
            Assert.False(There(r, goliath));
        }
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void OneOnWingsFliesThroughTheHoleUpAndDown(int from)
    {
        AudioRoom r = TwoLevels(stairs: false, hole: true);
        var bat = Make<mob_living_basic_bat>(r, 4, 9, from);
        mob_living_carbon_human man = Man(r, 5, 4, 3 - from);
        r.In(() => GLOB.move_manager.move_to(bat, man, 1f, 4f));
        for (int i = 0; i < 1200 && !There(r, bat); i++)
            r.Step();
        Assert.True(There(r, bat), $"it is at {StateOf(r, bat).TileX},{StateOf(r, bat).TileY},{StateOf(r, bat).Z}");
        Assert.Equal(3 - from, StateOf(r, bat).Z);
        r.In(() => Assert.Equal(bat.maxHealth, bat.health));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(3, 1)]
    [InlineData(1, 2)]
    public void OneOnWingsComesStraightThroughTheLevels(int from, int to)
    {
        AudioRoom r = Weightless(shaft: false);
        var carp = Make<mob_living_basic_carp>(r, 4, 3, from);
        mob_living_carbon_human man = Man(r, 14, 9, to);
        r.Step(2);
        MotionState start = StateOf(r, carp), end = StateOf(r, man);
        r.In(() => GLOB.move_manager.move_to(carp, man, 1f, 4f));
        double far = 0, most = 0, off = 0, straight = Between(start, end);
        for (int i = 0; i < 1200 && !There(r, carp); i++)
        {
            MotionState was = StateOf(r, carp);
            r.Step();
            MotionState now = StateOf(r, carp);
            double made = Between(was, now), share = Math.Clamp((Length(now.X - start.X, now.Y - start.Y)) / Length(end.X - start.X, end.Y - start.Y), 0, 1);
            (far, most) = (far + made, Math.Max(most, made));
            if (Between(now, end) > 3)
                off = Math.Max(off, Math.Abs(High(now) - High(start) - (High(end) - High(start)) * share) / 128);
        }
        MotionState there = StateOf(r, carp);
        Assert.True(There(r, carp), $"it is at {there.X / 256.0:0.00}, {there.Y / 256.0:0.00}, {there.Z}, {there.Height} up");
        Assert.InRange(far, straight - 3, straight * 1.05);
        Assert.InRange(most, 0.1, 0.52); // metres a tick
        Assert.InRange(off, 0, 0.6); // metres above or below the line between them
        Assert.InRange(Between(there, end), 0.35, 1.6);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void OneOnWingsGoesThroughAShaftAndBitesWhoHangsInIt(int from)
    {
        AudioRoom r = Weightless(shaft: true);
        var carp = Make<mob_living_basic_carp>(r, 3, 9, from);
        mob_living_carbon_human man = Man(r, 8, 6, 2); // (one tile wide: it can only come to his feet or to his head)
        r.Step(2);
        r.In(() =>
        {
            Assert.True(LocomotionSeam.TilesTo(carp, man) > 1);
            GLOB.move_manager.move_to(carp, man, 1f, 4f);
        });
        for (int i = 0; i < 1200 && !There(r, carp); i++)
            r.Step();
        MotionState there = StateOf(r, carp);
        Assert.True(There(r, carp), $"it is at {there.X / 256.0:0.00}, {there.Y / 256.0:0.00}, {there.Z}, {there.Height} up");
        r.In(() =>
        {
            Assert.Equal(1f, LocomotionSeam.TilesTo(carp, man));
            Assert.True(Reach.IsNear(carp, man));
            Waiting.Detach(((datum_ai_controller)carp.ai_controller).ai_interact(target: man, combat_mode: Dm.TRUE));
        });
        r.Step(4);
        r.In(() => Assert.True(Dm.num(man.get_brute_loss()) > 0, "it does not get at him"));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(ACCESS_JANITOR, true)]
    [InlineData(ACCESS_CAPTAIN, false)]
    public void ABotGoesThroughTheDoorItsAccessOpensAndNoOther(string near, bool opens)
    {
        AudioRoom r = Room();
        WallAcross(r, 10, 16, 6, 12);
        obj_machinery_door_airlock ahead = null, aside = null;
        r.In(() =>
        {
            ahead = Dm.@new<obj_machinery_door_airlock>(locate(10, 6, 1));
            aside = Dm.@new<obj_machinery_door_airlock>(locate(10, 12, 1));
            ahead.req_access = Dm.list(near);
            aside.req_access = Dm.list(ACCESS_JANITOR);
        });
        var bot = Make<mob_living_basic_bot_cleanbot>(r, 5, 6);
        turf goal = r.In(() => (turf)locate(15, 6, 1));
        bool one = false, other = false;
        r.In(() => GLOB.move_manager.jps_move(bot, goal, 4f, access: bot.get_access() as DmList, minimum_distance: 0f));
        for (int i = 0; i < 1200 && !There(r, bot); i++)
        {
            r.Step();
            one |= r.In(() => !Dm.truthy(ahead.density));
            other |= r.In(() => !Dm.truthy(aside.density));
        }
        Assert.True(There(r, bot), $"it is at {StateOf(r, bot).TileX},{StateOf(r, bot).TileY}");
        Assert.Equal((opens, !opens), (one, other));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APatrollingBotShowsTheWayItWillWalk(bool wall)
    {
        var r = new AudioRoom(24, 24, seed: 7807);
        r.In(() =>
        {
            LocomotionSeam.Install(r.World);
            foreach ((int x, int y, string location, string codes) in new[] { (4, 4, "A", "patrol;next_patrol=B"), (20, 9, "B", "patrol;next_patrol=A") })
            {
                var beacon = Dm.@new<obj_machinery_navbeacon>(locate(x, y, 1));
                (beacon.location, beacon.codes_txt) = (location, codes);
                beacon.glob_lists_deregister();
                beacon.set_codes();
                beacon.glob_lists_register();
            }
        });
        if (wall)
            WallAcross(r, 12, 24, 18);
        var bot = r.In(() => Dm.@new<mob_living_basic_bot_cleanbot_autopatrol>(locate(5, 5, 1)));
        List<(int X, int Y)> shown = null, walked = [];
        var left = 0;
        for (int i = 0; i < 1200 && !walked.Contains((20, 9)); i++)
        {
            r.Step();
            r.In(() =>
            {
                var path = Dm.each_cast<turf>(bot.current_pathed_turfs).Select(t => ((int)t.x, (int)t.y)).ToList();
                if (shown == null && path.Count > 5)
                    shown = path;
                (int, int) at = ((int)bot.x, (int)bot.y);
                if (shown != null && (walked.Count == 0 || walked[^1] != at))
                    walked.Add(at);
                left = path.Count;
            });
        }
        Assert.NotNull(shown);
        string trace = "shown " + string.Join(" ", shown) + "\nwalked " + string.Join(" ", walked);
        Assert.Contains((20, 9), walked);
        Assert.All(shown.Zip(shown.Skip(1)), p => Assert.True(Math.Abs(p.First.X - p.Second.X) + Math.Abs(p.First.Y - p.Second.Y) == 1, trace)); // (one beside the other, round the corners)
        Assert.True(walked.Skip(1).SkipLast(1).Count(t => !shown.Contains(t)) <= 2, trace); // (it may cut a corner)
        Assert.True(left == 0, $"{left} tiles are still shown\n{trace}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ItKnowsWhetherItCanGetThere()
    {
        AudioRoom r = Room();
        WallAcross(r, 10, 16);
        var cow = Make<mob_living_basic_cow>(r, 5, 6);
        mob_living_carbon_human man = r.Dummy(15, 6);
        bool? can = null;
        async DmTask Ask() => can = await LocomotionSeam.CanGetTo(cow, man, 60f, 1f);
        r.In(() => Waiting.Detach(Ask()));
        r.Step(40);
        Assert.False(can);
        r.In(() => Waiting.NoSleep(((turf)locate(10, 14, 1)).ChangeTurf(typeof(turf_open_floor_iron))));
        r.In(() => Waiting.Detach(Ask()));
        r.Step(40);
        Assert.True(can);
        r.AssertNoRuntimes();
    }
}
