using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Play;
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

/// <summary>Notes what bumps the thing it listens to.</summary>
public class datum_free_cart_bump_probe : datum
{
    public readonly List<atom_movable> By = new();

    [SignalHandler]
    public virtual object on_bumped(atom source = null, atom_movable by = null)
    {
        By.Add(by);
        return null;
    }
}

/// <summary>
/// The golf cart driven off the tile grid through the real server (DV1769): the bed follows its front on a rod with its load and its passengers, tg's
/// two objects stand on the tiles under the two ends, both ends run into people, stairs take the cart up and down, the driver's client predicts all
/// of it, and with free driving off the cart takes tg's steps.
/// </summary>
public class FreeGolfCartGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;
    private const double North = 0, East = -Math.PI / 2, South = Math.PI, West = Math.PI / 2;

    // Half the side of the square of floor the carts are driven on.
    private const int Yard = 6;

    private sealed class Ride : IDisposable
    {
        public RealHeadlessWorld W;
        public RealHeadlessWorld.Player P;
        public mob_living_carbon_human Me;
        public int X, Y, Z;
        public obj_vehicle_ridden_golfcart Cart;
        public obj_golfcart_rear Bed;
        public int Runtimes;
        public long WrongBefore;

        public void Dispose() => W.Dispose();

        public T In<T>(Func<T> f)
        {
            using (W.World.Enter())
                return f();
        }

        public MotionState Of(atom_movable thing) => In(() => { LocomotionSeam.TryGetState(W.World, thing.dm_id, out MotionState s, out _); return s; });

        public long Wrong => P.Counters.Corrections + P.Counters.Snaps + P.Counters.Mismatches;

        public (int X, int Y, int Z) TileOf(atom thing) => In(() => ((int)Dm.num(thing.x), (int)Dm.num(thing.y), (int)Dm.num(thing.z)));

        // the length of the rod as the server has the two ends, in tiles
        public double Rod()
        {
            MotionState front = Of(Cart), bed = Of(Bed);
            return Math.Sqrt(Math.Pow((front.X - bed.X) / 256.0, 2) + Math.Pow((front.Y - bed.Y) / 256.0, 2));
        }
    }

    // A yard of bare floor, and a cart in its middle at (X, Y) facing dir with its key in and me in its seat.
    private Ride Start<T>(ulong seed, float dir = NORTH, bool drive = true, int offX = 0, int offY = 0) where T : obj_vehicle_ridden_golfcart
    {
        // at the game's own speed (the headless world's own default is twice that), and with no space around the room: the yard would open its wall
        // to it, and the wind of the air going out moves a cart
        var config = new ServerConfig { Seed = 7, RoomWidth = 24, RoomHeight = 24, RoomSpace = 0, Console = false, StatusEveryTicks = 100000 };
        var r = new Ride { W = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 9000 }, config, strict: false) };
        r.P = r.W.Join("Driver");
        r.Me = (mob_living_carbon_human)r.W.MobOf(r.P);
        r.In(() =>
        {
            int maxx = (int)Dm.num(world.maxx), maxy = (int)Dm.num(world.maxy);
            r.Z = (int)r.Me.z;
            r.X = Math.Clamp((int)r.Me.x, Yard + 2, maxx - Yard - 2);
            r.Y = Math.Clamp((int)r.Me.y, Yard + 2, maxy - Yard - 2);
            for (int y = r.Y - Yard; y <= r.Y + Yard; y++)
                for (int x = r.X - Yard; x <= r.X + Yard; x++)
                {
                    foreach (atom_movable thing in Dm.each_cast<atom_movable>(locate(x, y, r.Z).contents).Where(a => a is obj).ToList())
                        qdel(thing);
                    LayFloor(r, x, y, r.Z);
                }
            return 0;
        });
        r.W.Run(Second);
        Make<T>(r, r.X + offX, r.Y + offY, dir, drive);
        return r;
    }

    // floor at (x, y, z); what was open space becomes part of the driver's own area, with its gravity
    private static void LayFloor(Ride r, int x, int y, int z)
    {
        if (locate(x, y, z) is not turf_open_floor)
            Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_open_floor_iron), null, CHANGETURF_NO_AREA_CHANGE));
        if (get_area(locate(x, y, z)) is area_space)
            set_turf_to_area(locate(x, y, z), get_area(r.Me) as area);
    }

    private void Make<T>(Ride r, int x, int y, float dir, bool drive) where T : obj_vehicle_ridden_golfcart
    {
        r.W.World.RuntimeErrorSink = e => output.WriteLine("RUNTIME: " + e);
        r.In(() =>
        {
            r.Cart = Dm.@new<T>(locate(x, y, r.Z));
            r.Bed = r.Cart.child;
            r.Cart.inserted_key = Dm.@new<obj_item_key_golfcart>(r.Cart);
            Waiting.NoSleep(r.Cart.setDir(dir));
            r.Cart.update_appearance();
            Waiting.NoSleep(r.Bed.move_from_parent(get_step(r.Cart, Dm.turn(dir, 180))));
            if (drive)
            {
                Waiting.NoSleep(r.Me.forceMove(r.Cart.loc));
                Assert.True(Dm.truthy(Waiting.NoSleep(r.Cart.buckle_mob(r.Me, TRUE))));
            }
            return 0;
        });
        r.W.Run(2 * Second);
        r.Runtimes = r.W.World.RuntimeErrorCount;
        r.WrongBefore = r.Wrong; // what the test's own teleports cost; from here on nothing may be mispredicted
        r.P.Session.Prediction.Corrected += c => output.WriteLine($"  correction at tick {r.W.World.Tick}: {c.ErrorTiles:0.000} tiles, {c.Kind}");
    }

    // drives with the forward key held toward a view, asking at every tick that the halves stand under the two ends of the rod
    private static void Steer(Ride r, double yaw, int ticks, Action each = null, bool stop = true)
    {
        r.P.Keys = MoveKeys.Forward;
        r.P.Yaw = yaw;
        r.W.Run(ticks, _ => { Whole(r); each?.Invoke(); });
        if (!stop)
            return;
        r.P.Keys = MoveKeys.None;
        r.W.Run(Second / 2, _ => { Whole(r); each?.Invoke(); });
    }

    private static void Whole(Ride r)
    {
        MotionState front = r.Of(r.Cart), bed = r.Of(r.Bed);
        (int X, int Y, int Z) cart = r.TileOf(r.Cart), rear = r.TileOf(r.Bed);
        Assert.True((front.TileX, front.TileY, front.Z) == cart, $"tick {r.W.World.Tick}: {cart} is not under the front, {At(front)}");
        Assert.True((bed.TileX, bed.TileY, bed.Z) == rear, $"tick {r.W.World.Tick}: {rear} is not under the bed, {At(bed)}, the front {At(front)}");
        Assert.Equal(1.0, r.Rod(), 0.01);
    }

    private static string At(in MotionState s)
        => $"{s.X / 256.0:0.00},{s.Y / 256.0:0.00},{s.Z} heading {Degrees(s.Yaw):0}{(s.Slide.Active ? " while something moves it" : "")}";

    // where a player's client draws a thing now
    private static RenderPose Drawn(RealHeadlessWorld.Player p, atom_movable thing)
    {
        Assert.True(p.Session.Replica.TryGet(thing.dm_id, out ReplicaEntity seen), $"{thing} is not on the client");
        Assert.True(p.Session.Poses.TryGetPose(seen, out RenderPose pose), $"{thing} is not drawn");
        return pose;
    }

    private static double Apart(in RenderPose a, in RenderPose b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    private static double Degrees(ushort yaw) => yaw * 360.0 / 65536;

    // the heading from north, clockwise, of a view's yaw (Godot turns left)
    private static double Compass(double yaw) => (360 - yaw * 180 / Math.PI) % 360;

    private void Clean(Ride r)
    {
        output.WriteLine($"corrections {r.P.Counters.Corrections}, snaps {r.P.Counters.Snaps}, mismatches {r.P.Counters.Mismatches}");
        Assert.Equal(r.WrongBefore, r.Wrong);
        Assert.Equal(r.Runtimes, r.W.World.RuntimeErrorCount);
    }

    [Fact]
    public void It_drives_at_any_angle_with_its_bed_behind_it_and_its_driver_is_never_mispredicted()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17690, offY: -4);
        Assert.Equal(0, Degrees(r.Of(r.Cart).Yaw), 0.1);
        float charge = r.In(() => Dm.num(r.Cart.cell.charge));

        double yaw = -Math.PI / 5; // 36 degrees east of north
        double farthest = 0;
        Steer(r, yaw, 26, () =>
        {
            // the driver's own client draws the two halves one length apart, along the way it is heading at that moment
            RenderPose f = Drawn(r.P, r.Cart);
            Assert.Equal(1.0, Apart(f, Drawn(r.P, r.Bed)), 0.01);
            MotionState server = r.Of(r.Cart);
            farthest = Math.Max(farthest, Math.Abs(f.X - server.X / 256.0) + Math.Abs(f.Y - server.Y / 256.0));
        });
        MotionState at = r.Of(r.Cart);
        output.WriteLine($"at {at.X / 256.0 - r.X:0.00},{at.Y / 256.0 - r.Y:0.00} heading {Degrees(at.Yaw):0.0}; drawn at most {farthest:0.00} from the server");
        Assert.Equal(Compass(yaw), Degrees(at.Yaw), 1.0);
        Assert.Equal((float)NORTH, r.In(() => Dm.num(r.Cart.dir)));
        Assert.Equal((at.X, at.Y), (r.Of(r.Me).X, r.Of(r.Me).Y));
        Assert.True(r.In(() => Dm.num(r.Cart.cell.charge)) < charge, "driving spends the cell");

        // round to the west by the northwest (a wish more than 120 degrees away backs it up): over the quarter it turns its halves and its driver
        Steer(r, Math.PI / 4, 12, stop: false);
        Steer(r, West, 20);
        Assert.Equal(270, Degrees(r.Of(r.Cart).Yaw), 2.0);
        Assert.Equal(((float)WEST, (float)WEST, (float)WEST), r.In(() => (Dm.num(r.Cart.dir), Dm.num(r.Bed.dir), Dm.num(r.Me.dir))));
        Clean(r);
    }

    [Fact]
    public void It_backs_up_at_half_speed_without_turning_round()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17691, offY: 3);
        Steer(r, South, 10, stop: false);
        MotionState a = r.Of(r.Cart);
        Steer(r, South, 10, stop: false);
        MotionState b = r.Of(r.Cart);
        output.WriteLine($"back {(a.Y - b.Y) / 256.0:0.00} tiles in half a second");
        double forward = MotionMath.TilesPerTickFor(obj_vehicle_ridden_golfcart.base_movedelay, r.W.Config.MoveSpeedScale);
        Assert.Equal(forward / 2 * 10, (a.Y - b.Y) / 256.0, 0.06);
        Assert.Equal(0, (short)b.Yaw * 360.0 / 65536, 0.5);
        Assert.Equal((float)NORTH, r.In(() => Dm.num(r.Cart.dir)));
        Steer(r, South, 1);
        Clean(r);
    }

    [Fact]
    public void Its_load_and_its_passengers_stay_on_the_bed_through_a_turn()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17692, offY: -4);
        obj_structure_closet_crate crate = r.In(() =>
        {
            var made = Dm.@new<obj_structure_closet_crate>(get_step(r.Bed, WEST));
            Waiting.NoSleep(r.Bed.load(made));
            return made;
        });
        Assert.Same(crate, r.In(() => r.Bed.cargo));
        r.W.Run(Second);
        r.WrongBefore = r.Wrong;
        Steer(r, -Math.PI / 4, 16);
        Assert.Same(crate, r.In(() => r.Bed.cargo));
        Assert.Same(r.Bed, r.In(() => crate.loc));
        r.In(() => { Waiting.NoSleep(r.Bed.unload()); return 0; });
        Assert.True(r.In(() => isturf(crate.loc)));

        // someone of flesh with a client of their own, and a second without
        RealHeadlessWorld.Player rider = r.W.Join("Rider");
        var ann = (mob_living_carbon_human)r.W.MobOf(rider);
        var bob = r.In(() => Dm.@new<mob_living_carbon_human>(r.Bed.loc));
        r.In(() =>
        {
            Waiting.NoSleep(crate.forceMove(locate(r.X - Yard, r.Y - Yard, r.Z)));
            Waiting.NoSleep(ann.forceMove(r.Bed.loc));
            Assert.True(Dm.truthy(Waiting.NoSleep(r.Bed.buckle_mob(ann, TRUE))));
            Assert.True(Dm.truthy(Waiting.NoSleep(r.Bed.buckle_mob(bob, TRUE))));
            return 0;
        });
        r.W.Run(Second);
        r.WrongBefore = r.Wrong;
        PredictionCounters before = rider.Counters;
        double worst = 0;
        Steer(r, Math.PI / 4, 24, () =>
        {
            Assert.Same(r.Bed, r.In(() => ann.buckled));
            Assert.Same(r.Bed, r.In(() => bob.buckled));
            Assert.Equal(r.TileOf(r.Bed), r.TileOf(ann));
            Assert.Equal(r.TileOf(r.Bed), r.TileOf(bob));
            MotionState bed = r.Of(r.Bed), sits = r.Of(ann);
            Assert.Equal((bed.X, bed.Y, bed.Z), (sits.X, sits.Y, sits.Z));
            // on her own screen she is on the bed too, and the bed one length behind the front
            RenderPose b = Drawn(rider, r.Bed), own = Drawn(rider, ann);
            Assert.Equal((b.X, b.Y), (own.X, own.Y));
            worst = Math.Max(worst, Math.Abs(1 - Apart(Drawn(rider, r.Cart), b)));
        });
        output.WriteLine($"the passenger sees the rod at most {worst:0.000} tiles too long or short");
        Assert.True(worst < 0.08, $"{worst}");
        Assert.Equal((before.Snaps, before.Mismatches), (rider.Counters.Snaps, rider.Counters.Mismatches));
        Clean(r);

        // she gets off beside it
        r.In(() => { Waiting.NoSleep(r.Bed.unbuckle_mob(ann, TRUE)); return 0; });
        r.W.Run(Second);
        Assert.Null(r.In(() => ann.buckled));
        MotionState off = r.Of(ann);
        Assert.Equal((off.TileX, off.TileY, off.Z), r.TileOf(ann));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void It_runs_into_a_person_with_the_end_that_meets_them(bool backward)
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_hotrod>(17693, offY: backward ? 2 : -2);
        int ahead = backward ? -1 : 1;
        var ann = r.In(() => Dm.@new<mob_living_carbon_human>(locate(r.X, r.Y + (backward ? 2 - 4 : -2 + 3), r.Z)));
        r.W.Run(Second);
        r.WrongBefore = r.Wrong;
        (int X, int Y, int Z) stood = r.TileOf(ann);
        List<atom_movable> bumps = r.In(() =>
        {
            var probe = Dm.@new<datum_free_cart_bump_probe>();
            probe.RegisterSignal(ann, COMSIG_ATOM_BUMPED, nameof(datum_free_cart_bump_probe.on_bumped));
            return probe.By;
        });
        Steer(r, backward ? South : North, 24);
        output.WriteLine($"stood {stood}, now {r.TileOf(ann)}; bumped by {string.Join(", ", bumps.Select(b => b?.GetType().Name))}; brute {r.In(() => Dm.num(ann.get_brute_loss()))}");
        (atom_movable met, atom_movable other) = backward ? ((atom_movable)r.Bed, (atom_movable)r.Cart) : (r.Cart, r.Bed);
        Assert.Contains(met, bumps);
        Assert.DoesNotContain(other, bumps);
        if (backward)
        {
            Assert.Equal(stood, r.TileOf(ann));
            Assert.Equal(r.WrongBefore, r.Wrong); // the driver's client knows where she stands
        }
        else
            Assert.NotEqual(stood, r.TileOf(ann)); // a hotrod flings who stands before it
        Assert.Equal(r.Runtimes, r.W.World.RuntimeErrorCount);
        Assert.True((r.Of(r.Cart).Y - (r.Y + (backward ? 2 : -2)) * 256) * ahead > 0, "it drove");
    }

    [Fact]
    public void A_walker_is_stopped_by_the_body_and_not_by_the_tiles_it_stands_on()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17694, drive: false);
        Assert.False(r.In(() => LocomotionSeam.IsSolid(r.W.World, r.X, r.Y, r.Z)), "the front's tile is not solid");
        Assert.False(r.In(() => LocomotionSeam.IsSolid(r.W.World, r.X, r.Y - 1, r.Z)), "the bed's tile is not solid");
        // against the middle of its side, between the two tiles (bolted down: tg's push would send it on ahead of the walker)
        r.In(() => { r.Cart.anchored = TRUE; r.Bed.anchored = TRUE; Waiting.NoSleep(r.Me.forceMove(locate(r.X - 3, r.Y, r.Z))); return 0; });
        r.W.Run(Second);
        Walk(South, 2);
        long wrong = r.Wrong;
        Walk(East, 2 * Second);
        MotionState me = r.Of(r.Me);
        double gap = r.X - me.X / 256.0;
        output.WriteLine($"stopped {gap:0.00} tiles from its middle line at y {me.Y / 256.0 - r.Y:0.00}");
        Assert.InRange(gap, TrailerMotion.EndRadius + MotionMath.DefaultRadius - 0.03, TrailerMotion.EndRadius + MotionMath.DefaultRadius + 0.2);
        Assert.Equal((r.X, r.Y, r.Z), r.TileOf(r.Cart));
        Assert.Equal(wrong, r.Wrong);

        // lying down, under it and out on the other side
        r.In(() => { Waiting.NoSleep(r.Me.forceMove(locate(r.X - 2, r.Y, r.Z))); Waiting.NoSleep(r.Me.set_resting(TRUE, TRUE, TRUE)); return 0; });
        r.W.Run(Second);
        Assert.True(r.In(() => Dm.eq(r.Me.body_position, LYING_DOWN)));
        Walk(East, 10 * Second, () => r.Of(r.Me).X > (r.X + 1) * 256);
        Assert.True(r.Of(r.Me).X > (r.X + 1) * 256, "crawled under the cart");

        void Walk(double yaw, int ticks, Func<bool> done = null)
        {
            r.P.Keys = MoveKeys.Forward;
            r.P.Yaw = yaw;
            for (int i = 0; i < ticks && done?.Invoke() != true; i++)
                r.W.Run(1);
            r.P.Keys = MoveKeys.None;
            r.W.Run(Second / 2);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Pulled_by_either_end_it_comes_along_in_one_line(bool byTheBed)
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17695, drive: false);
        atom_movable end = byTheBed ? r.Bed : r.Cart;
        r.In(() =>
        {
            Waiting.NoSleep(r.Me.forceMove(locate(r.X + 1, r.Y - (byTheBed ? 1 : 0), r.Z)));
            Waiting.NoSleep(r.Me.start_pulling(end));
            return 0;
        });
        Assert.Same(end, r.In(() => r.Me.pulling));
        (int X, int Y, int Z) from = r.TileOf(end);
        r.P.Keys = MoveKeys.Forward;
        r.P.Yaw = East;
        r.W.Run(2 * Second);
        r.P.Keys = MoveKeys.None;
        r.W.Run(2 * Second);
        (int X, int Y, int Z) front = r.TileOf(r.Cart), bed = r.TileOf(r.Bed);
        output.WriteLine($"front {front}, bed {bed}, from {from}");
        Assert.True(r.TileOf(end).X > from.X, "it was pulled along");
        Assert.Equal(1, Math.Abs(front.X - bed.X) + Math.Abs(front.Y - bed.Y));
        // at rest the place is tg's two tiles, and its heading the line between them
        MotionState f = r.Of(r.Cart), b = r.Of(r.Bed);
        Assert.Equal((front.X * 256, front.Y * 256), (f.X, f.Y));
        Assert.True(Math.Abs(b.X - bed.X * 256) <= 1 && Math.Abs(b.Y - bed.Y * 256) <= 1, $"the bed's place {b.X / 256.0:0.00},{b.Y / 256.0:0.00} is not its tile {bed}");
        Assert.Equal(r.Runtimes, r.W.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_door_opens_ahead_of_it_and_stops_it_behind_and_it_passes_the_one_tile_doorway_both_ways()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17696, offY: -3);
        obj_machinery_door_airlock door = r.In(() =>
        {
            for (int x = r.X - Yard; x <= r.X + Yard; x++)
                if (x != r.X)
                    Waiting.NoSleep(locate(x, r.Y, r.Z).ChangeTurf(typeof(turf_closed_wall)));
            return Dm.@new<obj_machinery_door_airlock>(locate(r.X, r.Y, r.Z));
        });
        r.W.Run(2 * Second);
        Assert.True(r.In(() => Dm.truthy(door.density)));
        Steer(r, North, 5 * Second);
        output.WriteLine($"front at y {r.Of(r.Cart).Y / 256.0 - r.Y:0.00}");
        Assert.True(r.TileOf(r.Bed).Y > r.Y, "the whole cart is through");
        r.In(() => { Waiting.Detach(door.close()); return 0; });
        r.W.Run(2 * Second);
        Assert.True(r.In(() => Dm.truthy(door.density)), "the door closed again");
        Steer(r, South, 8 * Second);
        Assert.Equal(r.Y + 1, r.TileOf(r.Bed).Y); // tg's bed opens no door
        Assert.True(r.In(() => Dm.truthy(door.density)));
        r.In(() => { door.autoclose = FALSE; Waiting.Detach(door.open()); return 0; });
        r.W.Run(2 * Second);
        Steer(r, South, 3 * Second);
        Assert.True(r.TileOf(r.Cart).Y < r.Y, "backed out through it");
        Assert.Equal((float)NORTH, r.In(() => Dm.num(r.Cart.dir)));
        Assert.Equal(r.Runtimes, r.W.World.RuntimeErrorCount);
    }

    [Fact]
    public void With_free_driving_off_it_takes_tgs_steps_from_tile_to_tile()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17697, offY: -4);
        Steer(r, -Math.PI / 5, 14);
        Assert.NotEqual(0, r.Of(r.Cart).X % 256);
        r.In(() => { LocomotionSeam.SetCartDrive(r.W.World, CartDrive.Default with { Free = false }); return 0; });
        r.W.Run(2 * Second);
        OnTheGrid("turned off");
        Assert.True(r.In(() => LocomotionSeam.IsSolid(r.W.World, r.TileOf(r.Cart).X, r.TileOf(r.Cart).Y, r.Z)), "its tiles are solid again");

        (int X, int Y, int Z) from = r.TileOf(r.Cart);
        r.P.Keys = MoveKeys.Forward;
        r.P.Yaw = North;
        r.W.Run(Second);
        r.P.Keys = MoveKeys.None;
        r.W.Run(2 * Second);
        (int X, int Y, int Z) to = r.TileOf(r.Cart);
        output.WriteLine($"stepped from {from} to {to}");
        Assert.Equal(from.X, to.X);
        Assert.True(to.Y > from.Y);
        OnTheGrid("stepped");
        Assert.Equal((float)NORTH, r.In(() => Dm.num(r.Cart.dir)));

        // and on again, from where it stands
        r.In(() => { LocomotionSeam.SetCartDrive(r.W.World, CartDrive.Default); return 0; });
        r.W.Run(Second);
        r.WrongBefore = r.Wrong;
        Steer(r, West, 16);
        Assert.True(r.Of(r.Cart).X < to.X * 256 - 128);
        Clean(r);

        void OnTheGrid(string when)
        {
            (int X, int Y, int Z) front = r.TileOf(r.Cart), bed = r.TileOf(r.Bed);
            float dir = r.In(() => Dm.num(r.Cart.dir));
            Assert.Equal(r.In(() => { atom behind = get_step(r.Cart, Dm.turn(dir, 180)); return ((int)Dm.num(behind.x), (int)Dm.num(behind.y)); }), (bed.X, bed.Y));
            MotionState f = r.Of(r.Cart), b = r.Of(r.Bed);
            Assert.True((f.X, f.Y) == (front.X * 256, front.Y * 256), $"{when}: the front's place {f.X / 256.0:0.00},{f.Y / 256.0:0.00} is not its tile {front}");
            Assert.True(Math.Abs(b.X - bed.X * 256) <= 1 && Math.Abs(b.Y - bed.Y * 256) <= 1, $"{when}: the bed's place is not its tile");
        }
    }

    [Fact]
    public void The_dev_command_sets_the_numbers_and_the_cart_drives_by_them_at_once()
    {
        using Ride r = Start<obj_vehicle_ridden_golfcart_loaded>(17698, offY: -4);
        r.P.Session.DevCommand("golfcart on 2.5 1.2 0.3 0.25");
        r.W.Run(4);
        Assert.Equal(new CartDrive(true, 2.5f, 1.2f, 0.3f, 0.25f), r.In(() => LocomotionSeam.CartDriveOf(r.W.World)));
        r.W.Run(Second);
        Assert.Equal(1.2, r.Rod(), 0.01);
        r.WrongBefore = r.Wrong;
        r.P.Keys = MoveKeys.Forward;
        r.P.Yaw = -Math.PI / 4;
        r.W.Run(Second);
        r.P.Keys = MoveKeys.None;
        r.W.Run(Second / 2);
        Assert.Equal(1.2, r.Rod(), 0.01);
        Clean(r);

        Assert.True(DevCommandLine.TryParse("golfcart off", out DevCommand off, out string error), error);
        Assert.Null(off.Ranges); // the numbers stay
        Assert.False(DevCommandLine.TryParse("golfcart on 2.5 1.2 0.6 0.25", out _, out _)); // no door is that wide
        Assert.False(DevCommandLine.TryParse("golfcart maybe", out _, out _));
        Assert.False(DevCommandLine.TryParse("golfcart on 1", out _, out _));
    }

    private static string RepoMaps()
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(dir, "maps");
            if (File.Exists(Path.Combine(candidate, "map_jsons", "multiz_debug.json"))) return candidate;
        }
        throw new InvalidOperationException("maps/map_jsons/multiz_debug.json not found");
    }

    // tg's debug map has a lone north stair at (23, 16, 7), its upper floor from (23, 17, 8) on
    [Fact]
    public void It_drives_up_the_stairs_and_backs_down_them_again()
    {
        var config = new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "multiz_debug", MapsFolder = RepoMaps() };
        using var r = new Ride { W = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 9000 }, config, strict: false), Z = 7 };
        r.P = r.W.Join("Driver");
        r.Me = (mob_living_carbon_human)r.W.MobOf(r.P);
        r.In(() =>
        {
            // a clear lane up to the stair and on from it, south to the station's outer wall
            for (int y = 12; y <= 21; y++)
            {
                if (y == 16)
                    continue;
                int z = y < 16 ? 7 : 8;
                foreach (atom_movable thing in Dm.each_cast<atom_movable>(locate(23, y, z).contents).Where(a => a is obj && Dm.truthy(a.density)).ToList())
                    qdel(thing);
                LayFloor(r, 23, y, z);
            }
            Assert.Contains(Dm.each_cast<atom>((locate(23, 16, 7) as turf).contents), a => a is obj_structure_stairs);
            return 0;
        });
        r.W.Run(Second);
        Make<obj_vehicle_ridden_golfcart_loaded>(r, 23, 13, NORTH, drive: true);
        float brute = r.In(() => Dm.num(r.Me.get_brute_loss()));
        bool apart = false;
        Steer(r, North, 28, () => apart |= r.TileOf(r.Cart).Z == 8 && r.TileOf(r.Bed).Z == 7);
        output.WriteLine($"front {r.TileOf(r.Cart)}, bed {r.TileOf(r.Bed)}");
        Assert.True(apart, "on the way up its front was on the upper floor while the bed was still on the stair");
        Assert.Equal((8, 8), (r.TileOf(r.Cart).Z, r.TileOf(r.Bed).Z));
        Assert.Same(r.Cart, r.In(() => r.Me.buckled));

        Steer(r, South, 5 * Second);
        output.WriteLine($"front {r.TileOf(r.Cart)}, bed {r.TileOf(r.Bed)}");
        Assert.Equal((7, 7), (r.TileOf(r.Cart).Z, r.TileOf(r.Bed).Z));
        Assert.Same(r.Cart, r.In(() => r.Me.buckled));
        Assert.Equal(brute, r.In(() => Dm.num(r.Me.get_brute_loss())));
        Clean(r);
    }
}
