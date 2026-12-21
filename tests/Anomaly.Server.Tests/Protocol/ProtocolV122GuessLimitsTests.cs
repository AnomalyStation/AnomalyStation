using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

public class ProtocolV122GuessLimitsTests
{
    [Fact]
    public void TheGuessLimitsEndTheOwnBlock()
    {
        Delta d = Msg.Delta(9);
        d.Own.GuessLimits = OwnGuessLimits.NoPickup | OwnGuessLimits.NoDoorByHand;
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(OwnGuessLimits.All, back.Own.GuessLimits);
        var buffer = new byte[64];
        // flags 0, depth 0, nothing settled, the version 43 flags byte, then the limits
        byte[] bytes = buffer.AsSpan(0, Codec.EncodeOwnBlock(new OwnBlock { GuessLimits = OwnGuessLimits.NoPickup }, buffer)).ToArray();
        Assert.Equal(new byte[] { 0, 0, 0, 0, 1 }, bytes);
    }
}
