using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 126: how wide an entity's body is, in a spawn and a change, and what the replica makes of it for the client's prediction.</summary>
public class ProtocolV126BodyTests
{
    private static readonly string[] Types = { "/mob/living/carbon/human", "/mob/living/basic/mouse", "/mob/living/basic/mining/goliath" };

    private static EntityState Body(long id, int type, int x, int y, byte radius)
        => Msg.State(id, type, x, y) with { HasPos = true, PosX = x * MotionMath.SubunitsPerTile, PosY = y * MotionMath.SubunitsPerTile, Radius = radius };

    [Fact]
    public void ABodysWidthRoundTripsInASpawnAndAChange()
    {
        Snapshot s = Msg.Snapshot(10, 0, 0, Types, Body(4, 2, 3, 8, 73));
        Assert.True(Codec.TryDecode(Codec.Encode(s), out Snapshot back, out ProtocolError error), error.ToString());
        Assert.Equal(73, back.Entities[0].Radius);
        Delta d = Msg.Delta(11, changed: new[] { new EntityChange { Id = 4, Mask = NetField.Radius, Radius = 0 }, new EntityChange { Id = 5, Mask = NetField.Radius, Radius = 115 } });
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta got, out error), error.ToString());
        Msg.AssertEqual(d, got);
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Snapshot(10, 0, 0, Types, Msg.State(4, 0, 3, 8) with { Radius = 45 }))); // no position of its own
    }

    [Fact]
    public void AWideBodyIsAWideObstacleAndOneOfNoWidthIsNoneAndPassesTheOthers()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, Types, Body(1, 0, 3, 8, 45), Body(2, 1, 4, 8, 0), Body(3, 2, 5, 8, 73)));
        var near = new List<CapsuleObstacle>();
        world.CollisionView.GatherCapsules(3 * 256, 8 * 256, 1, 1024, 1, near); // the human's
        CapsuleObstacle goliath = Assert.Single(near);
        Assert.Equal((3L, 73), (goliath.Id, MotionMath.Quantize(goliath.Radius)));

        near.Clear();
        world.CollisionView.GatherCapsules(4 * 256, 8 * 256, 1, 1024, 2, near); // the mouse's
        Assert.Empty(near);

        world.Apply(Msg.Delta(11, changed: new[] { new EntityChange { Id = 3, Mask = NetField.Radius, Radius = 0 } })); // it lets the others through soon
        for (long tick = 11; tick <= 18; tick++)
        {
            near.Clear();
            world.CollisionView.SteppingFrame = (uint)(tick - world.Tick);
            Assert.Equal(tick, world.TickOfFrame((uint)(tick - world.Tick)));
            world.CollisionView.GatherCapsules(3 * 256, 8 * 256, 1, 1024, 1, near);
            Assert.Equal(tick < 11 + Flow.Period ? 1 : 0, near.Count);
        }
    }

    [Fact]
    public void AnotherBodyIsTakenOnAsItWalksUpToTheOwnOne()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 5, 0, Types, Body(1, 0, 3, 8, 45), Body(5, 0, 6, 8, 45), Body(9, 0, 3, 5, 45)));
        for (int tick = 11; tick <= 12; tick++)
        {
            int x = 3 * 256 + (tick - 10) * 40;
            world.Apply(new MotionMessage { Tick = tick, Entries = { new MotionEntry(1, x, 8 * 256, 0), new MotionEntry(9, x, 5 * 256, 0) } });
        }
        Dictionary<long, int> At(uint frame, int x, int y)
        {
            var near = new List<CapsuleObstacle>();
            world.CollisionView.SteppingFrame = frame;
            world.CollisionView.GatherCapsules(x, y, 1, 4096, 5, near);
            return near.ToDictionary(o => o.Id, o => o.X);
        }
        // it comes up to the own body and no farther
        Assert.Equal(4 * 256 - 90, At(10, 4 * 256, 8 * 256)[1]);
        // in the frame of tick 15 (stepped again from where the server last saw them) they are three ticks on; the one with the higher number steps after the own body, so it is a tick behind
        Assert.Equal(new Dictionary<long, int> { [1] = 3 * 256 + 80 + 3 * 40, [9] = 3 * 256 + 80 + 2 * 40 }, At(5, 6 * 256, 6 * 256));
        // one who walks ahead of the own body stays ahead of it, also when that has come past where the server last saw them
        for (uint frame = 3; frame <= 10; frame++)
            Assert.Equal(3 * 256 + 40 * (int)frame, At(frame, 3 * 256 + 40 * (int)frame - 90, 8 * 256)[1]);
    }

    [Fact]
    public void ABodyThatIsPutOutOfTheOwnOneGoesOnOnlyUntilTheTwoTouch()
    {
        const int X = 3 * 256, Y = 8 * 256;
        foreach (bool stoodInIt in new[] { true, false })
        {
            var world = new ReplicaWorld();
            world.Apply(Msg.FlatMap(16, 16));
            int from = X + (stoodInIt ? 70 : 90);
            world.Apply(Msg.Snapshot(10, 5, 0, Types, Body(1, 0, 3, 8, 45) with { PosX = (ushort)from }, Body(5, 0, 3, 8, 45)));
            world.Apply(new MotionMessage { Tick = 11, Entries = { new MotionEntry(1, from + 16, Y, 0) } });
            var near = new List<CapsuleObstacle>();
            for (uint frame = 2; frame <= 5; frame++)
            {
                near.Clear();
                world.CollisionView.SteppingFrame = frame;
                world.CollisionView.GatherCapsules(X, Y, 1, 1024, 5, near);
                Assert.Equal(stoodInIt ? X + 90 : from + 16 * (int)frame, Assert.Single(near).X); // (or it walks off)
            }
        }
    }
}
