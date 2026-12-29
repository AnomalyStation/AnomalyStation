using System.Runtime.InteropServices;

namespace Anomaly.Core.Motion;

/// <summary>How one gets to a point of a way from the one before.</summary>
public enum WayKind : byte
{
    /// <summary>Straight over the floor.</summary>
    Walk,

    /// <summary>Along a flight of stairs, up or down.</summary>
    Stairs,

    /// <summary>Over an edge, and down to the floor below.</summary>
    Drop,

    /// <summary>On wings, straight up or down through a hole.</summary>
    Flight,
}

/// <summary>A point of a way: subunits, and its level.</summary>
public readonly record struct WayPoint(int X, int Y, int Z, WayKind Kind = WayKind.Walk);

/// <summary>Where a way is to lead.</summary>
/// <param name="Until">So many subunits before the point it ends, with nothing in between.</param>
/// <param name="Near">So near is enough, whatever is in between; 0: it is not.</param>
/// <param name="Filled">The tile the goal fills itself: what is on it is not in the way.</param>
/// <param name="Height">How high over the floor it is, for one that flies.</param>
public readonly record struct WayGoal(int X, int Y, int Z, int Until = 0, int Near = 0, (int X, int Y)? Filled = null, int Height = 0);

/// <summary>Who looks for a way.</summary>
public interface IWayfarer
{
    /// <summary>Its width, and what lets it through.</summary>
    MotionParams Body { get; }

    /// <summary>Whether it flies: holes do not swallow it, and lead it up and down.</summary>
    bool Flies { get; }

    /// <summary>Whether it jumps down a hole, one level, to get at a goal below.</summary>
    bool Drops { get; }

    /// <summary>Whether it sets foot on a tile (not into lava, a chasm or space).</summary>
    bool MayEnter(int x, int y, int z);

    /// <summary>Whether a thing of a tile (<see cref="WalkBox.Thing"/>; 0 is the tile itself) lets it through though its box is in the way: a door it has access to, a web it weaves.</summary>
    bool LetsThrough(int x, int y, int z, byte thing);
}

/// <summary>
/// The search for a way (docs/ai/specs/real-3d-ways.md): from place to place of the <see cref="WayGrid"/>, wherever the body goes straight from the one to the next,
/// along stairs and through holes from level to level, the most promising first (A*). It can be interrupted: it counts the places it visits, not the time, so that the
/// same round finds the same ways.
/// </summary>
public sealed class WaySearch
{
    /// <summary>A jump down a hole counts as so long a detour, since it hurts.</summary>
    public const int DropCost = 20 * Tile;

    /// <summary>What cutting a tile into cells costs, in visits.</summary>
    public const int CutCost = 20;

    private const int Tile = MotionMath.SubunitsPerTile, Half = Tile / 2;

    // The places of a tile: its 16 cells, its middle, before the low end of the flight of stairs on it, past the upper end of the flight under it, where the search
    // starts; on a tile with nothing on it, those straight in front of the cells of the tiles beside it, four to a side; and the corners a body turns between one cell and
    // the next where it cannot go straight, two for each side of each cell.
    private const int Middle = 16, Foot = 17, Head = 18, Start = 19, Front = 20, Corner = 36, PlaceBits = 8, PlaceMask = (1 << PlaceBits) - 1;

    // So far past the ends of a flight its two places lie: there the body has changed its level.
    private const int Past = 8;

    private struct Node
    {
        public int X, Y, Cost;
        public long From;
        public WayKind Kind;
        public bool Done;
    }

    private readonly WayGrid _grid;
    private readonly IWayfarer _who;
    private readonly Eyes _view;
    private readonly WayGoal _goal;
    private readonly int _startX, _startY, _startZ, _startHeight, _radius, _most;
    private readonly MotionParams _body, _strict; // (the strip of a body may touch a thing by one subunit, for one that leans on it; on the way it may not)
    private readonly Dictionary<long, Node> _nodes = new();
    private readonly Dictionary<(int X, int Y, int Z), bool> _allowed = new();
    private readonly PriorityQueue<long, long> _open = new();
    private int _left, _nearest = int.MaxValue;
    private long _nearestKey, _order;

