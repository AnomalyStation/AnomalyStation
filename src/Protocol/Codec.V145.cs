using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 145 (MessagesV145.cs, docs/ai/specs/protocol.md section 149): coordinates that reach beyond a field, and open space in the MapGrid.
//
//   a tile's x or y:             [varuint] from 1 on; below 1, only in open space, [u8 0] [varuint how far below 0]
//   the same in one byte:        [u8 1..255] inside a field, else [u8 0] [varint]
//   a position (1/256 tile):     [u16 x] [u16 y] inside a field, else [u16 0xFFFF] [varint x] [varint y]
//   MapGrid, after the grown-from size:
//     [count] { [varuint lowest level] [varuint levels - 1] [count fields] [varuint first field's level - the lowest, with fields] [4 tiles: west, south, east, north] [varuint rim] }*
//     and with grids: [count] { [varint x] [varint y] [varuint z] }*     the blocks
//   MapGrid, at its end, with grids: the plain tile, [varuint type] [varuint appearance] [varuint flags] [varuint base light] [varuint shape]
//
// Malformed: a coordinate past Limits.MinTile or MaxTile, one that is not in its shortest form, grids that overlap or lie outside the levels, more fields than
// Limits.MaxMapFields, a block twice or without a tile of open space, blocks in a growth, a plain tile whose parts are outside their tables.

public static partial class Codec
{
    private const ushort FarPos = ushort.MaxValue; // (no position inside a field has it)
    private const int MaxPosBytes = 2 + 4 + 4;
    private const int MinGridBytes = 8, MaxGridBytes = 8 * 5, MinBlockBytes = 3, MaxBlockBytes = 3 * 5, MaxPlainBytes = 5 * 5;

    // ---- tiles ----

    private static void CheckTile(long value, string what)
    {
        if (value < Limits.MinTile || value > Limits.MaxTile)
            throw Bad(what + " of " + value + " is outside " + Limits.MinTile + ".." + Limits.MaxTile);
    }

    private static void WriteTile(ref WireWriter w, int value, string what)
    {
        CheckTile(value, what);
        if (value < 1)
            w.WriteByte(0);
        w.WriteVarUInt((ulong)Math.Abs(value));
    }

    private static int ReadTile(ref WireReader r, string what)
    {
        ulong value = r.ReadVarUInt();
        bool below = value == 0;
        if (below)
            value = r.ReadVarUInt();
        if (value > int.MaxValue)
            throw Bad(what + " is out of range");
        int tile = below ? -(int)value : (int)value;
        CheckTile(tile, what);
        return tile;
    }

    // In one byte inside a field, which nearly all are.
    private static void WriteByteTile(ref WireWriter w, int value, string what)
    {
        CheckTile(value, what);
        bool near = value is >= 1 and <= Limits.MaxMapSize;
        w.WriteByte(near ? (byte)value : (byte)0);
        if (!near)
            w.WriteVarInt(value);
    }

    private static int ReadByteTile(ref WireReader r, string what)
    {
        int near = r.ReadByte();
        if (near != 0)
            return near;
        long far = r.ReadVarInt();
        CheckTile(far, what);
        if (far is >= 1 and <= Limits.MaxMapSize)
            throw Bad(what + " inside a field in the form of one outside");
        return (int)far;
    }

    private static int ReadLevel(ref WireReader r, string what) => ReadRanged(ref r, 1, Limits.MaxMapLevels, what);

    private static void WriteCell(ref WireWriter w, int x, int y, int z)
    {
        WriteTile(ref w, x, "a tile's x");
        WriteTile(ref w, y, "a tile's y");
        w.WriteVarUInt(CheckLevel(z));
    }

    private static void ReadCell(ref WireReader r, out int x, out int y, out int z)
    {
        x = ReadTile(ref r, "a tile's x");
        y = ReadTile(ref r, "a tile's y");
        z = ReadLevel(ref r, "a tile's level");
    }

    private static ulong CheckLevel(int z)
    {
        if (z < 1 || z > Limits.MaxMapLevels)
            throw Bad("a level " + z + " outside 1.." + Limits.MaxMapLevels);
        return (ulong)z;
    }

