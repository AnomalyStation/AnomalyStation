using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// The step of a driver whose vehicle has a trailing end (<c>TrailerMotion</c>, DV1769, the golf cart and its bed): it steers within its turning circle
/// with the bed behind it on the rod, backs up without turning round, and neither end nor the body between them enters a wall or a person.
/// </summary>
public class TrailerMotionTests
{
    private const double Speed = 0.2, HotrodSpeed = 0.385;
    private const float Turn = 1.25f;

    private static MotionParams Cart(double speed = Speed, CartDrive? drive = null)
        => (drive ?? CartDrive.Default).On(Run with { TilesPerTick = (float)speed, Feel = MoveFeel.Default });

    private static ushort Bearing(double degrees) => (ushort)((int)Math.Round(degrees / 360 * 65536) & 0xFFFF);

    private static double Degrees(ushort yaw) => yaw * 360.0 / 65536;

    // from one heading to another, the short way, in degrees
    private static double Turned(ushort from, ushort to) => (short)(ushort)(to - from) * 360.0 / 65536;

    private static MotionInput Toward(double degrees)
        => Frame((sbyte)Math.Round(127 * Math.Sin(degrees * Math.PI / 180)), (sbyte)Math.Round(127 * Math.Cos(degrees * Math.PI / 180)));

    private static MotionState At(double x, double y, double heading)
        => MotionState.AtTile(1, 1, 1, Bearing(heading)) with { X = (int)Math.Round(x * 256), Y = (int)Math.Round(y * 256) };

    private static (double X, double Y) Bed(in MotionState s, float length = 1f)
    {
        (int x, int y) = TrailerMotion.BedOf(s.X, s.Y, s.Yaw, length);
        return (x / 256.0, y / 256.0);
    }

    // a map drawn with its north row first; '#' is a wall, tile (1, 1) the lower left one
    private static GridView Map(params string[] rows)
    {
        var view = new GridView(rows[0].Length, rows.Length);
        for (int row = 0; row < rows.Length; row++)
            for (int x = 0; x < rows[row].Length; x++)
                if (rows[row][x] == '#')
                    view.Solid(x + 1, rows.Length - row);
        return view;
    }

    // how far the line between the two ends is from the nearest wall, in tiles, looked at in 200 points
    private static double Clearance(GridView view, in MotionState s, float length = 1f)
    {
        (double bx, double by) = Bed(s, length);
        double fx = s.X / 256.0, fy = s.Y / 256.0, nearest = double.MaxValue;
        for (int i = 0; i <= 200; i++)
        {
            double x = fx + (bx - fx) * i / 200, y = fy + (by - fy) * i / 200;
            for (int ty = (int)Math.Round(y) - 1; ty <= (int)Math.Round(y) + 1; ty++)
                for (int tx = (int)Math.Round(x) - 1; tx <= (int)Math.Round(x) + 1; tx++)
                {
                    if (!view.IsSolid(tx, ty, 1))
                        continue;
                    double dx = Math.Max(0, Math.Abs(x - tx) - 0.5), dy = Math.Max(0, Math.Abs(y - ty) - 0.5);
                    nearest = Math.Min(nearest, Math.Sqrt(dx * dx + dy * dy));
                }
        }
        return nearest;
    }

    // drives until the place is reached, and asks at every tick that no part of the cart is in a wall
    private static int Drive(ref MotionState s, GridView view, in MotionParams parameters, double wish, Func<MotionState, bool> until, int most = 200)
    {
        for (int tick = 1; tick <= most; tick++)
        {
            Step(ref s, Toward(wish), parameters, view);
            double clear = Clearance(view, s, parameters.TrailerLength);
            Assert.True(clear >= parameters.Radius - 1.5 / 256, $"tick {tick}: {clear:0.000} tiles from a wall at {s.X / 256.0:0.00},{s.Y / 256.0:0.00}, {Degrees(s.Yaw):0}°");
            if (until(s))
                return tick;
        }
        Assert.Fail($"stuck at {s.X / 256.0:0.00},{s.Y / 256.0:0.00}, {Degrees(s.Yaw):0}°");
        return 0;
    }

