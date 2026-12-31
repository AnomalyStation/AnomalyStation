using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 147 (docs/ai/specs/protocol.md section 151): the dev menu asks which blocks of tiles the server keeps round a tile.</summary>
public class ProtocolV147Tests
{
    private static readonly BlockAt Middle = new(-3, 12, 2001);

    private static DevBlockReport Report(params DevBlock[] blocks)
    {
        var report = new DevBlockReport { Middle = Middle };
        report.Blocks.AddRange(blocks);
        return report;
    }

    private static DevBlock Block(int east, int north, int up, DevBlockKind kind = DevBlockKind.Built, int tiles = 256, int built = 7)
        => new(new BlockAt(Middle.X + east, Middle.Y + north, Middle.Z + up), kind, tiles, built);

    [Fact]
    public void The_blocks_round_a_tile_come_back_as_they_were_sent()
    {
        DevBlockReport sent = Report(Block(-3, -3, -4, DevBlockKind.Passing, 1, 0), Block(0, 0, 0, tiles: 256, built: 31), Block(1, 0, 0, DevBlockKind.Rim, 128, 0), Block(3, 3, 4, DevBlockKind.Whole, 256, 256));
        byte[] bytes = Codec.Encode(sent);
        Assert.Equal((byte)MessageId.DevBlockReport, bytes[0]);
        Assert.True(Codec.TryDecode(bytes, out DevBlockReport back, out ProtocolError error), error.ToString());
        Assert.Equal(sent.Middle, back.Middle);
        Assert.Equal(sent.Blocks, back.Blocks);
        Assert.Equal(bytes, Codec.Encode(back));
        for (int cut = 0; cut < bytes.Length; cut++)
            Assert.False(Codec.TryDecode(bytes.AsSpan(0, cut), out DevBlockReport _, out ProtocolError _));

        Assert.True(Codec.TryDecode(Codec.Encode(Report()), out DevBlockReport none, out _));
        Assert.Empty(none.Blocks);
    }

    [Fact]
    public void A_report_with_every_block_fits()
    {
        DevBlockReport full = Report((from up in Enumerable.Range(-Limits.DevBlockLevels, 2 * Limits.DevBlockLevels + 1) from north in Enumerable.Range(-3, 7) from east in Enumerable.Range(-3, 7) select Block(east, north, up, tiles: 256, built: 256)).ToArray());
        Assert.Equal(Limits.MaxDevBlocks, full.Blocks.Count);
        Assert.True(Codec.TryDecode(Codec.Encode(full), out DevBlockReport back, out ProtocolError error), error.ToString());
        Assert.Equal(full.Blocks, back.Blocks);
    }

    [Fact]
    public void What_no_server_reports_is_refused()
    {
        DevBlock[][] wrong =
        [
            [Block(4, 0, 0)], [Block(0, -4, 0)], [Block(0, 0, Limits.DevBlockLevels + 1)], // too far
            [Block(1, 0, 0), Block(0, 0, 0)], [Block(0, 0, 0), Block(0, 0, 0)], // out of order, twice
            [Block(0, 0, 0, tiles: 0, built: 0)], [Block(0, 0, 0, tiles: 257)], [Block(0, 0, 0, tiles: 6, built: 7)], [Block(0, 0, 0, (DevBlockKind)4)],
        ];
        Assert.All(wrong, blocks => Assert.Throws<ProtocolException>(() => Codec.Encode(Report(blocks))));

        // the same on the way in: the place, the kind and the counts of one block, at the end of the message
        byte[] good = Codec.Encode(Report(Block(0, 0, 0, tiles: 100, built: 7)));
        foreach ((int fromEnd, byte value) in new (int, byte)[] { (4, 0xFF), (3, 4), (2, 6), (2, 0) })
        {
            byte[] bad = [.. good];
            bad[^fromEnd] = value;
            Assert.False(Codec.TryDecode(bad, out DevBlockReport _, out ProtocolError error));
            Assert.Equal(ProtocolError.BadValue, error);
        }
    }

    [Fact]
    public void The_probe_has_a_tile_for_its_target()
    {
        var probe = new ActionMessage(7, ActionKind.DevBlockProbe, 0, ClickButton.None, ClickModifiers.None, null) { TargetKind = TargetKind.Turf, TurfX = -30, TurfY = 400, TurfZ = 1990 };
        Assert.True(Codec.TryDecode(Codec.Encode(probe), out ActionMessage back, out ProtocolError error), error.ToString());
        Assert.Equal((ActionKind.DevBlockProbe, -30, 400, 1990), (back.Kind, back.TurfX, back.TurfY, back.TurfZ));
        Assert.Throws<ProtocolException>(() => Codec.Encode(probe with { TargetKind = TargetKind.Entity, Target = 5 }));
    }
}
