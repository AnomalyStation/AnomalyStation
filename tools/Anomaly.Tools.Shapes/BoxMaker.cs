using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Icons;
using Anomaly.Shapes;

namespace Anomaly.Tools.Shapes;

/// <summary>The triangles one material of a model draws. <paramref name="Picture"/>: its texture when that has clear pixels, which are no part of the shape; else null.</summary>
public readonly record struct Surface(Vector3[] Positions, int[] Indices, Vector2[] Uvs, Raster Picture);

/// <summary>
/// Makes the boxes of a hit shape, as few as tell where a thing is and where a shot goes past it: marks the cells the model's surface passes through (a cell is a
/// sprite pixel, 6.25 cm), fills what the surface closes off and every gap too narrow to matter, covers the cells with boxes, and joins boxes for as long as no real
/// opening is lost. What only sticks out a little gets no box of its own.
/// </summary>
public static class BoxMaker
{
    /// <summary>A sprite pixel: 32 of them to a tile of 2 m.</summary>
    public const int PixelUnits = 8;

    /// <summary>The most boxes a shape has; a thing bigger than a tile has one more for each metre its length, width and height come to past six.</summary>
    public const int MostBoxes = 6;

    /// <summary>The alpha from which a pixel of a picture is part of the shape: the one the client picks flat pictures by, so glass counts.</summary>
    public const byte Seen = 40;

    /// <summary>Gaps narrower than this many pixels (25 cm) are closed, the one between a thing and the floor too.</summary>
    private const int Narrow = 4;

    /// <summary>How far a part may stick out of the shape, in pixels, without a box of its own.</summary>
    private const int Bump = 2;

    // What a joined box may take in that is empty: an opening narrower than so many pixels, and so much of the box. A shape left with too many boxes takes the next step.
    private static readonly (int Opening, float Empty)[] Steps = [(5, .25f), (6, .4f), (8, .55f), (10, .7f), (14, .8f), (20, .9f)];

    private const int MostToJoin = 150, CoarsestPixels = 4;

    /// <summary>The boxes of the surfaces, and the size of the cells they were made from in pixels.</summary>
    /// <param name="filled">The thing is full of something from the floor up: a module of a tank is open where the next one joins it.</param>
    /// <param name="closing">Surfaces that are no part of the shape and close it: a machine is solid behind its panel or its glass.</param>
    public static (List<ShapeBox> Boxes, int Pixels) Make(IReadOnlyList<Surface> surfaces, bool filled = false, IReadOnlyList<Surface> closing = null)
    {
        for (int pixels = 1; ; pixels *= 2)
        {
            int size = pixels * PixelUnits;
            HashSet<(int X, int Y, int Z)> cells = Cells(surfaces, size);
            if (cells.Count == 0)
                return ([], pixels);
            if (closing is { Count: > 0 })
            {
                HashSet<(int X, int Y, int Z)> shut = Marked(closing, size), all = [.. cells, .. shut];
                Fill(all);
                shut.ExceptWith(cells);
                all.ExceptWith(shut);
                cells = all;
            }
            if (filled)
                foreach ((int x, int top, int z) in cells.ToArray())
                    for (int y = 0; y < top; y++)
                        cells.Add((x, y, z));
            CloseGaps(cells, (Narrow + pixels - 1) / pixels);
            List<ShapeBox> boxes = Cover(cells);
            if (boxes.Count > MostToJoin && pixels < CoarsestPixels)
                continue;
            var grid = new Grid(cells);
            int most = MostBoxes + Math.Max(0, grid.Sides * size / ShapeBox.UnitsPerMetre - 6);
            var dropped = new HashSet<(int X, int Y, int Z)>();
            foreach ((int opening, float empty) in Steps)
            {
                Join(boxes, dropped, grid, (opening + pixels - 1) / pixels, empty, Math.Max(1, Bump / pixels));
                if (boxes.Count <= most)
                    break;
            }
            return (Trim(boxes.Select(b => new ShapeBox(b.X0 * size, b.Y0 * size, b.Z0 * size, b.X1 * size, b.Y1 * size, b.Z1 * size)), surfaces), pixels);
        }
    }

