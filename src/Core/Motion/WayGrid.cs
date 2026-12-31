namespace Anomaly.Core.Motion;

/// <summary>
/// Where bodies find room (docs/ai/specs/real-3d-ways.md): a tile with nothing on it is one place, its middle; on any other each quarter of a quarter (0.5 m) has a
/// place, the point of it farthest from everything solid, and how wide a body fits there. A tile is looked at when a way first leads to it, and kept until it or a tile
/// beside it changes; of open space nothing is kept, since one who flies through it would leave tiles without end behind.
/// </summary>
public sealed class WayGrid
{
    /// <summary>A tile's side is cut into so many cells.</summary>
    public const int Side = 4;

    /// <summary>Room for the widest body and more: how much there is past it nobody asks.</summary>
    public const int Wide = MotionMath.SubunitsPerTile / 2;

    private const int Half = MotionMath.SubunitsPerTile / 2, CellSide = MotionMath.SubunitsPerTile / Side;

    // How long a tile's shape is trusted without a look at the world's.
    private const int Trust = 100;

    /// <summary>The place of a cell, in subunits from the middle of its tile, and how far everything solid is from it.</summary>
    public readonly record struct Place(short X, short Y, short Room);

    private sealed class Tile(WalkTile shape, long seen)
    {
        internal readonly WalkTile Shape = shape;
        internal long Seen = seen;
        internal List<(int Passes, Place[] Places)> Cells;
    }

    private readonly ICollisionView _view;

    // The tiles by the block they are in (its TileKey), and the block that was asked for last: a search goes from tile to tile.
    private readonly Dictionary<long, Tile[]> _blocks = new();
    private long _lastKey = long.MinValue;
    private Tile[] _last;

    private readonly Tile _space = new(WalkTile.Space, long.MaxValue);
    private long _now;

    public WayGrid(ICollisionView view) => _view = view ?? throw new ArgumentNullException(nameof(view));

    /// <summary>How many tiles were cut into cells so far: the dear part of a search.</summary>
    public long Cuts { get; private set; }

    /// <summary>The time (ticks): a shape is compared with the world's again after five seconds, for a change nobody told of.</summary>
    public void Tick(long now) => _now = now;

    /// <summary>Something about the tile changed that bodies meet.</summary>
    public void Forget(int x, int y, int z)
    {
        for (int ty = y - 1; ty <= y + 1; ty++)
            for (int tx = x - 1; tx <= x + 1; tx++)
            {
                if (BlockOf(tx, ty, z) is not { } block)
                    continue;
                ref Tile tile = ref block[BlockAt.CellOf(tx, ty)];
                if ((tx, ty) == (x, y))
                    tile = null;
                else if (tile != null)
                    tile.Cells = null;
            }
    }

    private Tile[] BlockOf(int x, int y, int z)
    {
        long key = TileKey.Of(BlockAt.Of(x), BlockAt.Of(y), z);
        if (key != _lastKey && _blocks.TryGetValue(key, out Tile[] block))
            (_lastKey, _last) = (key, block);
        return key == _lastKey ? _last : null;
    }

    internal int LevelHeight => _view.LevelHeight;

    /// <summary>What bodies meet on a tile.</summary>
    public WalkTile ShapeAt(int x, int y, int z) => At(x, y, z).Shape;

    private Tile At(int x, int y, int z)
    {
        Tile tile = BlockOf(x, y, z)?[BlockAt.CellOf(x, y)];
        if (tile != null && _now - tile.Seen <= Trust)
            return tile;
        WalkTile shape = _view.ShapeAt(x, y, z);
        if (tile != null && shape.Equals(tile.Shape))
        {
            tile.Seen = _now;
            return tile;
        }
        bool space = shape.Equals(WalkTile.Space);
        if (tile != null || !space)
            Forget(x, y, z); // (one that is seen for the first time may have been open space before)
        if (space)
            return _space;
        long key = TileKey.Of(BlockAt.Of(x), BlockAt.Of(y), z);
        if (!_blocks.TryGetValue(key, out Tile[] block))
            _blocks[key] = block = new Tile[BlockAt.Cells];
        return block[BlockAt.CellOf(x, y)] = new Tile(shape, _now);
    }

