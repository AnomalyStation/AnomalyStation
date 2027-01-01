using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Client.Shared.World;

/// <summary>One thing the map draws of a tile, for <see cref="FarTiles"/>: its picture (a number of <see cref="FarPicture"/>), and of a wall those of its four sides.</summary>
public readonly record struct FarFace(TileCell Tile, ushort Picture, ushort South = 0, ushort East = 0, ushort North = 0, ushort West = 0);

/// <summary>
/// What the tiles of the client's map look like from beyond the draw distance (docs/ai/specs/endless-space.md 3.8): from what the map draws of a chunk, and from what the client knows of
/// the things far away, which is only what stops bodies and sight.
/// </summary>
public sealed class FarTiles
{
    private const string Openspace = "/turf/open/openspace";

    private readonly ReplicaWorld _replica;
    private readonly TileGrid _grid;
    private readonly ushort _plating;

    /// <param name="plating">The picture of every underside.</param>
    public FarTiles(ReplicaWorld replica, TileGrid grid, ushort plating) => (_replica, _grid, _plating) = (replica, grid, plating);

    /// <summary>The tiles of a chunk, in the order of <see cref="BlockAt.CellOf"/>, by what the map draws there.</summary>
    public FarTile[] Of((int X, int Y, int Z) chunk, IEnumerable<FarFace> faces)
    {
        var made = new FarTile[BlockAt.Cells];
        var floors = new ushort[BlockAt.Cells];
        var roofed = new bool[BlockAt.Cells];
        foreach (FarFace face in faces)
        {
            TileCell t = face.Tile;
            int cell = BlockAt.CellOf(t.X, t.Y);
            ref FarTile tile = ref made[cell];
            if (t.Hull == HullFace.Roof)
                tile = tile with { Top = face.Picture };
            else if (t.Hull == HullFace.Underside)
                continue; // (drawn only where no tile under it draws that as its ceiling)
            else if (t.Shape == TileShape.Ceiling)
            {
                // over open space it may be the underside of what stands on the next level: that is the other tile's
                if (IsVoid(t.X, t.Y, t.Z) && !_replica.CeilingAt(t.X, t.Y, t.Z).Exists)
                    continue;
                roofed[cell] = true;
                if (tile.Top == FarPicture.None)
                    tile = tile with { Top = t.Ceiling.IsGlass ? FarPicture.Glass : face.Picture };
            }
            else if (t.Shape == TileShape.Floor)
            {
                bool glass = t.TypeIndex >= 0 && t.TypeIndex < _replica.TurfTypes.Count && TurfStyle.GlassFloor(_replica.TurfTypes[t.TypeIndex]);
                floors[cell] = glass ? FarPicture.Glass : face.Picture;
                tile = tile with { Under = glass ? FarPicture.Glass : _plating };
            }
            else
            {
                tile = tile with { Kind = FarKind.Wall, Under = _plating, South = face.South, East = face.East, North = face.North, West = face.West };
                if (tile.Top == FarPicture.None)
                    tile = tile with { Top = face.Picture };
            }
        }
        for (int cell = 0; cell < made.Length; cell++)
        {
            ref FarTile tile = ref made[cell];
            if (tile.Kind == FarKind.Wall)
                continue;
            (int x, int y, int z) = new BlockAt(chunk.X, chunk.Y, chunk.Z).At(cell);
            tile = roofed[cell] ? tile with { Kind = FarKind.Room, South = ClosedBy(x, y, z) }
                : floors[cell] != FarPicture.None ? tile with { Kind = FarKind.Deck, Top = floors[cell], South = ClosedBy(x, y, z) }
                : _replica.TurfTypeAt(x, y, z)?.StartsWith(Openspace, StringComparison.Ordinal) == true ? new FarTile(FarKind.Hole, South: ClosedBy(x, y, z))
                : LatticeAt(x, y, z);
        }
        return made;
    }

    /// <summary>A tile on which something else stands now: a window broke, a door opened, somebody laid a lattice.</summary>
    public FarTile Changed(FarTile was, int x, int y, int z) => was.Kind switch
    {
        FarKind.Room or FarKind.Deck or FarKind.Hole => was with { South = ClosedBy(x, y, z) },
        FarKind.Space or FarKind.Lattice => LatticeAt(x, y, z),
        _ => was,
    };

    // What one sees at the side of a room from outside.
    private ushort ClosedBy(int x, int y, int z)
        => _replica.IsOpaque(x, y, z) ? FarPicture.Door : _replica.ShapeAt(x, y, z).Boxes.Length > 0 ? FarPicture.Glass : FarPicture.Opening;

    // Open space one does not fall through, though nothing is under it, has a lattice or a catwalk. A machine as broad as the tile over that is a solar panel; a grille, which is no
    // machine, looks like the lattice from afar.
    private FarTile LatticeAt(int x, int y, int z)
    {
        if (z <= _grid.Low || !_replica.TryGetTile(x, y, z, out _) || _replica.IsPlain(x, y, z))
            return default;
        WalkTile shape = _replica.ShapeAt(x, y, z);
        if (shape.Through || !IsVoid(x, y, z) || !IsVoid(x, y, z - 1) || _replica.CeilingAt(x, y, z - 1).Exists)
            return default;
        return new FarTile(FarKind.Lattice, HoldsPanel(shape) ? FarPicture.Panel : FarPicture.None);
    }

    private static bool HoldsPanel(WalkTile shape)
    {
        foreach (WalkBox box in shape.Boxes)
            if ((box.Passes & PASSMACHINE) != 0 && Math.Min(box.East - box.West, box.North - box.South) >= MotionMath.SubunitsPerTile / 2)
                return true;
        return false;
    }

    private bool IsVoid(int x, int y, int z) => TurfStyle.Classify(_replica.TurfTypeAt(x, y, z)) == TurfKind.Void;
}
