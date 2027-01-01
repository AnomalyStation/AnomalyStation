using System.Linq;
using System.Numerics;
using Anomaly.Core.Motion;
using Anomaly.Shapes;

namespace Anomaly.Client.Shared.World;

// Engine-free: Render/FarHullLayer.cs draws what this makes. docs/ai/specs/endless-space.md section 3.8.

/// <summary>What stands on a tile, as seen from beyond the draw distance.</summary>
public enum FarKind : byte
{
    /// <summary>Open space.</summary>
    Space,

    /// <summary>A wall: a full block.</summary>
    Wall,

    /// <summary>A tile with a ceiling or another level's floor over it: from outside one sees what closes its sides, a window, a door or nothing.</summary>
    Room,

    /// <summary>A floor under the open sky.</summary>
    Deck,

    /// <summary>A lattice or a catwalk in open space, with or without a solar panel on it.</summary>
    Lattice,

    /// <summary>An opening in a deck with nothing over it on its level: a part of a hall if a level higher up has a roof, else as open space.</summary>
    Hole,
}

/// <summary>A tile of the far hull. The pictures are numbers of <see cref="FarPicture"/>, 0 where there is none to see.</summary>
/// <param name="Top">Of the roof, of a deck's floor, or of the panel over a lattice.</param>
/// <param name="Under">Of the underside.</param>
/// <param name="South">Of the side that faces south; of a room, and of a deck or an opening that may be the lower part of a hall, what closes all its sides.</param>
/// <param name="East">Of a wall's east side.</param>
/// <param name="North">Of a wall's north side.</param>
/// <param name="West">Of a wall's west side.</param>
public readonly record struct FarTile(FarKind Kind, ushort Top = 0, ushort Under = 0, ushort South = 0, ushort East = 0, ushort North = 0, ushort West = 0);

/// <summary>The numbers of the pictures of the far hull: a few plain colours, then the layers of the tile kit's pages.</summary>
public static class FarPicture
{
    public const ushort None = 0, Door = 1, Glass = 2, Opening = 3, Lattice = 4, Panel = 5;

    /// <summary>The plain ones, <see cref="None"/> with them.</summary>
    public const int Plain = 8;

    private const int PageLayers = 2048;

    public static ushort Of(int page, int layer) => layer < 0 || page * PageLayers + layer + Plain > ushort.MaxValue ? None : (ushort)(page * PageLayers + layer + Plain);

    public static (int Page, int Layer) PlaceOf(ushort picture) => Math.DivRem(picture - Plain, PageLayers);
}

/// <summary>A piece of the far hull: 32 x 32 tiles of 32 levels, a cube of 64 m.</summary>
public readonly record struct FarPiece(int X, int Y, int Z)
{
    public const int Side = 32;

    /// <summary>The piece that a chunk of 16 x 16 tiles is in.</summary>
    public static FarPiece Of((int X, int Y, int Z) chunk) => new(chunk.X >> 1, chunk.Y >> 1, chunk.Z >> 5);

    /// <summary>Its first tile each way, and its first level.</summary>
    public (int X, int Y, int Z) First => (X * Side + 1, Y * Side + 1, Z * Side);
}

/// <summary>The faces of one piece, as large as neighbours of one picture make them: four corners each, counter-clockwise from outside, in world metres.</summary>
public sealed class FarMesh
{
    public List<Vector3> Corners { get; } = new();
    public List<Vector3> Normals { get; } = new();

    /// <summary>In tiles: the picture repeats.</summary>
    public List<Vector2> Uvs { get; } = new();

    /// <summary>The picture of each face (one for its four corners).</summary>
    public List<ushort> Pictures { get; } = new();

    /// <summary>The least box around it.</summary>
    public Vector3 Least { get; internal set; } = new(float.MaxValue);

    public Vector3 Greatest { get; internal set; } = new(float.MinValue);

    public int Faces => Pictures.Count;
}

/// <summary>
/// The station and the ruins from beyond the draw distance: their outside alone, walls, roofs, undersides, windows and doors, without rooms, things, lamps and shadows. Its pieces are
/// made from the tiles the client knows anyway.
/// </summary>
public static class FarHull
{
    /// <summary>How far away the hull is seen (metres), and over how much of that it fades.</summary>
    public const float Reach = 3000f, Fade = 500f;

