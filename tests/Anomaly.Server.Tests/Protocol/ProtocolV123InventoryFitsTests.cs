using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

public class ProtocolV123InventoryFitsTests
{
    [Fact]
    public void TheAskAndTheAnswerRoundTrip()
    {
        Assert.True(Codec.TryDecode(Codec.Encode(new InventoryFitsAskMessage(77)), out InventoryFitsAskMessage ask, out ProtocolError error), error.ToString());
        Assert.Equal(77, ask.Item);
        var fits = new InventoryFitsMessage
        {
            Item = 77, Slots = 0x8000 | 0x10000, Hands = 0b10, Storages = new long[] { 5, 9 }, StripWindow = 3, StripKeys = new[] { "left_hand", "left_pocket" },
        };
        byte[] bytes = Codec.Encode(fits);
        Assert.Equal(MessageId.InventoryFits, (MessageId)bytes[0]);
        Assert.True(Codec.TryDecode(bytes, out InventoryFitsMessage back, out error), error.ToString());
        Assert.Equal(fits.ToString(), back.ToString());
        Assert.True(back.FitsHand(2));
        Assert.False(back.FitsHand(1));
        Assert.Equal(bytes, Codec.Encode(back));
    }

    [Fact]
    public void AnAnswerOutOfRangeIsRefused()
    {
        Assert.Throws<ProtocolException>(() => Codec.Encode(new InventoryFitsAskMessage(0)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new InventoryFitsMessage { Item = 1, Slots = 0x2000 })); // the hands' bit is no worn slot
        Assert.Throws<ProtocolException>(() => Codec.Encode(new InventoryFitsMessage { Item = 1, StripKeys = new[] { "head" } })); // keys without a window
        Assert.Throws<ProtocolException>(() => Codec.Encode(new InventoryFitsMessage { Item = 1, Storages = new long[] { 0 } }));
        Assert.False(Codec.TryDecode(new byte[] { (byte)MessageId.InventoryFitsAsk, 0 }, out InventoryFitsAskMessage _, out _));
    }
}
