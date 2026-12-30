using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 135 (docs/ai/specs/protocol.md section 139): what the wind or a pull carries over the floor is where its flight says, and near the own body where the prediction has it.</summary>
public class ProtocolV135Tests
{
    private const int Size = 40;
    private static readonly WalkBox Box = new(-60, -50, 60, 50, 0, 80, 0, BoxKind.Climbed);
    private static readonly LooseBody Crate = new(1, LooseBody.LoadOf(0, gives: true), 0);

    // From rest at (x, 5) in tick `start` to about a tenth of a tile a tick east within six ticks.
    private const float Speed = 25.5f / MotionMath.SubunitsPerTile;
    private static FlightArc Wind(float x, long start) => new(start, x, 5f, 1, 0f, 0f, 0f, 0f, 0f, Speed, 0f, Flow.Period);

    private static ReplicaWorld Replica(params EntityState[] entities) => Replica(false, entities);

    private static ReplicaWorld Replica(bool waits, params EntityState[] entities)
    {
        MapGrid grid = Msg.FlatMap(Size, Size, 2);
        grid.Shapes.Add(new WalkTile([Box]));
        grid.ShapeRuns.Add(new TurfRun(Size * Size * 2, 0));
        var replica = new ReplicaWorld { OwnStateWaits = waits };
        replica.Apply(grid);
        replica.Apply(Msg.Snapshot(10, 9, 0, ["/obj/structure/closet/crate", "/mob/living/carbon/human"], [Msg.State(9, 1, 5, 5) with { HasPos = true, Radius = 45 }, .. entities]));
        return replica;
    }

    private static EntityState At(int x, long id = 20) => Msg.State(id, 0, x, 5) with { Loose = Crate };

    // The west side of the box of one that is at x, on the tile it is on: the rest is on the tile before.
    private static int West(int x) => Math.Max(-128, x + Box.West - MotionMath.TileOf(x) * MotionMath.SubunitsPerTile);

    // The server's word of the next tick, with the own body standing on the tile (x, 5).
    private static void Tell(ReplicaWorld replica, int x, params EntityChange[] changes) => Tell(replica, x, [], changes);