    [Fact]
    public void The_bearing_of_a_facing_is_that_facing()
    {
        for (int yaw = 0; yaw < 65536; yaw += 7)
        {
            (float east, float north) = MotionMath.Facing((ushort)yaw);
            Assert.InRange((short)(ushort)(TrailerMotion.YawOf(east * 200, north * 200) - yaw), -1, 1);
        }
        Assert.Equal(0, TrailerMotion.YawOf(0, 0));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(-35)]
    [InlineData(110)]
    public void It_turns_to_any_angle_with_the_bed_behind_it(double wish)
    {
        var view = new GridView(40, 40);
        MotionParams cart = Cart();
        MotionState s = At(20, 20, 0);
        double most = Speed / Turn * 180 / Math.PI;
        for (int tick = 0; tick < 60; tick++)
        {
            MotionState before = s;
            Step(ref s, Toward(wish), cart, view);
            Assert.True(Math.Abs(Turned(before.Yaw, s.Yaw)) <= most * 1.05, $"tick {tick}: turned {Turned(before.Yaw, s.Yaw):0.0}° in one tick, at most {most:0.0}°");
            // the bed rolls along the rod: it is never pushed sideways
            (double bx, double by) = Bed(before);
            (double nx, double ny) = Bed(s);
            double middle = (Degrees(before.Yaw) + Turned(before.Yaw, s.Yaw) / 2) * Math.PI / 180;
            Assert.True(Math.Abs((nx - bx) * Math.Cos(middle) - (ny - by) * Math.Sin(middle)) < 0.02, $"tick {tick}: the bed slipped aside");
        }
        Assert.Equal(0, Turned(Bearing(wish), s.Yaw), 0.6);
        double speed = Math.Sqrt((double)s.VelX * s.VelX + (double)s.VelY * s.VelY) / MotionMath.VelocityPerTile;
        Assert.Equal(Speed, speed, 0.01);
    }

    [Theory]
    [InlineData(1.25f)]
    [InlineData(2f)]
    public void It_turns_round_in_its_circle_and_never_on_the_spot(float turn)
    {
        var view = new GridView(40, 40);
        MotionParams cart = Cart(drive: CartDrive.Default with { Turn = turn });
        MotionState s = At(20, 20, 0);
        double way = 0, turned = 0;
        for (int tick = 0; tick < 100; tick++)
        {
            MotionState before = s;
            Step(ref s, Toward(Degrees(s.Yaw) + 90), cart, view); // always hard to the right
            double step = Math.Sqrt(Math.Pow((s.X - before.X) / 256.0, 2) + Math.Pow((s.Y - before.Y) / 256.0, 2));
            if (step == 0)
                Assert.Equal(before.Yaw, s.Yaw);
            if (tick >= 20)
            {
                way += step;
                turned += Turned(before.Yaw, s.Yaw) * Math.PI / 180;
            }
        }
        Assert.Equal(turn, way / turned, 0.05);
    }

    [Fact]
    public void Without_a_wish_it_coasts_straight_on_and_stops()
    {
        var view = new GridView(40, 40);
        MotionState s = At(20, 20, 30);
        for (int tick = 0; tick < 10; tick++)
            Step(ref s, Toward(30), Cart(), view);
        ushort heading = s.Yaw;
        for (int tick = 0; tick < 10; tick++)
            Step(ref s, Frame(0, 0), Cart(), view);
        Assert.Equal((0, 0), (s.VelX, s.VelY));
        Assert.InRange(Turned(heading, s.Yaw), -0.5, 0.5);
    }

    private static readonly string[] Corner =
    {
        "########",
        "#......#",
        "######.#",
        "######.#",
        "######.#",
        "######.#",
        "########",
    };

    [Theory]
    [InlineData(Speed, 5.4)]
    [InlineData(Speed, 5.95)]
    [InlineData(HotrodSpeed, 5.4)]
    [InlineData(HotrodSpeed, 5.95)]
    public void It_gets_round_a_corner_one_tile_wide_and_the_bed_stays_out_of_the_wall(double speed, double turnAt)
    {
        GridView view = Map(Corner);
        MotionState s = At(4, 6, 90);
        // (the map's tiles count from 1: the corridor runs along y 6 to x 7 and then down x 7)
        Drive(ref s, view, Cart(speed), 90, c => c.X / 256.0 >= turnAt + 1);
        Drive(ref s, view, Cart(speed), 180, c => c.Y / 256.0 <= 3);
        Assert.InRange(Turned(Bearing(180), s.Yaw), -10, 10);
    }

