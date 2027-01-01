using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2028): how far things are from each other (docs/ai/specs/real-3d-distances.md): the straight way between their real places, in tiles of 2 m, the height and the
/// levels over each other included. What tg has within n tiles is within n + 0.5 tiles here, 2n + 1 metres: a ball around the thing, not a box of tiles.
/// </summary>
internal static class Distances
{
    /// <summary>Where something is: tiles east and north (the middle of a tile is a whole number), tiles over its level's floor, the level.</summary>
    internal readonly record struct Place(float X, float Y, float Up, int Z)
    {
        internal int TileX => (int)MathF.Floor(X + 0.5f);
        internal int TileY => (int)MathF.Floor(Y + 0.5f);
    }

    /// <summary>The half tile that every one of tg's radii has beside its whole ones: from the middle of the last tile to its edge.</summary>
    internal const float Half = 0.5f;

    // How far a thing may be from the middle of the tile that tg has it on, its height included.
    internal const float Lean = 1.5f;

    /// <summary>Where a thing is: at its own place, what is in something where that is, a turf in its middle. False for what is not on the map.</summary>
    internal static bool TryPlace(World world, object thing, out Place place)
    {
        MapGrid grid = MapGrid.Current;
        if (thing is atom_movable movable)
        {
            grid.Sync();
            if (Reach.Outermost(movable) is atom_movable { dm_loc_raw: turf { dm_on_grid: true } on } outer)
            {
                place = Of(world, outer, on);
                return true;
            }
        }
        else if (grid.Position(thing, out int x, out int y, out int z))
        {
            place = new Place(x, y, 0f, z);
            return true;
        }
        place = default;
        return false;
    }

    /// <summary>Where a thing is that tg has on a turf.</summary>
    internal static Place Of(World world, atom_movable thing, turf on)
    {
        const float pixels = FlightArc.PixelsPerTile;
        int z = on.dm_grid_z;
        if (StandsInMiddle(world, thing))
            return new Place(on.dm_grid_x, on.dm_grid_y, 0f, z);
        if (LocomotionSeam.TryPlaceOf(world, thing, on, out MotionState at))
            return new Place(MotionMath.ToTiles(at.X), MotionMath.ToTiles(at.Y), MotionMath.ToTiles(at.Height), z);
        if (LocomotionSeam.PlaceIn(world, thing) is { } inside)
            return new Place((float)inside.X, (float)inside.Y, (float)inside.Lift / pixels, z);
        FlightArc arc = thing.dm_flight;
        if (!arc.IsNone && arc.Z == z)
        {
            (double x, double y, double lift) = arc.At(world.Tick);
            return new Place((float)x, (float)y, (float)lift / pixels, z);
        }
        if (thing is not obj_item)
            return new Place(on.dm_grid_x, on.dm_grid_y, 0f, z);
        static float Off(float offset) => Math.Clamp(offset / pixels, -0.45f, 0.45f);
        return new Place(on.dm_grid_x + Off(thing.pixel_x), on.dm_grid_y + Off(thing.pixel_y), 0f, z);
    }

    // Whatever is bolted down, and nearly all else that is no item and no body, stands in the middle of its tile.
    private static bool StandsInMiddle(World world, atom_movable thing)
        => thing is not (mob or obj_item or obj_vehicle) && thing.dm_flight.IsNone && (Dm.truthy(thing.anchored) || !LocomotionSeam.HasPlace(world, thing));

    /// <summary>
    /// What tg has on a turf and is within n tiles of a place, each thing by its own place; <paramref name="rise"/>: how many tiles the turf's level is higher.
    /// </summary>
    internal static IEnumerable<atom_movable> On(World world, Place from, float n, turf on, float rise = 0f)
    {
        if (on.dm_held.Count == 0)
            yield break;
        float dx = on.dm_grid_x - from.X, dy = on.dm_grid_y - from.Y, up = rise - from.Up;
        if (!IsAround(dx, dy, n + Lean, up))
            yield break;
        bool middle = IsAround(dx, dy, n, up), all = n > Lean && IsAround(dx, dy, n - Lean, up);
        foreach (atom_movable thing in Dm.each<atom_movable>(on))
            if (all || (StandsInMiddle(world, thing) ? middle : Between(world, from, Of(world, thing, on)) <= n + Half))
                yield return thing;
    }

