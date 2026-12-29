using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 136: the private block says how far a hand reaches when that is not the default.</summary>
public class ProtocolV136Tests
{
    [Fact]
    public void AHandsReachOtherThanTheDefaultIsSentInCentimetres()
    {
        Delta d = Msg.Delta(9);
        d.Own.HandReachCm = 235;
        d.Own.GuessLimits = OwnGuessLimits.NoDoorByHand;
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(d.Own, back.Own);
        var buffer = new byte[64];
        // flags 0, depth 0, nothing settled, no version 43 flag, then the byte of guess limits with bit 64 and 235 as a varuint
        byte[] block = buffer.AsSpan(0, Codec.EncodeOwnBlock(new OwnBlock { HandReachCm = 235 }, buffer)).ToArray();
        Assert.Equal(new byte[] { 0, 0, 0, 0, 64, 0xEB, 0x01 }, block);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 0 }, buffer.AsSpan(0, Codec.EncodeOwnBlock(new OwnBlock(), buffer)).ToArray());
        foreach (int wrong in new[] { OwnBlock.MinHandReachCm - 1, OwnBlock.MaxHandReachCm + 1 })
        {
            d.Own.HandReachCm = wrong;
            Assert.Throws<ProtocolException>(() => Codec.Encode(d));
        }
    }
}
