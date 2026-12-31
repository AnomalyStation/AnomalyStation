using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 147 (MessagesV147.cs, docs/ai/specs/protocol.md section 151).
//
//   DevBlockProbe (action 36): [target: a turf]
//   DevBlockReport (server to client, Control): [u8 id = 53] [varint x] [varint y] [varuint z]     the block asked for
//     [count <= 3185] { [u16 its place: ((levels up + 32) * 7 + blocks north + 3) * 7 + blocks east + 3] [u8 kind 0..3] [varuint tiles 1..256] [varuint built <= tiles] }*
//
// Malformed: blocks out of the order of their places, a tile count outside 1..256, more built tiles than tiles, a kind above 3.

public static partial class Codec
{
    private const int DevBlockSide = 2 * Limits.DevBlockRadius + 1;
    private const int MinDevBlockBytes = 2 + 1 + 1 + 1;

    /// <summary>Encodes a <see cref="DevBlockReport"/> for the Control channel (at most <see cref="Limits.MaxDevBlockReportBytes"/>).</summary>
    public static int Encode(DevBlockReport message, Span<byte> destination)
    {
        ArgumentNullException.ThrowIfNull(message);
        var w = new WireWriter(destination);
        w.WriteMessageId(MessageId.DevBlockReport);
        BlockAt middle = message.Middle;
        CheckBlock(middle);
        w.WriteVarInt(middle.X);
        w.WriteVarInt(middle.Y);
        w.WriteVarUInt((ulong)middle.Z);
        w.WriteCount(message.Blocks.Count, Limits.MaxDevBlocks);
        int last = -1;
        foreach (DevBlock block in message.Blocks)
        {
            (int east, int north, int up) = (block.At.X - middle.X, block.At.Y - middle.Y, block.At.Z - middle.Z);
            if (Math.Abs(east) > Limits.DevBlockRadius || Math.Abs(north) > Limits.DevBlockRadius || Math.Abs(up) > Limits.DevBlockLevels)
                throw Bad("a dev block outside its report");
            int place = ((up + Limits.DevBlockLevels) * DevBlockSide + north + Limits.DevBlockRadius) * DevBlockSide + east + Limits.DevBlockRadius;
            CheckDevBlock(place, last, block.Kind, block.Tiles, block.Built);
            last = place;
            w.WriteUInt16((ushort)place);
            w.WriteByte((byte)block.Kind);
            w.WriteVarUInt((ulong)block.Tiles);
            w.WriteVarUInt((ulong)block.Built);
        }
        return Finish(ref w, Limits.MaxDevBlockReportBytes);
    }

    /// <summary>The encoded <see cref="DevBlockReport"/>.</summary>
    public static byte[] Encode(DevBlockReport message) => EncodeToArray(Limits.MaxDevBlockReportBytes, (Span<byte> buffer) => Encode(message, buffer));

    /// <summary>Decodes a <see cref="DevBlockReport"/>.</summary>
    public static bool TryDecode(ReadOnlySpan<byte> message, out DevBlockReport value, out ProtocolError error)
    {
        value = null;
        if (!Begin(message, MessageId.DevBlockReport, Limits.MaxDevBlockReportBytes, out error))
            return false;
        try
        {
            var r = new WireReader(message[1..]);
            long x = r.ReadVarInt(), y = r.ReadVarInt();
            ulong z = r.ReadVarUInt();
            if (Math.Abs(x) > Limits.MaxTile || Math.Abs(y) > Limits.MaxTile || z > Limits.MaxMapLevels)
                throw Bad("a dev block report round a block outside the map's range");
            var middle = new BlockAt((int)x, (int)y, (int)z);
            CheckBlock(middle);
            var result = new DevBlockReport { Middle = middle };
            int count = r.ReadCount(Limits.MaxDevBlocks, MinDevBlockBytes);
            result.Blocks.Capacity = count;
            for (int i = 0, last = -1; i < count; i++)
            {
                int place = r.ReadUInt16();
                var kind = (DevBlockKind)r.ReadByte();
                ulong tiles = r.ReadVarUInt(), built = r.ReadVarUInt();
                if (tiles > BlockAt.Cells || built > BlockAt.Cells)
                    throw Bad("a dev block of more tiles than a block has");
                CheckDevBlock(place, last, kind, (int)tiles, (int)built);
                last = place;
                int east = place % DevBlockSide - Limits.DevBlockRadius, north = place / DevBlockSide % DevBlockSide - Limits.DevBlockRadius;
                int up = place / DevBlockSide / DevBlockSide - Limits.DevBlockLevels;
                result.Blocks.Add(new DevBlock(new BlockAt(middle.X + east, middle.Y + north, middle.Z + up), kind, (int)tiles, (int)built));
            }
            r.ExpectEnd();
            value = result;
            return true;
        }
        catch (ProtocolException e)
        {
            error = e.Error;
            return false;
        }
    }

    private static void CheckBlock(BlockAt at)
    {
        if (at.Z is < 1 or > Limits.MaxMapLevels || !Limits.IsTile(at.West, at.South))
            throw Bad("a dev block report round a block outside the map's range");
    }

    private static void CheckDevBlock(int place, int last, DevBlockKind kind, int tiles, int built)
    {
        if (place <= last || place >= Limits.MaxDevBlocks)
            throw Bad("the blocks of a dev block report are not in their order");
        if (kind > DevBlockKind.Passing || tiles is < 1 or > BlockAt.Cells || built < 0 || built > tiles)
            throw Bad("a dev block of a kind or with counts that no block has");
    }
}
