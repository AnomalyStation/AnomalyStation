using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>A test collision view of several levels, for the heights: every tile is an empty floor until something is put on it; outside the map is wall.</summary>
internal sealed class LevelsView(int levels = 3, int size = 20) : ICollisionView
{
    private readonly Dictionary<(int X, int Y, int Z), WalkTile> _tiles = new();

    public int LevelHeight { get; init; } = MotionMath.SubunitsPerTile;

    /// <summary>The other bodies, with the level each is on.</summary>
    public List<(int Z, CapsuleObstacle Body)> Bodies { get; } = new();

    public WalkTile this[int x, int y, int z]
    {
        get => IsOutsideMap(x, y, z) ? WalkTile.Wall : _tiles.GetValueOrDefault((x, y, z), WalkTile.Empty);
        set => _tiles[(x, y, z)] = value;
    }

    /// <summary>Puts a box on a tile, beside what is there: subunits from the tile's middle and from the floor.</summary>
    public LevelsView Box(int x, int y, int z, int top, int west = -128, int south = -128, int east = 128, int north = 128, BoxKind kind = BoxKind.None, int bottom = 0, ushort passes = 0)
    {
        WalkTile there = this[x, y, z];
        var box = new WalkBox((short)west, (short)south, (short)east, (short)north, (short)bottom, (short)top, passes, kind, Thing: (byte)(there.All.Length + 1));
        this[x, y, z] = new WalkTile([.. there.All, box], there.Open, there.Rise, there.Through);
        return this;
    }

    /// <summary>Open space: nobody falls through it, and one who flies gets through.</summary>
    public LevelsView Space(int x, int y, int z)
    {
        this[x, y, z] = new WalkTile(this[x, y, z].All.ToArray(), through: true);
        return this;
    }

    public LevelsView Table(int x, int y, int z = 1, int top = GridView.TableTop) => Box(x, y, z, top, kind: BoxKind.Climbed);

    public LevelsView Wall(int x, int y, int z = 1)
    {
        this[x, y, z] = WalkTile.Wall;
        return this;
    }

    /// <summary>A tile without a floor.</summary>
    public LevelsView Hole(int x, int y, int z)
    {
        this[x, y, z] = new WalkTile(this[x, y, z].All.ToArray(), open: true);
        return this;
    }

    /// <summary>A flight of stairs, with the hole above it that it leads up through.</summary>
    public LevelsView Stairs(int x, int y, int z, byte up)
    {
        this[x, y, z] = new WalkTile(this[x, y, z].All.ToArray(), rise: up);
        return Hole(x, y, z + 1);
    }

    /// <summary>The loose things, which come on top of what is on the tiles.</summary>
    public LooseThings Loose { get; } = new();

    public WalkTile ShapeAt(int x, int y, int z) => Loose.On(this[x, y, z], x, y, z);

    public long LooseAt(int x, int y, int z, byte thing) => Loose.At(x, y, z, thing);

    public bool TryGetThing(long id, out MotionState state, out MotionParams parameters) => Loose.TryGet(id, out state, out parameters);

    public void PutThing(long id, in MotionState state)
    {
        Loose.TryGet(id, out _, out MotionParams parameters);
        Loose.Put(id, in state, in parameters);
    }

    public bool IsLinkedBelow(int z) => z > 1 && z <= levels;

    public bool IsSolid(int x, int y, int z) => this[x, y, z].Boxes.Length > 0;

    public bool IsOutsideMap(int x, int y, int z) => x < 1 || y < 1 || z < 1 || x > size || y > size || z > levels;

    public TileEdges EdgesOf(int x, int y, int z) => TileEdges.None;

    public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
        => into.AddRange(Bodies.Where(b => b.Z == z && b.Body.Id != exclude && Math.Abs(b.Body.X - x) <= range && Math.Abs(b.Body.Y - y) <= range).Select(b => b.Body));
}
