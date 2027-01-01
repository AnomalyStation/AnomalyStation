// The part of the map grid that is open space (docs/ai/specs/endless-space.md 3.1). BYOND has no such thing: its map is a box of turfs.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;

namespace Anomaly.Core.Tg;

/// <summary>
/// Open space: levels without a floor, a ceiling or edges (<see cref="TileGrid"/>), where a tile exists only for a reason. There are two:
/// <list type="bullet">
/// <item>something is built within the grid's rim of it: the tile is made for good, listed in its area as every tile of a level is
/// (<see cref="Settle"/>);</item>
/// <item>something needs it now, what a flier is in or a tool is used on: it is made on the spot (<see cref="Make(int, int, int)"/>),
/// stands alone (its loc is the space area, but the area does not list it) and is dropped once nothing has needed it for a while, or as soon as the last thing on it goes.</item>
/// </list>
/// Every other tile is plain space without being there. Who only wants to know what a tile is like uses <see cref="Ask"/> and makes
/// nothing; <see cref="TurfAt(int, int, int)"/> gives what exists.
/// </summary>
internal sealed partial class MapGrid
{
    /// <summary>A tile that stands alone is looked at this often, in tenths of a second, and dropped when nothing needed it twice in a row.</summary>
    internal const float IdleTime = 300;

    private float _nextTidy;

    private TileGrid[] _grids = [];

    // the tiles in blocks that _map does not keep, by Key; every other one is in _cells
    private readonly Dictionary<long, turf> _made = new();

    // the tiles that stand alone (by their ids: one that is dropped sooner is not kept in memory here) in the order they are looked at next, and whether they were idle the last time
    private readonly Queue<(long Tile, float Due, bool WasIdle)> _idle = new();

    // the tiles that stand alone and that the last thing on them left this tick
    private readonly List<turf> _left = new();

    // the tiles of open space (and of a field's edge) where something changed this tick
    private readonly List<turf> _touched = new();

    // whether the turf the grid is creating is made for good
    private bool _slot_keep;

    private turf _space;

    /// <summary>Which cells the grid keeps.</summary>
    internal MapCells Map => _map;

    /// <summary>How far a level goes: a field's edges, or the bounds of its grid of open space.</summary>
    internal (int West, int South, int East, int North) Bounds(int z) => _map.BoundsOf(z);

    /// <summary>How many tiles stand where no block is kept (diagnostics).</summary>
    internal int PassingCount => _made.Count;

    private static long Key(int x, int y, int z) => (long)z << 48 | (long)(x & 0xFFFFFF) << 24 | (long)(y & 0xFFFFFF);

    /// <summary>Adds levels of open space above every level there is; they exist once <c>world.maxz</c> reaches them, and no turf is made for them but their fields'.</summary>
    internal void Open(TileGrid grid)
    {
        if (grid.Low <= maxz || grid.High < grid.Low || Array.Exists(_grids, g => g.Low <= grid.High && grid.Low <= g.High))
            throw new ArgumentException($"levels {grid.Low} to {grid.High} cannot be opened: the map has {maxz} levels, and a level belongs to one grid", nameof(grid));
        if (_grids.Length == 0)
            _world.AddPhase("open space", static w => Of(w).Settle());
        DefaultArea(); // (it takes an id when it is made, so it is not left to whoever only asks)
        _grids = [.. _grids, grid];
    }

    /// <summary>Whether the tile is a part of the map that nobody needed yet: plain space without a turf.</summary>
    internal bool IsUnmade(int x, int y, int z) => _grids.Length > 0 && _map.IsOpen(x, y, z) && TurfAt(x, y, z) == null;

    /// <summary>Whether two levels belong to one grid of open space, whose levels all lie on each other.</summary>
    internal bool InOneGrid(int z, int other) => _grids.Length > 0 && _map.GridOf(z) is { } grid && grid.Holds(other);

    /// <summary>Every turf there is: the fields' in their order, then those of open space.</summary>
    internal IEnumerable<turf> Turfs()
    {
        for (int i = 0; i < _fields.Length; i++)
            if (_fields[i] is { } t) yield return t;
        foreach (turf t in OpenTurfs())
            yield return t;
    }

    /// <summary>The turfs of open space: those of its blocks, then those that stand where no block is kept.</summary>
    internal IEnumerable<turf> OpenTurfs()
    {
        for (int b = 0; b < _cells.BlockCount; b++)
        {
            turf[] block = _cells.Block(b);
            for (int cell = 0; cell < block.Length; cell++)
                if (block[cell] is { } t) yield return t;
        }
        foreach (turf t in _made.Values)
            yield return t;
    }