    // ---- positions, in 1/256 tile ----

    private static bool IsInField(int x, int y)
        => MotionMath.TileOf(x) is >= 1 and <= Limits.MaxMapSize && MotionMath.TileOf(y) is >= 1 and <= Limits.MaxMapSize;

    private static void CheckPos(long x, long y)
    {
        if (x < Limits.MinPosSubunits || x > Limits.MaxPosSubunits || y < Limits.MinPosSubunits || y > Limits.MaxPosSubunits)
            throw Bad("a position of " + x + "," + y + " (1/256 tile) is outside the range of a map");
    }

    private static void WritePos(ref WireWriter w, int x, int y)
    {
        CheckPos(x, y);
        if (IsInField(x, y))
        {
            w.WriteUInt16((ushort)x);
            w.WriteUInt16((ushort)y);
            return;
        }
        w.WriteUInt16(FarPos);
        w.WriteVarInt(x);
        w.WriteVarInt(y);
    }

    private static void ReadPos(ref WireReader r, out int x, out int y) => ReadPos(ref r, r.ReadUInt16(), out x, out y);

    private static void ReadPos(ref WireReader r, ushort first, out int x, out int y)
    {
        bool far = first == FarPos;
        long east = far ? r.ReadVarInt() : first, north = far ? r.ReadVarInt() : r.ReadUInt16();
        CheckPos(east, north);
        (x, y) = ((int)east, (int)north);
        if (IsInField(x, y) == far)
            throw Bad("a position of " + x + "," + y + " (1/256 tile) is not in the form that its place has");
    }

    // ---- open space in a MapGrid ----

    private static long MaxOpenSpaceBytes(MapGrid m) => 10 + (long)m.Grids.Count * MaxGridBytes + (long)m.Blocks.Count * MaxBlockBytes + MaxPlainBytes;

    private static void WriteGrids(ref WireWriter w, MapGrid m)
    {
        CheckGrids(m);
        w.WriteCount(m.Grids.Count, Limits.MaxMapGrids);
        foreach (TileGrid g in m.Grids)
        {
            int fields = Math.Max(0, g.FieldHigh - g.FieldLow + 1);
            w.WriteVarUInt((ulong)g.Low);
            w.WriteVarUInt((ulong)(g.High - g.Low));
            w.WriteVarUInt((ulong)fields);
            if (fields > 0)
                w.WriteVarUInt((ulong)(g.FieldLow - g.Low));
            WriteTile(ref w, g.MinX, "a grid's west end");
            WriteTile(ref w, g.MinY, "a grid's south end");
            WriteTile(ref w, g.MaxX, "a grid's east end");
            WriteTile(ref w, g.MaxY, "a grid's north end");
            w.WriteVarUInt((ulong)g.Rim);
        }
        if (m.Grids.Count == 0)
            return;
        CheckBlocks(m);
        w.WriteCount(m.Blocks.Count, Limits.MaxMapBlocks);
        foreach (BlockAt block in m.Blocks)
        {
            w.WriteVarInt(block.X);
            w.WriteVarInt(block.Y);
            w.WriteVarUInt((ulong)block.Z);
        }
    }

    private static void ReadGrids(ref WireReader r, MapGrid m)
    {
        int grids = r.ReadCount(Limits.MaxMapGrids, MinGridBytes);
        for (int i = 0; i < grids; i++)
        {
            int low = ReadRanged(ref r, 1, m.Levels, "a grid's lowest level");
            int high = low + ReadRanged(ref r, 0, m.Levels - low, "a grid's levels");
            int fields = ReadRanged(ref r, 0, high - low + 1, "a grid's fields");
            (int first, int last) = (1, 0);
            if (fields > 0)
                last = (first = low + ReadRanged(ref r, 0, high - low + 1 - fields, "a grid's first field")) + fields - 1;
            int west = ReadTile(ref r, "a grid's west end"), south = ReadTile(ref r, "a grid's south end");
            int east = ReadTile(ref r, "a grid's east end"), north = ReadTile(ref r, "a grid's north end");
            m.Grids.Add(new TileGrid(low, high, first, last, west, south, east, north, ReadRanged(ref r, 0, Limits.MaxMapSize, "a grid's rim")));
        }
        CheckGrids(m);
        if (grids == 0)
            return;
        int blocks = r.ReadCount(Limits.MaxMapBlocks, MinBlockBytes);
        m.Blocks.Capacity = blocks;
        for (int i = 0; i < blocks; i++)
        {
            long x = r.ReadVarInt(), y = r.ReadVarInt();
            if (x is < short.MinValue or > short.MaxValue || y is < short.MinValue or > short.MaxValue)
                throw Bad("a block of open space is out of range");
            m.Blocks.Add(new BlockAt((int)x, (int)y, ReadLevel(ref r, "a block's level")));
        }
        CheckBlocks(m);
    }

