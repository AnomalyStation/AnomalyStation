using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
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

    /// <summary>How far a level goes: from 1 to the width and the height, or to the ends of its grid of open space.</summary>
    public static (int West, int South, int East, int North) BoundsOf(World world, int z) => MapGrid.Of(world).Bounds(z);

    /// <summary>
    /// The turf of the cell (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>), null outside the map and for a tile of open space
    /// that nobody needed yet (<see cref="Ask"/>, <see cref="IsUnmade"/>).
    /// </summary>
    public static turf TurfAt(World world, int x, int y, int z) => MapGrid.Of(world).TurfAt(x, y, z);

    /// <summary>
    /// What the cell is like: its turf, or for open space that nobody needed yet a turf like it that is on no map (its coordinates are 0, nothing is
    /// on it): to be read, never to be handed to tg's code. Null outside the map.
    /// </summary>
    public static turf Ask(World world, int x, int y, int z) => MapGrid.Of(world).Ask(x, y, z);

    /// <summary>Whether the cell is open space that nobody needed yet: plain space without a turf.</summary>
    public static bool IsUnmade(World world, int x, int y, int z) => MapGrid.Of(world).IsUnmade(x, y, z);

    /// <summary>What <see cref="Ask"/> gives for open space that nobody needed yet.</summary>
    public static turf PlainSpace(World world) => MapGrid.Of(world).PlainSpace;

    /// <summary>The size of the map, its grids of open space and which blocks of them the world keeps whole. It changes with the world: to be read, and not kept.</summary>
    public static MapCells CellsOf(World world) => MapGrid.Of(world).Map;

    /// <summary>How much of the open space is stored (diagnostics): the blocks that are kept, and the tiles that are there only while something needs them.</summary>
    public static (int Blocks, int Passing) OpenSpaceStored(World world) => (MapGrid.Of(world).Map.Blocks.Count, MapGrid.Of(world).PassingCount);

    /// <summary>Every turf in open space that is there now, whatever it is there for.</summary>
    public static IEnumerable<turf> OpenTurfs(World world) => MapGrid.Of(world).OpenTurfs();

    /// <summary>
    /// A block of tiles as the world keeps it: whether it lies on a level that is stored whole, whether a block of open space is kept for good there, how many of its tiles are
    /// real and on how many of them something is built.
    /// </summary>
    public readonly record struct KeptBlock(BlockAt At, bool IsWhole, bool IsKept, int Tiles, int Built);

    /// <summary>
    /// The blocks with at least one real tile within so many blocks and levels of one, from the lowest level up, each from the south-west (diagnostics; inside the world's step).
    /// </summary>
    public static IEnumerable<KeptBlock> BlocksRound(World world, BlockAt middle, int blocks, int levels)
    {
        MapGrid grid = MapGrid.Of(world);
        DmList list = LevelsOf(world);
        (int low, int high) = (middle.Z, middle.Z);
        while (low > middle.Z - levels && LinkedBelow(list, low))
            low--;
        while (high < middle.Z + levels && LinkedBelow(list, high + 1))
            high++;
        // most of these levels have nothing but a tile here and there: those are counted from the tiles there are, not cell by cell
        var passing = new Dictionary<BlockAt, (int Tiles, int Built)>();
        foreach (turf t in grid.Passing)
        {
            BlockAt at = BlockAt.Of(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z);
            if (at.Z < low || at.Z > high || Math.Abs(at.X - middle.X) > blocks || Math.Abs(at.Y - middle.Y) > blocks)
                continue;
            (int tiles, int built) = passing.GetValueOrDefault(at);
            passing[at] = (tiles + 1, built + (OpenSpace.IsBuilt(t) ? 1 : 0));
        }
        for (int z = low; z <= high; z++)
        {
            for (int row = middle.Y - blocks; row <= middle.Y + blocks; row++)
            {
                for (int column = middle.X - blocks; column <= middle.X + blocks; column++)
                {
                    var at = new BlockAt(column, row, z);
                    bool whole = grid.Map.HasField(z) && at.East >= 1 && at.North >= 1 && at.West <= grid.maxx && at.South <= grid.maxy, kept = grid.Map.Keeps(at);
                    (int tiles, int built) = passing.GetValueOrDefault(at);
                    for (int y = at.South; (whole || kept) && y <= at.North; y++)
                    {
                        for (int x = at.West; x <= at.East; x++)
                        {
                            if (grid.TurfAt(x, y, z) is not { } t)
                                continue;
                            tiles++;
                            if (OpenSpace.IsBuilt(t))
                                built++;
                        }
                    }
                    if (tiles > 0)
                        yield return new KeptBlock(at, whole, kept, tiles, built);
                }
            }
        }
    }

    /// <summary>Whether the level stands on the one below it (tg's <c>ZTRAIT_DOWN</c>).</summary>
    public static bool LinkedBelow(World world, int z) => LinkedBelow(LevelsOf(world), z);

    /// <summary>The same for a host that asks it of every level: <paramref name="levels"/> is <see cref="LevelsOf"/>.</summary>
    public static bool LinkedBelow(DmList levels, int z)
        => z > 1 && z <= (levels?.Count ?? 0) && levels[z] is datum_space_level level && Dm.truthy(level.traits?[ZTRAIT_DOWN]);

    /// <summary>tg's <c>SSmapping.z_list</c>; null before the world has one.</summary>
    public static DmList LevelsOf(World world) => Dm.each<datum_controller_subsystem_mapping>(TgState.Of(world).Master?.subsystems).FirstOrDefault()?.z_list;
}