    private static readonly string[] Door =
    {
        "#########",
        "#.......#",
        "#.......#",
        "####.####",
        "#.......#",
        "#.......#",
        "#.......#",
        "#########",
    };

    [Theory]
    [InlineData(Speed, 0)]
    [InlineData(Speed, 0.14)]
    [InlineData(Speed, -0.3)]
    [InlineData(HotrodSpeed, 0.3)]
    public void It_drives_through_a_door_one_tile_wide_and_backs_out_again(double speed, double aside)
    {
        GridView view = Map(Door);
        MotionState s = At(5 + aside, 4, 0);
        Drive(ref s, view, Cart(speed), 0, c => c.Y / 256.0 >= 6.9);
        Drive(ref s, view, Cart(speed), 180, c => c.Y / 256.0 <= 3.5);
        Assert.InRange(Turned(0, s.Yaw), -10, 10); // still facing the door
    }

    [Fact]
    public void Backing_up_is_half_as_fast_and_does_not_turn_it_round()
    {
        var view = new GridView(40, 40);
        MotionState s = At(20, 20, 0);
        for (int tick = 0; tick < 20; tick++)
            Step(ref s, Toward(180), Cart(), view);
        int from = s.Y;
        Step(ref s, Toward(180), Cart(), view);
        Assert.Equal(-Speed / 2, (s.Y - from) / 256.0, 0.005);
        Assert.Equal(0, Turned(0, s.Yaw), 0.1);

        // aside: the bed turns toward the wish and the front away from it
        for (int tick = 0; tick < 60; tick++)
            Step(ref s, Toward(225), Cart(), view);
        Assert.Equal(45, Degrees(s.Yaw), 1.0);
    }

    [Fact]
    public void It_brakes_before_it_drives_the_other_way()
    {
        var view = new GridView(40, 40);
        MotionState s = At(20, 20, 0);
        for (int tick = 0; tick < 10; tick++)
            Step(ref s, Toward(0), Cart(), view);
        int y = s.Y;
        Step(ref s, Toward(180), Cart(), view);
        Assert.True(s.Y > y && s.VelY > 0, "a tick of braking is still a tick forward");
        for (int tick = 0; tick < 10; tick++)
            Step(ref s, Toward(180), Cart(), view);
        Assert.True(s.VelY < 0);
    }

    [Fact]
    public void Its_front_presses_the_door_ahead_and_its_bed_the_one_behind()
    {
        GridView view = Map(Door).Solid(5, 5);
        MotionState s = At(5, 3.6, 0);
        var events = new List<MotionEvent>();
        for (int tick = 0; tick < 20; tick++)
            events.AddRange(Step(ref s, Toward(0), Cart(), view));
        MotionEvent press = events.First(e => e.Kind != MotionEventKind.Crossed);
        Assert.Equal((MotionEventKind.Pressing, 5, 5, MotionDir.North), (press.Kind, press.ToX, press.ToY, press.Dir));

        // facing away from it, backing toward it
        s = At(5, 2.4, 180);
        events.Clear();
        for (int tick = 0; tick < 40; tick++)
            events.AddRange(Step(ref s, Toward(0), Cart(), view));
        press = events.First(e => e.Kind != MotionEventKind.Crossed);
        Assert.Equal((MotionEventKind.BedPressing, 5, 5, MotionDir.North), (press.Kind, press.ToX, press.ToY, press.Dir));
        Assert.Equal(180, Degrees(s.Yaw), 0.5);
        Assert.True(Clearance(view, s) >= TrailerMotion.EndRadius - 1.5 / 256);
    }