    /// <param name="from">Where the body is.</param>
    /// <param name="height">How high its feet are over the floor of its level.</param>
    /// <param name="most">The longest way it takes, in subunits.</param>
    /// <param name="visits">After so many places it gives up.</param>
    public WaySearch(WayGrid grid, IWayfarer who, WayPoint from, int height, in WayGoal goal, int most, int visits)
    {
        (_grid, _who, _goal, _most, _left) = (grid ?? throw new ArgumentNullException(nameof(grid)), who ?? throw new ArgumentNullException(nameof(who)), goal, most, visits);
        (_startX, _startY, _startZ, _startHeight, _body) = (from.X, from.Y, from.Z, height, who.Body);
        _radius = MotionMath.Quantize(_body.Radius);
        _strict = _body with { Radius = (_radius + 1) / (float)Tile };
        _view = new Eyes(grid, who);
        long start = Key(MotionMath.TileOf(from.X), MotionMath.TileOf(from.Y), from.Z, Start);
        _nodes[start] = new Node { X = from.X, Y = from.Y };
        _open.Enqueue(start, 0);
    }

    /// <summary>Whether it has ended.</summary>
    public bool Over { get; private set; }

    /// <summary>Whether <see cref="Way"/> leads to the goal; else it leads to the place nearest to it.</summary>
    public bool Found { get; private set; }

    /// <summary>The points to go to, one after the other; null as long as it searches.</summary>
    public List<WayPoint> Way { get; private set; }

    /// <summary>How many places it has looked around from.</summary>
    public int Visited { get; private set; }

    /// <summary>Searches on, for as many visits as the budget has left. Returns whether it is over.</summary>
    public bool Go(ref int budget)
    {
        while (!Over && budget > 0)
        {
            if (_left <= 0 || !_open.TryDequeue(out long key, out _))
            {
                Finish(_nearestKey, false);
                break;
            }
            ref Node known = ref CollectionsMarshal.GetValueRefOrNullRef(_nodes, key);
            if (known.Done)
                continue;
            known.Done = true;
            Node node = known; // (the table may move while its neighbours are added)
            long cuts = _grid.Cuts;
            int z = ZOf(key), left = Left(node.X, node.Y, z);
            if (left < _nearest)
                (_nearest, _nearestKey) = (left, key);
            if (IsThere(node, z, out bool on))
            {
                Finish(key, true, on);
                break;
            }
            Visit(key, node);
            Visited++;
            int cost = 1 + CutCost * (int)(_grid.Cuts - cuts);
            budget -= cost;
            _left -= cost;
        }
        return Over;
    }

    // ---- places ----

    private static long Key(int x, int y, int z, int place) => (((long)z << 12 | (uint)x & 0xFFF) << 12 | (uint)y & 0xFFF) << PlaceBits | (uint)place;

    private static int XOf(long key) => (int)(key >> 12 + PlaceBits) & 0xFFF;

    private static int YOf(long key) => (int)(key >> PlaceBits) & 0xFFF;

    private static int ZOf(long key) => (int)(key >> 24 + PlaceBits);

    private static int PlaceOf(long key) => (int)(key & PlaceMask);

    // The least there is still to go from a point, subunits.
    private int Left(int x, int y, int z)
    {
        double east = x - _goal.X, north = y - _goal.Y;
        return Math.Max(0, (int)Math.Sqrt(east * east + north * north) - Math.Max(_goal.Until, _goal.Near)) + Math.Abs(z - _goal.Z) * Tile;
    }

    // Whether the way ends at a node: near enough, or with nothing between it and the goal (it goes on to that then).
    private bool IsThere(in Node node, int z, out bool on)
    {
        on = false;
        if (z != _goal.Z)
            return false;
        double east = _goal.X - node.X, north = _goal.Y - node.Y, far = Math.Sqrt(east * east + north * north);
        if (_goal.Near > 0 && far <= _goal.Near)
            return true;
        if (far - _goal.Until > 2 * Tile)
            return false;
        return on = IsStraight(_view, _who, node.X, node.Y, z, node.From == 0 ? _startHeight : 0, _goal, in _body, out _);
    }