    private static void Tell(ReplicaWorld replica, int x, TakenThing[] things, params EntityChange[] changes)
    {
        Delta d = Msg.Delta(replica.Tick + 1, own: 9, changed: changes);
        d.Own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(x, 5, 1), Params = MotionParams.DefaultRun };
        d.Own.Things.AddRange(things);
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        replica.Apply(back);
    }

    [Fact]
    public void WhatTheOwnBodyTookAlongHasItsFlow()
    {
        MotionState there = MotionState.AtTile(6, 5, 1);
        var own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun };
        own.Things.AddRange([
            new TakenThing(7, there with { Flow = Flow.Turn((3.5, -2, 0), (25.5, 0, 0)) with { Tick = 5 } }, 0, 0, false, false),
            new TakenThing(8, there with { VelX = 900, VelH = -803, Flow = new Flow(-30000, 1, 2, 3, 4, 5, 0, -6, 7, 32000) }, 0, 0, true, false),
            new TakenThing(9, there with { VelY = 5 }, 0, 0, false, false),
        ]);
        byte[] bytes = Codec.Encode(new Delta { Tick = 4, Own = own });
        Assert.True(Codec.TryDecode(bytes, out Delta back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(own, back.Own);

        // the third says that it has a speed: with none, and none of a flow either, it is refused; so is a flow past its knot
        int at = bytes.AsSpan().LastIndexOf(new byte[] { 2, 0, 10, 0, 0 }); // what it says, its speeds (5 is 10 in zigzag), no flow
        Assert.True(at > 0);
        foreach ((int part, byte value) in new[] { (2, (byte)0), (4, (byte)(Flow.Period + 1)) })
        {
            byte[] bad = [.. bytes];
            bad[at + part] = value;
            Assert.False(Codec.TryDecode(bad, out Delta _, out ProtocolError _));
        }
        own.Things[0] = own.Things[0] with { State = there with { Flow = new Flow(1, 0, 0, 0, 0, 0, Flow.Period) } };
        Assert.Throws<ProtocolException>(() => Codec.Encode(new Delta { Tick = 4, Own = own }));
    }

    [Fact]
    public void NearTheOwnBodyThePredictionCarriesItOnAlongItsFlight()
    {
        ReplicaWorld replica = Replica(At(7));
        FlightArc arc = Wind(7f, 10);
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight, Flight = arc });
        ICollisionView view = replica.CollisionView;
        for (int message = 0; message < 12; message++)
        {
            Assert.Equal([20L], replica.Taken);
            Assert.Equal([20L], view.UnderWay);
            // as the own frames ahead of the server's word do
            for (int frame = 0; frame <= 9; frame++)
            {
                Assert.True(replica.TryGetTaken(20, out MotionState at));
                Assert.Equal(arc.At(replica.Tick + frame).X * 256, at.X, 1.5);
                Assert.Equal(West(at.X), replica.ShapeAt(at.TileX, 5, 1).Boxes[0].West);
                Assert.True(MotionStep.Coast(view, 20));
            }
            Assert.True(replica.TryGetTaken(20, out MotionState was));
            Tell(replica, 5);
            Assert.True(replica.TryGetTakenBefore(20, out MotionState before));
            Assert.Equal((was.X, was.Y), (before.X, before.Y));
        }
    }

    [Fact]
    public void AfterSeveralMessagesAtOnceItIsKnownWhereThePredictionHadIt()
    {
        ReplicaWorld replica = Replica(true, At(7));
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight, Flight = Wind(7f, 10) });
        replica.TellOwnState();
        for (int message = 0; message < 2; message++)
        {
            for (int frame = 0; frame < 9; frame++)
                Assert.True(MotionStep.Coast(replica.CollisionView, 20));
            Assert.True(replica.TryGetTaken(20, out MotionState had));
            Tell(replica, 5);
            Tell(replica, 5);
            Assert.True(replica.TryGetTakenBefore(20, out MotionState before));
            Assert.Equal((had.X, had.Y), (before.X, before.Y));
            replica.TellOwnState();
        }
    }

    [Fact]
    public void ThePredictionHasItFromEightTilesOffUntilItIsFourteenAway()
    {
        ReplicaWorld replica = Replica(At(14), At(30, 21));
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight, Flight = Wind(14f, 10) }, new EntityChange { Id = 21, Mask = NetField.Flight, Flight = Wind(30f, 10) });
        Assert.Empty(replica.Taken);
        Tell(replica, 6);
        Assert.Equal([20L], replica.Taken);
        while (replica.TryGet(20, out ReplicaEntity crate) && crate.State.Flight.At(replica.Tick + 1).X < 20.4)
        {
            Tell(replica, 6);
            Assert.Equal([20L], replica.Taken);
        }
        Tell(replica, 6);
        Tell(replica, 6);
        Assert.Empty(replica.Taken);
        // what the own body sits on is the server's: its eye goes with that
        Tell(replica, 30, new EntityChange { Id = 9, Mask = NetField.Posture | NetField.Mount, Posture = PostureBits.Encode(false, 0, false, buckled: true), Mount = 21 });
        Assert.Empty(replica.Taken);
        Tell(replica, 30, new EntityChange { Id = 9, Mask = NetField.Posture | NetField.Mount });
        Assert.Equal([21L], replica.Taken);
    }

    [Fact]
    public void ItsPlaceComesWithTheEndOfItsFlightAndIsDrawnFromWhenThatBroughtItThere()
    {
        ReplicaWorld replica = Replica(At(20));
        FlightArc arc = Wind(20f, 10);
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight, Flight = arc });
        while (replica.Tick < 29)
            Tell(replica, 5);
        // in tick 30 a wall stopped it after a third of that tick's way; its box is there at once
        int x = MotionMath.Quantize((float)(arc.At(29).X + Speed / 3));
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight | NetField.X | NetField.Pos | NetField.Yaw, X = 22, PosX = x, PosY = 5 * 256 });
        Assert.True(replica.TryGet(20, out ReplicaEntity crate));
        Assert.Equal((true, x), (crate.State.HasPos, crate.State.PosX));
        Assert.Equal(West(x), replica.ShapeAt(22, 5, 1).Boxes[0].West);
        Assert.Equal(arc, crate.FlightAt(29.3));
        Assert.Equal(FlightArc.None, crate.FlightAt(29.4));
        Assert.Equal((29L, x), (crate.Sample(1).Tick, crate.Sample(1).PosX));

        // a place that was on its way before that says nothing
        replica.Apply(new MotionMessage { Tick = 29, Entries = { new MotionEntry(20, x - 90, 5 * 256, 0) } });
        Assert.Equal(x, crate.State.PosX);
        replica.Apply(new MotionMessage { Tick = 31, Entries = { new MotionEntry(20, x - 90, 5 * 256, 0) } });
        Assert.Equal(x - 90, crate.State.PosX);
    }

    [Fact]
    public void WhereTheFloorEndsItGoesOnByItsPlaceOnTheLevelBelow()
    {
        ReplicaWorld replica = Replica(At(20) with { Z = 2 });
        FlightArc arc = Wind(20f, 10) with { Z = 2 };
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight, Flight = arc });
        while (replica.Tick < 24)
            Tell(replica, 5);
        int x = MotionMath.Quantize((float)arc.At(25).X), high = replica.LevelHeight - 20;
        Tell(replica, 5, new EntityChange { Id = 20, Mask = NetField.Flight | NetField.X | NetField.Z | NetField.Pos | NetField.Yaw, X = 21, Z = 1, PosX = x, PosY = 5 * 256, Height = (short)high });
        Assert.True(replica.TryGet(20, out ReplicaEntity crate));
        Assert.Equal((1, x, high), (crate.State.Z, crate.State.PosX, (int)crate.State.Height));
        Assert.Equal(0, replica.ShapeAt(21, 5, 2).Boxes.Length);
        Assert.Equal(high, replica.ShapeAt(21, 5, 1).Boxes[0].Bottom);
        Assert.Equal(arc, crate.FlightAt(24.5));
        Assert.Equal(FlightArc.None, crate.FlightAt(25));
    }
}
