using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;

namespace Anomaly.Shapes;

/// <summary>Whom a walk shape stops.</summary>
public enum Stops : byte
{
    Nobody,

    /// <summary>Things that are pushed or pulled, but no creature (a chair, a bed, a sleeper that is open, a device on a wall).</summary>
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

    // What is thinner is not in the way of a crate at a wall: it covers a sign or a button there, and gets past the arm of a camera.
    private const float ThinOnWall = 0.1f;

    /// <summary>The whole of a tile, as a wall fills it.</summary>
    public static ShapeBox Block(int x, int y, int wide = 1, int deep = 1)
        => new((x - 1) * Tile, 0, -(y - 1 + deep) * Tile, (x - 1 + wide) * Tile, Units((float)WorldScale.WallHeight), -(y - 1) * Tile);

    /// <summary>The strip of a tile along the border a direction names, so many units wide; the whole tile for a diagonal one (a window that fills it).</summary>
    public static ShapeBox Edge(int x, int y, byte dir, int wide = Jamb)
    {
        ShapeBox tile = Block(x, y);
        return dir switch
        {
            1 => tile with { Z1 = tile.Z0 + wide },
            2 => tile with { Z0 = tile.Z1 - wide },
            4 => tile with { X0 = tile.X1 - wide },
            8 => tile with { X1 = tile.X0 + wide },
            _ => tile,
        };
    }

    /// <summary>
    /// Adds the boxes of a thing and says whom they stop: everybody when it is dense or a door (an open one by the ends of its leaves), only things when it is a chair,
    /// a bed or other furniture that fills the middle of its tile, or when it hangs on a wall (<paramref name="hangs"/>) and stands out from it. A shaped piece keeps its boxes and a model gets one box around what is in a body's way, tg's small steps
    /// one each (they stop nobody and are there to be stood on); a dense thing drawn as a flat picture, or not at all, fills its tiles. A machine built into a wall (<paramref name="line"/>) closes it from side to side, and a shut door closes the sides of its doorway: nobody gets
    /// round either into a locked room. <paramref name="covers"/>: the tiles it stands on (<see cref="Block"/>). <paramref name="hit"/>: its hit shape
    /// (<see cref="ThingShapes.Hit"/>).
    /// </summary>
    public static Stops Of(string path, DrawnAs drawn, bool dense, bool hangs, in ShapeBox covers, WallLine line, IReadOnlyList<ShapePart> hit, List<ShapeBox> into)
    {
        bool steps = PropKinds.Is(path, "/obj/structure/steps");
        Stops whom = dense || drawn == DrawnAs.Piece && PropKinds.Is(path, "/obj/machinery/door") ? Stops.Everybody
            : hangs || HoldsUpThings(path, drawn, covers, hit) ? Stops.Things : Stops.Nobody;
        if (whom == Stops.Nobody && !steps)
            return whom;
        int first = into.Count, high = Units(BodyHeight);
        foreach (ShapePart part in hit)
            foreach (ShapeBox box in part.Boxes.Boxes)
            {
                ShapeBox placed = Placed(box, part);
                if (placed.Y0 >= high)
                    continue;
                if (drawn == DrawnAs.Piece || steps || into.Count == first)
                    into.Add(placed);
                else
                    into[first] = ShapeBox.Around(into[first], placed);
            }
        for (int i = into.Count - 1; i >= first; i--)
            if ((!hangs || dense ? Within(into[i], covers) : StandsOut(into[i]) ? into[i] : null) is { } inside) // (tg has some of what hangs on a wall on the wall's own tile)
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

    // Not dense, high and in the middle of the tile, but crates go over it all the same: what is made to have them on it, and what runs through a tile.
    private static readonly string[] Under =
    [
        "/obj/structure/steps", "/obj/structure/stairs", "/obj/structure/fence", "/obj/structure/transit_tube", "/obj/structure/disposalpipe", "/obj/structure/cable",
        "/obj/machinery/atmospherics/pipe", "/obj/machinery/mass_driver", "/obj/machinery/destructive_scanner", "/obj/machinery/power/manufacturing", "/obj/machinery/porta_turret_cover",
        "/obj/machinery/modular_shield_generator/gate",
    ];

    // Whether furniture that is not dense is in the way of a crate all the same: a chair or a bed, an open locker, or anything that stands in the middle of its tile between a shin and
    // a hip high.
    private static bool HoldsUpThings(string path, DrawnAs drawn, in ShapeBox covers, IReadOnlyList<ShapePart> hit)
    {
        if (PropKinds.Is(path, "/obj/structure/chair") || PropKinds.Is(path, "/obj/structure/bed"))
            return true;
        if (drawn != DrawnAs.Model || !PropKinds.Is(path, "/obj/structure") && !PropKinds.Is(path, "/obj/machinery") || Array.Exists(Under, u => PropKinds.Is(path, u)))
            return false;
        if (PropKinds.Is(path, "/obj/structure/closet"))
            return true;
        int near = Units(0.25f), shin = Units(0.35f), hip = Units(1.2f), east = (covers.X0 + covers.X1) / 2, south = (covers.Z0 + covers.Z1) / 2;
        foreach (ShapePart part in hit)
            foreach (ShapeBox box in part.Boxes.Boxes)
                if (Placed(box, part) is var b && b.X0 < east + near && b.X1 > east - near && b.Z0 < south + near && b.Z1 > south - near && b.Y1 > shin && b.Y0 < hip)
                    return true;
        return false;
    }

    private static ShapeBox Placed(in ShapeBox box, in ShapePart part)
    {
        (Vector3 min, Vector3 max) = new ShapePart(new PartBoxes([box]), part.Place).Bounds();
        return new ShapeBox(Units(min.X), Units(min.Y), Units(min.Z), Units(max.X), Units(max.Y), Units(max.Z));
    }

    private static ShapeBox? Within(in ShapeBox a, in ShapeBox b)
    {
        var both = new ShapeBox(Math.Max(a.X0, b.X0), a.Y0, Math.Max(a.Z0, b.Z0), Math.Min(a.X1, b.X1), a.Y1, Math.Min(a.Z1, b.Z1));
        return both.X0 < both.X1 && both.Z0 < both.Z1 ? both : null;
    }

    private static bool StandsOut(in ShapeBox box) => Math.Min(box.X1 - box.X0, box.Z1 - box.Z0) > Units(ThinOnWall);

    private static int Units(float metres) => (int)MathF.Round(metres * ShapeBox.UnitsPerMetre);
}