    // What looks narrower than this is not drawn, and it comes in over a fifth more.
    private const float LeastAngle = MathF.PI / 180f, ComesIn = 0.2f;

    // How far a face reaches over its own edges (metres): two that meet at a corner of a third would let the sky through between them.
    private const float Overlap = 0.03f;

    // How high over a lattice a panel stands (metres).
    private const float PanelHeight = 1f;

    private const int Side = FarPiece.Side;

    // The faces of a tile: its roof, the floor of a deck, its underside, the four sides, and both sides of a panel.
    private const int Roof = 0, Floor = 1, Under = 2, South = 3, East = 4, North = 5, West = 6, PanelTop = 7, PanelUnder = 8, Kinds = 9;

    /// <summary>How much of a structure so wide is drawn at a distance: 0 where it would be too small to see, 1 where it is all there.</summary>
    public static float ShareOf(float width, float distance)
        => distance <= width ? 1f : Math.Clamp((width / (distance * MathF.Tan(LeastAngle)) - 1f) / ComesIn, 0f, 1f);

    /// <summary>
    /// How far a thing at <paramref name="at"/> is moved so that it is where <paramref name="eye"/> sees it: space leads on at its far ends to the opposite side, so the nearer way to it
    /// may be across them.
    /// </summary>
    /// <param name="round">How far one goes until one is back (metres), each way.</param>
    public static Vector3 Nearest(Vector3 at, Vector3 eye, Vector3 round)
    {
        return new Vector3(Turn(at.X, eye.X, round.X), Turn(at.Y, eye.Y, round.Y), Turn(at.Z, eye.Z, round.Z));

        static float Turn(float at, float eye, float round) => round <= 0f ? 0f : MathF.Round((eye - at) / round) * round;
    }

    /// <summary>How far one goes in a grid of open space until one is back (metres), as <see cref="Nearest"/> takes it.</summary>
    public static Vector3 RoundOf(TileGrid grid)
        => new(TileSpace.TileSize * (grid.MaxX - grid.MinX - 1), TileSpace.LevelHeight * (grid.High - grid.Low - 1), TileSpace.TileSize * (grid.MaxY - grid.MinY - 1));

