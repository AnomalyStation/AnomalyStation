using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Ridden vehicles through the real server (DV1719): a rider in a wheelchair drives it off the tile grid the way the view steers, the chair
/// faces the way it goes and its rider with it, the client predicts the ride and is sent the chair's own place; a parked chair stops a walker
/// as a body does, not as a solid tile.
/// </summary>
public class RideGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // A clear square of plain floor, so the rides below meet nothing.
    private static (int X, int Y) ClearSquare(RealHeadlessWorld w, int z, int half)
        => In(w, () =>
        {
            int maxx = (int)Dm.num(world.maxx), maxy = (int)Dm.num(world.maxy);
            for (int y = half + 1; y < maxy - half; y++)
                for (int x = half + 1; x < maxx - half; x++)
                {
                    bool clear = true;
                    for (int dy = -half; dy <= half && clear; dy++)
                        for (int dx = -half; dx <= half && clear; dx++)
                        {
                            turf t = locate(x + dx, y + dy, z) as turf;
                            clear = t is turf_open and not turf_open_space && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));
                        }
                    if (clear)
                        return (x, y);
                }
            throw new InvalidOperationException("no clear square");
        });

    private static void Steer(RealHeadlessWorld w, RealHeadlessWorld.Player p, double yaw, int ticks)
    {
        p.Keys = MoveKeys.Forward;
        p.Yaw = yaw;
        w.Run(ticks);
        p.Keys = MoveKeys.None;
        w.Run(Second / 2);
    }

    private static MotionState StateOf(RealHeadlessWorld w, long id)
        => In(w, () => { LocomotionSeam.TryGetState(w.World, id, out MotionState s, out _); return s; });

    [Fact]
    public void A_rider_drives_a_wheelchair_freely_and_the_chair_and_rider_face_the_way_it_goes()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 1715, TimeoutSteps = 9000 }, strict: false);
        RealHeadlessWorld.Player rider = w.Join("Rider");
        var me = (mob_living_carbon_human)w.MobOf(rider);
        int z = In(w, () => (int)me.z);
        (int cx, int cy) = ClearSquare(w, z, 3);
        w.World.RuntimeErrorSink = e => output.WriteLine("RUNTIME: " + e);
        int runtimesBefore = w.World.RuntimeErrorCount;

        obj_vehicle_ridden_wheelchair chair = In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(cx - 1, cy, z)));
            var made = Dm.@new<obj_vehicle_ridden_wheelchair>(locate(cx, cy, z));
            Waiting.NoSleep(made.setDir((float)SOUTH));
            return made;
        });
        w.Run(Second);
        Assert.True(In(w, () => LocomotionSeam.IsRideWalked(chair)), "the chair has a free place");
        Assert.False(In(w, () => LocomotionSeam.IsSolid(w.World, cx, cy, z)), "a ridden vehicle is no solid tile");
        In(w, () => { Waiting.NoSleep(me.forceMove(chair.loc)); Waiting.NoSleep(chair.buckle_mob(me, TRUE)); return 0; });
        w.Run(Second);
        Assert.Same(chair, In(w, () => me.buckled));
        Assert.True(In(w, () => Dm.truthy(chair.is_driver(me))));

        string phase = "sitting";
        long Wrong() => rider.Counters.Corrections + rider.Counters.Snaps + rider.Counters.Mismatches;
        long wrongBefore = Wrong(); // the test's teleport onto the chair is the server's, and counted; from here on nothing may be
        rider.Session.Prediction.Corrected += r => output.WriteLine($"  correction ({phase}): {r.ErrorTiles:0.000} tiles, {r.Kind}");

        // a bearing between north and west: off the eight directions, so a tile ride could not follow it
        double yaw = Math.PI / 3;
        phase = "driving";
        MotionState from = StateOf(w, chair.dm_id);
        Steer(w, rider, yaw, Second);
        MotionState to = StateOf(w, chair.dm_id);
        double dx = (to.X - from.X) / 256.0, dy = (to.Y - from.Y) / 256.0;
        output.WriteLine($"moved {dx:0.00},{dy:0.00}");
        double along = dx * -Math.Sin(yaw) + dy * Math.Cos(yaw);
        double across = Math.Abs(dx * Math.Cos(yaw) + dy * Math.Sin(yaw));
        Assert.True(along > 1.5, $"{dx},{dy}");
        Assert.True(across < 0.15, $"{dx},{dy}");
        // the chair's place is its driver's capsule, and the world holds both on the tile under it
        MotionState mine = StateOf(w, me.dm_id);
        Assert.Equal((to.X, to.Y), (mine.X, mine.Y));
        (int tx, int ty) = In(w, () => ((int)Dm.num(chair.x), (int)Dm.num(chair.y)));
        Assert.Equal(((to.X + 128) >> 8, (to.Y + 128) >> 8), (tx, ty));
        Assert.Same(In(w, () => chair.loc), In(w, () => me.loc));
        // it goes mostly west: the chair faces west and turns its rider with it
        Assert.Equal((float)WEST, In(w, () => Dm.num(chair.dir)));
        Assert.Equal((float)WEST, In(w, () => Dm.num(me.dir)));
        // the client is sent the chair's own place, and predicts its ride where the server has it
        Assert.True(rider.Session.Replica.TryGet(chair.dm_id, out ReplicaEntity seen) && seen.HasPos, "the chair is sent with a free place");
        Assert.True(Math.Abs(seen.State.PosX - to.X) < 64 && Math.Abs(seen.State.PosY - to.Y) < 64, $"sent {seen.State.PosX},{seen.State.PosY} server {to.X},{to.Y}");
        MotionState predicted = rider.Session.Prediction.Predicted;
        Assert.True(Math.Abs(predicted.X - to.X) < 64 && Math.Abs(predicted.Y - to.Y) < 64, $"predicted {predicted.X},{predicted.Y} server {to.X},{to.Y}");

        // turning north: the chair turns, the rider with it
        phase = "turning";
        Steer(w, rider, 0, Second / 2);
        Assert.Equal((float)NORTH, In(w, () => Dm.num(chair.dir)));
        Assert.Equal((float)NORTH, In(w, () => Dm.num(me.dir)));
        output.WriteLine($"corrections {rider.Counters.Corrections}, snaps {rider.Counters.Snaps}, mismatches {rider.Counters.Mismatches}");
        Assert.Equal(wrongBefore, Wrong()); // no misprediction while the chair sets off, drives, turns and stops
        Assert.Equal(runtimesBefore, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_walker_meets_a_parked_wheelchair_as_a_body_and_pushes_it_along()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 1716, TimeoutSteps = 9000 }, strict: false);
        RealHeadlessWorld.Player walker = w.Join("Walker");
        var me = (mob_living_carbon_human)w.MobOf(walker);
        int z = In(w, () => (int)me.z);
        (int cx, int cy) = ClearSquare(w, z, 3);
        obj_vehicle_ridden_wheelchair chair = In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(cx - 2, cy, z)));
            return Dm.@new<obj_vehicle_ridden_wheelchair>(locate(cx - 1, cy, z));
        });
        w.Run(Second);
        // east, into the chair: it is met at the two radii, not at its tile's edge, and tg's living/Bump pushes it a tile at a time
        Steer(w, walker, -Math.PI / 2, 2 * Second);
        MotionState mine = StateOf(w, me.dm_id), seat = StateOf(w, chair.dm_id);
        double gap = (seat.X - mine.X) / 256.0;
        float chairX = In(w, () => Dm.num(chair.x));
        output.WriteLine($"chair at x {chairX} (from {cx - 1}), {gap:0.000} tiles ahead of the walker");
        Assert.True(chairX > cx - 1, "the walker pushed the chair");
        Assert.True(gap >= MotionMath.VehicleRadius + MotionMath.DefaultRadius - 0.02, $"the walker passed into the chair: {gap}");
        Assert.False(In(w, () => LocomotionSeam.IsSolid(w.World, (int)chairX, cy, z)), "a ridden vehicle is no solid tile");
    }

    private static long Wrong(RealHeadlessWorld.Player p) => p.Counters.Corrections + p.Counters.Snaps + p.Counters.Mismatches;

    // A vehicle of type T made at (x, y) with me in its seat.
    private static T Mount<T>(RealHeadlessWorld w, mob_living me, int x, int y, int z) where T : obj_vehicle_ridden
        => In(w, () =>
        {
            var v = Dm.@new<T>(locate(x, y, z));
            Waiting.NoSleep(me.forceMove(v.loc));
            Waiting.NoSleep(v.buckle_mob(me, TRUE));
            return v;
        });

    private (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob_living_carbon_human Me, int X, int Y, int Z) Room(ulong seed)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 9000 }, strict: false);
        RealHeadlessWorld.Player p = w.Join("Rider");
        var me = (mob_living_carbon_human)w.MobOf(p);
        int z = In(w, () => (int)me.z);
        (int cx, int cy) = ClearSquare(w, z, 3);
        w.World.RuntimeErrorSink = e => output.WriteLine("RUNTIME: " + e);
        w.Run(Second);
        return (w, p, me, cx, cy, z);
    }

    private const double East = -Math.PI / 2;

    [Fact]
    public void A_janicart_drives_only_with_its_key_in_and_its_driver_is_never_mispredicted()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, var me, int cx, int cy, int z) = Room(1717);
        using (w)
        {
            obj_vehicle_ridden_janicart cart = Mount<obj_vehicle_ridden_janicart>(w, me, cx - 3, cy, z);
            w.Run(Second);
            string phase = "no key";
            p.Session.Prediction.Corrected += r => output.WriteLine($"  correction ({phase}, tick {w.World.Tick}): {r.ErrorTiles:0.000} tiles, {r.Kind}");
            long wrong = Wrong(p);
            int runtimes = w.World.RuntimeErrorCount;
            MotionState a = StateOf(w, cart.dm_id);
            Steer(w, p, East, Second);
            MotionState b = StateOf(w, cart.dm_id);
            Assert.True(Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y) < 8, $"no key, no drive: {a.X},{a.Y} -> {b.X},{b.Y}");
            In(w, () => cart.inserted_key = Dm.@new<obj_item_key_janitor>(cart));
            w.Run(Second / 2); // the client hears the cart can move before it is driven, as after a hand puts the key in
            phase = "key";
            Steer(w, p, East, Second / 2); // a fast cart: half a second keeps it in the clear square

            MotionState c = StateOf(w, cart.dm_id);
            output.WriteLine($"with the key: {(c.X - b.X) / 256.0:0.00} tiles east");
            Assert.True((c.X - b.X) / 256.0 > 1, "with its key in, the cart drives");
            Assert.Equal(wrong, Wrong(p));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void A_motorized_wheelchair_spends_its_cell_driving_and_stays_put_without_one()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, var me, int cx, int cy, int z) = Room(1718);
        using (w)
        {
            obj_vehicle_ridden_wheelchair_motorized chair = Mount<obj_vehicle_ridden_wheelchair_motorized>(w, me, cx - 2, cy, z);
            w.Run(Second);
            long wrong = Wrong(p);
            int runtimes = w.World.RuntimeErrorCount;
            float charge = In(w, () => Dm.num(chair.power_cell.charge));
            MotionState a = StateOf(w, chair.dm_id);
            Steer(w, p, East, Second);
            MotionState b = StateOf(w, chair.dm_id);
            float spent = charge - In(w, () => Dm.num(chair.power_cell.charge));
            output.WriteLine($"drove {(b.X - a.X) / 256.0:0.00} tiles on {spent} of the cell");
            Assert.True((b.X - a.X) / 256.0 > 1, "the powered chair drives");
            Assert.True(spent > 0, "driving spends the cell");
            In(w, () => { var cell = chair.power_cell; chair.power_cell = null; qdel(cell); return 0; });
            Steer(w, p, -East, Second);
            MotionState c = StateOf(w, chair.dm_id);
            Assert.True(Math.Abs(c.X - b.X) + Math.Abs(c.Y - b.Y) < 8, $"no cell, no drive: {b.X},{b.Y} -> {c.X},{c.Y}");
            Assert.Equal(wrong, Wrong(p));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void A_skateboard_run_into_a_wall_crashes_and_throws_its_rider_off()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, var me, int cx, int cy, int z) = Room(1719);
        using (w)
        {
            In(w, () => Waiting.NoSleep(locate(cx + 2, cy, z).ChangeTurf(typeof(turf_closed_wall))));
            obj_vehicle_ridden_scooter_skateboard board = Mount<obj_vehicle_ridden_scooter_skateboard>(w, me, cx - 1, cy, z);
            In(w, () => me.move_intent = MOVE_INTENT_RUN); // a walk does not crash (can_slow_down)
            w.Run(Second);
            Steer(w, p, East, 3 * Second);
            output.WriteLine($"board at {In(w, () => Dm.num(board.x))}, rider buckled {In(w, () => me.buckled != null)}, stamina {In(w, () => Dm.num(me.get_stamina_loss()))}");
            Assert.Null(In(w, () => me.buckled));
            Assert.True(In(w, () => Dm.truthy(me.IsParalyzed())), "the crash floors the rider");
        }
    }

    [Fact]
    public void A_speedbike_leaves_its_trail_as_it_drives()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, var me, int cx, int cy, int z) = Room(1720);
        using (w)
        {
            obj_vehicle_ridden_speedbike bike = Mount<obj_vehicle_ridden_speedbike>(w, me, cx - 3, cy, z);
            w.Run(Second);
            int runtimes = w.World.RuntimeErrorCount;
            p.Keys = MoveKeys.Forward;
            p.Yaw = East;
            int trails = 0;
            for (int i = 0; i < Second; i++)
            {
                w.Run(1);
                trails = Math.Max(trails, In(w, () => Enumerable.Range(cx - 3, 7)
                    .Sum(x => Dm.each_cast<atom>((locate(x, cy, z) as turf).contents).Count(a => a is obj_effect_temp_visual_dir_setting_speedbike_trail))));
            }
            p.Keys = MoveKeys.None;
            output.WriteLine($"bike at {In(w, () => Dm.num(bike.x))} from {cx - 3}, {trails} trails at once");
            Assert.True(In(w, () => Dm.num(bike.x)) > cx - 2, "the bike drives");
            Assert.True(trails > 0, "a ridden speedbike leaves its trail");
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void A_lava_boat_rows_off_the_lava_onto_the_shore_and_no_further()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, var me, int cx, int cy, int z) = Room(1721);
        using (w)
        {
            In(w, () =>
            {
                for (int x = cx - 2; x <= cx; x++)
                    Waiting.NoSleep(locate(x, cy, z).ChangeTurf(typeof(turf_open_lava_smooth)));
                return 0;
            });
            obj_vehicle_ridden_lavaboat boat = Mount<obj_vehicle_ridden_lavaboat>(w, me, cx - 2, cy, z);
            In(w, () => boat.inserted_key = Dm.@new<obj_item_oar>(boat));
            w.Run(Second);
            Steer(w, p, East, 2 * Second);
            MotionState s = StateOf(w, boat.dm_id);
            output.WriteLine($"boat at tile {In(w, () => Dm.num(boat.x))} ({s.X / 256.0:0.00}), lava ends at {cx}");
            // tg's turf_check lets a boat on lava onto the next tile whatever it is (riding.dm turf_check: beached), and no further
            Assert.Equal((float)(cx + 1), In(w, () => Dm.num(boat.x)));
            Assert.True(s.X / 256.0 < cx + 1.5, "the boat's place stays on its beached tile");
            Assert.Same(boat, In(w, () => me.buckled));
        }
    }
}