    /// <summary>
    /// The places on a tile for bodies with these pass flags, row by row from the south-west; null when nothing there is in their way, and the tile is one place. Doors do
    /// not count: whether one opens is asked on the way through.
    /// </summary>
    public Place[] PlacesOf(int x, int y, int z, in MotionParams body)
    {
        Tile tile = At(x, y, z);
        bool stands = false;
        foreach (ref readonly WalkBox box in tile.Shape.Boxes)
            stands |= Counts(in box, in body);
        if (!stands)
            return null;
        // which of the flags matter here
        int flags = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                foreach (ref readonly WalkBox box in At(x + dx, y + dy, z).Shape.Boxes)
                    flags |= box.Passes | ((box.Kind & BoxKind.Flaps) != 0 ? 1 << 16 : 0);
        flags &= body.Passes | (body.PassesFlaps ? 1 << 16 : 0);
        tile.Cells ??= new List<(int, Place[])>(1);
        foreach ((int passes, Place[] known) in tile.Cells)
            if (passes == flags)
                return known;
        Place[] cells = Cut(x, y, z, in body);
        tile.Cells.Add((flags, cells));
        Cuts++;
        return cells;
    }

    private static bool Counts(in WalkBox box, in MotionParams body)
        => (box.Kind & BoxKind.Door) == 0 && box.Top > 0 && box.Bottom < MotionStep.StoopHeight && MotionStep.Holds(in box, in body, lying: false);

    private Place[] Cut(int x, int y, int z, in MotionParams body)
    {
        Span<(int West, int South, int East, int North)> room = stackalloc (int, int, int, int)[64];
        var boxes = new SpanList(room);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                (int cx, int cy) = (dx * MotionMath.SubunitsPerTile, dy * MotionMath.SubunitsPerTile);
                WalkTile there = At(x + dx, y + dy, z).Shape;
                if (there.Rise != MotionDir.None && (dx, dy) != (0, 0))
                    boxes.Add((cx - Half, cy - Half, cx + Half, cy + Half)); // (its low end is a way of its own)
                foreach (ref readonly WalkBox box in there.Boxes)
                    if (Counts(in box, in body))
                        boxes.Add((cx + box.West, cy + box.South, cx + box.East, cy + box.North));
            }
        var cells = new Place[Side * Side];
        Span<(int West, int South, int East, int North)> near = new (int, int, int, int)[boxes.Items.Length];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = Roomiest(boxes.Items, near, -Half + i % Side * CellSide, -Half + i / Side * CellSide);
        return cells;
    }

    // The point of a cell with the most room: its middle when that has enough, else the best of nine, and from there uphill in ever smaller steps.
    private static Place Roomiest(ReadOnlySpan<(int West, int South, int East, int North)> all, Span<(int West, int South, int East, int North)> near, int west, int south)
    {
        int x = west + CellSide / 2, y = south + CellSide / 2, count = 0;
        long best = RoomAt(all, x, y);
        // what is so much farther from the middle than the nearest is nowhere in the cell the nearest
        double reach = Math.Sqrt(best) + CellSide * 1.5;
        foreach (ref readonly (int West, int South, int East, int North) box in all)
            if (Room2(in box, x, y) < reach * reach)
                near[count++] = box;
        ReadOnlySpan<(int West, int South, int East, int North)> boxes = near[..count];
        for (int step = CellSide / 2; step >= 1 && best < (long)Wide * Wide; step /= 2)
        {
            (int fromX, int fromY) = (x, y);
            for (int dy = -step; dy <= step; dy += step)
                for (int dx = -step; dx <= step; dx += step)
                {
                    int px = Math.Clamp(fromX + dx, west, west + CellSide), py = Math.Clamp(fromY + dy, south, south + CellSide);
                    long room = RoomAt(boxes, px, py);
                    if (room > best)
                        (x, y, best) = (px, py, room);
                }
            if (best == 0)
                break; // (a gap that shows at none of the nine is too narrow for any body)
        }
        return new Place((short)x, (short)y, (short)Math.Min(Wide, (int)Math.Sqrt(best)));
    }

    // The square of the distance to the nearest box.
    private static long RoomAt(ReadOnlySpan<(int West, int South, int East, int North)> boxes, int x, int y)
    {
        long least = (long)Wide * Wide;
        foreach (ref readonly (int West, int South, int East, int North) box in boxes)
            least = Math.Min(least, Room2(in box, x, y));
        return least;
    }

    private static int Room2(in (int West, int South, int East, int North) box, int x, int y)
    {
        int dx = Math.Max(Math.Max(box.West - x, x - box.East), 0), dy = Math.Max(Math.Max(box.South - y, y - box.North), 0);
        return dx * dx + dy * dy;
    }

    // Boxes on the stack; past their room on the heap.
    private ref struct SpanList(Span<(int West, int South, int East, int North)> room)
    {
        private Span<(int West, int South, int East, int North)> _items = room;
        private int _count;

        public readonly ReadOnlySpan<(int West, int South, int East, int North)> Items => _items[.._count];

        public void Add((int, int, int, int) item)
        {
            if (_count == _items.Length)
            {
                var more = new (int, int, int, int)[_count * 2];
                _items.CopyTo(more);
                _items = more;
            }
            _items[_count++] = item;
        }
    }
}
