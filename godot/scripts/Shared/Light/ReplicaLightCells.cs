using Anomaly.Core.Motion;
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
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _spaceTypes = new(); // read from several threads (LightPages.Update)

    public ReplicaLightCells(ReplicaWorld world) => _world = world;

    public bool Holds(int x, int y, int z) => _world.Cells.Holds(x, y, z);

    public IEnumerable<BlockAt> BlocksOn(int low, int high, int west, int south, int east, int north)
    {
        MapCells map = _world.Cells;
        for (int z = Math.Max(low, 1); z <= Math.Min(high, map.Levels); z++)
            if (map.HasField(z))
                for (int y = Math.Max(south, 0); y <= Math.Min(north, BlockAt.Of(map.Height)); y++)
                    for (int x = Math.Max(west, 0); x <= Math.Min(east, BlockAt.Of(map.Width)); x++)
                        yield return new BlockAt(x, y, z);
        foreach (BlockAt block in map.Blocks)
            if (block.Z >= low && block.Z <= high && block.X >= west && block.X <= east && block.Y >= south && block.Y <= north)
                yield return block;
    }

    public bool Stands(BlockAt block)
    {
        for (int cell = 0; cell < BlockAt.Cells; cell++)
        {
            (int x, int y, int z) = block.At(cell);
            if (_world.Cells.Holds(x, y, z) && !_world.IsPlain(x, y, z))
                return true;
        }
        return false;
    }

    public int NextUnder(int x, int y, int z) => _world.NextUnder(x, y, z);

    public bool IsOpaque(int x, int y, int z) => _world.IsOpaque(x, y, z);

    public uint BaseLight(int x, int y, int z)
    {
        int index = _world.BaseLightIndexAt(x, y, z);
        if (index <= 0)
            return 0u;
        IReadOnlyList<BaseLight> table = _world.BaseLights;
        return index <= table.Count ? table[index - 1].Rgba : 0u;
    }

    public bool IsStarlit(int x, int y, int z) => _world.ReceivesExteriorLight(x, y, z);

    public Sky SkyOver(int x, int y, int z)
    {
        CeilingState ceiling = _world.CeilingAt(x, y, z);
        if (_world.IsOpaque(x, y, z) || !ceiling.TransmitsLight)
            return Sky.None;
        bool glass = ceiling.Exists;
        // D325: a cell under a level of its multi-z stack sees the sky only through open space (or space) all the way up
        for (int up = _world.NextOver(x, y, z); up != 0 && up - z <= ReplicaWorld.SkyReach; up = _world.NextOver(x, y, up))
        {
            ceiling = _world.CeilingAt(x, y, up);
            if (_world.IsOpaque(x, y, up) || !IsVoid(_world.TurfTypeAt(x, y, up)) || !ceiling.TransmitsLight)
                return Sky.None;
            glass |= ceiling.Exists;
        }
        return glass ? Sky.Glass : Sky.Open;
    }

    public bool OpensBelow(int x, int y, int z)
        => _world.IsLinkedBelow(z) && !_world.IsOpaque(x, y, z) && IsVoid(_world.TurfTypeAt(x, y, z)) && !_world.CeilingAt(x, y, z - 1).Sealed;

    public bool ShowsBelow(int x, int y, int z)
    {
        if (!_world.IsLinkedBelow(z) || _world.IsOpaque(x, y, z))
            return false;
        string type = _world.TurfTypeAt(x, y, z);
        CeilingState under = _world.CeilingAt(x, y, z - 1);
        return (IsVoid(type) || TurfStyle.GlassFloor(type)) && (!under.Exists || under.TransmitsLight);
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _voidTypes = new(); // read from several threads (LightPages.Update)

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
