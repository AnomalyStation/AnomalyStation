using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

public sealed partial class ReplicaWorld
{
    private readonly Dictionary<(int, int, int), CeilingState> _ceilings = new();
    private readonly Dictionary<(int, int, int), TableRef> _ceilingLooks = new();
    public CeilingState CeilingAt(int x, int y, int z) => _ceilings.GetValueOrDefault((x, y, z));
    /// <summary>The public-table picture of the ceiling's block (D295); none without a ceiling.</summary>
    public TableRef CeilingLookAt(int x, int y, int z) => _ceilingLooks.GetValueOrDefault((x, y, z));
    /// <summary>Protocol version 60: whether level <paramref name="z"/> has tg's <c>ZTRAIT_NOPARALLAX</c> (Lavaland): no space behind it.</summary>
    public bool IsNoParallax(int z) => _map?.NoParallaxLevels.Contains(z) ?? false;

    /// <summary>Version 76 (D325): level <paramref name="z"/> stands on level z - 1 (tg's <c>ZTRAIT_DOWN</c>), one multi-z stack.</summary>
    public bool IsLinkedBelow(int z) => _cells.IsLinkedBelow(z) || _map != null && _map.LinkedBelowLevels.Contains(z);

    /// <summary>
    /// Whether something is over the tile (x, y) of level <paramref name="z"/>: a ceiling of its own (D295: a block, a lattice or a catwalk), or the floor of the level standing on it:
    /// what is not open space, or has a lattice or a catwalk over it. The server's <c>LocomotionSeam.IsCovered</c>.
    /// </summary>
    public bool IsCovered(int x, int y, int z)
        => CeilingAt(x, y, z).Exists || IsLinkedBelow(z + 1) && TurfTypeAt(x, y, z + 1) is { } above && (!IsBottomless(above) || IsLattice(x, y, z + 1));

    /// <summary>Whether the tile has a floor to touch: its own, or the roof of the level below. The server's <c>LocomotionSeam.IsFloored</c>.</summary>
    public bool IsFloored(int x, int y, int z) => TurfTypeAt(x, y, z) is { } turf && !IsBottomless(turf) || CeilingAt(x, y, z - 1).Exists && IsLinkedBelow(z);

    private static bool IsBottomless(string turf) => turf.StartsWith("/turf/open/openspace", StringComparison.Ordinal) || turf.StartsWith("/turf/open/space", StringComparison.Ordinal);

    /// <summary>Version 76 (D325): whether two levels are one multi-z stack (the same level is).</summary>
    public bool SameStack(int a, int b)
    {
        if (a == b) return true;
        (int low, int high) = a < b ? (a, b) : (b, a);
        if (_cells.GridOf(high) is { } grid) return grid.Holds(low);
        for (int z = high; z > low; z--)
            if (!IsLinkedBelow(z)) return false;
        return true;
    }

    private const string StepladderPath = "/obj/structure/stepladder";

    /// <summary>DV1700: the dir of a stepladder standing on the tile (the axis of its two step sides), 0 when none stands there.</summary>
    public byte StepladderDir(int x, int y, int z)
    {
        foreach (ReplicaEntity e in Entities)
            if (e.State.X == x && e.State.Y == y && e.State.Z == z && IsOrUnder(e.TypePath, StepladderPath))
                return e.State.Dir == 0 ? (byte)2 : e.State.Dir;
        return 0;
    }

    /// <summary>D325: whether an elevator's platform (tg's /obj/structure/transport/linear) or a ladder stands on the tile.</summary>
    public bool LiftAt(int x, int y, int z)
    {
        foreach (ReplicaEntity e in Entities)
            if (e.State.X == x && e.State.Y == y && e.State.Z == z && (IsOrUnder(e.TypePath, "/obj/structure/transport/linear") || IsOrUnder(e.TypePath, "/obj/structure/ladder")))
                return true;
        return false;
    }

    private readonly HashSet<(int X, int Y, int Z)> _ladders = new();
    private long _laddersTick = long.MinValue;
    private int _laddersCount = -1;

    /// <summary>
    /// DV397: whether a ladder (tg's /obj/structure/ladder) stands on the tile: its rails block capsules (<c>Anomaly.Core.Motion.LadderBody</c>), as the server's
    /// <c>LocomotionSeam.LadderAt</c>. The ladders' tiles are gathered once per applied tick (the predictor asks every step).
    /// </summary>
    public bool LadderAt(int x, int y, int z)
    {
        if (_laddersTick != _tick || _laddersCount != Count)
        {
            _ladders.Clear();
            foreach (ReplicaEntity e in Entities)
                if (IsOrUnder(e.TypePath, "/obj/structure/ladder") && !(TryGetAppearance(e.State.Appearance, out AppearanceEntry look) && ResolveString(look.IconState) == LadderBody.LyingState))
                    _ladders.Add((e.State.X, e.State.Y, e.State.Z));
            (_laddersTick, _laddersCount) = (_tick, Count);
        }
        return _ladders.Contains((x, y, z));
    }

    private static bool IsOrUnder(string path, string root)
        => path != null && path.StartsWith(root, StringComparison.Ordinal) && (path.Length == root.Length || path[root.Length] == '/');

    public bool ReceivesExteriorLight(int x, int y, int z)
    {
        if (IsOpaque(x, y, z) || !CeilingAt(x, y, z).TransmitsLight
            || !(IsStarlit(x, y, z) || TurfTypeAt(x, y, z) is string type
                && !type.StartsWith("/turf/open/space", StringComparison.Ordinal)
                && !type.StartsWith("/turf/open/openspace", StringComparison.Ordinal)))
            return false;
        // D325: under a level of its stack the cell has no ceiling of its own; the stars reach it only through space or open space all the way up
        for (int up = NextOver(x, y, z); up != 0 && up - z <= SkyReach; up = NextOver(x, y, up))
        {
            if (IsOpaque(x, y, up) || !CeilingAt(x, y, up).TransmitsLight || TurfTypeAt(x, y, up) is not string above
                || !above.StartsWith("/turf/open/space", StringComparison.Ordinal) && !above.StartsWith("/turf/open/openspace", StringComparison.Ordinal))
                return false;
        }
        return true;
    }

    private void TakeCeilings(MapGrid grid)
    {
        _ceilings.Clear();
        _ceilingLooks.Clear();
        foreach (var c in grid.Ceilings)
        {
            Changed(c.X, c.Y, c.Z); // (a tile with a ceiling is not one that nobody built on, though all the rest of it may be plain space)
            if (!_ceilings.TryAdd((c.X, c.Y, c.Z), c.State)) throw Bad("duplicate ceiling");
            _ceilingLooks[(c.X, c.Y, c.Z)] = c.Look;
        }
    }
    private void ApplyCeilings(Delta delta)
    {
        foreach (var c in delta.Ceilings)
        {
            Changed(c.X, c.Y, c.Z);
            if (c.State.Exists) { _ceilings[(c.X, c.Y, c.Z)] = c.State; _ceilingLooks[(c.X, c.Y, c.Z)] = c.Look; }
            else { _ceilings.Remove((c.X, c.Y, c.Z)); _ceilingLooks.Remove((c.X, c.Y, c.Z)); }
            _cellsChanged.Add((c.X, c.Y, c.Z));
        }
    }
}
