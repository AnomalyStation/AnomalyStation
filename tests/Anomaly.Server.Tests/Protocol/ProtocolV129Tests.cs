using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 129 (docs/ai/specs/protocol.md section 133): the push in the own motion state is a stumble or a shove, and may reach farther than a tile.</summary>
public class ProtocolV129Tests
{
    [Fact]
    public void AShoveRoundTripsInTheOwnMotion()
    {
        MotionState motion = MotionState.AtTile(5, 5, 1);
        motion.Lurch = Lurch.Shove(-3, 4, 768) with { TicksLeft = 7 };
        var delta = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } };
        Assert.True(Codec.TryDecode(Codec.Encode(delta), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(motion, back.Own.Motion);
        Assert.True(back.Own.Motion.Lurch.Shoves);
    }

    [Theory]
    [InlineData(0x80)] // a shove that is over
    [InlineData(0x80 | (Lurch.Ticks + 1))] // one longer than a whole one
    [InlineData(Lurch.Total + 1)]
    public void APushThatCannotBeIsRefused(byte ticks)
    {
        MotionState motion = MotionState.AtTile(5, 5, 1);
        motion.Lurch = Lurch.Shove(1, 0) with { TicksLeft = 7 };
        byte[] bytes = Codec.Encode(new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } });
        int at = Array.IndexOf(bytes, (byte)0x87);
        Assert.Equal(at, Array.LastIndexOf(bytes, (byte)0x87));
        bytes[at] = ticks;
        Assert.False(Codec.TryDecode(bytes, out Delta _, out ProtocolError _));
    }
}
