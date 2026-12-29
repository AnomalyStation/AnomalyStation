using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// A test collision view (M2 P4): a rectangular map of open tiles (1..Width, 1..Height on level 1; outside is solid, as
/// the contract says), a set of solid tiles, blocked faces, and standing capsules. What the server's bridge and a client's
/// replica give the controller, without a world.
/// </summary>
internal sealed class GridView : ICollisionView
{
    private readonly HashSet<(int X, int Y)> _solid = new();
    private readonly Dictionary<(int X, int Y), TileEdges> _edges = new();
    private readonly HashSet<(int X, int Y)> _tables = new();

    public GridView(int width = 20, int height = 20)
    {
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>The standing capsules (a test edits the list; ids are what GatherCapsules sorts by).</summary>
    public List<CapsuleObstacle> Capsules { get; } = new();

    public int IsSolidCalls { get; private set; }

    public GridView Solid(int x, int y)
    {
        _solid.Add((x, y));
        return this;
    }

    /// <summary>How high a table is.</summary>
    public const int TableTop = 109;

    /// <summary>A table that fills its tile.</summary>
    public GridView Table(int x, int y)
    {
        _solid.Add((x, y));
        _tables.Add((x, y));
        return this;
    }

    private readonly HashSet<(int X, int Y)> _flaps = new();

    /// <summary>DV360: tg's airtight plastic flaps on a tile (not solid).</summary>
    public GridView Flaps(int x, int y)
    {
        _flaps.Add((x, y));
        return this;
    }


    private readonly HashSet<(int X, int Y)> _blob = new();

    /// <summary>A tile solid only through tg's blob tiles (PASSBLOB).</summary>
    public GridView Blob(int x, int y)
    {
        _solid.Add((x, y));
        _blob.Add((x, y));
        return this;
    }


    private readonly HashSet<(int X, int Y)> _ladders = new();

    /// <summary>DV397: a ladder on a tile (its rails block, LadderBody).</summary>
    public GridView Ladder(int x, int y)
    {
        _ladders.Add((x, y));
        return this;
    }

    public bool LadderAt(int x, int y, int z) => z == 1 && _ladders.Contains((x, y));

    private readonly HashSet<(int X, int Y)> _doors = new();

    /// <summary>DV915: a closed door on a tile (solid until <see cref="Open"/>).</summary>
    public GridView Door(int x, int y)
    {
        _doors.Add((x, y));
        _solid.Add((x, y));
        return this;
    }

    /// <summary>The tile is no longer solid (a door opened).</summary>
    public GridView Open(int x, int y)
    {
        _solid.Remove((x, y));
        return this;
    }

    public bool HoldsAhead(int x, int y, int z) => z != 1 || !_doors.Contains((x, y));

    public GridView Edge(int x, int y, TileEdges edges)
    {
        _edges[(x, y)] = edges;
        return this;
    }

    public bool IsSolid(int x, int y, int z)
    {
        IsSolidCalls++;
        if (z != 1 || x < 1 || y < 1 || x > Width || y > Height) return true;
        return _solid.Contains((x, y));
    }

    private readonly Dictionary<(int X, int Y), List<WalkBox>> _boxes = new();

    /// <summary>A box on a tile that is not solid: subunits from its middle.</summary>
    public GridView Box(int x, int y, int west, int south, int east, int north, BoxKind kind = BoxKind.None, byte thing = 1)
    {
        if (!_boxes.TryGetValue((x, y), out List<WalkBox> there))
            _boxes[(x, y)] = there = new List<WalkBox>();
        there.Add(new WalkBox((short)west, (short)south, (short)east, (short)north, 0, WalkTile.Full, Kind: kind, Thing: thing));
        return this;
    }

    private const ushort PassBlob = 8;

    public WalkTile ShapeAt(int x, int y, int z)
    {
        if (z == 1 && _boxes.TryGetValue((x, y), out List<WalkBox> boxes))
            return new WalkTile(boxes.ToArray());
        if (!IsSolid(x, y, z))
            return z == 1 && _flaps.Contains((x, y)) ? Whole(BoxKind.Flaps) : WalkTile.Of(false, EdgesOf(x, y, z));
        return z == 1 && _tables.Contains((x, y)) ? Whole(BoxKind.Climbed, top: TableTop) : z == 1 && _doors.Contains((x, y)) ? Whole(BoxKind.Door)
            : z == 1 && _blob.Contains((x, y)) ? Whole(BoxKind.None, PassBlob) : WalkTile.Wall;
    }

    private static WalkTile Whole(BoxKind kind, ushort passes = 0, short top = WalkTile.Full)
        => new([WalkTile.Wall.Boxes[0] with { Kind = kind, Passes = passes, Thing = 1, Top = top }]);

    public TileEdges EdgesOf(int x, int y, int z) => z == 1 && _edges.TryGetValue((x, y), out TileEdges e) ? e : TileEdges.None;

    public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
    {
        if (z != 1) return;
        foreach (CapsuleObstacle c in Capsules.OrderBy(c => c.Id))
        {
            if (c.Id == exclude) continue;
            if (Math.Abs(c.X - x) <= range && Math.Abs(c.Y - y) <= range)
                into.Add(c);
        }
    }

    /// <summary>Whether the body's circle (r subunits) overlaps a box of a tile (touching is allowed).</summary>
    public bool CircleInSolid(int cx, int cy, int r) => Nearest(cx, cy, r) < r;

    /// <summary>How near the nearest box is to a point, r when none is nearer than that.</summary>
    public double Nearest(int cx, int cy, int r)
    {
        double nearest = r;
        for (int tx = MotionMath.TileOf(cx - r); tx <= MotionMath.TileOf(cx + r); tx++)
            for (int ty = MotionMath.TileOf(cy - r); ty <= MotionMath.TileOf(cy + r); ty++)
                foreach (WalkBox box in ShapeAt(tx, ty, 1).Boxes)
                {
                    long dx = cx - Math.Clamp(cx, tx * 256 + box.West, tx * 256 + box.East), dy = cy - Math.Clamp(cy, ty * 256 + box.South, ty * 256 + box.North);
                    nearest = Math.Min(nearest, Math.Sqrt(dx * dx + dy * dy));
                }
        return nearest;
    }

    /// <summary>Whether the capsule's circle overlaps a standing capsule (touching is allowed).</summary>
    public bool InCapsule(int cx, int cy, int r)
    {
        foreach (CapsuleObstacle c in Capsules)
        {
            long min = r + MotionMath.Quantize(c.Radius);
            long dx = cx - c.X, dy = cy - c.Y;
            if (dx * dx + dy * dy < min * min) return true;
        }
        return false;
    }
}

/// <summary>Helpers shared by the motion tests.</summary>
internal static class MotionTest
{
    public static readonly MotionParams Run = MotionParams.DefaultRun;

