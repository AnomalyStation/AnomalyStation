using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 119: the key layout message (id 47): a round trip, the bounds a forged one breaks, and the client's layout of its default keys.</summary>
public class ProtocolV119KeyLayoutTests
{
    [Fact]
    public void ALayoutRoundTrips()
    {
        var layout = new KeyLayoutMessage(new[] { new KeyLayoutEntry("drop_item", new[] { "Q" }), new KeyLayoutEntry("look up", new[] { "L", "CtrlL" }), new KeyLayoutEntry("rest", Array.Empty<string>()) });
        Assert.True(Codec.TryDecode(Codec.Encode(layout), out KeyLayoutMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(layout.Entries.Select(e => (e.Name, string.Join(',', e.Keys))), back.Entries.Select(e => (e.Name, string.Join(',', e.Keys))));
        Assert.Equal(MessageId.KeyLayout, (MessageId)Codec.Encode(layout)[0]);
    }

    [Fact]
    public void ABadNameKeyOrCountIsNotEncodedAndNotDecoded()
    {
        Assert.Throws<ProtocolException>(() => Codec.Encode(new KeyLayoutMessage(new[] { new KeyLayoutEntry("drop item!", new[] { "Q" }) })));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new KeyLayoutMessage(new[] { new KeyLayoutEntry("rest", new[] { "a b" }) })));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new KeyLayoutMessage(new[] { new KeyLayoutEntry("rest", new[] { "A", "B", "C", "D" }) })));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new KeyLayoutMessage(Enumerable.Range(0, Limits.MaxKeyLayoutEntries + 1).Select(i => new KeyLayoutEntry("k" + i, new[] { "A" })).ToArray())));

        // a forged count: 200 entries and no bytes for them
        Assert.False(Codec.TryDecode(new byte[] { (byte)MessageId.KeyLayout, 200, 1 }, out KeyLayoutMessage _, out ProtocolError error));
        Assert.Equal(ProtocolError.CountTooLarge, error);
        // trailing bytes
        byte[] ok = Codec.Encode(new KeyLayoutMessage(Array.Empty<KeyLayoutEntry>()));
        Assert.False(Codec.TryDecode(ok.Append((byte)0).ToArray(), out KeyLayoutMessage _, out ProtocolError _));
        Assert.False(Codec.TryDecode(Array.Empty<byte>(), out KeyLayoutMessage _, out ProtocolError _));
    }

    [Fact]
    public void TheClientsDefaultKeysAreNamedInTgsForm()
    {
        KeyLayoutMessage layout = KeyLayouts.Of(KeyBindings.Defaults());
        string[] KeysOf(string name) => layout.Entries.Single(e => e.Name == name).Keys;
        Assert.Equal(new[] { "Q" }, KeysOf("drop_item"));
        Assert.Equal(new[] { "X" }, KeysOf("swap_hands"));
        Assert.Equal(new[] { "R" }, KeysOf("toggle_throw_mode"));
        Assert.Equal(new[] { "G" }, KeysOf("Give_Item")); // a tg datum the default layout binds
        Assert.Equal(new[] { "H", "Delete" }, KeysOf("stop_pulling"));
        Assert.Equal("Numpad8", KeyLayouts.Combo("Kp8"));
        Assert.Null(KeyLayouts.Combo("MouseLeft"));
        Assert.Null(KeyLayouts.Combo("Shift"));
        Assert.True(Codec.TryDecode(Codec.Encode(layout), out KeyLayoutMessage _, out ProtocolError error), error.ToString());
    }
}
