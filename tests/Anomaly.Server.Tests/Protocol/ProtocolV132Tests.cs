using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 132 (docs/ai/specs/protocol.md section 136): bodies that fly move up and down too.</summary>
public class ProtocolV132Tests
{
    private static OwnBlock Own(MotionParams parameters) => new() { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = parameters };

    [Fact]
    public void AWishRoundTripsWithItsPartUpOrDown()
    {
        var m = new MotionInputMessage();
        for (int i = 0; i < Limits.MaxInputFramesPerMessage; i++)
            m.Frames.Add(new MotionInput((uint)(7 + i), 3, -4, 500, MotionInputFlags.None, (sbyte)(i % 2 == 0 ? 127 : -127)));
        Assert.True(Codec.TryDecode(Codec.Encode(m), out MotionInputMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(m.Frames, back.Frames);
    }

    [Fact]
    public void ADriftRoundTripsWithItsClimbStraightUpToo()
    {
        foreach ((short x, short y, short z) in new (short, short, short)[] { (0, 0, 25), (10, -20, -7), (25, 0, 0) })
        {
            MotionParams drifts = MotionParams.DefaultRun with { DriftX = x, DriftY = y, DriftZ = z };
            Assert.True(Codec.TryDecode(Codec.Encode(new Delta { Tick = 4, Own = Own(drifts) }), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal(drifts, back.Own.Params);
        }
        Assert.Throws<ProtocolException>(() => Codec.Encode(new Delta { Tick = 4, Own = Own(MotionParams.DefaultRun with { DriftZ = short.MinValue }) }));
    }

    [Fact]
    public void ATileSaysThatAFlierGoesThroughIt()
    {
        var space = new WalkTile([], through: true);
        var lattice = new WalkTile([new WalkBox(-128, -128, 128, 128, 0, 1)], through: true);
        var delta = new Delta { Tick = 4, FirstNewShape = 1 };
        delta.NewShapes.AddRange([space, lattice, new WalkTile([], open: true), WalkTile.Empty, new WalkTile([], rise: MotionDir.West)]);
        byte[] bytes = Codec.Encode(delta);
        Assert.True(Codec.TryDecode(bytes, out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(delta.NewShapes, back.NewShapes);
        Assert.Equal([true, true, true, false, false], back.NewShapes.ConvertAll(s => s.Through));
        Assert.Equal([false, false, true, false, false], back.NewShapes.ConvertAll(s => s.Open));

        // a tile that says both, or a bit there is not
        int at = bytes.AsSpan().LastIndexOf(new byte[] { 1, 0, 0, 0, MotionDir.West << 1, 0 });
        Assert.True(at > 0);
        foreach (byte bad in new byte[] { 33, 65, 3 << 1 })
        {
            byte[] broken = [.. bytes];
            broken[at] = bad;
            Assert.False(Codec.TryDecode(broken, out Delta _, out ProtocolError _), $"{bad}");
        }
    }

    [Fact]
    public void ThePrivateBlockWithEveryPartOfTheMotionFitsItsLargestSize()
    {
        MotionState state = MotionState.AtTile(255, 255, 16);
        (state.PressTimer, state.VelX, state.VelY, state.Height, state.VelH) = (short.MinValue, -65000, 65000, short.MaxValue, -65000);
        (state.Driver, state.Fraction) = (MotionDriver.ZeroG, (7, 7, 7));
        state.Lurch = new Lurch(-127, 127, ushort.MaxValue, Lurch.Total);
        state.Flow = new Flow(short.MinValue, short.MinValue, short.MinValue, short.MinValue, short.MinValue, short.MinValue, Flow.Period - 1, short.MinValue, short.MinValue, short.MinValue);
        MotionParams whole = MotionParams.DefaultRun with
        {
            DriftX = -short.MaxValue, DriftY = -short.MaxValue, DriftZ = -short.MaxValue, GravityMask = MotionParams.GravityMaskAll, GravityX = 255, GravityY = 255, UnblockTicks = short.MaxValue, Passes = ushort.MaxValue,
            MoveDelayTicks = short.MaxValue, IntentMoveDelayTicks = short.MaxValue, Pulling = long.MaxValue, TurnSeq = 255, Stagger = 255, Sway = 255, Tremor = 255,
        };
        var own = new OwnBlock { HasMotion = true, Motion = state, Params = whole };
        var buffer = new byte[4096];
        int size = Codec.EncodeOwnBlock(own, buffer), without = Codec.EncodeOwnBlock(new OwnBlock(), buffer);
        Assert.InRange(size - without, 100, 254 - 55); // (the belts around take up to 55 more)
        Assert.True(size <= Codec.MaxOwnBlockSize(own));
    }
}
