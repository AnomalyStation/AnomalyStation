using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol versions 137 and 139: how high each body is, in a spawn, a change and the own parameters, and what the client's movement makes of it.</summary>
public class ProtocolV137Tests
{
    private static readonly string[] Types = { "/mob/living/carbon/human", "/mob/living/basic/mouse" };

    private static EntityState Body(long id, int type, int x, int y, byte radius, ushort tall)
        => Msg.State(id, type, x, y) with { HasPos = true, PosX = x * MotionMath.SubunitsPerTile, PosY = y * MotionMath.SubunitsPerTile, Radius = radius, Tall = tall };

    [Fact]
    public void ABodysHeightGoesWithItsWidthInASpawnAndAChange()
    {
        Snapshot s = Msg.Snapshot(10, 0, 0, Types, Body(4, 0, 3, 8, 45, 96), Body(5, 1, 4, 8, 0, 12)); // (a mouse is in nobody's way and has a height)
        Assert.True(Codec.TryDecode(Codec.Encode(s), out Snapshot back, out ProtocolError error), error.ToString());
        Assert.Equal(new[] { ((byte)45, (ushort)96), ((byte)0, (ushort)12) }, back.Entities.Select(e => (e.Radius, e.Tall)));
        Delta d = Msg.Delta(11, changed: new[] { new EntityChange { Id = 4, Mask = NetField.Radius, Radius = 45, Tall = 70 } });
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta got, out error), error.ToString());
        Msg.AssertEqual(d, got);
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Snapshot(10, 0, 0, Types, Msg.State(4, 0, 3, 8) with { Tall = 96 }))); // no position of its own
    }

    [Theory]
    [InlineData((short)0)]
    [InlineData((short)71)]
    [InlineData((short)MotionMath.MostTall)]
    public void TheOwnHeightIsOneOfTheOwnParameters(short tall)
    {
        Delta d = Msg.Delta(9);
        d.Own.HasMotion = true;
        d.Own.Motion = MotionState.AtTile(3, 3, 1);
        d.Own.Params = new MotionParams(0.25f, 0.175f, true, 3, Tall: tall);
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(d.Own.Params, back.Own.Params);
        d.Own.Params = d.Own.Params with { Tall = MotionMath.MostTall + 1 };
        Assert.Throws<ProtocolException>(() => Codec.Encode(d)); // eight metres hold everything
    }

    [Fact]
    public void OneThatGrowsIsWiderAtOnceAndOneThatLetsOthersThroughATimeLater()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, Types, Body(1, 0, 3, 8, 45, 96), Body(2, 0, 5, 8, 45, 96)));
        void Becomes(long tick, byte radius) => world.Apply(Msg.Delta(tick, changed: new[] { new EntityChange { Id = 2, Mask = NetField.Radius, Radius = radius, Tall = 96 } }));
        Becomes(11, 90);
        Assert.Equal(90, WidthIn(11));
        Becomes(12, 0);
        Assert.Equal((90, 0), (WidthIn(12 + Flow.Period - 1), WidthIn(12 + Flow.Period)));
        for (long tick = 13; tick < 30; tick++)
            world.Apply(Msg.Delta(tick));
        Becomes(30, 60);
        Assert.Equal((0, 60), (WidthIn(30 + Flow.Period - 1), WidthIn(30 + Flow.Period)));

        int WidthIn(long tick)
        {
            var near = new List<CapsuleObstacle>();
            world.CollisionView.SteppingFrame = (uint)(tick - world.Tick);
            Assert.Equal(tick, world.TickOfFrame((uint)(tick - world.Tick)));
            world.CollisionView.GatherCapsules(3 * 256, 8 * 256, 1, 1024, 1, near);
            return near.Count == 0 ? 0 : MotionMath.Quantize(near[0].Radius);
        }
    }

    [Fact]
    public void ABodyIsInTheWayAsHighAsItIs()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 1, 0, Types, Body(1, 0, 3, 8, 45, 96), Body(2, 0, 5, 8, 45, 70)));
        Assert.Equal(70, Assert.Single(Near()).Tall);
        world.Apply(Msg.Delta(11, changed: new[] { new EntityChange { Id = 2, Mask = NetField.Radius, Radius = 45, Tall = 30 } }));
        Assert.Equal(30, Assert.Single(Near()).Tall);
        world.Apply(Msg.Delta(12, changed: new[] { new EntityChange { Id = 2, Mask = NetField.Radius, Radius = 90, Tall = 384 } }));
        Assert.Equal((384, 90), (Assert.Single(Near()).Tall, MotionMath.Quantize(Assert.Single(Near()).Radius))); // under the open sky
        // under a ceiling a high one is as low as the room, and narrower by as much
        Delta roof = Msg.Delta(13);
        roof.Ceilings.Add(new CeilingChange(5, 8, 1, new CeilingState(CeilingState.Plating)));
        world.Apply(roof);
        CapsuleObstacle low = Assert.Single(Near());
        Assert.Equal((MotionMath.SubunitsPerTile - MotionStep.HeadGap, 56), (low.Tall, MotionMath.Quantize(low.Radius)));

        List<CapsuleObstacle> Near()
        {
            var near = new List<CapsuleObstacle>();
            world.CollisionView.GatherCapsules(3 * 256, 8 * 256, 1, 1024, 1, near);
            return near;
        }
    }
}