    // Fills every row of clear cells shorter than so many between two marked ones, and under the lowest one over the floor.
    private static void CloseGaps(HashSet<(int X, int Y, int Z)> cells, int narrow)
    {
        bool stands = cells.Min(c => c.Y) is >= 0 and var low && low < narrow;
        for (int round = 0; round < 2; round++)
            foreach ((int x, int y, int z) in new[] { (1, 0, 0), (0, 1, 0), (0, 0, 1) })
                foreach ((int X, int Y, int Z) from in cells.ToArray())
                {
                    if (stands && y == 1 && from.Y < narrow)
                        for (int down = from.Y - 1; down >= 0; down--)
                            cells.Add((from.X, down, from.Z));
                    int gap = 1;
                    while (gap <= narrow && !cells.Contains((from.X + x * gap, from.Y + y * gap, from.Z + z * gap)))
                        gap++;
                    if (gap <= narrow)
                        for (int i = 1; i < gap; i++)
                            cells.Add((from.X + x * i, from.Y + y * i, from.Z + z * i));
                }
    }

    // Joins the two boxes that take in the least empty space, or drops a smaller one that hardly sticks out of the others, for as long as it may.
    private static void Join(List<ShapeBox> boxes, HashSet<(int X, int Y, int Z)> dropped, Grid grid, int opening, float mostEmpty, int bump)
    {
        while (boxes.Count > 1)
        {
            (long cost, ShapeBox best) = (long.MaxValue, default);
            for (int i = 1; i < boxes.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    ShapeBox joined = ShapeBox.Around(boxes[i], boxes[j]);
                    long empty = joined.Volume - grid.Marked(joined);
                    if (empty < cost && empty <= mostEmpty * joined.Volume && !grid.HasOpening(joined, opening))
                        (cost, best) = (empty, joined);
                }
            if (boxes.Where(b => b.Volume < cost / 2).OrderBy(b => b.Volume).Where(b => MayGo(b, boxes, dropped, b.Volume * 8 <= grid.All ? bump : 1)).Cast<ShapeBox?>().FirstOrDefault() is { } small)
            {
                boxes.Remove(small);
                dropped.UnionWith(CellsOf(small));
                continue;
            }
            if (cost == long.MaxValue)
                return;
            boxes.RemoveAll(b => ShapeBox.Around(b, best) == best);
            boxes.Add(best);
        }
    }

    // Whether every cell of a box, and every cell dropped before, is within so many cells of the other boxes.
    private static bool MayGo(ShapeBox box, List<ShapeBox> boxes, HashSet<(int X, int Y, int Z)> dropped, int near)
    {
        bool Near((int X, int Y, int Z) c, int far)
        {
            foreach (ShapeBox b in boxes)
                if (c.X >= b.X0 - far && c.X < b.X1 + far && c.Y >= b.Y0 - far && c.Y < b.Y1 + far && c.Z >= b.Z0 - far && c.Z < b.Z1 + far && b != box)
                    return true;
            return false;
        }
        return CellsOf(box).All(c => Near(c, near)) && dropped.All(c => Near(c, Bump));
    }

    /// <summary>Whether a sprite pixel's cell is within so many of a box.</summary>
    internal static bool IsNear((int X, int Y, int Z) cell, in ShapeBox box, int pixels)
        => (cell.X + pixels) * PixelUnits >= box.X0 && (cell.X + 1 - pixels) * PixelUnits <= box.X1 && (cell.Y + pixels) * PixelUnits >= box.Y0
           && (cell.Y + 1 - pixels) * PixelUnits <= box.Y1 && (cell.Z + pixels) * PixelUnits >= box.Z0 && (cell.Z + 1 - pixels) * PixelUnits <= box.Z1;

    private static IEnumerable<(int X, int Y, int Z)> CellsOf(ShapeBox box)
    {
        for (int x = box.X0; x < box.X1; x++)
            for (int y = box.Y0; y < box.Y1; y++)
                for (int z = box.Z0; z < box.Z1; z++)
                    yield return (x, y, z);
    }

    /// <summary>Counts the marked cells in any box at once, by sums over the whole grid.</summary>
    private sealed class Grid
    {
        private readonly (int X, int Y, int Z) _from, _size;
        private readonly int[,,] _marked;
        private readonly Dictionary<(int, int, int), int[,,]> _openings = new();

        public Grid(HashSet<(int X, int Y, int Z)> cells)
        {
            _from = (cells.Min(c => c.X), cells.Min(c => c.Y), cells.Min(c => c.Z));
            _size = (cells.Max(c => c.X) + 1 - _from.X, cells.Max(c => c.Y) + 1 - _from.Y, cells.Max(c => c.Z) + 1 - _from.Z);
            All = cells.Count;
            _marked = Sums(_size.X, _size.Y, _size.Z, (x, y, z) => cells.Contains((x + _from.X, y + _from.Y, z + _from.Z)));
        }