    [Theory]
    [InlineData(0, MotionEventKind.Contact, true)]
    [InlineData(180, MotionEventKind.BedContact, true)]
    [InlineData(0, MotionEventKind.Contact, false)]
    [InlineData(180, MotionEventKind.BedContact, false)]
    public void A_person_in_the_way_is_touched_by_the_end_that_meets_him(double heading, MotionEventKind kind, bool player)
    {
        var view = new GridView(40, 40);
        if (player)
            view.Capsules.Add(new CapsuleObstacle(77, 20 * 256, 24 * 256, MotionMath.DefaultRadius));
        else
            view.Bodies.Add(77, (20, 24));
        MotionState s = At(20, heading == 0 ? 22 : 20.5, heading);
        var events = new List<MotionEvent>();
        for (int tick = 0; tick < 40; tick++)
            events.AddRange(Step(ref s, Toward(0), Cart(), view));
        Assert.Contains(events, e => e.Kind == kind && e.OtherId == 77);
        Assert.DoesNotContain(events, e => e.Kind is MotionEventKind.Contact or MotionEventKind.BedContact && e.Kind != kind);
        double end = heading == 0 ? s.Y / 256.0 : Bed(s).Y;
        Assert.InRange(24 - end, TrailerMotion.EndRadius + MotionMath.DefaultRadius - 0.01, TrailerMotion.EndRadius + MotionMath.DefaultRadius + 0.05);
    }

