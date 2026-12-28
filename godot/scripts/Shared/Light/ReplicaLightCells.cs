using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Light;

// Owner: M3 P7. Engine-free.

/// <summary>
/// <see cref="ILightCells"/> over the replica's version-3 map state (<c>ReplicaWorld.IsOpaque</c>, <c>BaseLightIndexAt</c>,
/// <c>BaseLights</c>, <c>TurfTypeAt</c>); P5 fills those members.
/// </summary>
public sealed class ReplicaLightCells : ILightCells
{
    private const string SpacePrefix = "/turf/open/space";

    private readonly ReplicaWorld _world;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _spaceTypes = new(); // read from several threads (LightGrid.Flush)

    public ReplicaLightCells(ReplicaWorld world, int maxX, int maxY)
    {
        _world = world;
        MaxX = maxX;
        MaxY = maxY;
    }

    public int MaxX { get; }

    public int MaxY { get; }

    public bool IsOpaque(int x, int y, int z) => _world.IsOpaque(x, y, z);

    public uint BaseLight(int x, int y, int z)
    {
        int index = _world.BaseLightIndexAt(x, y, z);
        if (index <= 0)
            return 0u;
        IReadOnlyList<BaseLight> table = _world.BaseLights;
        return index <= table.Count ? table[index - 1].Rgba : 0u;
    }

    public bool IsOpenToSky(int x, int y, int z)
    {
        if (_world.IsOpaque(x, y, z) || !_world.CeilingAt(x, y, z).TransmitsLight)
            return false;
        // D325: a cell under a level of its multi-z stack sees the sky only through open space (or space) all the way up
        for (int up = z + 1; _world.IsLinkedBelow(up); up++)
        {
            if (_world.IsOpaque(x, y, up) || TurfStyle.Classify(_world.TurfTypeAt(x, y, up)) != TurfKind.Void || !_world.CeilingAt(x, y, up).TransmitsLight)
                return false;
        }
        return true;
    }

    public bool OpensBelow(int x, int y, int z)
        => _world.IsLinkedBelow(z) && !_world.IsOpaque(x, y, z) && IsVoid(_world.TurfTypeAt(x, y, z)) && !_world.CeilingAt(x, y, z - 1).Sealed;

    /// <summary>Whether a ladder's hatch is open in the floor of a cell, and in the ceiling under it (the map renderer's plan knows them); null: nowhere.</summary>
    public Func<int, int, int, bool> LadderHoleAt { get; init; }

    public bool LightPassesHead(int x, int y, int z)
        => (_world.CeilingAt(x, y, z).TransmitsLight && (!_world.IsLinkedBelow(z + 1) || SeesThrough(_world.TurfTypeAt(x, y, z + 1))) || HatchOver(x, y, z))
            && !FillsTile(x, y, z);

    // The hatch is smaller than its tile: the shadow map draws its rim.
    private bool HatchOver(int x, int y, int z) => LadderHoleAt?.Invoke(x, y, z + 1) == true && _world.IsLinkedBelow(z + 1);

    private bool SeesThrough(string type) => IsVoid(type) || TurfStyle.GlassFloor(type);

    // A wall as wide as its tile; the diagonal corner of a shuttle's hull (tg's SMOOTH_DIAGONAL_CORNERS) leaves half of it free.
    private bool FillsTile(int x, int y, int z)
        => _world.IsOpaque(x, y, z) && IsWallTurf(x, y, z) && !(_world.TryGetAppearance(_world.TurfAppearance(x, y, z), out AppearanceEntry look)
            && _world.ResolveString(look.IconState) is string state && state.EndsWith("-diagonal", StringComparison.Ordinal));

    /// <summary>
    /// <see cref="SkyLight.At"/> of every level of the stack in one pass down each column (the owner, 2026-11-15: filled level by level, each cell
    /// looking up the whole stack, a 13-level stack froze the game for half a second at every change of level).
    /// </summary>
    public void FillSkyStack(byte[][] levels, int low, int x0 = 1, int y0 = 1, int x1 = int.MaxValue, int y1 = int.MaxValue)
    {
        int w = MaxX + 1, fromX = Math.Max(1, x0), toX = Math.Min(MaxX, x1), fromY = Math.Max(1, y0), toY = Math.Min(MaxY, y1);
        void Row(int y)
        {
            for (int x = fromX; x <= toX; x++)
            {
                bool open = true; // nothing over this cell of the level below blocks the sky so far
                bool through = true; // light passes the turf of the level above, or there is none
                for (int i = levels.Length - 1; i >= 0; i--)
                {
                    int z = low + i;
                    bool opaque = _world.IsOpaque(x, y, z);
                    var ceiling = _world.CeilingAt(x, y, z);
                    bool clear = open && !opaque && ceiling.TransmitsLight;
                    levels[i][y * w + x] = clear ? SkyLight.Open : (through && ceiling.TransmitsLight || HatchOver(x, y, z)) && !FillsTile(x, y, z) ? SkyLight.OpenAbove : (byte)0;
                    string type = _world.TurfTypeAt(x, y, z);
                    open = clear && IsVoid(type);
                    through = SeesThrough(type);
                }
            }
        }
        // a whole stack (a new one in sight) by rows across the cores: each cell's column only reads the replica
        if ((long)(toX - fromX + 1) * (toY - fromY + 1) >= 128 * 128)
            System.Threading.Tasks.Parallel.For(fromY, toY + 1, Row);
        else
            for (int y = fromY; y <= toY; y++)
                Row(y);
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _voidTypes = new(); // read from several threads (FillSkyStack)

    private bool IsVoid(string type)
        => type == null ? TurfStyle.Classify(type) == TurfKind.Void : _voidTypes.GetOrAdd(type, static t => TurfStyle.Classify(t) == TurfKind.Void);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _closedTypes = new();

    // a cell whose turf is not known is taken for a wall, as before opaque things were told apart
    public bool IsWallTurf(int x, int y, int z)
    {
        string type = _world.TurfTypeAt(x, y, z);
        return type == null || _closedTypes.GetOrAdd(type, static t => TurfStyle.Classify(t) == TurfKind.Closed);
    }

    public bool IsSpaceTurf(int x, int y, int z)
    {
        string type = _world.TurfTypeAt(x, y, z);
        if (type == null)
            return false;
        return _spaceTypes.GetOrAdd(type, static t => t.StartsWith(SpacePrefix, StringComparison.Ordinal));
    }
}