        public int All { get; }

        /// <summary>Its length, width and height together.</summary>
        public int Sides => _size.X + _size.Y + _size.Z;

        public int Marked(in ShapeBox box) => Count(_marked, box.X0 - _from.X, box.Y0 - _from.Y, box.Z0 - _from.Z, box.X1 - _from.X, box.Y1 - _from.Y, box.Z1 - _from.Z);

        /// <summary>Whether a clear block of so many cells a side (or as thick as the box, where that is less) lies in the box.</summary>
        public bool HasOpening(in ShapeBox box, int cells)
        {
            (int w, int h, int d) = (Math.Min(cells, box.X1 - box.X0), Math.Min(cells, box.Y1 - box.Y0), Math.Min(cells, box.Z1 - box.Z0));
            if (!_openings.TryGetValue((w, h, d), out int[,,] clear))
                _openings[(w, h, d)] = clear = Sums(_size.X - w + 1, _size.Y - h + 1, _size.Z - d + 1, (x, y, z) => Count(_marked, x, y, z, x + w, y + h, z + d) == 0);
            return Count(clear, box.X0 - _from.X, box.Y0 - _from.Y, box.Z0 - _from.Z, box.X1 - _from.X - w + 1, box.Y1 - _from.Y - h + 1, box.Z1 - _from.Z - d + 1) > 0;
        }

        private static int[,,] Sums(int nx, int ny, int nz, Func<int, int, int, bool> marked)
        {
            var sums = new int[nx + 1, ny + 1, nz + 1];
            for (int x = 1; x <= nx; x++)
                for (int y = 1; y <= ny; y++)
                    for (int z = 1; z <= nz; z++)
                        sums[x, y, z] = (marked(x - 1, y - 1, z - 1) ? 1 : 0) + sums[x - 1, y, z] + sums[x, y - 1, z] + sums[x, y, z - 1]
                            - sums[x - 1, y - 1, z] - sums[x - 1, y, z - 1] - sums[x, y - 1, z - 1] + sums[x - 1, y - 1, z - 1];
            return sums;
        }

        private static int Count(int[,,] s, int x0, int y0, int z0, int x1, int y1, int z1)
            => s[x1, y1, z1] - s[x0, y1, z1] - s[x1, y0, z1] - s[x1, y1, z0] + s[x0, y0, z1] + s[x0, y1, z0] + s[x1, y0, z0] - s[x0, y0, z0];
    }

    /// <summary>The cells, <paramref name="size"/> subunits wide, that the surfaces pass through or close off.</summary>
    internal static HashSet<(int X, int Y, int Z)> Cells(IReadOnlyList<Surface> surfaces, int size)
    {
        HashSet<(int X, int Y, int Z)> marked = Marked(surfaces, size);
        Fill(marked);
        return marked;
    }

    private static HashSet<(int X, int Y, int Z)> Marked(IReadOnlyList<Surface> surfaces, int size)
    {
        var marked = new HashSet<(int X, int Y, int Z)>();
        float scale = ShapeBox.UnitsPerMetre / (float)size;
        foreach (Surface surface in surfaces)
            for (int t = 0; t + 2 < surface.Indices.Length; t += 3)
            {
                (int i, int j, int k) = (surface.Indices[t], surface.Indices[t + 1], surface.Indices[t + 2]);
                Vector3 a = surface.Positions[i] * scale, b = surface.Positions[j] * scale, c = surface.Positions[k] * scale;
                Vector3 normal = Vector3.Cross(c - a, b - a); // (the client's triangles wind clockwise seen from the front)
                if (normal.LengthSquared() < 1e-12f)
                    continue;
                // A face on the border of two cells belongs to the one behind it, where the body is.
                Vector3 inside = Vector3.Normalize(normal) * -0.05f;
                Mark(a + inside, b + inside, c + inside, marked,
                    surface.Picture == null ? null : cell => Shows(surface.Picture, cell, a + inside, b + inside, c + inside, surface.Uvs[i], surface.Uvs[j], surface.Uvs[k]));
            }
        return marked;
    }

