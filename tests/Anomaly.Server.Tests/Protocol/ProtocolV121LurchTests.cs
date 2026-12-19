using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 121 (DV1710): the own motion state carries a stumble in progress, and a state without one round-trips as before.</summary>
public class ProtocolV121LurchTests
{
    [Fact]
    public void AStumbleRoundTripsInTheOwnMotion()
    {
        MotionState motion = MotionState.AtTile(5, 5, 1);
        motion.Lurch = new Lurch(-90, 90, 200, 7);
        var delta = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } };
        Assert.True(Codec.TryDecode(Codec.Encode(delta), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(motion, back.Own.Motion);

        motion.Lurch = default;
        var still = new Delta { Tick = 5, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } };
        Assert.True(Codec.TryDecode(Codec.Encode(still), out back, out error), error.ToString());
        Assert.False(back.Own.Motion.Lurch.Active);
    }
}