    /// <summary>The tiles that stand where no block is kept.</summary>
    internal IReadOnlyCollection<turf> Passing => _made.Values;

    /// <summary>A box of open space with more cells than this is searched by the turfs it has (<see cref="TurfsOf"/>), not cell by cell.</summary>
    internal const int FewCells = 4096;

    /// <summary>
    /// The turfs of levels of open space inside a box, level by level and row by row as BYOND's <c>block</c> gives them; the box may be as large as a grid.
    /// </summary>
    internal IEnumerable<turf> TurfsOf(int west, int south, int low, int east, int north, int high)
    {
        var open = new List<turf>();
        void Take(turf t)
        {
            if (t != null && t.dm_grid_z >= low && t.dm_grid_z <= high && t.dm_grid_x >= west && t.dm_grid_x <= east && t.dm_grid_y >= south && t.dm_grid_y <= north)
                open.Add(t);
        }
        for (int b = 0; b < _map.Blocks.Count; b++)
            if (_map.Blocks[b].Z >= low && _map.Blocks[b].Z <= high)
                foreach (turf t in _cells.Block(b)) Take(t);
        foreach (turf t in _made.Values) Take(t);
        open.Sort(static (a, b) => a.dm_grid_z != b.dm_grid_z ? a.dm_grid_z.CompareTo(b.dm_grid_z)
            : a.dm_grid_y != b.dm_grid_y ? a.dm_grid_y.CompareTo(b.dm_grid_y) : a.dm_grid_x.CompareTo(b.dm_grid_x));
        int next = 0;
        for (int z = Math.Max(low, 1); z <= Math.Min(high, _map.Levels); z++)
        {
            if (!_map.HasField(z)) continue;
            for (; next < open.Count && open[next].dm_grid_z < z; next++)
                yield return open[next];
            for (int y = Math.Max(south, 1); y <= Math.Min(north, maxy); y++)
            {
                for (; next < open.Count && open[next].dm_grid_z == z && (open[next].dm_grid_y < y || open[next].dm_grid_y == y && open[next].dm_grid_x < 1); next++)
                    yield return open[next];
                for (int x = Math.Max(west, 1); x <= Math.Min(east, maxx); x++)
                    if (TurfAt(x, y, z) is { } t) yield return t;
            }
        }
        for (; next < open.Count; next++)
            yield return open[next];
    }

    /// <summary>Makes every tile of a box of one level that is not there yet.</summary>
    internal void MakeBox(int west, int south, int east, int north, int z)
    {
        if (_grids.Length == 0 || _map.GridOf(z) == null) return;
        for (int y = south; y <= north; y++)
        {
            for (int x = west; x <= east; x++)
                Make(x, y, z);
        }
    }

    /// <summary>
    /// What the tile is like, without making it: its turf, or for open space that nobody needed yet one turf that stands for all of it.
    /// That one is no part of the world (no id, no coordinates): it is there to be read, and must never reach tg's code. Null outside the map.
    /// </summary>
    internal turf Ask(int x, int y, int z) => TurfAt(x, y, z) ?? (_grids.Length > 0 && _map.IsOpen(x, y, z) ? PlainSpace : null);

    /// <summary>The turf that stands for all open space nobody needed yet (<see cref="Ask"/>).</summary>
    internal turf PlainSpace => _space ??= OpenSpace.StandIn(_world, DefaultArea());

    /// <summary>The turf of the cell, made now if it is open space that nobody needed yet; null outside the map. Only the simulation may call it: it takes an id.</summary>
    internal turf Make(int x, int y, int z)
    {
        turf there = TurfAt(x, y, z);
        if (there != null || _grids.Length == 0 || !_map.IsOpen(x, y, z)) return there;
        return MakeSpace(x, y, z, false);
    }