    /// <summary>
    /// Whether a body gets straight from a point to the goal: past everything solid, and only over tiles it may enter. One that flies gets to the goal's height on the way, on
    /// another level too; where that is not free it may still get there at the height it has (<paramref name="level"/>).
    /// </summary>
    public static bool IsStraight(ICollisionView view, IWayfarer who, int x, int y, int z, int height, in WayGoal goal, in MotionParams body, out bool level)
    {
        level = false;
        if (who.Flies && (goal.Z != z || goal.Height != height) && IsStraight(view, who, x, y, z, height, in goal, goal.Z, goal.Height, in body))
            return true;
        return goal.Z == z && IsStraight(view, who, x, y, z, height, in goal, z, height, in body) && (level = true);
    }

    private static bool IsStraight(ICollisionView view, IWayfarer who, int x, int y, int z, int height, in WayGoal goal, int endZ, int endHeight, in MotionParams body)
    {
        double east = goal.X - x, north = goal.Y - y, far = Math.Sqrt(east * east + north * north), share = far <= goal.Until ? 0 : (far - goal.Until) / far;
        (int endX, int endY, int rise) = (x + (int)(east * share), y + (int)(north * share), (endZ - z) * view.LevelHeight + endHeight - height);
        if (!(who.Flies ? MotionStep.IsFree(view, x, y, z, height, endX, endY, endZ, endHeight, in body, goal.Filled) : MotionStep.IsFree(view, x, y, endX, endY, z, in body, goal.Filled, height)))
            return false;
        (int X, int Y, int Z) tile = (MotionMath.TileOf(x), MotionMath.TileOf(y), z);
        int steps = (int)Math.Ceiling(Math.Max(far * share, Math.Abs(rise)) / (Tile / 4));
        for (int i = 1; i <= steps; i++)
        {
            (int X, int Y, int Z) now = (MotionMath.TileOf(x + (endX - x) * i / steps), MotionMath.TileOf(y + (endY - y) * i / steps),
                rise == 0 ? z : z + (int)Math.Floor((height + rise * i / steps) / (double)view.LevelHeight));
            if (now != tile && !(who.MayEnter(now.X, now.Y, now.Z) && (who.Flies || !view.ShapeAt(now.X, now.Y, now.Z).Open)))
                return false;
            tile = now;
        }
        return true;
    }

    // Whether it may walk onto a tile: one with a floor for it.
    private bool Allowed(int x, int y, int z)
    {
        if (_allowed.TryGetValue((x, y, z), out bool known))
            return known;
        return _allowed[(x, y, z)] = (_who.Flies || !_grid.ShapeAt(x, y, z).Open) && _who.MayEnter(x, y, z);
    }

    private void Visit(long key, in Node node)
    {
        (int x, int y, int z, int place) = (XOf(key), YOf(key), ZOf(key), PlaceOf(key));
        switch (place)
        {
            case Start:
                SetOut(key, node, x, y, z);
                return;
            case Foot:
            {
                (int ux, int uy) = StepOf(_grid.ShapeAt(x, y, z).Rise);
                Climb(key, node, x, y, z, up: true);
                Into(key, node, x - ux, y - uy, z, -ux, -uy);
                return;
            }
            case Head:
            {
                (int ux, int uy) = StepOf(_grid.ShapeAt(x, y, z - 1).Rise);
                Climb(key, node, x, y, z - 1, up: false);
                Into(key, node, x + ux, y + uy, z, ux, uy);
                return;
            }
            case Middle:
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if ((dx, dy) != (0, 0))
                            Into(key, node, x + dx, y + dy, z, dx, dy);
                break;
            case >= Corner:
            {
                int cell = place - Corner & 15;
                (int dx, int dy) = StepOf((byte)(1 << (place - Corner >> 4 & 3)));
                Beside(key, node, x, y, z, cell % WayGrid.Side + dx, cell / WayGrid.Side + dy, dx, dy);
                return;
            }
            case >= Front:
            {
                (int dx, int dy) = StepOf((byte)(1 << (place - Front >> 2)));
                Around(key, node, x, y, z);
                int cell = Facing(dx, dy, place - Front & 3);
                if (_grid.PlacesOf(x + dx, y + dy, z, in _body) is { } places)
                    ToCell(key, node, x + dx, y + dy, z, cell, places[cell]);
                return;
            }
            default:
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if ((dx, dy) != (0, 0))
                            Beside(key, node, x, y, z, place % WayGrid.Side + dx, place / WayGrid.Side + dy, dx, dy);
                break;
        }
        if (!_who.Flies)
            return;
        if (_grid.ShapeAt(x, y, z).Through)
            Onto(key, node, x, y, z - 1, WayKind.Flight, Tile);
        if (_grid.ShapeAt(x, y, z + 1).Through)
            Onto(key, node, x, y, z + 1, WayKind.Flight, Tile);
    }

