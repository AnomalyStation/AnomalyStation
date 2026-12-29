using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 127 (MessagesV127.cs):
//   [shape] = [u8 1: open, + 2 * the direction its stairs go up in (version 128), + 32: not open, but a flier goes through (version 132)] [count] { [u8 west + 128] [u8 south + 128] [u8 east + 127] [u8 north + 127] [varuint bottom] [varuint top] [varuint pass flags] [u8 kind] [u8 thing] }*
//   MapGrid, after the starlight: [count] { [shape] }*  [count] { [varuint run length] [varuint number] }* (none, or covering every cell)
//   Delta, two more parts of the version-3 byte: 64 new shapes, [varuint first number] [count] { [shape] }*; 128 changes, [count] { [cell] [varuint number] }*

public static partial class Codec
{
    private const int V3NewShapes = 64, V3ShapeChanges = 128;
    private const int MinShapeBoxBytes = 9, MaxShapeBoxBytes = 15, ThroughBit = 32;
    private const BoxKind BothGates = BoxKind.GateNorthSouth | BoxKind.GateEastWest;

    private static long MaxShapeBytes(List<WalkTile> shapes)
    {
        long size = 10;
        foreach (WalkTile shape in shapes)
            size += 11 + (long)shape.All.Length * MaxShapeBoxBytes;
        return size;
    }

    private static void WriteShape(ref WireWriter w, WalkTile shape)
    {
        w.WriteByte((byte)((shape.Open ? 1 : shape.Through ? ThroughBit : 0) | shape.Rise << 1));
        w.WriteCount(shape.All.Length, Limits.MaxShapeBoxes);
        foreach (WalkBox box in shape.All)
        {
            CheckBox(in box);
            w.WriteByte((byte)(box.West + 128));
            w.WriteByte((byte)(box.South + 128));
            w.WriteByte((byte)(box.East + 127));
            w.WriteByte((byte)(box.North + 127));
            w.WriteVarUInt((ulong)box.Bottom);
            w.WriteVarUInt((ulong)box.Top);
            w.WriteVarUInt(box.Passes);
            w.WriteByte((byte)box.Kind);
            w.WriteByte(box.Thing);
        }
    }

    private static WalkTile ReadShape(ref WireReader r)
    {
        byte way = r.ReadByte();
        bool open = (way & 1) != 0, through = (way & ThroughBit) != 0;
        var rise = (byte)(way >> 1 & 15);
        if (rise is not (MotionDir.None or MotionDir.North or MotionDir.South or MotionDir.East or MotionDir.West) || way >= 2 * ThroughBit)
            throw Bad("a tile whose stairs go up in no direction there is");
        if (open && through)
            throw Bad("a tile without a floor that says a flier goes through it");
        var boxes = new WalkBox[r.ReadCount(Limits.MaxShapeBoxes, MinShapeBoxBytes)];
        for (int i = 0; i < boxes.Length; i++)
        {
            int west = r.ReadByte() - 128, south = r.ReadByte() - 128, east = r.ReadByte() - 127, north = r.ReadByte() - 127;
            int bottom = ReadRanged(ref r, 0, short.MaxValue, "a box's bottom"), top = ReadRanged(ref r, 0, short.MaxValue, "a box's top");
            int passes = ReadRanged(ref r, 0, ushort.MaxValue, "a box's pass flags");
            boxes[i] = new WalkBox((short)west, (short)south, (short)east, (short)north, (short)bottom, (short)top, (ushort)passes, (BoxKind)r.ReadByte(), r.ReadByte());
            CheckBox(in boxes[i]);
        }
        return new WalkTile(boxes, open, rise, through);
    }

    private static void CheckBox(in WalkBox box)
    {
        if (box.West < -128 || box.South < -128 || box.East > 128 || box.North > 128 || box.West >= box.East || box.South >= box.North || box.Bottom < 0 || box.Bottom > box.Top)
            throw Bad("a box outside its tile, or without a size");
        if ((box.Kind & BothGates) == BothGates)
            throw Bad("the end of a door that one goes through both ways");
    }

