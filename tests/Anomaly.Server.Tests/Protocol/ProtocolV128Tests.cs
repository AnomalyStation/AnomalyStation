using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 128 (docs/ai/specs/protocol.md section 132): how high the bodies are over the floor of their level, whether the own one floats, and the tiles that are open
/// below or carry a flight of stairs.
/// </summary>
public class ProtocolV128Tests
{
    private const long Mob = 7;

    private static T Sent<T>(T message, Func<T, byte[]> encode, Decode<T> decode)
    {
        Assert.True(decode(encode(message), out T back, out ProtocolError error), error.ToString());
        return back;
    }

    private delegate bool Decode<T>(ReadOnlySpan<byte> bytes, out T value, out ProtocolError error);

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(115, 0, true)]
    [InlineData(230, -8030, false)]
    [InlineData(-3, -12045, false)] // the tick it falls through a level
    public void TheOwnBodyHasItsHeightItsFallAndWhetherItFloats(int height, int fall, bool floats)
    {
        var motion = MotionState.AtTile(5, 5, 1) with { Height = height, VelH = fall };
        var own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun with { Floats = floats } };
        Delta back = Sent(new Delta { Tick = 4, Own = own }, Codec.Encode, Codec.TryDecode);
        Assert.Equal((height, fall), (back.Own.Motion.Height, back.Own.Motion.VelH));
        Assert.Equal(own.Params, back.Own.Params);
    }

    [Fact]
    public void ABodyIsSentWithItsHeightWhenItAppearsAndWhenItMoves()
    {
        EntityState high = Msg.State(Mob, 0, 2, 2) with { HasPos = true, Height = 143 };
        Snapshot s = Sent(Msg.Snapshot(10, 0, 0, new[] { "/mob/living" }, high), Codec.Encode, Codec.TryDecode);
        Assert.Equal(143, Assert.Single(s.Entities).Height);
        Delta d = Sent(Msg.Delta(11, changed: new[] { new EntityChange { Id = Mob, Mask = NetField.Pos, PosX = 600, PosY = 512, Height = 20 } }), Codec.Encode, Codec.TryDecode);
        Assert.Equal((600, (short)20), (d.Changed[0].PosX, d.Changed[0].Height));
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Snapshot(10, 0, 0, new[] { "/mob/living" }, high with { Height = -1 })));
        Assert.Throws<ProtocolException>(() => Codec.Encode(Msg.Snapshot(10, 0, 0, new[] { "/mob/living" }, high with { HasPos = false })));
    }

    [Fact]
    public void ATileSaysThatItIsOpenAndWhichWayItsStairsGoUp()
    {
        var table = new WalkBox(-128, -128, 128, 128, 0, 115, 1, BoxKind.Climbed, 1);
        WalkTile[] tiles = [new([], open: true), new([], rise: MotionDir.East), new([table], open: true, rise: MotionDir.South)];
        var d = new Delta { Tick = 4, FirstNewShape = 1 };
        d.NewShapes.AddRange(tiles);
        Delta back = Sent(d, Codec.Encode, Codec.TryDecode);
        Assert.Equal(tiles, back.NewShapes);
        Assert.Equal((true, MotionDir.South), (back.NewShapes[2].Open, back.NewShapes[2].Rise));
        d.NewShapes[0] = new WalkTile([], rise: 3); // no side of a tile
        Assert.False(Codec.TryDecode(TryEncode(d), out Delta _, out _));
    }

    private static byte[] TryEncode(Delta d)
    {
        try
        {
            return Codec.Encode(d);
        }
        catch (ProtocolException)
        {
            return [];
        }
    }

    private static ReplicaWorld Replica(short height)
    {
        var replica = new ReplicaWorld();
        replica.Apply(Msg.FlatMap(10, 10, 2));
        replica.Apply(Msg.Snapshot(10, 0, 0, new[] { "/mob/living" }, Msg.State(Mob, 0, 2, 2) with { HasPos = true, Height = height }));
        return replica;
    }

    private static readonly EntityChange Up = new() { Id = Mob, Mask = NetField.Z, Z = 2 };

    private static MotionMessage Motion(long tick, short height)
    {
        var message = new MotionMessage { Tick = tick };
        message.Entries.Add(new MotionEntry(Mob, 2 * 256, 2 * 256 + 20, 0, height));
        return message;
    }

    // Over the top of the stairs the level comes with the Delta and the height with the Motion, in any order: the body is never drawn a level too high or too low.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeOfLevelKeepsTheBodyWhereItIsInTheWorldWhicheverMessageComesFirst(bool motionFirst)
    {
        ReplicaWorld replica = Replica(250);
        int level = replica.LevelHeight;
        Assert.Equal(256, level); // 2 m
        Assert.True(replica.TryGet(Mob, out ReplicaEntity e));
        int High(int age) => e.Sample(age).Z * level + e.Sample(age).Height;
        int before = High(0);
        if (motionFirst)
        {
            replica.Apply(Motion(11, 0));
            replica.Apply(Msg.Delta(11, changed: new[] { Up }));
        }
        else
        {
            replica.Apply(Msg.Delta(11, changed: new[] { Up }));
            Assert.InRange(High(0) - before, 0, 6);
            replica.Apply(Motion(11, 0));
        }
        Assert.Equal((2, (short)0), (e.State.Z, e.State.Height));
        Assert.Equal(2 * level, High(0));
        Assert.Equal(11, e.Sample(0).Tick);
        Assert.Equal(before, High(1));
    }
}