    /// <summary>The faces of a piece.</summary>
    /// <param name="chunks">The tiles of the chunks of 16 x 16 in which something stands, in the order of <see cref="BlockAt.CellOf"/>; those round the piece decide what is seen at its edges.</param>
    public static FarMesh MeshOf(FarPiece piece, IReadOnlyDictionary<(int X, int Y, int Z), FarTile[]> chunks)
    {
        var mesh = new FarMesh();
        var faces = new ushort[Kinds][];
        (int west, int south, int low) = piece.First;
        for (int z = low; z < low + Side; z++)
            for (int by = piece.Y * 2; by <= piece.Y * 2 + 1; by++)
                for (int bx = piece.X * 2; bx <= piece.X * 2 + 1; bx++)
                    if (chunks.TryGetValue((bx, by, z), out FarTile[] tiles))
                        Look(bx, by, z, tiles);
        for (int kind = 0; kind < Kinds; kind++)
            if (faces[kind] != null)
                Join(mesh, faces[kind], kind, west, south, low);
        return mesh;

        FarTile Own(int x, int y, int z) => chunks.TryGetValue(((x - 1) >> 4, (y - 1) >> 4, z), out FarTile[] tiles) ? tiles[BlockAt.CellOf(x, y)] : default;

        FarTile At(int x, int y, int z) => InHall(Own(x, y, z), x, y, z);

        // A hall's floor has its roof over an opening, or several: up to it all of it is a room.
        FarTile InHall(FarTile tile, int x, int y, int z)
        {
            if (tile.Kind is not (FarKind.Deck or FarKind.Hole))
                return tile;
            FarTile over;
            do
                over = Own(x, y, ++z);
            while (over.Kind == FarKind.Hole);
            return over is { Kind: FarKind.Room, Under: FarPicture.None } ? tile with { Kind = FarKind.Room, Top = FarPicture.None } : tile.Kind == FarKind.Hole ? default : tile;
        }

        void Look(int bx, int by, int z, FarTile[] tiles)
        {
            for (int cell = 0; cell < tiles.Length; cell++)
            {
                if (tiles[cell].Kind == FarKind.Space)
                    continue;
                (int x, int y, _) = new BlockAt(bx, by, z).At(cell);
                FarTile t = InHall(tiles[cell], x, y, z);
                if (t.Kind == FarKind.Space)
                    continue;
                if (t.Kind == FarKind.Lattice)
                {
                    Note(Floor, x, y, z, FarPicture.Lattice);
                    Note(Under, x, y, z, FarPicture.Lattice);
                    Note(PanelTop, x, y, z, t.Top);
                    Note(PanelUnder, x, y, z, t.Top);
                    continue;
                }
                if (IsOpen(At(x, y, z + 1).Kind))
                    Note(t.Kind == FarKind.Deck ? Floor : Roof, x, y, z, t.Top);
                if (IsOpen(At(x, y, z - 1).Kind))
                    Note(Under, x, y, z, t.Under);
                if (t.Kind == FarKind.Deck)
                    continue;
                bool wall = t.Kind == FarKind.Wall;
                if (IsOutside(At(x, y - 1, z).Kind))
                    Note(South, x, y, z, t.South);
                if (IsOutside(At(x + 1, y, z).Kind))
                    Note(East, x, y, z, wall ? t.East : t.South);
                if (IsOutside(At(x, y + 1, z).Kind))
                    Note(North, x, y, z, wall ? t.North : t.South);
                if (IsOutside(At(x - 1, y, z).Kind))
                    Note(West, x, y, z, wall ? t.West : t.South);
            }
        }

        // Each kind in slices of one plane: the levels of what lies flat, the rows or the columns of what stands.
        void Note(int kind, int x, int y, int z, ushort picture)
        {
            if (picture == FarPicture.None)
                return;
            (int a, int b, int c) = (x - west, y - south, z - low);
            (int slice, int along, int up) = kind is South or North ? (b, a, c) : kind is East or West ? (a, b, c) : (c, a, b);
            (faces[kind] ??= new ushort[Side * Side * Side])[(slice * Side + up) * Side + along] = picture;
        }
    }

    /// <summary>
    /// The windows, doors and openings in the sides of a piece, a little inside of where they stand: for the part of the map whose walls are drawn, but of whose things the client
    /// is not told, so that there would be holes in the walls.
    /// </summary>
    public static FarMesh OpeningsOf(FarMesh piece)
    {
        const float inside = 0.05f;
        var mesh = new FarMesh { Least = piece.Least, Greatest = piece.Greatest };
        for (int face = 0; face < piece.Faces; face++)
        {
            Vector3 normal = piece.Normals[face * 4];
            if (piece.Pictures[face] is not (FarPicture.Door or FarPicture.Glass or FarPicture.Opening) || normal.Y != 0f)
                continue;
            for (int corner = face * 4; corner < face * 4 + 4; corner++)
            {
                mesh.Corners.Add(piece.Corners[corner] - normal * inside);
                mesh.Normals.Add(normal);
                mesh.Uvs.Add(piece.Uvs[corner]);
            }
            mesh.Pictures.Add(piece.Pictures[face]);
        }
        return mesh;
    }

    private static bool IsOpen(FarKind above) => above is FarKind.Space or FarKind.Lattice;

    private static bool IsOutside(FarKind beside) => beside is FarKind.Space or FarKind.Lattice or FarKind.Deck;

    // Makes one face of neighbours that have the same picture: first as long as they go, then as high as whole rows of that length go.
    private static void Join(FarMesh mesh, ushort[] faces, int kind, int west, int south, int low)
    {
        for (int slice = 0; slice < Side; slice++)
        {
            Span<ushort> plane = faces.AsSpan(slice * Side * Side, Side * Side);
            for (int up = 0; up < Side; up++)
            {
                for (int along = 0; along < Side; along++)
                {
                    ushort picture = plane[up * Side + along];
                    if (picture == 0)
                        continue;
                    int length = 1, height = 1;
                    while (along + length < Side && plane[up * Side + along + length] == picture)
                        length++;
                    while (up + height < Side && plane.Slice((up + height) * Side + along, length).IndexOfAnyExcept(picture) < 0)
                        height++;
                    for (int row = 0; row < height; row++)
                        plane.Slice((up + row) * Side + along, length).Clear();
                    Add(mesh, kind, picture, slice, along, up, length, height, west, south, low);
                    along += length - 1;
                }
            }
        }
    }