    private static long MaxMapGridV127Size(MapGrid m) => MaxShapeBytes(m.Shapes) + 10 + (long)m.ShapeRuns.Count * MaxTurfRunBytes;

    private static void WriteMapGridV127(ref WireWriter w, MapGrid m, int cells)
    {
        w.WriteCount(m.Shapes.Count, Limits.MaxShapeEntries);
        foreach (WalkTile shape in m.Shapes)
            WriteShape(ref w, shape);
        WriteValueRuns(ref w, m.ShapeRuns, cells, m.Shapes.Count, "shape");
    }

    private static void ReadMapGridV127(ref WireReader r, MapGrid m, int cells)
    {
        int shapes = r.ReadCount(Limits.MaxShapeEntries, 2);
        m.Shapes.Capacity = shapes;
        for (int i = 0; i < shapes; i++)
            m.Shapes.Add(ReadShape(ref r));
        ReadValueRuns(ref r, m.ShapeRuns, cells, shapes, "shape");
    }

    private static long MaxDeltaV127Size(Delta d) => 10 + MaxShapeBytes(d.NewShapes) + 10 + (long)d.CellShapeChanged.Count * (5 + 5 + 5 + 3 + 1);

    private static void WriteDeltaV127(ref WireWriter w, Delta d, int parts)
    {
        if ((parts & V3NewShapes) != 0)
        {
            if (d.FirstNewShape < 1 || (long)d.FirstNewShape - 1 + d.NewShapes.Count > Limits.MaxShapeEntries)
                throw new ProtocolException(ProtocolError.CountTooLarge, "the table of shapes would pass " + Limits.MaxShapeEntries + " entries");
            w.WriteVarUInt(d.FirstNewShape);
            w.WriteCount(d.NewShapes.Count, Limits.MaxNewShapesPerDelta);
            foreach (WalkTile shape in d.NewShapes)
                WriteShape(ref w, shape);
        }

        if ((parts & V3ShapeChanges) != 0)
        {
            w.WriteCount(d.CellShapeChanged.Count, Limits.MaxCellChangesPerDelta);
            foreach (CellShapeChange c in d.CellShapeChanged)
            {
                if (c.Shape > Limits.MaxShapeEntries)
                    throw Bad("a shape change names an entry outside its table");
                WriteCell(ref w, c.X, c.Y, c.Z);
                w.WriteVarUInt(c.Shape);
                w.WriteByte(c.In);
            }
        }
    }

    private static void ReadDeltaV127(ref WireReader r, Delta d, int parts, int cellBudget)
    {
        if ((parts & V3NewShapes) != 0)
        {
            d.FirstNewShape = (uint)ReadRanged(ref r, 1, Limits.MaxShapeEntries, "a Delta first new shape");
            int n = r.ReadCount(Math.Min(Limits.MaxNewShapesPerDelta, Limits.MaxShapeEntries - (int)d.FirstNewShape + 1), 2);
            if (n == 0) throw Bad("a Delta flags new shapes and has none");
            d.NewShapes.Capacity = n;
            for (int i = 0; i < n; i++)
                d.NewShapes.Add(ReadShape(ref r));
        }

        if ((parts & V3ShapeChanges) != 0)
        {
            int n = r.ReadCount(cellBudget, MinCellChangeBytes);
            if (n == 0) throw Bad("a Delta flags shape changes and has none");
            d.CellShapeChanged.Capacity = n;
            for (int i = 0; i < n; i++)
            {
                ReadCell(ref r, out int x, out int y, out int z);
                d.CellShapeChanged.Add(new CellShapeChange(x, y, z, (ushort)ReadRanged(ref r, 0, Limits.MaxShapeEntries, "a cell's shape"), r.ReadByte()));
            }
        }
    }
}
