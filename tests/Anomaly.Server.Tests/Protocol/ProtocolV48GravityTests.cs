using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 48: the own capsule's motion parameters end with the tiles around it where the mob would be weightless and its speed on
/// the other kind, so the client predicts stepping off a floor into space and back.
/// </summary>
public class ProtocolV48GravityTests
{
    [Fact]
    public void TheGravityMaskRoundTripsInThePrivateBlock()
    {
        foreach (MotionParams p in new[]
        {
            MotionParams.DefaultRun,
            MotionParams.DefaultRun with { GravityMask = MotionParams.GravityMaskAll >> 1, GravityX = 39, GravityY = 118, OtherTilesPerTick = 0.417f },
            MotionParams.DefaultRun with { GravityMask = MotionParams.AllWeigh, GravityX = 39, GravityY = 118, OtherTilesPerTick = 0.417f },
            MotionParams.DefaultRun with { GravityMask = MotionParams.GravityMaskAll, GravityX = -39, GravityY = 118, WeightBelow = 1UL << 24 | 1, GravityZ = 2003 }, // version 149
            MotionParams.DefaultRun with { Weightless = MotionParams.GravityMaskAll }, // version 150
            MotionParams.DefaultRun with { Weightless = 5, GravityX = -39, GravityY = 118 },
            MotionParams.DefaultRun with { GravityMask = 5, GravityX = 39, GravityY = 118, Weightless = 5 },
            MotionParams.DefaultRun with { GravityMask = MotionParams.AllWeigh, GravityX = 39, GravityY = 118, Weightless = 6 },
        })
        {
            var own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(39, 118, 1), Params = p };
            Delta d = new() { Tick = 4, Own = own };
            Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta decoded, out ProtocolError error), error.ToString());
            Assert.Equal(p, decoded.Own.Params);
        }
    }

    [Fact]
    public void AMaskWiderThanSevenBySevenIsRefused()
    {
        var own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun with { GravityMask = MotionParams.AllWeigh | 1, GravityX = 5, GravityY = 5 } };
        Assert.False(Codec.TryDecode(Codec.Encode(new Delta { Tick = 4, Own = own }), out Delta _, out ProtocolError _));
    }
}