    /// <summary>As <see cref="Make(int, int, int)"/>, with BYOND's coordinates (floored).</summary>
    internal turf Make(float x, float y, float z)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) return null;
        return Make((int)MathF.Floor(x), (int)MathF.Floor(y), (int)MathF.Floor(z));
    }

    private turf MakeSpace(int x, int y, int z, bool keep)
    {
        CreateTurf(OpenSpace.Plain, x, y, z, DefaultArea(), keep);
        turf made = TurfAt(x, y, z);
        OpenSpace.Initialise(made);
        if (keep) Stays(made);
        return made;
    }

    /// <summary>A tile of open space is there for good from now on: whoever watches the space round it listens to it as to every other.</summary>
    internal void Stays(turf t) => SpaceWatch.Of(_world).Stays(t);

    // Puts a new turf into a cell outside the fields (Place).
    private void PlaceInSpace(turf t, int index, area into)
    {
        if (index >= 0)
            _cells[index] = t;
        else
            _made[Key(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z)] = t;
        t.dm_in_space = t.dm_alone = true;
        t.dm_set_loc_alone(into);
        if (_slot_keep)
            List(t);
        else
            _idle.Enqueue((t.dm_id, _world.Time + IdleTime, false));
    }

    // Whether a tile of a field is so near its edge that the rim of what is built there reaches into open space.
    private bool AtOpenEdge(int x, int y, int z)
        => _grids.Length > 0 && _map.GridOf(z) is { } grid && (x <= grid.Rim || y <= grid.Rim || x > maxx - grid.Rim || y > maxy - grid.Rim);

    // A tile that stood alone becomes one of its area's, as every tile of a level is: in the contents and in tg's list of the level.
    private void List(turf t)
    {
        t.dm_alone = false;
        if (t.dm_loc_raw is not area holder) return;
        holder.dm_list_turf(t);
        if (holder.turfs_by_zlevel == null) return;
        datum_controller_subsystem_mapping.ListAssertLen(holder.turfs_by_zlevel, t.dm_grid_z);
        ((DmList)holder.turfs_by_zlevel[t.dm_grid_z]).Add(t);
    }

    // A cell that a field takes over when the map grows keeps the turf that was made there.
    private bool TakeIntoField(MapCells old, int x, int y, int z)
    {
        if (_grids.Length == 0) return false;
        int index = old.IndexOf(x, y, z);
        turf there = index >= MapCells.FirstOfBlocks ? _cells[index] : _made.GetValueOrDefault(Key(x, y, z));
        if (there == null) return false;
        if (index >= 0) _cells[index] = null;
        _made.Remove(Key(x, y, z));
        _fields[_map.IndexOf(x, y, z)] = there;
        there.dm_in_space = AtOpenEdge(x, y, z);
        if (there.dm_alone)
        {
            List(there);
            Stays(there);
        }
        return true;
    }

    /// <summary>Something was put or changed on a tile of open space: the next <see cref="Settle"/> looks whether something is built there now.</summary>
    internal void Touch(turf t) => _touched.Add(t);

    /// <summary>The last thing on a tile that stands alone went: what drifts through space leaves one behind at every step, which the next <see cref="Settle"/> drops.</summary>
    internal void Left(turf t) => _left.Add(t);

    /// <summary>Once a tick: gives what was built its rim of real tiles, and drops the tiles that nothing needs any more.</summary>
    internal void Settle()
    {
        for (int i = 0; i < _touched.Count; i++)
        {
            turf t = _touched[i];
            if (t.dm_on_grid && !t.dm_dropped && OpenSpace.IsBuilt(t))
                KeepRound(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z);
        }
        _touched.Clear();
        foreach (turf t in _left)
            LetGo(t);
        _left.Clear();

        float now = _world.Time;
        while (_idle.TryPeek(out var next) && next.Due <= now)
        {
            _idle.Dequeue();
            if (!_world.Objects.TryGet(next.Tile, out object one) || one is not turf { dm_alone: true, dm_dropped: false, dm_on_grid: true } t) continue; // kept, replaced or gone since
            bool idle = OpenSpace.IsIdle(t);
            if (idle && next.WasIdle)
                Drop(t);
            else
                _idle.Enqueue((t.dm_id, now + IdleTime, idle));
        }
        if (now >= _nextTidy)
        {
            _nextTidy = now + IdleTime;
            OpenSpace.Tidy();
        }
    }

    // Makes every tile within the grid's rim of (x, y), for good.
    private void KeepRound(int x, int y, int z)
    {
        int rim = _map.GridOf(z) is { } grid ? grid.Rim : 0;
        for (int by = BlockAt.Of(y - rim); by <= BlockAt.Of(y + rim); by++)
        {
            for (int bx = BlockAt.Of(x - rim); bx <= BlockAt.Of(x + rim); bx++)
                KeepBlock(new BlockAt(bx, by, z));
        }
        for (int ty = y - rim; ty <= y + rim; ty++)
        {
            for (int tx = x - rim; tx <= x + rim; tx++)
            {
                turf t = TurfAt(tx, ty, z);
                if (t == null)
                {
                    if (_map.IsOpen(tx, ty, z)) MakeSpace(tx, ty, z, true);
                }
                else if (t.dm_alone)
                {
                    List(t);
                    Stays(t);
                }
            }
        }
    }

    // Gives a block a table of its own, and puts the tiles into it that were made there before.
    private void KeepBlock(BlockAt block)
    {
        if (_map.NumberOf(block) >= 0 || !_map.IsOpen(block)) return; // (all of it is a field's, or past the bounds)
        _map.AddBlock(block);
        _cells.AddBlock();
        if (_made.Count == 0) return;
        turf[] cells = _cells.Block(_cells.BlockCount - 1);
        for (int cell = 0; cell < BlockAt.Cells; cell++)
        {
            (int x, int y, int z) = block.At(cell);
            if (_made.Remove(Key(x, y, z), out turf made)) cells[cell] = made;
        }
    }

    // Takes a tile off the map that is like the one Make would make. Who still refers to it gets it back (Back), so it keeps its place.
    private void Drop(turf t)
    {
        int index = _map.IndexOf(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z);
        if (index >= 0)
            _cells[index] = null;
        else
            _made.Remove(Key(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z));
        t.dm_dropped = true;
        _world.Objects.Unregister(t.dm_id);
    }

    /// <summary>Drops a tile now that nothing needs any more, without waiting whether it stays so.</summary>
    internal void LetGo(turf t)
    {
        if (t.dm_alone && !t.dm_dropped && t.dm_on_grid && OpenSpace.IsIdle(t))
            Drop(t);
    }

    /// <summary>
    /// Whether a box lies in open space with nothing built in it, nor the rim of that: no block is kept there, it is in no field, no turret watches it, and no end of the grid is there.
    /// </summary>
    internal bool IsBare(int west, int south, int low, int east, int north, int high)
    {
        if (_grids.Length == 0 || _map.GridOf(low) is not { } grid || !grid.Holds(west - 1, south - 1, low - 1) || !grid.Holds(east + 1, north + 1, high + 1)) return false;
        for (int z = low; z <= high; z++)
        {
            if (_map.HasField(z) && east >= 1 && west <= maxx && north >= 1 && south <= maxy) return false;
            for (int by = BlockAt.Of(south); by <= BlockAt.Of(north); by++)
            {
                for (int bx = BlockAt.Of(west); bx <= BlockAt.Of(east); bx++)
                    if (_map.Keeps(new BlockAt(bx, by, z))) return false;
            }
        }
        return !SpaceWatch.Of(_world).Reaches(west, south, low, east, north, high);
    }

    /// <summary>
    /// Takes a tile that stands alone to another place where no tile is, with what is on it. False, and nothing done, where one is or a block is kept.
    /// </summary>
    internal bool TryCarry(turf t, int x, int y, int z)
    {
        long from = Key(t.dm_grid_x, t.dm_grid_y, t.dm_grid_z);
        if (!t.dm_alone || t.dm_dropped || t is turf_open { atmos_adjacent_turfs.len: > 0 } || !_map.IsOpen(x, y, z) || _map.IndexOf(x, y, z) >= 0
            || !_made.ContainsKey(from) || !_made.TryAdd(Key(x, y, z), t))
            return false;
        _made.Remove(from);
        t.dm_set_grid_coords(x, y, z);
        return true;
    }

    /// <summary>
    /// The turf that a reference to a dropped tile names (in BYOND a turf's reference is its location): the one that was made there since,
    /// else the dropped one, which goes back to its place.
    /// </summary>
    internal turf Back(turf gone)
    {
        int x = gone.dm_grid_x;
        int y = gone.dm_grid_y;
        int z = gone.dm_grid_z;
        gone.dm_dropped = false;
        turf now = TurfAt(x, y, z);
        if (now != null)
        {
            gone.dm_replaced_by = now;
            gone.dm_set_grid_coords(0, 0, 0);
            gone.dm_set_loc_alone(null);
            return now;
        }
        int index = _map.IndexOf(x, y, z);
        if (index >= 0)
            _cells[index] = gone;
        else
            _made[Key(x, y, z)] = gone;
        _world.Objects.Register(gone.dm_id, gone);
        _idle.Enqueue((gone.dm_id, _world.Time + IdleTime, false));
        return gone;
    }
}
