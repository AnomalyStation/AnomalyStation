using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 130 (docs/ai/specs/protocol.md section 134): the own motion state carries the flow of the wind and pulls.</summary>
public class ProtocolV130Tests
{
    private static Delta With(Flow flow)
    {
        MotionState motion = MotionState.AtTile(5, 5, 1);
        motion.Flow = flow;
        return new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } };
    }

    [Fact]
    public void AFlowRoundTripsInTheOwnMotionAndCostsAByteWhenThereIsNone()
    {
        foreach (Flow flow in new[] { default, Flow.Steady(4.25, -60), new Flow(1, -2, 3, -4, short.MaxValue, short.MinValue, Flow.Period - 1), Flow.Steady(0, 0, 3), new Flow(1, 2, 3, 4, 5, 6, 2, 7, -8, 9) })
        {
            Assert.True(Codec.TryDecode(Codec.Encode(With(flow)), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal(flow, back.Own.Motion.Flow);
        }
        Assert.Equal(Codec.Encode(With(default)).Length + 9, Codec.Encode(With(new Flow(1, 1, 1, 1, 1, 1))).Length);
    }

    [Fact]
    public void AFlowThatCannotBeIsRefused()
    {
        foreach (Flow bad in new[] { new Flow(1, 0, 0, 0, 0, 0, Flow.Period), new Flow(0, 0, 0, 0, 0, 0, 1) })
            Assert.Throws<ProtocolException>(() => Codec.Encode(With(bad)));
        byte[] bytes = Codec.Encode(With(new Flow(50, 51, 52, 53, 54, 55))); // zigzag varints from 100 on
        int at = Array.IndexOf(bytes, (byte)100) - 1;
        Assert.Equal(1, bytes[at]);
        bytes[at] = Flow.Period + 1;
        Assert.False(Codec.TryDecode(bytes, out Delta _, out ProtocolError _));
        bytes[at] = 1;
        for (int i = 1; i <= 9; i++)
            bytes[at + i] = 0;
        Assert.False(Codec.TryDecode(bytes, out Delta _, out ProtocolError _));
    }
}
