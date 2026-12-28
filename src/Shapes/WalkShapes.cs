using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;

namespace Anomaly.Shapes;

/// <summary>Whom a walk shape stops.</summary>
public enum Stops : byte
{
    Nobody,

    /// <summary>Things that are pushed, pulled or thrown, but no creature (a chair, a bed).</summary>
    Things,

    Everybody,
}

/// <summary>The ways a wall goes on past a thing that stands in it: walls, windows, doors or tables on both opposite sides.</summary>
[Flags]
public enum WallLine : byte
{
    None = 0,
    EastWest = 1,
    NorthSouth = 2,
}

/// <summary>
/// The walk shape of a thing: what moving bodies bump into (docs/ai/specs/real-3d.md, section 5.1). Plain boxes in subunits of the level's frame (east, up from the
/// floor, south), square to the grid, and never past the tiles the thing covers: a shape can open a way past a thing, but not close one.
/// </summary>
public static class WalkShapes
{
    /// <summary>How tall a standing body is (metres): what hangs higher is in nobody's way.</summary>
    public const float BodyHeight = 1.8f;

    private const int Tile = (int)TileSpace.TileSize * ShapeBox.UnitsPerMetre;

    private const int Jamb = ShapeBox.UnitsPerMetre / 16; // a sprite pixel

    /// <summary>The whole of a tile, as a wall fills it.</summary>
    public static ShapeBox Block(int x, int y, int wide = 1, int deep = 1)
        => new((x - 1) * Tile, 0, -(y - 1 + deep) * Tile, (x - 1 + wide) * Tile, Units((float)WorldScale.WallHeight), -(y - 1) * Tile);

    /// <summary>The strip of a tile along the border a direction names; the whole tile for a diagonal one (a window that fills it).</summary>
    public static ShapeBox Edge(int x, int y, byte dir)
    {
        ShapeBox tile = Block(x, y);
        return dir switch
        {
            1 => tile with { Z1 = tile.Z0 + Jamb },
            2 => tile with { Z0 = tile.Z1 - Jamb },
            4 => tile with { X0 = tile.X1 - Jamb },
            8 => tile with { X1 = tile.X0 + Jamb },
            _ => tile,
        };
    }

    /// <summary>
    /// Adds the boxes of a thing and says whom they stop: everybody when it is dense or a door (an open one by the ends of its leaves), only things when it is a chair,
    /// a stool or a bed. A shaped piece keeps its boxes and a model gets one box around what is in a body's way; a dense thing drawn as a flat picture, or not at all,
    /// fills its tiles. A machine built into a wall (<paramref name="line"/>) closes it from side to side, and a shut door closes the sides of its doorway: nobody gets
    /// round either into a locked room. <paramref name="covers"/>: the tiles it stands on (<see cref="Block"/>). <paramref name="hit"/>: its hit shape
    /// (<see cref="ThingShapes.Hit"/>).
    /// </summary>
    public static Stops Of(string path, DrawnAs drawn, bool dense, in ShapeBox covers, WallLine line, IReadOnlyList<ShapePart> hit, List<ShapeBox> into)
    {
        Stops whom = dense || drawn == DrawnAs.Piece && PropKinds.Is(path, "/obj/machinery/door") ? Stops.Everybody
            : PropKinds.Is(path, "/obj/structure/chair") || PropKinds.Is(path, "/obj/structure/bed") ? Stops.Things : Stops.Nobody;
        if (whom == Stops.Nobody)
            return whom;
        int first = into.Count, high = Units(BodyHeight);
        foreach (ShapePart part in hit)
            foreach (ShapeBox box in part.Boxes.Boxes)
            {
                (Vector3 min, Vector3 max) = new ShapePart(new PartBoxes([box]), part.Place).Bounds();
                var placed = new ShapeBox(Units(min.X), Units(min.Y), Units(min.Z), Units(max.X), Units(max.Y), Units(max.Z));
                if (placed.Y0 >= high)
                    continue;
                if (drawn == DrawnAs.Piece || into.Count == first)
                    into.Add(placed);
                else
                    into[first] = ShapeBox.Around(into[first], placed);
            }
        for (int i = into.Count - 1; i >= first; i--)
            if (Within(into[i], covers) is { } inside)
                into[i] = inside;
            else
                into.RemoveAt(i);
        if (into.Count == first && dense && (drawn != DrawnAs.Piece || hit.Count == 0))
            into.Add(covers);
        else if (into.Count > first && dense && drawn == DrawnAs.Model)
        {
            if ((line & WallLine.EastWest) != 0)
                into[first] = into[first] with { X0 = covers.X0, X1 = covers.X1 };
            if ((line & WallLine.NorthSouth) != 0)
                into[first] = into[first] with { Z0 = covers.Z0, Z1 = covers.Z1 };
        }
        else if (into.Count > first && dense && PropKinds.FillsDoorway(path))
        {
            bool eastWest = into[first].X1 - into[first].X0 > into[first].Z1 - into[first].Z0;
            into.Add(eastWest ? covers with { X1 = covers.X0 + Jamb } : covers with { Z1 = covers.Z0 + Jamb });
            into.Add(eastWest ? covers with { X0 = covers.X1 - Jamb } : covers with { Z0 = covers.Z1 - Jamb });
        }
        return into.Count == first ? Stops.Nobody : whom;
    }

    private static ShapeBox? Within(in ShapeBox a, in ShapeBox b)
    {
        var both = new ShapeBox(Math.Max(a.X0, b.X0), a.Y0, Math.Max(a.Z0, b.Z0), Math.Min(a.X1, b.X1), a.Y1, Math.Min(a.Z1, b.Z1));
        return both.X0 < both.X1 && both.Z0 < both.Z1 ? both : null;
    }

    private static int Units(float metres) => (int)MathF.Round(metres * ShapeBox.UnitsPerMetre);
}