    private static void Add(FarMesh mesh, int kind, ushort picture, int slice, int along, int up, int length, int height, int west, int south, int low)
    {
        const float tile = TileSpace.TileSize, m = Overlap, n = Overlap / tile;
        // the edges of tiles in the world: x grows to the east, z to the south
        float X(int x) => (x - 1) * tile;
        float Z(int y) => -(y - 1) * tile;
        float Y(int z) => (z - TileSpace.GroundLevel) * TileSpace.LevelHeight;
        Vector3 a, b, c, d, normal;
        Vector2 ua = new(-n, height + n), ub = new(length + n, height + n), uc = new(length + n, -n), ud = new(-n, -n); // the picture's foot is at the first two
        if (kind is South or North)
        {
            float z = kind == South ? Z(south + slice) : Z(south + slice + 1);
            (float left, float right) = (X(west + along) - m, X(west + along + length) + m);
            (float foot, float head) = (Y(low + up) - m, Y(low + up + height) + m);
            if (kind == North)
                (left, right) = (right, left);
            (a, b, c, d) = (new(left, foot, z), new(right, foot, z), new(right, head, z), new(left, head, z));
            normal = kind == South ? Vector3.UnitZ : -Vector3.UnitZ;
        }
        else if (kind is East or West)
        {
            float x = kind == East ? X(west + slice + 1) : X(west + slice);
            (float left, float right) = (Z(south + along) + m, Z(south + along + length) - m); // from the south to the north, as one sees an east side
            (float foot, float head) = (Y(low + up) - m, Y(low + up + height) + m);
            if (kind == West)
                (left, right) = (right, left);
            (a, b, c, d) = (new(x, foot, left), new(x, foot, right), new(x, head, right), new(x, head, left));
            normal = kind == East ? Vector3.UnitX : -Vector3.UnitX;
        }
        else
        {
            float y = kind switch
            {
                Roof => Y(low + slice + 1) + WorldGeometry.RoofLift,
                PanelTop or PanelUnder => Y(low + slice) + PanelHeight,
                _ => Y(low + slice),
            };
            (float left, float right) = (X(west + along) - m, X(west + along + length) + m);
            (float near, float far) = (Z(south + up) + m, Z(south + up + height) - m);
            bool down = kind is Under or PanelUnder;
            (a, b, c, d) = (new(left, y, near), new(right, y, near), new(right, y, far), new(left, y, far));
            if (down)
                (b, d, ub, ud) = (d, b, ud, ub);
            normal = down ? -Vector3.UnitY : Vector3.UnitY;
        }
        mesh.Corners.AddRange([a, b, c, d]);
        mesh.Normals.AddRange([normal, normal, normal, normal]);
        mesh.Uvs.AddRange([ua, ub, uc, ud]);
        mesh.Pictures.Add(picture);
        mesh.Least = Vector3.Min(mesh.Least, Vector3.Min(a, c));
        mesh.Greatest = Vector3.Max(mesh.Greatest, Vector3.Max(a, c));
    }

    /// <summary>The pieces that hang together: each list a structure, the station or a ruin.</summary>
    public static List<List<FarPiece>> Structures(IEnumerable<FarPiece> pieces)
    {
        var left = new HashSet<FarPiece>(pieces);
        var structures = new List<List<FarPiece>>();
        var next = new Stack<FarPiece>();
        while (left.Count > 0)
        {
            var one = new List<FarPiece>();
            FarPiece first = left.First();
            left.Remove(first);
            next.Push(first);
            while (next.TryPop(out FarPiece piece))
            {
                one.Add(piece);
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        for (int z = -1; z <= 1; z++)
                            if (new FarPiece(piece.X + x, piece.Y + y, piece.Z + z) is var beside && left.Remove(beside))
                                next.Push(beside);
            }
            structures.Add(one);
        }
        return structures;
    }
}