    public static MotionInput Frame(sbyte x, sbyte y, uint seq = 1, ushort yaw = 0) => new(seq, x, y, yaw, MotionInputFlags.None);

    public static List<MotionEvent> Step(ref MotionState state, MotionInput input, MotionParams parameters, ICollisionView view)
    {
        var events = new MotionEvents();
        MotionStep.Step(ref state, in input, in parameters, view, events);
        var list = new List<MotionEvent>();
        for (int i = 0; i < events.Count; i++) list.Add(events[i]);
        return list;
    }

    /// <summary>tg moved the body's mob over a floor with nothing on it.</summary>
    public static void Displace(ref MotionState state, int x, int y, int z, ushort glideTicks, int reach = 1)
        => MotionStep.Displace(ref state, x, y, z, glideTicks, new LevelsView(), in Run, reach);

    /// <summary>An FNV-1a hash of a state, for the determinism goldens.</summary>
    public static ulong Hash(ulong h, in MotionState s)
    {
        h = Mix(h, (uint)s.X);
        h = Mix(h, (uint)s.Y);
        h = Mix(h, (uint)s.Z);
        h = Mix(h, s.Yaw);
        h = Mix(h, (uint)s.Posture);
        h = Mix(h, (uint)s.Driver);
        h = Mix(h, (uint)s.Slide.TargetX);
        h = Mix(h, (uint)s.Slide.TargetY);
        h = Mix(h, s.Slide.TicksLeft);
        h = Mix(h, (uint)(ushort)s.PressTimer);
        h = Mix(h, (uint)s.Height);
        h = Mix(h, (uint)s.VelH);
        return h;
    }

    public static ulong Mix(ulong h, uint v)
    {
        for (int i = 0; i < 4; i++)
        {
            h ^= (byte)(v >> (8 * i));
            h *= 1099511628211UL;
        }
        return h;
    }

    public const ulong FnvOffset = 14695981039346656037UL;
}