    private static void CheckGrids(MapGrid m)
    {
        int over = 0;
        foreach (TileGrid g in m.Grids)
        {
            bool fields = g.FieldHigh >= g.FieldLow;
            if (g.Low <= over || g.High < g.Low || g.High > m.Levels || fields && (g.FieldLow < g.Low || g.FieldHigh > g.High))
                throw Bad("a grid of open space whose levels are another's, or none of the map's");
            if (g.MinX > g.MaxX || g.MinY > g.MaxY || g.Rim < 0 || g.Rim > Limits.MaxMapSize)
                throw Bad("a grid of open space without a tile, or with a rim over " + Limits.MaxMapSize);
            over = g.High;
        }
        if (m.FieldCount > Limits.MaxMapFields)
            throw Bad("a MapGrid of " + m.FieldCount + " levels that are stored whole, over " + Limits.MaxMapFields);
        if (m.Grids.Count == 0 && (m.Blocks.Count > 0 || m.Plain != default))
            throw Bad("a MapGrid without open space that says something of it");
    }

    private static void CheckBlocks(MapGrid m)
    {
        if (m.Blocks.Count == 0)
            return;
        if (m.IsGrowth)
            throw Bad("a map growth with blocks of open space, which its receiver has");
        var map = new MapCells(m.Width, m.Height, m.Levels, m.Grids);
        var seen = new HashSet<BlockAt>();
        foreach (BlockAt block in m.Blocks)
            if (!map.IsOpen(block) || !seen.Add(block))
                throw Bad("a block of open space twice, or without a tile of open space");
    }

    private static void WritePlain(ref WireWriter w, MapGrid m)
    {
        if (m.Grids.Count == 0)
            return;
        CheckPlain(m);
        w.WriteVarUInt((ulong)m.Plain.TypeIndex);
        w.WriteVarUInt(m.Plain.Appearance);
        w.WriteVarUInt(m.Plain.Flags);
        w.WriteVarUInt(m.Plain.BaseLight);
        w.WriteVarUInt(m.Plain.Shape);
    }

    private static void ReadPlain(ref WireReader r, MapGrid m)
    {
        if (m.Grids.Count == 0)
            return;
        m.Plain = new TileState(ReadRanged(ref r, 0, Limits.MaxTypeTableEntries, "plain space's type"), (uint)ReadRanged(ref r, 0, Limits.MaxAppearanceTableEntries, "plain space's appearance"),
            (ushort)ReadRanged(ref r, 0, ushort.MaxValue, "plain space's flags"), (ushort)ReadRanged(ref r, 0, ushort.MaxValue, "plain space's base light"),
            (ushort)ReadRanged(ref r, 0, ushort.MaxValue, "plain space's shape"), false);
        CheckPlain(m);
    }

    private static void CheckPlain(MapGrid m)
    {
        TileState plain = m.Plain;
        if (plain.Solid || plain.TypeIndex < 0 || plain.TypeIndex >= m.TurfTypes.Count || plain.Appearance > (uint)Limits.MaxAppearanceTableEntries
            || (plain.Flags & ~CellFlags.All) != 0 || plain.BaseLight > m.BaseLights.Count || plain.Shape > m.Shapes.Count)
            throw Bad("a MapGrid whose plain space is solid, or has something outside its table");
    }
}
