using Anomaly.Protocol;
using Anomaly.Server.Tests.Integration;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 119 (docs/ai/specs/protocol.md section 123): the ServerFile message, a file of the server's to a client, and the checks that keep
/// it to the kinds the client takes (an Ogg or WAV sound under a server sound folder, or a sound or a map's text to save under a plain name).
/// </summary>
public class ProtocolV119Tests
{
    private static readonly byte[] Wav = [.. "RIFF"u8, 4, 0, 0, 0, .. "WAVE"u8];
    private static readonly byte[] MapText = "// an .as3dmap\nturf 1 1 1 /turf/open/floor/iron\n"u8.ToArray();

    [Fact]
    public void A_server_file_round_trips_for_each_kind_it_allows()
    {
        Assert.True(ProtocolVersion.Current >= 119);
        byte[] ogg = OggFixture.Make();
        foreach (var message in new[]
        {
            new ServerFileMessage(ServerFileKind.Sound, "config/jukebox_music/sounds/song.ogg", ogg),
            new ServerFileMessage(ServerFileKind.Sound, "config/jukebox_music/sounds/beep.wav", Wav),
            new ServerFileMessage(ServerFileKind.Save, "song.ogg", ogg),
            new ServerFileMessage(ServerFileKind.Save, "Beep.WAV", Wav),
            new ServerFileMessage(ServerFileKind.Save, "box station.as3dmap", MapText),
            new ServerFileMessage(ServerFileKind.Save, "alice_preferences_Dec_18_2026_10-00-00.json", MapText),
        })
        {
            byte[] bytes = Codec.Encode(message);
            Assert.True(Codec.TryPeekId(bytes, out MessageId id));
            Assert.Equal(MessageId.ServerFile, id);
            Assert.True(Codec.TryDecode(bytes, out ServerFileMessage decoded, out ProtocolError error), error.ToString());
            Assert.Equal((message.Kind, message.Name), (decoded.Kind, decoded.Name));
            Assert.Equal(message.Bytes, decoded.Bytes);
            Assert.Equal(bytes, Codec.Encode(decoded));
        }
    }

    [Theory]
    [InlineData(ServerFileKind.Sound, "sound/machines/airlock.ogg")] // the client's own sounds are never sent
    [InlineData(ServerFileKind.Sound, "config/jukebox_music/sounds/")]
    [InlineData(ServerFileKind.Sound, "config/jukebox_music/sounds/../../server.txt")]
    [InlineData(ServerFileKind.Sound, "config/jukebox_music/sounds/a\\b.ogg")]
    [InlineData(ServerFileKind.Save, "../song.ogg")]
    [InlineData(ServerFileKind.Save, "music/song.ogg")]
    [InlineData(ServerFileKind.Save, "C:song.ogg")]
    [InlineData(ServerFileKind.Save, ".ogg")]
    [InlineData(ServerFileKind.Save, "song.exe")]
    [InlineData(ServerFileKind.Save, "song.ogg.bat")]
    [InlineData(ServerFileKind.Save, "so\nng.ogg")]
    [InlineData(ServerFileKind.Save, "")]
    [InlineData((ServerFileKind)2, "song.ogg")]
    public void A_name_outside_what_the_kind_allows_is_refused(ServerFileKind kind, string name)
    {
        byte[] ogg = OggFixture.Make();
        Assert.NotNull(ServerFileMessage.Check(kind, name, ogg));
        Assert.Throws<ProtocolException>(() => Codec.Encode(new ServerFileMessage(kind, name, ogg)));
    }

    [Fact]
    public void Contents_that_do_not_match_the_kind_or_are_over_the_cap_are_refused_both_ways()
    {
        byte[] ogg = OggFixture.Make();
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Sound, "config/jukebox_music/sounds/a.ogg", "this is no sound"u8));
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.ogg", MapText));
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.as3dmap", [.. MapText, 0])); // a NUL: not text
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.as3dmap", [0xC3, 0x28])); // not UTF-8
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.json", [.. MapText, 0]));
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.json", [0xC3, 0x28]));
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.ogg", ReadOnlySpan<byte>.Empty));
        Assert.NotNull(ServerFileMessage.Check(ServerFileKind.Save, "a.ogg", new byte[Limits.MaxServerFileBytes + 1]));

        // a decoder refuses what an encoder would: a valid message with its kind byte changed, and one with its file's first byte changed
        byte[] bytes = Codec.Encode(new ServerFileMessage(ServerFileKind.Save, "a.ogg", ogg));
        bytes[1] = 2;
        Assert.False(Codec.TryDecode(bytes, out ServerFileMessage _, out ProtocolError error));
        Assert.Equal(ProtocolError.BadValue, error);
        bytes[1] = 0; // a sound named a.ogg: not under a server sound folder
        Assert.False(Codec.TryDecode(bytes, out ServerFileMessage _, out _));
        bytes[1] = 1;
        bytes[^ogg.Length] = (byte)'X';
        Assert.False(Codec.TryDecode(bytes, out ServerFileMessage _, out _));
        Assert.False(Codec.TryDecode(bytes.AsSpan(0, bytes.Length - 1), out ServerFileMessage _, out _));
    }
}
