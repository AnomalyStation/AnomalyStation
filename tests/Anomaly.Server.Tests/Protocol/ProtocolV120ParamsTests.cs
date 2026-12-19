using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Replication;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 120: an own block may leave its motion parameters out (they are the last ones sent), and a pipe's gas colour is sent
/// again only on a visible step (DV1708).
/// </summary>
public class ProtocolV120ParamsTests
{
    [Fact]
    public void ABlockWithoutParametersRoundTripsAndIsShorter()
    {
        MotionState motion = MotionState.AtTile(5, 5, 1);
        var with = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun } };
        var without = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = motion, Params = MotionParams.DefaultRun, ParamsOmitted = true } };
        byte[] full = Codec.Encode(with), bare = Codec.Encode(without);
        Assert.True(bare.Length + 20 < full.Length, $"{bare.Length} against {full.Length}");

        Assert.True(Codec.TryDecode(full, out Delta a, out ProtocolError error), error.ToString());
        Assert.False(a.Own.ParamsOmitted);
        Assert.Equal(MotionParams.DefaultRun, a.Own.Params);
        Assert.True(Codec.TryDecode(bare, out Delta b, out error), error.ToString());
        Assert.True(b.Own.ParamsOmitted);
        Assert.Equal(motion, b.Own.Motion);

        // the replica keeps the last parameters for a block that names none
        var replica = new ReplicaWorld();
        replica.Apply(new Snapshot { Tick = 3, Own = with.Own });
        replica.Apply(b);
        Assert.Equal(MotionParams.DefaultRun, replica.Own.Params);
    }

    [Fact]
    public void APipeSendsItsGasColourOnlyOnAVisibleStep()
    {
        const uint sent = 0x01808080u;
        Assert.False(Replicator.GasColourMoved(sent, sent));
        Assert.False(Replicator.GasColourMoved(sent, 0x01838180u)); // a shade on two channels
        Assert.True(Replicator.GasColourMoved(sent, 0x01848080u)); // a whole step on one
        Assert.True(Replicator.GasColourMoved(sent, 0x0180807Cu));
        Assert.True(Replicator.GasColourMoved(0, sent)); // the pipe gains its colour
        Assert.True(Replicator.GasColourMoved(sent, 0));
        Assert.True(Replicator.GasColourMoved(0x01000000u, 0x01000004u));
    }
}