    /// <summary>
    /// tg's <c>locate(T) in range(1, turf)</c> for what stands in the middle of its tile, without a list of all that is there: everything that drifts asks it at each tile it comes to.
    /// </summary>
    internal static bool HasAround<T>(turf on) where T : atom_movable
    {
        MapGrid grid = MapGrid.Current;
        grid.Sync();
        for (int x = on.dm_grid_x - 1; x <= on.dm_grid_x + 1; x++)
            for (int y = on.dm_grid_y - 1; y <= on.dm_grid_y + 1; y++)
                if (grid.TurfAt(x, y, on.dm_grid_z) is { dm_held.Count: > 0 } tile)
                    foreach (T _ in Dm.each<T>(tile))
                        return true;
        return false;
    }

    /// <summary>The straight way between two places, in tiles; infinite when their levels do not lie over each other.</summary>
    internal static float Between(World world, in Place a, in Place b)
    {
        float dx = b.X - a.X, dy = b.Y - a.Y, up = b.Up - a.Up;
        if (a.Z != b.Z)
            up += Rise(world, a.Z, b.Z);
        return MathF.Sqrt(dx * dx + dy * dy + up * up);
    }

    /// <summary>A way in tg's whole tiles: n is up to n and a half.</summary>
    internal static float Whole(float tiles) => MathF.Ceiling(tiles - Half) + 0f; // (no minus zero)

    /// <summary>How much higher (tiles) a level is than another one of the same stack; infinite when they do not lie over each other.</summary>
    internal static float Rise(World world, int from, int to)
    {
        MapCells map = MapGrid.Current.Map;
        if (map.GridOf(from) is { } grid) // (all levels of a grid of open space lie over each other, and no other one does)
            return grid.Holds(to) ? (to - from) * LevelHeight.Of(world).Metres / TileSpace.TileSize : float.PositiveInfinity;
        if (map.GridOf(to) != null)
            return float.PositiveInfinity;
        DmList levels = SSmapping?.multiz_levels;
        for (int z = Math.Min(from, to); z < Math.Max(from, to); z++)
            if (z < 1 || levels == null || z > levels.Count || levels[z] is not DmList links || !Dm.truthy(links[Defines.Z_LEVEL_UP]))
                return float.PositiveInfinity;
        return (to - from) * LevelHeight.Of(world).Metres / TileSpace.TileSize;
    }

    /// <summary>The other levels of a level's stack that a ball of so many tiles around it reaches, the nearest first, the one above before the one below.</summary>
    internal static IEnumerable<int> LevelsWithin(World world, int z, float reach)
    {
        bool up = true, down = true;
        for (int away = 1; up || down; away++)
        {
            up = up && Rise(world, z, z + away) <= reach;
            down = down && -Rise(world, z, z - away) <= reach && !float.IsInfinity(Rise(world, z, z - away));
            if (up)
                yield return z + away;
            if (down)
                yield return z - away;
        }
    }

    /// <summary>Adds the turfs of some other levels that are within n tiles of a turf; with <paramref name="kept"/> not those of open space that stand only for the moment.</summary>
    internal static void AddLevels(World world, DmList turfs, turf center, float n, IEnumerable<int> levels, bool kept = false)
    {
        foreach (int z in levels)
        {
            float rise = Rise(world, (int)center.z, z);
            MapGrid grid = MapGrid.Current;
            int around = (int)MathF.Ceiling(n);
            for (int dy = -around; dy <= around; dy++)
            {
                for (int dx = -around; dx <= around; dx++)
                {
                    if (!IsAround(dx, dy, n, rise))
                        continue;
                    (int x, int y) = (center.dm_grid_x + dx, center.dm_grid_y + dy);
                    if (grid.TurfAt(x, y, z) is { } near && !(kept && near.dm_alone))
                        turfs.Add(near);
                }
            }
        }
    }

    /// <summary>
    /// Whether a tile so many tiles east and north of another is one of the n around it: its middle is within n and a half tiles. On a level that is
    /// <paramref name="rise"/> tiles higher or lower the ball is as much smaller.
    /// </summary>
    internal static bool IsAround(float dx, float dy, float n, float rise = 0f) => dx * dx + dy * dy + rise * rise <= (n + Half) * (n + Half);

    /// <summary>tg's distance on the grid, for what goes from tile to tile and for what is built on them: how many steps of a tile there are, a diagonal one counted as one.</summary>
    internal static float Steps(object a, object b)
    {
        if (a != null && ReferenceEquals(a, b))
            return -1;
        MapGrid grid = MapGrid.Current;
        if (!grid.Position(a, out int x1, out int y1, out int z1) || !grid.Position(b, out int x2, out int y2, out int z2))
            return float.PositiveInfinity;
        return Math.Max(Math.Abs(x2 - x1), Math.Max(Math.Abs(y2 - y1), Math.Abs(z2 - z1)));
    }
}