    // From where the body stands: to the places of its tile; when it can go to none of them, to those of the tiles around.
    private void SetOut(long key, in Node node, int x, int y, int z)
    {
        if (_grid.ShapeAt(x, y, z).Rise != MotionDir.None)
        {
            Climb(key, node, x, y, z, up: true);
            Climb(key, node, x, y, z, up: false);
            return;
        }
        if (_grid.ShapeAt(x, y, z).Open && !_who.Flies && _grid.ShapeAt(x, y, z - 1).Rise != MotionDir.None)
        {
            Climb(key, node, x, y, z - 1, up: true);
            Climb(key, node, x, y, z - 1, up: false);
            return;
        }
        int before = _nodes.Count;
        Around(key, node, x, y, z);
        if (_nodes.Count > before)
            return;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx, dy) != (0, 0))
                    if (_grid.PlacesOf(x + dx, y + dy, z, in _body) != null && Allowed(x + dx, y + dy, z))
                        Around(key, node, x + dx, y + dy, z);
                    else
                        Into(key, node, x + dx, y + dy, z, dx, dy);
    }

    private void Around(long key, in Node node, int x, int y, int z)
    {
        WayGrid.Place[] places = _grid.PlacesOf(x, y, z, in _body);
        if (places == null)
            Reach(key, node, Key(x, y, z, Middle), x * Tile, y * Tile, z, WayKind.Walk, 0, sure: false);
        else
            for (int i = 0; i < places.Length; i++)
                ToCell(key, node, x, y, z, i, places[i]);
    }

    // A flight of stairs from end to end: the low one on its level, the high one at the edge of the floor above.
    private void Climb(long key, in Node node, int x, int y, int z, bool up)
    {
        (int ux, int uy) = StepOf(_grid.ShapeAt(x, y, z).Rise);
        if (!_grid.ShapeAt(x, y, z + 1).Open)
            return;
        if (up)
            Reach(key, node, Key(x, y, z + 1, Head), x * Tile + ux * (Half + Past), y * Tile + uy * (Half + Past), z + 1, WayKind.Stairs, Half, sure: true);
        else
            Reach(key, node, Key(x, y, z, Foot), x * Tile - ux * (Half + Past), y * Tile - uy * (Half + Past), z, WayKind.Stairs, Half, sure: true);
    }

    // Onto the tile (x, y), which lies in the direction (dx, dy) of the node.
    private void Into(long key, in Node node, int x, int y, int z, int dx, int dy)
    {
        WalkTile shape = _grid.ShapeAt(x, y, z);
        bool aslant = dx != 0 && dy != 0;
        if (shape.Rise != MotionDir.None)
        {
            if ((dx, dy) == StepOf(shape.Rise) && _who.MayEnter(x, y, z))
                Reach(key, node, Key(x, y, z, Foot), x * Tile - dx * (Half + Past), y * Tile - dy * (Half + Past), z, WayKind.Walk, 0, sure: false);
            return;
        }
        if (shape.Open && !_who.Flies)
        {
            byte under = _grid.ShapeAt(x, y, z - 1).Rise;
            if (under != MotionDir.None)
            {
                (int ux, int uy) = StepOf(under);
                if ((dx, dy) == (-ux, -uy))
                    Reach(key, node, Key(x, y, z, Head), x * Tile + ux * (Half + Past), y * Tile + uy * (Half + Past), z, WayKind.Walk, 0, sure: false);
            }
            else if (_who.Drops && !aslant && _goal.Z < z && !_grid.ShapeAt(x, y, z - 1).Open && MotionStep.IsFree(_view, node.X, node.Y, x * Tile, y * Tile, z, in _body))
            {
                Onto(key, node, x, y, z - 1, WayKind.Drop, DropCost);
            }
            return;
        }
        if (!Allowed(x, y, z) || aslant && !(Allowed(x - dx, y, z) && Allowed(x, y - dy, z)))
            return;
        WayGrid.Place[] places = _grid.PlacesOf(x, y, z, in _body);
        if (places == null)
        {
            // from the middle of an empty tile to that of another nothing can be in the way, straight ahead, or aslant between two more of them
            bool sure = PlaceOf(key) == Middle && IsBare(shape) && IsBare(_grid.ShapeAt(x - dx, y - dy, z))
                && (!aslant || IsBare(_grid.ShapeAt(x - dx, y, z)) && IsBare(_grid.ShapeAt(x, y - dy, z)));
            if (!Reach(key, node, Key(x, y, z, Middle), x * Tile, y * Tile, z, WayKind.Walk, 0, sure) && !aslant && PlaceOf(key) < Middle)
                Before(key, node, x, y, z, -dx, -dy, (int)(dx != 0 ? key >> 2 : key) & 3);
            return;
        }
        // the cells along the side it comes from
        if (aslant)
        {
            int corner = (dy > 0 ? 0 : Last) * WayGrid.Side + (dx > 0 ? 0 : Last);
            ToCell(key, node, x, y, z, corner, places[corner]);
            return;
        }
        for (int i = 0; i < WayGrid.Side; i++)
        {
            int cell = Facing(dx, dy, i);
            if (!ToCell(key, node, x, y, z, cell, places[cell]) && places[cell].Room >= _radius && PlaceOf(key) == Middle)
                Before(key, node, x - dx, y - dy, z, dx, dy, i);
        }
    }

    // The i-th cell of the side of a tile that one coming in the direction (dx, dy) gets to.
    private static int Facing(int dx, int dy, int i) => dx != 0 ? i * WayGrid.Side + (dx > 0 ? 0 : Last) : (dy > 0 ? 0 : Last) * WayGrid.Side + i;

    private const int Last = WayGrid.Side - 1;

    // On an empty tile, to the place straight in front of a cell of the tile beside it: into a narrow gap one gets only straight ahead.
    private void Before(long key, in Node node, int x, int y, int z, int dx, int dy, int i)
    {
        if (_grid.PlacesOf(x + dx, y + dy, z, in _body) is not { } places)
            return;
        WayGrid.Place place = places[Facing(dx, dy, i)];
        int inside = Half - _radius - 1;
        Reach(key, node, Key(x, y, z, Front + SideOf(dx, dy) * 4 + i), x * Tile + (dx != 0 ? dx * inside : place.X), y * Tile + (dy != 0 ? dy * inside : place.Y), z, WayKind.Walk, 0, sure: false);
    }

    // The sides of a tile, numbered as the bits of a direction.
    private static int SideOf(int dx, int dy) => dx > 0 ? 2 : dx < 0 ? 3 : dy > 0 ? 0 : 1;

    // From a cell to the next one, which may be on another tile: (column, row) counts on past the edges of its own.
    private void Beside(long key, in Node node, int x, int y, int z, int column, int row, int dx, int dy)
    {
        int tx = column < 0 ? -1 : column >= WayGrid.Side ? 1 : 0, ty = row < 0 ? -1 : row >= WayGrid.Side ? 1 : 0;
        bool cells = (tx, ty) == (0, 0);
        if (!cells)
        {
            WalkTile shape = _grid.ShapeAt(x + tx, y + ty, z);
            cells = shape.Rise == MotionDir.None && (!shape.Open || _who.Flies) && _grid.PlacesOf(x + tx, y + ty, z, in _body) != null;
            if (!cells)
            {
                if ((dx, dy) == (tx, ty)) // (the middle of the tile beside is one place, whichever of the cells there it is)
                    Into(key, node, x + tx, y + ty, z, tx, ty);
                return;
            }
            if (!Allowed(x + tx, y + ty, z) || tx != 0 && ty != 0 && !(Allowed(x + tx, y, z) && Allowed(x, y + ty, z)))
                return;
        }
        int cell = (row & WayGrid.Side - 1) * WayGrid.Side + (column & WayGrid.Side - 1);
        WayGrid.Place place = _grid.PlacesOf(x + tx, y + ty, z, in _body)[cell];
        if (ToCell(key, node, x + tx, y + ty, z, cell, place) || place.Room < _radius || dx != 0 && dy != 0 || PlaceOf(key) >= Middle)
            return;
        // into a narrow gap, or out of it: first abreast and then on, or the other way round
        (int toX, int toY) = ((x + tx) * Tile + place.X, (y + ty) * Tile + place.Y);
        for (int i = 0; i < 2; i++)
        {
            (int atX, int atY) = i == 0 == (dx != 0) ? (node.X, toY) : (toX, node.Y);
            if (MotionStep.IsFree(_view, atX, atY, toX, toY, z, in _strict)
                && Reach(key, node, Key(x, y, z, Corner + (i << 6) + (SideOf(dx, dy) << 4) + PlaceOf(key)), atX, atY, z, WayKind.Walk, 0, sure: false))
                return;
        }
    }

    private bool ToCell(long key, in Node node, int x, int y, int z, int cell, WayGrid.Place place)
        => place.Room >= _radius && Reach(key, node, Key(x, y, z, cell), x * Tile + place.X, y * Tile + place.Y, z, WayKind.Walk, 0, sure: false);

    // To the roomiest place of a tile above or below.
    private void Onto(long key, in Node node, int x, int y, int z, WayKind kind, int extra)
    {
        if (!Allowed(x, y, z) || _grid.ShapeAt(x, y, z).Rise != MotionDir.None)
            return;
        WayGrid.Place[] places = _grid.PlacesOf(x, y, z, in _body);
        if (places == null)
        {
            Reach(key, node, Key(x, y, z, Middle), x * Tile, y * Tile, z, kind, extra, sure: true);
            return;
        }
        int best = 0;
        for (int i = 1; i < places.Length; i++)
            if (places[i].Room > places[best].Room)
                best = i;
        if (places[best].Room >= _radius)
            Reach(key, node, Key(x, y, z, best), x * Tile + places[best].X, y * Tile + places[best].Y, z, kind, extra, sure: true);
    }

    private static bool IsBare(WalkTile shape) => shape.Boxes.Length == 0 && shape.Rise == MotionDir.None;

    private static (int X, int Y) StepOf(byte dir)
        => dir switch { MotionDir.North => (0, 1), MotionDir.South => (0, -1), MotionDir.East => (1, 0), MotionDir.West => (-1, 0), _ => (0, 0) };

    // A place one gets to from a node; kept when it is the shortest way there so far and nothing stands between (sure: that is known already), which is the answer.
    private bool Reach(long from, in Node node, long key, int x, int y, int z, WayKind kind, int extra, bool sure)
    {
        double east = x - node.X, north = y - node.Y;
        int cost = node.Cost + (int)Math.Sqrt(east * east + north * north) + extra, left = Left(x, y, z);
        if (cost + left > _most)
            return true;
        ref Node known = ref CollectionsMarshal.GetValueRefOrNullRef(_nodes, key);
        if (!System.Runtime.CompilerServices.Unsafe.IsNullRef(ref known) && (known.Done || known.Cost <= cost))
            return true;
        if (!sure && !(PlaceOf(from) == Start ? MotionStep.IsFree(_view, node.X, node.Y, x, y, z, in _body, null, _startHeight) : MotionStep.IsFree(_view, node.X, node.Y, x, y, z, in _strict)))
            return false;
        _nodes[key] = new Node { X = x, Y = y, Cost = cost, From = from, Kind = kind };
        // a little in favour of what lies toward the goal, and among equals the first
        _open.Enqueue(key, ((long)cost + left + left / 4 << 24) + (_order++ & 0xFFFFFF));
        return true;
    }

    private void Finish(long key, bool found, bool on = false)
    {
        (Over, Found) = (true, found);
        Way = new List<WayPoint>();
        if (on)
            Way.Add(new WayPoint(_goal.X, _goal.Y, _goal.Z));
        while (key != 0 && _nodes[key] is { From: not 0 } node)
        {
            Way.Add(new WayPoint(node.X, node.Y, ZOf(key), node.Kind));
            key = node.From;
        }
        Way.Reverse();
    }

    // The world as the one who searches meets it.
    private sealed class Eyes(WayGrid grid, IWayfarer who) : ICollisionView
    {
        public WalkTile ShapeAt(int x, int y, int z) => grid.ShapeAt(x, y, z);

        public bool LetsThrough(int x, int y, int z, byte thing) => who.LetsThrough(x, y, z, thing);

        public int LevelHeight => grid.LevelHeight;

        public bool IsSolid(int x, int y, int z) => grid.ShapeAt(x, y, z).Boxes.Length > 0;

        public TileEdges EdgesOf(int x, int y, int z) => TileEdges.None;

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
        {
        }
    }
}
