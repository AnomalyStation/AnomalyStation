using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 117 (docs/ai/specs/protocol.md section 121): the ObjectRange action, the client's object distance in chunks.</summary>
public class ProtocolV117Tests
{
    private static ActionMessage Range(int chunks) => new(7, ActionKind.ObjectRange, 0, ClickButton.None, ClickModifiers.None, null) { ObjectChunks = chunks };

    [Fact]
    public void TheRangeHasItsBytesAndRoundTrips()
    {
        Assert.True(ProtocolVersion.Current >= 117);
        Assert.Equal(34, (int)ActionKind.ObjectRange);
        Assert.True(ActionKinds.Last >= ActionKind.ObjectRange); // version 125: Language follows it
        Assert.Equal(new byte[] { 10, 7, 34, 6 }, Codec.Encode(Range(6))); // id 10, seq 7, kind 34, six chunks
        Assert.True(Codec.TryDecode(Codec.Encode(Range(ObjectRange.MaxChunks)), out ActionMessage back, out ProtocolError error), error.ToString());
        Assert.Equal((ActionKind.ObjectRange, ObjectRange.MaxChunks), (back.Kind, back.ObjectChunks));
    }

    [Fact]
    public void TheRangeIsWithinItsBoundsAndOnItsOwnAction()
    {
        Assert.Throws<ProtocolException>(() => Codec.Encode(Range(ObjectRange.MinChunks - 1)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(Range(ObjectRange.MaxChunks + 1)));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new ActionMessage(7, ActionKind.Emote, 0, ClickButton.None, ClickModifiers.None, "wave") { ObjectChunks = 4 }));
        Assert.False(Codec.TryDecode(new byte[] { 10, 7, 34, (byte)(ObjectRange.MaxChunks + 1) }, out ActionMessage _, out _));
        Assert.False(Codec.TryDecode(new byte[] { 10, 7, 34, 1 }, out ActionMessage _, out _));
    }
}
