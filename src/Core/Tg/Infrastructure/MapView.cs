using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tg;

// Owner: M1 contracts step (complete). A host seam, not tg code.

/// <summary>
/// Read-only access to a world's map for hosts that read the world from outside it (the replicator after
/// <c>World.Step</c>, <c>Anomaly.Server.Replication.IReplicator</c>): the size and the turf of a cell, with no ambient
/// <see cref="World"/>. Unlike <c>locate(x, y, z)</c> it applies no pending DM contents edit and runs no tg code, so a read
/// never changes the world (or its state hash). Atoms themselves are read through their builtin vars (<c>loc</c>,
/// <c>x</c>, <c>y</c>, <c>z</c>, <c>dir</c>), which outside a world scope also read raw.
/// </summary>
public static class MapView
{
    /// <summary>BYOND <c>world.maxx</c> as the map grid has built it (0 before a map exists).</summary>
    public static int Width(World world) => MapGrid.Of(world).maxx;

    /// <summary>BYOND <c>world.maxy</c> as built.</summary>
    public static int Height(World world) => MapGrid.Of(world).maxy;

    /// <summary>BYOND <c>world.maxz</c> as built.</summary>
    public static int Levels(World world) => MapGrid.Of(world).maxz;

    /// <summary>The turf of the cell (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>), null outside the map.</summary>
    public static turf TurfAt(World world, int x, int y, int z) => MapGrid.Of(world).TurfAt(x, y, z);

    /// <summary>Whether the level stands on the one below it (tg's <c>ZTRAIT_DOWN</c>).</summary>
    public static bool LinkedBelow(World world, int z) => LinkedBelow(LevelsOf(world), z);

    /// <summary>The same for a host that asks it of every level: <paramref name="levels"/> is <see cref="LevelsOf"/>.</summary>
    public static bool LinkedBelow(DmList levels, int z)
        => z > 1 && z <= (levels?.Count ?? 0) && levels[z] is datum_space_level level && Dm.truthy(level.traits?[ZTRAIT_DOWN]);

    /// <summary>tg's <c>SSmapping.z_list</c>; null before the world has one.</summary>
    public static DmList LevelsOf(World world) => Dm.each<datum_controller_subsystem_mapping>(TgState.Of(world).Master?.subsystems).FirstOrDefault()?.z_list;
}
