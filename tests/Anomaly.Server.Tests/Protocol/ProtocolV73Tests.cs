using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 73 (DV360): the own parameters' PassesFlaps round-trips.</summary>
public class ProtocolV73Tests
{
    [Fact]
    public void PassesFlapsRoundTrips()
    {
        Assert.True(ProtocolVersion.Current >= 73);
        foreach (bool on in new[] { false, true })
        {
            var d = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun with { PassesFlaps = on } } };
            Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal(on, back.Own.Params.PassesFlaps);
        }
    }
}
