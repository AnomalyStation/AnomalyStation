using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary><see cref="ISightCells"/> over the replica's map, less what the view leaves out (ceilings, roofs, the levels above, faded walls).</summary>
public sealed class ReplicaSightCells : ISightCells
{
    private readonly ReplicaWorld _world;

    public ReplicaSightCells(ReplicaWorld world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>The view draws no ceilings (from above the rooms).</summary>
    public bool CeilingsHidden { get; set; }

    /// <summary>The highest level the view draws; 0: every level of the stack.</summary>
    public int LevelsTo { get; set; }

    /// <summary>Whether the view leaves out a cell's floor (a roof under the far camera); null: none.</summary>
    public Func<int, int, int, bool> FloorHidden { get; set; }

    /// <summary>Whether the view has faded a wall away; null: none.</summary>
    public Func<int, int, int, bool> WallFaded { get; set; }

    public bool IsOpaque(int x, int y, int z) => _world.IsOpaque(x, y, z) && WallFaded?.Invoke(x, y, z) != true;

    public bool FloorOpen(int x, int y, int z)
    {
        if (!_world.IsLinkedBelow(z))
            return false;
        if (FloorHidden?.Invoke(x, y, z) == true)
            return true;
        string turf = _world.TurfTypeAt(x, y, z);
        return CeilingOpen(x, y, z - 1) && (TurfStyle.Classify(turf) == TurfKind.Void || TurfStyle.GlassFloor(turf));
    }

    public bool CeilingOpen(int x, int y, int z) => CeilingsHidden || _world.CeilingAt(x, y, z).TransmitsLight;

    public int TopOf(int z)
    {
        while ((LevelsTo == 0 || z < LevelsTo) && _world.IsLinkedBelow(z + 1))
            z++;
        return z;
    }
}