    [Fact]
    public void A_person_beside_the_middle_of_the_body_is_not_driven_through()
    {
        var view = new GridView(40, 40);
        view.Capsules.Add(new CapsuleObstacle(77, (int)(20.9 * 256), (int)(20.6 * 256), MotionMath.DefaultRadius));
        MotionState s = At(20, 21, 0);
        for (int tick = 0; tick < 30; tick++)
        {
            Step(ref s, Toward(90), Cart(), view);
            (double bx, double by) = Bed(s);
            double fx = s.X / 256.0, fy = s.Y / 256.0;
            for (int i = 0; i <= 50; i++)
            {
                double x = fx + (bx - fx) * i / 50, y = fy + (by - fy) * i / 50, apart = Math.Sqrt(Math.Pow(x - 20.9, 2) + Math.Pow(y - 20.6, 2));
                Assert.True(apart >= TrailerMotion.EndRadius + MotionMath.DefaultRadius - 0.02, $"tick {tick}: {apart:0.00} from the person");
            }
        }
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(-0.3)]
    [InlineData(-0.5)]
    [InlineData(-0.6)]
    [InlineData(-0.9)]
    public void Who_walks_against_its_side_is_stopped_and_not_led_round_it(double along)
    {
        var view = new GridView(40, 40);
        view.Rods.Add((new CapsuleObstacle(5, 20 * 256, 20 * 256, TrailerMotion.EndRadius), new CapsuleObstacle(6, 20 * 256, 19 * 256, TrailerMotion.EndRadius)));
        MotionState s = At(18, 20 + along, 0);
        for (int tick = 0; tick < 60; tick++)
            Step(ref s, Toward(90), Run, view);
        Assert.InRange(20 - s.X / 256.0, TrailerMotion.EndRadius + MotionMath.DefaultRadius - 0.01, TrailerMotion.EndRadius + MotionMath.DefaultRadius + 0.2);
        Assert.InRange(s.Y / 256.0, 20 + along - 0.03, 20 + along + 0.03);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Stairs_lift_it_over_a_railing_on_the_lower_floor_and_not_over_one_on_the_upper(int railing, bool passes)
    {
        var view = new Flight { Railing = railing };
        MotionState s = At(5, 3, 0);
        for (int tick = 0; tick < 40; tick++)
            Step(ref s, Toward(0), Cart(), view);
        if (passes)
            Assert.True(s.Y / 256.0 > 6, $"at y {s.Y / 256.0:0.00}");
        else
            Assert.InRange(s.Y / 256.0, 5.5 - TrailerMotion.EndRadius - 0.05, 5.5 - TrailerMotion.EndRadius + 0.01);
    }

    // open floor on two levels, joined by a stair on (5, 5) of the lower one that goes up northward, with a railing across its top on one of them
    private sealed class Flight : ICollisionView
    {
        public int Railing { get; init; }

        public bool IsSolid(int x, int y, int z) => false;

        public TileEdges EdgesOf(int x, int y, int z) => (x, y, z) == (5, 6, Railing) ? TileEdges.South : TileEdges.None;

        public int LevelShift(int x, int y, int z, byte dir) => (x, y, z, dir) == (5, 5, 1, MotionDir.North) ? 1 : 0;

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
        {
        }
    }

    [Fact]
    public void At_rest_against_a_wall_it_does_not_creep()
    {
        GridView view = Map(Door);
        MotionState s = At(3, 3, 20);
        for (int tick = 0; tick < 60; tick++)
            Step(ref s, Toward(20), Cart(), view);
        MotionState held = s;
        for (int tick = 0; tick < 40; tick++)
            Step(ref s, Toward(0), Cart(), view);
        MotionState still = s;
        for (int tick = 0; tick < 10; tick++)
            Step(ref s, Toward(0), Cart(), view);
        Assert.Equal((still.X, still.Y, still.Yaw), (s.X, s.Y, s.Yaw));
        Assert.True(Clearance(view, held) >= TrailerMotion.EndRadius - 1.5 / 256);
    }

    [Fact]
    public void One_that_may_not_move_stands_still()
    {
        var view = new GridView(40, 40);
        MotionState s = At(20, 20, 70);
        MotionParams held = Cart() with { CanMove = false };
        Assert.Empty(Step(ref s, Toward(0), held, view));
        Assert.Equal((20 * 256, 20 * 256, Bearing(70)), (s.X, s.Y, s.Yaw));
    }

    [Fact]
    public void The_prediction_drives_it_as_the_server_does()
    {
        GridView view = Map(Corner);
        MotionParams cart = Cart();
        MotionState server = At(4, 6, 90);
        var predictor = new MotionPredictor(server);
        var sent = new Queue<MotionInput>();
        for (int tick = 0; tick < 120; tick++)
        {
            double wish = tick < 18 ? 90 : tick < 60 ? 180 : tick < 90 ? 0 : 200;
            MotionInput toward = Toward(wish);
            sent.Enqueue(predictor.Push(toward.MoveX, toward.MoveY, Bearing(-wish), MotionInputFlags.None, in cart, view)); // the driver looks somewhere else
            if (sent.Count <= 4)
                continue; // the server is four frames behind
            MotionInput frame = sent.Dequeue();
            Step(ref server, frame, cart, view);
            predictor.Reconcile(in server, frame.Seq, in cart, view);
        }
        Assert.Equal((0L, 0L, 0L), (predictor.Counters.Corrections, predictor.Counters.Snaps, predictor.Counters.Mismatches));
        Assert.True(predictor.Counters.Reconciliations > 100);
    }

    [Theory]
    [InlineData(0.5f, 1f, 0.35f, 0.5f, false)] // tighter than it can steer
    [InlineData(1.25f, 0.5f, 0.35f, 0.5f, false)]
    [InlineData(1.25f, 1f, 0.5f, 0.5f, false)] // would fit no door
    [InlineData(1.25f, 1f, 0.35f, 0f, false)]
    [InlineData(float.NaN, 1f, 0.35f, 0.5f, false)]
    [InlineData(6f, 1.4f, 0.1f, 1f, true)]
    [InlineData(0.6f, 0.6f, 0.45f, 0.1f, true)]
    public void Only_numbers_a_cart_can_drive_with_are_taken(float turn, float length, float radius, float back, bool valid)
    {
        var drive = new CartDrive(true, turn, length, radius, back);
        Assert.Equal(valid, drive.IsValid);
        if (!valid)
            return;
        MotionParams cart = drive.On(Run with { Feel = MoveFeel.Default });
        Assert.True(cart.Feel.IsValid);
        Assert.Equal((length, radius), (cart.TrailerLength, cart.Radius));
        Assert.Equal(back, 1f - cart.Feel.BackSlow, 0.001);
    }

    [Fact]
    public void Every_other_capsule_has_no_trailing_end()
    {
        Assert.Equal(0f, Run.TrailerLength);
        Assert.Equal(0f, (Run with { IntentTilesPerTick = 0.3f, IntentMoveDelayTicks = 3 }).TrailerLength);
    }
}