    // Whether the picture on a triangle has anything to see in the cell around a point: nine places of the cell, each at the triangle's nearest point to it.
    private static bool Shows(Raster picture, Vector3 cell, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
    {
        Vector3 ab = b - a, ac = c - a, along = Vector3.Normalize(ab), across = Vector3.Normalize(Vector3.Cross(Vector3.Cross(ab, ac), ab));
        float width = Vector3.Dot(ab, along), height = Vector3.Dot(ac, across), lean = Vector3.Dot(ac, along);
        for (int n = 0; n < 9; n++)
        {
            Vector3 at = cell + along * ((n % 3 - 1) / 3f) + across * ((n / 3 - 1) / 3f) - a;
            float v = Math.Clamp(Vector3.Dot(at, across) / height, 0f, 1f), u = Math.Clamp((Vector3.Dot(at, along) - v * lean) / width, 0f, 1f - v);
            Vector2 uv = ua + (ub - ua) * u + (uc - ua) * v;
            if (Alpha(picture, Pixel(uv.X, picture.Width), Pixel(1f - uv.Y, picture.Height)) >= Seen) // (ModelMesh's v runs up the picture)
                return true;
        }
        return false;
    }

    internal static byte Alpha(Raster picture, int x, int y) => picture.Pixels[(y * picture.Width + x) * 4 + 3];

    private static int Pixel(float share, int size) => Math.Clamp((int)((share - MathF.Floor(share)) * size), 0, size - 1);

    private static void Mark(Vector3 a, Vector3 b, Vector3 c, HashSet<(int X, int Y, int Z)> marked, Func<Vector3, bool> shows)
    {
        Vector3 min = Vector3.Min(a, Vector3.Min(b, c)), max = Vector3.Max(a, Vector3.Max(b, c));
        (int x0, int x1) = Entered(min.X, max.X);
        (int y0, int y1) = Entered(min.Y, max.Y);
        (int z0, int z1) = Entered(min.Z, max.Z);
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                {
                    var centre = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f);
                    if (!marked.Contains((x, y, z)) && Touches(a - centre, b - centre, c - centre) && shows?.Invoke(centre) != false)
                        marked.Add((x, y, z));
                }
    }

    /// <summary>A triangle that only reaches into a cell by a hair (a table's rim a tenth of a millimetre over its top) is not in it.</summary>
    private const float Hair = 0.04f;

    private static (int From, int To) Entered(float min, float max)
        => max - min > 2 * Hair ? (Floor(min + Hair), Floor(max - Hair)) : (Floor((min + max) / 2f), Floor((min + max) / 2f));

    private static int Floor(float v) => (int)MathF.Floor(v);

    // Whether the triangle touches the unit cube around the origin: no axis separates them (the cube's faces are the caller's loop).
    private static bool Touches(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, bc = c - b, ca = a - c;
        Vector3 normal = Vector3.Cross(ab, bc);
        if (MathF.Abs(Vector3.Dot(normal, a)) > 0.5f * (MathF.Abs(normal.X) + MathF.Abs(normal.Y) + MathF.Abs(normal.Z)))
            return false;
        foreach (Vector3 edge in new[] { ab, bc, ca })
            foreach (Vector3 axis in new[] { new Vector3(0, -edge.Z, edge.Y), new Vector3(edge.Z, 0, -edge.X), new Vector3(-edge.Y, edge.X, 0) })
            {
                float pa = Vector3.Dot(a, axis), pb = Vector3.Dot(b, axis), pc = Vector3.Dot(c, axis);
                float reach = 0.5f * (MathF.Abs(axis.X) + MathF.Abs(axis.Y) + MathF.Abs(axis.Z));
                if (MathF.Min(pa, MathF.Min(pb, pc)) > reach || MathF.Max(pa, MathF.Max(pb, pc)) < -reach)
                    return false;
            }
        return true;
    }

    // Marks what cannot be reached from outside, nor from under a thing that stands on the floor: a closed body is solid, which takes fewer boxes than its shell.
    private static void Fill(HashSet<(int X, int Y, int Z)> marked)
    {
        if (marked.Count == 0)
            return;
        int low = marked.Min(c => c.Y);
        int x0 = marked.Min(c => c.X) - 1, x1 = marked.Max(c => c.X) + 1, y0 = low is 0 or 1 ? low : low - 1, y1 = marked.Max(c => c.Y) + 1,
            z0 = marked.Min(c => c.Z) - 1, z1 = marked.Max(c => c.Z) + 1;
        var outside = new HashSet<(int X, int Y, int Z)> { (x0, y1, z0) };
        var open = new Queue<(int X, int Y, int Z)>(outside);
        while (open.Count > 0)
        {
            (int x, int y, int z) = open.Dequeue();
            foreach ((int X, int Y, int Z) next in new[] { (x + 1, y, z), (x - 1, y, z), (x, y + 1, z), (x, y - 1, z), (x, y, z + 1), (x, y, z - 1) })
                if (next.X >= x0 && next.X <= x1 && next.Y >= y0 && next.Y <= y1 && next.Z >= z0 && next.Z <= z1 && !marked.Contains(next) && outside.Add(next))
                    open.Enqueue(next);
        }
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    if (!outside.Contains((x, y, z)))
                        marked.Add((x, y, z));
    }

