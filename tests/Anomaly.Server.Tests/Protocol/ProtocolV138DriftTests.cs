using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 138 (docs/ai/specs/protocol.md section 142): the part of a subunit that a weightless body's drift is past it, and the jet that flies it.</summary>
public class ProtocolV138DriftTests
{
    private static Delta Drifting(MotionDriver driver, sbyte x, sbyte y, sbyte z)
    {
        MotionState state = MotionState.AtTile(5, 5, 1);
        (state.Driver, state.Fraction) = (driver, (x, y, z));
        return new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = state, Params = MotionParams.DefaultRun with { DriftX = 7, DriftY = -19 } } };
    }

    [Fact]
    public void TheFractionOfADriftRoundTripsWithoutWeight()
    {
        foreach ((sbyte x, sbyte y, sbyte z) in new (sbyte, sbyte, sbyte)[] { (0, 0, 0), (-8, 7, -1), (7, -8, 3) })
        {
            Assert.True(Codec.TryDecode(Codec.Encode(Drifting(MotionDriver.ZeroG, x, y, z)), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal((x, y, z), back.Own.Motion.Fraction);
            Assert.Equal((7, -19), (back.Own.Params.DriftX, back.Own.Params.DriftY));
        }
        // a body on its feet has none, and pays no byte for it
        byte[] feet = Codec.Encode(Drifting(MotionDriver.Grounded, 0, 0, 0)), space = Codec.Encode(Drifting(MotionDriver.ZeroG, 0, 0, 0));
        Assert.Equal(feet.Length + 2, space.Length);
    }

    [Fact]
    public void MoreThanAWholeSubunitIsRefused()
    {
        byte[] bytes = Codec.Encode(Drifting(MotionDriver.ZeroG, 0, 0, 0));
        int at = bytes.AsSpan().LastIndexOf(new byte[] { 0x88, 0x08 }); // (8, 8, 8): none
        Assert.True(at > 0);
        bytes[at + 1] = 0x18;
        Assert.False(Codec.TryDecode(bytes, out Delta _, out ProtocolError _));
    }

    private static byte[] Flying(Jet jet)
    {
        Delta delta = Drifting(MotionDriver.ZeroG, 0, 0, 0);
        OwnBlock own = delta.Own;
        own.Params = own.Params with { Jet = jet };
        delta.Own = own;
        return Codec.Encode(delta);
    }

    [Fact]
    public void AJetRoundTripsAndOneThatDoesNotThrustIsRefused()
    {
        foreach (Jet jet in new Jet[] { default, new(1, false), new(38, true), new(short.MaxValue, false) })
        {
            Assert.True(Codec.TryDecode(Flying(jet), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal(jet, back.Own.Params.Jet);
        }
        byte[] none = Flying(default), one = Flying(new Jet(1, true));
        Assert.Equal(none.Length + 1, one.Length);
        int at = one.Length - 1 - one.Reverse().Zip(none.Reverse()).TakeWhile(b => b.First == b.Second).Count(); // (before what both end with)
        Assert.Equal(3, one[at]); // thrust 1, doubled, plus 1
        one[at] = 1; // stabilizers without a thrust
        Assert.False(Codec.TryDecode(one, out Delta _, out ProtocolError _));
        Assert.Throws<ProtocolException>(() => Flying(new Jet(0, true)));
    }
}
