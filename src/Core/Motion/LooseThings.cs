namespace Anomaly.Core.Motion;

/// <summary>
/// Where the loose things of a world are (docs/ai/specs/real-3d-things.md), and what its tiles look like with them: the boxes of those that reach into a tile come on top of what
/// is fixed there, cut at its edges, in the order of their ids. The server and a client use the same, so both collide with the same boxes.
/// </summary>
public sealed class LooseThings
{
    private sealed class Thing(long id)
    {
        public readonly long Id = id;
        public MotionState State;
        public MotionParams Parameters;
        public (int West, int South, int East, int North, int Z) Tiles;
    }

    private sealed class Tile
    {
        public readonly List<Thing> Things = [];

        // What is fixed there, and how it looks with the things: made when somebody asks.
        public WalkTile Ground, Shape;
    }

    private readonly Dictionary<long, Thing> _things = [];
    private readonly Dictionary<(int X, int Y, int Z), Tile> _tiles = [];

    /// <summary>A tile looks different now.</summary>
    public Action<int, int, int> Changed { get; init; }

    public int Count => _things.Count;

    public bool TryGet(long id, out MotionState state, out MotionParams parameters)
    {
        bool known = _things.TryGetValue(id, out Thing thing);
        (state, parameters) = known ? (thing.State, thing.Parameters) : default;
        return known;
    }

    /// <summary>Has a thing at a place, a new one or one that moved.</summary>
    public void Put(long id, in MotionState state, in MotionParams parameters)
    {
        WalkBox box = parameters.Cargo.Box;
        (int West, int South, int East, int North, int Z) tiles =
            (MotionMath.TileOf(state.X + box.West), MotionMath.TileOf(state.Y + box.South), MotionMath.TileOf(state.X + box.East - 1), MotionMath.TileOf(state.Y + box.North - 1), state.Z);
        if (!_things.TryGetValue(id, out Thing thing))
            _things[id] = thing = new Thing(id);
        else if (thing.Tiles != tiles)
            Leave(thing);
        bool enters = thing.Tiles != tiles;
        (thing.State, thing.Parameters, thing.Tiles) = (state, parameters, tiles);
        for (int y = tiles.South; y <= tiles.North; y++)
            for (int x = tiles.West; x <= tiles.East; x++)
            {
                if (!_tiles.TryGetValue((x, y, tiles.Z), out Tile tile))
                    _tiles[(x, y, tiles.Z)] = tile = new Tile();
                if (enters)
                {
                    int at = tile.Things.FindIndex(other => other.Id > id);
                    tile.Things.Insert(at < 0 ? tile.Things.Count : at, thing);
                }
                tile.Shape = null;
                Changed?.Invoke(x, y, tiles.Z);
            }
    }

    public bool Remove(long id)
    {
        if (!_things.Remove(id, out Thing thing))
            return false;
        Leave(thing);
        return true;
    }

    private void Leave(Thing thing)
    {
        (int west, int south, int east, int north, int z) = thing.Tiles;
        for (int y = south; y <= north; y++)
            for (int x = west; x <= east; x++)
            {
                Tile tile = _tiles[(x, y, z)];
                tile.Things.Remove(thing);
                tile.Shape = null;
                if (tile.Things.Count == 0)
                    _tiles.Remove((x, y, z));
                Changed?.Invoke(x, y, z);
            }
    }

    /// <summary>How a tile looks with the loose things that reach into it.</summary>
    /// <param name="ground">What is fixed there.</param>
    public WalkTile On(WalkTile ground, int x, int y, int z)
    {
        if (!_tiles.TryGetValue((x, y, z), out Tile tile))
            return ground;
        if (tile.Shape == null || !ReferenceEquals(tile.Ground, ground))
        {
            (int most, int count) = (Math.Min(tile.Things.Count, byte.MaxValue - WalkTile.Loose), 0);
            Span<WalkBox> boxes = most <= 16 ? stackalloc WalkBox[most] : new WalkBox[most];
            for (int i = 0; i < most; i++)
            {
                MotionState at = tile.Things[i].State;
                if (WalkTile.TryCut(tile.Things[i].Parameters.Cargo.Box, at.X - x * MotionMath.SubunitsPerTile, at.Y - y * MotionMath.SubunitsPerTile, at.Height, i, out WalkBox part))
                    boxes[count++] = part;
            }
            (tile.Ground, tile.Shape) = (ground, ground.With(boxes[..count]));
        }
        return tile.Shape;
    }

    /// <summary>The id of the thing whose box on a tile has that number (<see cref="WalkBox.Thing"/>); 0 for none.</summary>
    public long At(int x, int y, int z, byte thing)
        => thing >= WalkTile.Loose && _tiles.TryGetValue((x, y, z), out Tile tile) && thing - WalkTile.Loose < tile.Things.Count ? tile.Things[thing - WalkTile.Loose].Id : 0;
}
