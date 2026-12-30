using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV2031 through the real server and the game's own prediction: a body too high for a room is smaller in it, for the server, its player and everybody else alike.</summary>
public class BodySizeGameplayTests(ITestOutputHelper output)
{
    private const int Hall = 12, Row = 12; // from this column on the two lower levels are one room; the passage from there to the west is one tile wide

    private const int Low = MotionMath.SubunitsPerTile - MotionStep.HeadGap;

    private static readonly Lazy<string> Maps = new(() => LevelFlightGameplayTests.HallMap("size-hall", gravity: true));

    private static RealHeadlessWorld House(int latency)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "hall", MapsFolder = Maps.Value }, strict: false);
        using (w.World.Enter())
        {
            for (int x = Hall; x <= 23; x++)
                for (int y = 2; y <= 23; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
            for (int x = 2; x <= 23; x++)
                foreach (int y in (ReadOnlySpan<int>)[Row - 1, Row + 1])
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
            Dm.@new<obj_structure_lattice_catwalk>(locate(16, Row, 2)); // over the way through the hall: a low place in it
        }
        return w;
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    public enum Body { Queen, Giant, Dragon, Drake }

    private static mob_living Become(RealHeadlessWorld w, RealHeadlessWorld.Player p, Body body)
        => In(w, () =>
        {
            var me = (mob_living_carbon_human)w.MobOf(p);
            Waiting.NoSleep(me.forceMove(locate(18, Row, 1)));
            if (body == Body.Giant)
            {
                Waiting.NoSleep(me.update_transform(2f));
                return me;
            }
            mob_living made = body switch
            {
                Body.Queen => Dm.@new<mob_living_carbon_alien_adult_royal_queen>(locate(18, Row, 1)),
                Body.Drake => Dm.@new<mob_living_simple_animal_hostile_megafauna_dragon>(locate(18, Row, 1)),
                _ => Dm.@new<mob_living_basic_space_dragon>(locate(18, Row, 1)),
            };
            (made as mob_living_simple_animal)?.toggle_ai(AI_OFF);
            Waiting.NoSleep(me.mind.transfer_to(made));
            GlobalProcs.qdel(me);
            return made;
        });

    private static MotionState State(RealHeadlessWorld w, mob who)
    {
        Assert.True(LocomotionSeam.TryGetState(w.World, who.dm_id, out MotionState state, out _));
        return state;
    }

    // How high a client takes a body to be where it sees it.
    private static CapsuleObstacle SeenBy(RealHeadlessWorld.Player viewer, long who, MotionState at)
    {
        var near = new List<CapsuleObstacle>();
        viewer.Client.Replica.CollisionView.GatherCapsules(at.X, at.Y, at.Z, 2560, viewer.Client.OwnEntity, near);
        return near.Single(c => c.Id == who);
    }

    private static float ShareOf(RealHeadlessWorld w, mob who, float natural) => In(w, () => ShotGeometry.ScaleOf(who, out _)) / natural;

    [Theory]
    [InlineData(Body.Queen, 0)]
    [InlineData(Body.Queen, 2)]
    [InlineData(Body.Queen, 4)]
    [InlineData(Body.Giant, 2)]
    public void AHighOneWalksFromAHallIntoATunnelAndBackAsItsClientForesees(Body body, int latency)
    {
        using RealHeadlessWorld w = House(latency);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: latency > 0 ? 2 : 1), bob = w.Join("Bob", inputBufferTarget: 2);
        mob_living me = Become(w, p, body);
        w.Run(40);
        Assert.Equal(me.dm_id, p.Client.OwnEntity);
        float natural = ShareOf(w, me, 1f);
        Assert.True(p.Client.Replica.TryGet(me.dm_id, out ReplicaEntity own));
        Assert.Equal(384, own.State.Tall);
        var trace = new PredictionTrace(p);
        foreach ((string leg, int east, double north) in ((string, int, double)[])[("into the tunnel", -1, 0.4), ("back into the hall", 1, -0.4), ("into it along the wall", -1, -0.7), ("out of it along the wall", 1, 0.7)])
        {
            trace.Leg = leg;
            (p.Yaw, p.Keys) = (Math.Atan2(-east, north), MoveKeys.Forward);
            int ticks = 0;
            for (; ticks < 600 && (east < 0 ? State(w, me).X > 5 * 256 : State(w, me).X < 18 * 256); ticks++)
                w.Run(1, _ => trace.Note());
            Assert.True(ticks < 600, $"{leg}: it stands at {PredictionTrace.At(State(w, me))}");
            p.Keys = MoveKeys.None;
            w.Run(30, _ => trace.Note());
            MotionState at = State(w, me);
            int tall = east < 0 ? Low : 384;
            output.WriteLine($"{leg}: {ticks} ticks, {PredictionTrace.At(at)}");
            Assert.Equal(tall / 384f, ShareOf(w, me, natural), 4); // what is hit and reached
            Assert.Equal(tall, MotionStep.SizeAt(p.Client.Replica.CollisionView, at.X, at.Y, at.Z, at.Height, own.State.Radius, own.State.Tall)); // what is drawn
            CapsuleObstacle seen = SeenBy(bob, me.dm_id, at);
            Assert.Equal(tall, seen.Tall);
            Assert.Equal(own.State.Radius * tall / 384.0, seen.Radius * MotionMath.SubunitsPerTile, 1.0);
        }
        Assert.True(trace.Faults == 0, $"{trace.Faults} corrections:\n{trace}");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Theory]
    [InlineData(Body.Queen)]
    [InlineData(Body.Giant)]
    [InlineData(Body.Drake)]
    public void TheWidestGetThroughOpenDoorsWithTheirPlayers(Body body)
    {
        using RealHeadlessWorld w = House(2);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: 2);
        mob_living me = Become(w, p, body);
        using (w.World.Enter())
        {
            Waiting.NoSleep(me.forceMove(locate(22, Row, 1)));
            foreach ((int x, Type kind) in new[]
                {
                    (20, typeof(obj_machinery_door_window)), (18, typeof(obj_machinery_door_airlock)), (14, typeof(obj_machinery_door_firedoor)), // in the hall
                    (10, typeof(obj_machinery_door_window)), (8, typeof(obj_machinery_door_airlock)), (6, typeof(obj_machinery_door_firedoor)), // and in the tunnel
                })
            {
                var door = (obj_machinery_door)Dm.@new(kind, locate(x, Row, 1));
                Waiting.NoSleep(door.setDir(Dm.WEST));
                door.autoclose = Dm.FALSE;
                Waiting.Detach(door.open(BYPASS_DOOR_CHECKS));
            }
        }
        w.Run(60);
        Assert.Equal(me.dm_id, p.Client.OwnEntity);
        var trace = new PredictionTrace(p);
        (p.Yaw, p.Keys) = (Math.Atan2(1, 0.4), MoveKeys.Forward); // along the wall, so that each frame is in the way
        int ticks = 0;
        for (; ticks < 900 && State(w, me).X > 4 * 256; ticks++)
        {
            trace.Leg = $"at {State(w, me).X / 256.0:0.0}";
            w.Run(1, _ => trace.Note());
        }
        output.WriteLine($"{ticks} ticks, {PredictionTrace.At(State(w, me))}");
        Assert.True(ticks < 900, $"it stands at {PredictionTrace.At(State(w, me))}");
        Assert.True(trace.Faults == 0, $"{trace.Faults} corrections:\n{trace}");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // The corrections of these players from now on, and how far they were off, metres.
    private static Func<(int Count, double Metres)> Corrections(params RealHeadlessWorld.Player[] players)
    {
        (int count, double metres) = (0, 0);
        foreach (RealHeadlessWorld.Player p in players)
            p.Session.Prediction.Corrected += r => (count, metres) = (count + 1, metres + r.ErrorTiles * 2);
        return () => (count, metres);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(4, true)]
    [InlineData(4, false)]
    public void TwoWhoWalkIntoEachOtherTouchWhereTheirClientsForesee(int latency, bool low)
    {
        using RealHeadlessWorld w = House(latency);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: 2), bob = w.Join("Bob", inputBufferTarget: 2);
        mob_living queen = Become(w, p, Body.Queen), man = w.MobOf(bob);
        int west = low ? 3 : 14;
        In(w, () => Waiting.NoSleep(man.forceMove(locate(west, Row, 1))));
        In(w, () => Waiting.NoSleep(queen.forceMove(locate(west + 7, Row, 1))));
        w.Run(40);
        Func<(int Count, double Metres)> corrected = Corrections(p, bob);
        (p.Yaw, p.Keys, bob.Yaw, bob.Keys) = (Math.PI / 2, MoveKeys.Forward, -Math.PI / 2, MoveKeys.Forward);
        w.Run(80);
        int apart = State(w, queen).X - State(w, man).X;
        output.WriteLine($"{apart / 128.0:0.00} m apart, {corrected().Count} corrections, {corrected().Metres:0.00} m");
        Assert.InRange(apart, (low ? 111 * Low / 384 : 111) + 40, (low ? 111 * Low / 384 : 111) + 50); // they touch
        Assert.InRange(corrected().Metres, 0, 0.1);
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void OneWhoGrowsPushesAnotherAwayInTheSameTicksForBoth(int latency)
    {
        using RealHeadlessWorld w = House(latency);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: 2), bob = w.Join("Bob", inputBufferTarget: 2);
        mob_living grows = w.MobOf(p), man = w.MobOf(bob);
        In(w, () => Waiting.NoSleep(man.forceMove(locate(15, Row, 1))));
        In(w, () => Waiting.NoSleep(grows.forceMove(locate(17, Row, 1))));
        w.Run(40);
        (bob.Yaw, bob.Keys) = (-Math.PI / 2, MoveKeys.Forward);
        w.Run(30); // up to the other
        Func<(int Count, double Metres)> corrected = Corrections(bob);
        In(w, () => Waiting.NoSleep(grows.update_transform(2f)));
        w.Run(40);
        int apart = State(w, grows).X - State(w, man).X;
        output.WriteLine($"{apart / 128.0:0.00} m apart, {corrected().Count} corrections, {corrected().Metres:0.00} m");
        Assert.InRange(apart, 3 * 45 - 2, 3 * 45 + 5);
        Assert.InRange(corrected().Count, 0, 2); // he learns of it a round trip late
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ADragonFliesUpToTheCeilingAndIntoTheLowRoomUpThere(int latency)
    {
        using RealHeadlessWorld w = House(latency);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: latency > 0 ? 2 : 1);
        mob_living me = Become(w, p, Body.Dragon);
        w.Run(40);
        Assert.Equal(me.dm_id, p.Client.OwnEntity);
        float natural = ShareOf(w, me, 1f);
        Assert.True(p.Client.Replica.TryGet(me.dm_id, out ReplicaEntity own));
        int tall = own.State.Tall;
        Assert.InRange(tall, 2.8 * 128, 3.4 * 128);
        var trace = new PredictionTrace(p);
        double highest = 0;
        void Fly(string leg, double yaw, double pitch, MoveKeys keys, int ticks)
        {
            trace.Leg = leg;
            (p.Yaw, p.Pitch, p.Keys) = (yaw, pitch, keys);
            w.Run(ticks, _ =>
            {
                trace.Note();
                MotionState s = State(w, me);
                highest = Math.Max(highest, (s.Z - 1) * 2 + s.Height / 128.0 + ShareOf(w, me, natural) * tall / 128.0);
            });
            output.WriteLine($"{leg}: {PredictionTrace.At(State(w, me))}, {ShareOf(w, me, natural):0.00} of its size");
        }
        Fly("up", 0, 0, MoveKeys.Up, 80);
        Assert.Equal(2, State(w, me).Z); // it made itself small to get up there
        Assert.InRange(highest, 3.9, 4.01); // and its head is never in the ceiling
        Fly("west", Math.PI / 2, 0, MoveKeys.Forward, 120);
        Assert.True(State(w, me).X < 10 * 256 && State(w, me).Z == 2, PredictionTrace.At(State(w, me)));
        Assert.Equal(Low / (float)tall, ShareOf(w, me, natural), 3);
        Fly("east", -Math.PI / 2, 0, MoveKeys.Forward, 120);
        Fly("down", 0, 0, MoveKeys.Down, 80);
        Assert.Equal((1, 0), (State(w, me).Z, (int)State(w, me).Height));
        Assert.Equal(1f, ShareOf(w, me, natural), 3);
        Assert.InRange(highest, 3.9, 4.01);
        Assert.True(trace.Faults == 0, $"{trace.Faults} corrections:\n{trace}");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
