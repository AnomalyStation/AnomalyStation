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

        world.Apply(Msg.Delta(11, changed: new[] { new EntityChange { Id = 3, Mask = NetField.Radius, Radius = 0 } })); // it lets the others through now
        world.CollisionView.GatherCapsules(3 * 256, 8 * 256, 1, 1024, 1, near);
        Assert.Empty(near);
    }
}
