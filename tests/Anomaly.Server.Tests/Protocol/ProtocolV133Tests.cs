using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 133 (docs/ai/specs/protocol.md section 137): loose things stand where they were left, and the prediction of who drags or pushes one has it.</summary>
public class ProtocolV133Tests
{
    private static readonly LooseBody Crate = new(1, LooseBody.LoadOf(0, gives: true), 0), Locker = new(2, LooseBody.LoadOf(6, gives: true), 0x40);
    private static readonly WalkBox CrateBox = new(-60, -50, 60, 50, 0, 80, 0, BoxKind.Climbed), LockerBox = new(-58, -39, 58, 39, 0, 231, 0, BoxKind.None);

    private static OwnBlock Own(params TakenThing[] things)
    {
        var own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun };
        own.Things.AddRange(things);
        return own;
    }

    [Fact]
    public void AnEntityRecordHasItsLooseBodyWithItsFlagsOrWithoutThem()
    {
        Snapshot s = Msg.Snapshot(5, 1, 0, ["/obj/structure/closet/crate"], Msg.State(1, 0, 2, 2) with { Loose = Crate }, Msg.State(2, 0, 3, 2, flagsOf: EntityFlags.Thrown) with { Loose = Locker },
            Msg.State(3, 0, 4, 2, flagsOf: EntityFlags.Thrown), Msg.State(4, 0, 5, 2) with { Loose = Locker, HasPos = true, PosX = 5 * 256 - 40, PosY = 2 * 256 + 90 });
        byte[] bytes = Codec.Encode(s);
        Assert.True(Codec.TryDecode(bytes, out Snapshot back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(s, back);
        Assert.Equal((6, true), (back.Entities[1].Loose.Weight, back.Entities[1].Loose.Gives));

        // a record that says so and has none: the byte of its flags (8), then the shape
        int at = bytes.AsSpan().IndexOf(new byte[] { 8, 1, LooseBody.LoadOf(0, true), 0 });
        Assert.True(at > 0);
        bytes[at + 1] = 0;
        Assert.False(Codec.TryDecode(bytes, out Snapshot _, out ProtocolError _));
    }

    [Fact]
    public void AChangeBoltsAThingDownAndPutsItBackIntoTheMiddleOfItsTile()
    {
        Delta d = Msg.Delta(6, changed: [
            new EntityChange { Id = 1, Mask = NetField.Loose, Loose = Locker }, new EntityChange { Id = 2, Mask = NetField.Loose },
            new EntityChange { Id = 3, Mask = NetField.Pos | NetField.Yaw }, new EntityChange { Id = 4, Mask = NetField.Pos, PosX = 700, PosY = 800, Height = 20 }]);
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(d, back);
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Delta(6, changed: [new EntityChange { Id = 2, Mask = NetField.Loose, Loose = new LooseBody(0, 3, 0) }])));
    }

    [Fact]
    public void ThePrivateBlockHasWhatTheOwnBodyTookAlong()
    {
        OwnBlock own = Own(
            new TakenThing(7, MotionState.AtTile(6, 5, 1) with { X = 6 * 256 + 17 }, 0, 0, false, false),
            new TakenThing(300, new MotionState { X = 1500, Y = 1200, Z = 2, Height = 210, VelX = 900, VelY = -20, VelH = -803 }, 0, 0, true, false),
            new TakenThing(90000, new MotionState { X = 1100, Y = 1290, Z = 1, Posture = Posture.Lying, Driver = MotionDriver.ZeroG, Slide = new Slide(1024, 1280, 6) }, 45, 0x210, false, true));
        own.GuessLimits = OwnGuessLimits.All;
        var d = new Delta { Tick = 4, Own = own };
        byte[] bytes = Codec.Encode(d);
        Assert.True(Codec.TryDecode(bytes, out Delta back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(own, back.Own);
        // a thing at rest beside its dragger is ten bytes: the count, the id, the place against the own one, what it says, its height
        int with = Codec.Encode(new Delta { Tick = 4, Own = Own(own.Things[0]) }).Length, without = Codec.Encode(new Delta { Tick = 4, Own = Own() }).Length;
        Assert.InRange(with - without, 6, 10);
    }

    [Fact]
    public void WhatATakenThingCannotBeIsRefused()
    {
        MotionState there = MotionState.AtTile(5, 5, 1);
        foreach (OwnBlock bad in new[]
                 {
                     Own(new TakenThing(7, there, 0, 5, false, false)), Own(new TakenThing(7, there, 0, 0, false, true)), Own(new TakenThing(7, there with { X = Limits.MinPosSubunits - 1 }, 0, 0, false, false)),
                     Own(new TakenThing(7, there, 0, 0, false, false), new TakenThing(7, there, 0, 0, false, false)),
                     Own(Enumerable.Range(1, Limits.MaxTakenThings + 1).Select(i => new TakenThing(i, there, 0, 0, false, false)).ToArray()),
                 })
            Assert.Throws<ProtocolException>(() => Codec.Encode(new Delta { Tick = 4, Own = bad }));
        OwnBlock still = Own(new TakenThing(7, there, 0, 0, false, false));
        still.HasMotion = false;
        Assert.Throws<ProtocolException>(() => Codec.Encode(new Delta { Tick = 4, Own = still }));

        // the byte of guess limits, one thing, its id (zigzag), where the own body is, nothing more to say, on the floor
        byte[] bytes = Codec.Encode(new Delta { Tick = 4, Own = Own(new TakenThing(1000, there, 0, 0, false, false)) });
        int at = bytes.AsSpan().IndexOf(new byte[] { 128, 1, 0xD0, 0x0F, 0, 0, 0, 0 });
        Assert.True(at > 0);
        byte[] Broken(int index, params byte[] instead) => [.. bytes[..(at + index)], .. instead, .. bytes[(at + index + 1)..]];
        Assert.True(Codec.TryDecode(Broken(6, 8), out Delta _, out ProtocolError _)); // (it floats)
        foreach ((string what, byte[] broken) in new[]
                 {
                     ("no thing", Broken(1, 0)), ("the own level", Broken(6, 1, 1)), ("no speed", Broken(6, 2, 0, 0, 0)), ("no slide", Broken(6, 4, 0, 5, 0, 5, 0)),
                     ("no radius", Broken(6, 32, 0, 0)), ("a thing through flaps", Broken(6, 64)),
                 })
            Assert.False(Codec.TryDecode(broken, out Delta _, out ProtocolError _), what);
    }

    // ---- the replica ----

    private static ReplicaWorld Replica(params EntityState[] entities)
    {
        MapGrid grid = Msg.FlatMap(12, 12);
        grid.Shapes.AddRange([new WalkTile([CrateBox]), new WalkTile([LockerBox])]);
        grid.ShapeRuns.Add(new TurfRun(12 * 12, 0));
        Assert.True(Codec.TryDecode(Codec.Encode(grid), out MapGrid read, out ProtocolError error), error.ToString());
        var replica = new ReplicaWorld();
        replica.Apply(read);
        replica.Apply(Msg.Snapshot(10, 9, 0, ["/obj/structure/closet/crate", "/mob/living/carbon/human"], [Msg.State(9, 1, 5, 5) with { HasPos = true, Radius = 45 }, .. entities]));
        return replica;
    }

    private static readonly EntityState AtSix = Msg.State(20, 0, 6, 5) with { Loose = Crate };

    [Fact]
    public void ALooseThingIsInTheWayWhereItStands()
    {
        ReplicaWorld replica = Replica(AtSix);
        WalkBox box = Assert.Single(replica.ShapeAt(6, 5, 1).Boxes.ToArray());
        Assert.Equal(CrateBox with { Thing = WalkTile.Loose }, box);
        Assert.Equal(0, replica.ShapeAt(7, 5, 1).Boxes.Length);
        Assert.True(replica.TryGet(20, out ReplicaEntity crate));
        Assert.True(crate.IsLoose);
        Assert.False(crate.HasPos); // it is no body

        // it is pushed east, over the border of its tile: a place of its own, then the unreliable motion
        Delta moved = Msg.Delta(11, changed: [new EntityChange { Id = 20, Mask = NetField.Pos | NetField.Yaw, PosX = 6 * 256 + 100, PosY = 5 * 256 }]);
        replica.Apply(moved);
        Assert.Equal(128, replica.ShapeAt(6, 5, 1).Boxes[0].East);
        Assert.Equal((-128, 100 + 60 - 256), (replica.ShapeAt(7, 5, 1).Boxes[0].West, replica.ShapeAt(7, 5, 1).Boxes[0].East));
        replica.Apply(new MotionMessage { Tick = 12, Entries = { new MotionEntry(20, 7 * 256, 5 * 256, 0) } });
        Assert.Equal(0, replica.ShapeAt(6, 5, 1).Boxes.Length);
        Assert.Equal(-60, replica.ShapeAt(7, 5, 1).Boxes[0].West);
        Assert.True(crate.State.HasPos);
        Assert.False(crate.HasPos);

        // bolted down it is the tile's again, back in the middle it has no place, and gone it is in nobody's way
        replica.Apply(Msg.Delta(12, changed: [new EntityChange { Id = 20, Mask = NetField.X | NetField.Pos | NetField.Yaw, X = 7, PosX = EntityChange.NoPlace, PosY = EntityChange.NoPlace }]));
        Assert.Equal((false, 7 * 256), (crate.State.HasPos, crate.State.PosX));
        Assert.Equal(-60, replica.ShapeAt(7, 5, 1).Boxes[0].West);
        replica.Apply(Msg.Delta(13, changed: [new EntityChange { Id = 20, Mask = NetField.Loose }]));
        Assert.Equal(0, replica.ShapeAt(7, 5, 1).Boxes.Length);
        replica.Apply(Msg.Delta(14, changed: [new EntityChange { Id = 20, Mask = NetField.Loose, Loose = Locker }]));
        Assert.Equal(231, replica.ShapeAt(7, 5, 1).Boxes[0].Top);
        replica.Apply(Msg.Delta(15, despawned: [20]));
        Assert.Equal(0, replica.ShapeAt(7, 5, 1).Boxes.Length);
    }

    [Fact]
    public void ALooseThingWithoutItsBoxIsRefused()
        => Assert.Throws<ProtocolException>(() => Replica(AtSix with { Loose = new LooseBody(3, 0, 0) }));

    [Fact]
    public void WhatTheOwnBodyTookAlongIsWhereItsNewestFrameLeftIt()
    {
        ReplicaWorld replica = Replica(AtSix);
        Delta With(int tick, params TakenThing[] things)
        {
            Delta d = Msg.Delta(tick, own: 9);
            d.Own = Own(things);
            return d;
        }
        MotionState at = MotionState.AtTile(6, 5, 1) with { X = 6 * 256 + 50 };
        replica.Apply(With(11, new TakenThing(20, at, 0, 0, false, false), new TakenThing(77, at, 0, 0, false, false))); // (it knows of no 77)
        Assert.Equal([20L], replica.Taken);
        Assert.Equal(50 - 60, replica.ShapeAt(6, 5, 1).Boxes[0].West);

        // the frames ahead push it on
        ICollisionView view = replica.CollisionView;
        Assert.True(view.TryGetThing(20, out MotionState now, out MotionParams body));
        Assert.Equal((at.X, true), (now.X, body.Cargo.Gives));
        Assert.True(MotionStep.Take(view, 20, new Haul(40, 0, 0, 9)));
        Assert.True(replica.TryGetTaken(20, out now));
        Assert.Equal(at.X + 40, now.X);
        Assert.Equal(90 - 60, replica.ShapeAt(6, 5, 1).Boxes[0].West);

        // the server's word of its place is old while it is the prediction's; a block without it gives it back
        replica.Apply(new MotionMessage { Tick = 11, Entries = { new MotionEntry(20, 6 * 256 + 20, 5 * 256, 0) } });
        Assert.Equal(90 - 60, replica.ShapeAt(6, 5, 1).Boxes[0].West);
        replica.Apply(With(12));
        Assert.Empty(replica.Taken);
        Assert.Equal(20 - 60, replica.ShapeAt(6, 5, 1).Boxes[0].West);
    }
}