    /// <summary>Covers the cells with boxes, each grown as far as it goes along one axis after the other; the order of the axes that needs the fewest boxes wins.</summary>
    private static List<ShapeBox> Cover(HashSet<(int X, int Y, int Z)> cells)
    {
        List<ShapeBox> best = null;
        foreach (int[] order in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } })
        {
            var left = new HashSet<(int X, int Y, int Z)>(cells);
            var boxes = new List<ShapeBox>();
            foreach ((int X, int Y, int Z) start in cells.OrderBy(c => c.Y).ThenBy(c => c.X).ThenBy(c => c.Z))
            {
                if (!left.Contains(start))
                    continue;
                int[] lo = { start.X, start.Y, start.Z }, hi = { start.X, start.Y, start.Z };
                foreach (int axis in order)
                    while (Row(lo, hi, axis).All(left.Contains))
                        hi[axis]++;
                for (int x = lo[0]; x <= hi[0]; x++)
                    for (int y = lo[1]; y <= hi[1]; y++)
                        for (int z = lo[2]; z <= hi[2]; z++)
                            left.Remove((x, y, z));
                boxes.Add(new ShapeBox(lo[0], lo[1], lo[2], hi[0] + 1, hi[1] + 1, hi[2] + 1));
                if (best != null && boxes.Count >= best.Count)
                    break;
            }
            if (best == null || boxes.Count < best.Count)
                best = boxes;
        }
        return best;
    }

    // The layer of cells just past the box's far side along an axis.
    private static IEnumerable<(int X, int Y, int Z)> Row(int[] lo, int[] hi, int axis)
    {
        int[] from = (int[])lo.Clone(), to = (int[])hi.Clone();
        from[axis] = to[axis] = hi[axis] + 1;
        for (int x = from[0]; x <= to[0]; x++)
            for (int y = from[1]; y <= to[1]; y++)
                for (int z = from[2]; z <= to[2]; z++)
                    yield return (x, y, z);
    }

    // Cuts the boxes to the model's own bounds: a plate thinner than a cell keeps its thickness (at least one subunit), also when it lies on the border of two cells.
    private static List<ShapeBox> Trim(IEnumerable<ShapeBox> boxes, IReadOnlyList<Surface> surfaces)
    {
        Vector3 min = surfaces.SelectMany(s => s.Positions).Aggregate(Vector3.Min) * ShapeBox.UnitsPerMetre, max = surfaces.SelectMany(s => s.Positions).Aggregate(Vector3.Max) * ShapeBox.UnitsPerMetre;
        (int x0, int y0, int z0) = (Floor(min.X + 0.01f), Floor(min.Y + 0.01f), Floor(min.Z + 0.01f));
        (int x1, int y1, int z1) = (Math.Max(x0 + 1, Ceiling(max.X)), Math.Max(y0 + 1, Ceiling(max.Y)), Math.Max(z0 + 1, Ceiling(max.Z)));
        List<ShapeBox> cut = boxes.Select(b =>
        {
            ((int bx0, int bx1), (int by0, int by1), (int bz0, int bz1)) = (Within(b.X0, b.X1, x0, x1), Within(b.Y0, b.Y1, y0, y1), Within(b.Z0, b.Z1, z0, z1));
            return new ShapeBox(bx0, by0, bz0, bx1, by1, bz1);
        }).Distinct().ToList();
        return cut.Where(b => !cut.Any(o => o != b && ShapeBox.Around(o, b) == o)).ToList();
    }

    private static (int From, int To) Within(int from, int to, int least, int most)
    {
        from = Math.Clamp(from, least, most - 1);
        return (from, Math.Clamp(to, from + 1, most));
    }

    private static int Ceiling(float v) => (int)MathF.Ceiling(v - 0.01f);
}
