using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Replication;

// The map's tiles as the clients have them (docs/ai/specs/replication.md 8): the tables a join's MapGrid is written from, and every tick the tiles that are not as they were
// sent. Of open space (docs/ai/specs/endless-space.md 3.4) they have the blocks of 16 by 16 tiles in which some tile is, or once was, other than plain space; whatever else lies
// there is plain on both sides and costs nothing. A flier makes tiles as it goes, and as those are plain too nothing is said of them.
public sealed partial class Replicator
{
    // What there is about a tile besides its state.
    [Flags]
    private enum TileMark : byte
    {
        None = 0,
        Dirty = 1, // it waits to be read again
        Gas = 2, // it shows gas (_gas)
        Lit = 4, // its own turf gives light (_light)
    }

    // What a tile is like in the world now.
    private readonly record struct TileReading(TileState State, GasLevel[] Gas, LightState Light);

    private MapCells _cells = new(0, 0, 0); // which tiles the clients have; none before there is a map
    private Cells<TileState> _tiles; // what they have of each, null before there is a map
    private Cells<TileMark> _marks;
    private TileState _plain; // what they take the rest of open space for (MapGrid.Plain)
    private readonly Dictionary<int, GasLevel[]> _gas = new();
    private readonly Dictionary<int, LightState> _light = new(); // version 96 (TurfLightOf)
    private readonly List<int> _dirtyCells = new();
    private readonly HashSet<(int X, int Y, int Z)> _dirtyOpen = new(); // tiles to read again that the clients have as plain space
    private int _cellCursor; // where the sweep is, in the row of all tiles (Cells<T>.Count)

    // The append-only tables that the tiles' states point into (a Delta extends them; a join sends them whole).
    private readonly List<BaseLight> _baseLights = new();
    private readonly Dictionary<uint, int> _baseLightIndex = new(); // rgba -> table index (1-based)
    private readonly List<string> _turfTypePaths = new();
    private readonly Dictionary<Type, int> _turfTypeIndex = new();
    private readonly List<WalkTile> _shapes = new(); // version 127
    private readonly Dictionary<WalkTile, ushort> _shapeNumbers = new();
    private readonly List<string> _gasKinds = new(); // version 5: tg's gas overlay icon states, a fixed table
    private readonly Dictionary<string, int> _gasKindIndex = new();
    private readonly List<(string State, int Level)> _gasScratch = new();
    private int _baseLightsBefore, _turfTypesBefore, _shapesBefore;

    // ---- the MapGrid ----

    /// <summary>
    /// The map as the tables have it: its size, the runs of what every tile is like, x fastest, then y, then z, and since version 145 the blocks of open space behind them.
    /// </summary>
    public MapGrid ReadMapGrid()
    {
        EnsureAttached();
        EnsureOutsideWorld();
        return ReadMap(null);
    }

    /// <summary>
    /// Version 110: the growth MapGrid of the cells outside <paramref name="growth"/>'s old box, as the tables hold them; the tables and the
    /// level lists whole (tests read it; the replicator sends it when the world grows).
    /// </summary>
    public MapGrid ReadMapGrowth(MapGrowth growth)
    {
        EnsureAttached();
        EnsureOutsideWorld();
        return ReadMap(growth);
    }

    // The map from the tables: every tile (growth null, a join's), or only the new tiles of a growth.
    private MapGrid ReadMap(MapGrowth? growth)
    {
        bool known = _tiles != null;
        var grid = new MapGrid
        {
            Tick = _stateTick,
            Width = known ? _cells.Width : MapView.Width(_world),
            Height = known ? _cells.Height : MapView.Height(_world),
            Levels = known ? _cells.Levels : MapView.Levels(_world),
        };
        if (growth is { } g)
            (grid.GrownFromWidth, grid.GrownFromHeight, grid.GrownFromLevels) = (g.OldWidth, g.OldHeight, g.OldLevels);
        // The turf types come from the persistent table (the clients' table plus every Delta's additions): index order is the
        // replicator's, so a late joiner and a client that joined earlier agree on every TurfTypeChanged index.
        grid.TurfTypes.AddRange(_turfTypePaths);
        if (known)
        {
            grid.Grids.AddRange(_cells.Grids);
            grid.Plain = _plain;
            grid.BaseLights.AddRange(_baseLights);
            grid.Shapes.AddRange(_shapes);
            WriteTiles(grid, growth);
        }
        else
        {
            if (grid.TurfTypes.Count == 0) grid.TurfTypes.Add(AtomShapes.PathOf(typeof(turf)));
            grid.Runs.Add(new TurfRun(grid.SentCellCount, 0));
        }

        // (who gets a growth has every tile of open space already)
        bool Sent(int x, int y, int z) => !grid.IsGrowth ? grid.Cells.Holds(x, y, z) : !grid.WasHeld(x, y, z) && _cells.IndexOf(x, y, z) is >= 0 and < MapCells.FirstOfBlocks;
        foreach (int i in _gas.Keys.Order())
            if (_cells.At(i) is var (x, y, z) && Sent(x, y, z))
                grid.GasCells.Add(new CellGasChange(x, y, z, _gas[i]));
        foreach (int i in _light.Keys.Order())
            if (_cells.At(i) is var (x, y, z) && Sent(x, y, z))
                grid.TurfLights.Add(new TurfLightChange(x, y, z, false, _light[i]));
        grid.GasKinds.AddRange(_gasKinds);
        foreach (var entry in _ceilingShadow.OrderBy(e => e.Key.Z).ThenBy(e => e.Key.Y).ThenBy(e => e.Key.X))
            if (Sent(entry.Key.X, entry.Key.Y, entry.Key.Z))
                grid.Ceilings.Add(entry.Value);
        foreach (var entry in _ceilingLight.OrderBy(e => e.Key.Z).ThenBy(e => e.Key.Y).ThenBy(e => e.Key.X))
            if (Sent(entry.Key.X, entry.Key.Y, entry.Key.Z))
                grid.TurfLights.Add(new TurfLightChange(entry.Key.X, entry.Key.Y, entry.Key.Z, true, entry.Value));

        grid.Starlight = StarlightState(_starlight);
        // read raw, outside the world's step (protocol 60): the levels with tg's ZTRAIT_NOPARALLAX (Lavaland)
        DmList levels = MapView.LevelsOf(_world);
        for (int z = 1; z <= Math.Min(grid.Levels, levels?.Count ?? 0); z++)
            if (levels[z] is datum_space_level level && Dm.truthy(level.traits?[ZTRAIT_NOPARALLAX]))
                grid.NoParallaxLevels.Add(z);
        // protocol 76 (D325): the levels that stand on the level below them (tg's ZTRAIT_DOWN), the multi-z stacks; those of a grid of open space all do, and need no word
        for (int z = 2; z <= Math.Min(grid.Levels, levels?.Count ?? 0); z++)
            if (_cells.GridOf(z) == null && MapView.LinkedBelow(levels, z))
                grid.LinkedBelowLevels.Add(z);
        grid.Look = MapLookOf(_world);
        grid.WallHeightMillimetres = LevelHeight.Of(_world).Millimetres; // protocol 91: the clients build their world with it
        return grid;
    }

    // The runs and bits of the tiles a message has: the fields' and the blocks', or the new ones of a growth.
    private void WriteTiles(MapGrid grid, MapGrowth? growth)
    {
        var pieces = new List<TileState[]>();
        if (growth is { } g)
        {
            pieces.Add(g.NewCells().Select(i => _tiles[i]).ToArray());
        }
        else
        {
            pieces.Add(_tiles.Fields);
            for (int b = 0; b < _cells.Blocks.Count; b++)
            {
                if (IsPlainBlock(b)) continue; // (all that was built there is gone again)
                grid.Blocks.Add(_cells.Blocks[b]);
                pieces.Add(_tiles.Block(b));
            }
        }

        grid.SolidBits = new byte[(pieces.Sum(p => p.Length) + 7) / 8];
        int at = 0;
        var run = new TileRuns(grid);
        foreach (TileState[] piece in pieces)
            for (int i = 0; i < piece.Length; i++, at++)
            {
                if (piece[i].Solid) grid.SolidBits[at >> 3] |= (byte)(1 << (at & 7));
                run.Add(in piece[i]);
            }
        run.End();
    }

    private bool IsPlainBlock(int number)
    {
        TileState plain = _plain.On(_cells.Blocks[number].Z, _cells);
        foreach (ref readonly TileState tile in _tiles.Block(number).AsSpan())
            if (tile != plain) return false;
        foreach (TileMark mark in _marks.Block(number))
            if ((mark & (TileMark.Gas | TileMark.Lit)) != 0) return false;
        return true;
    }

    // Writes the runs of a MapGrid, tile after tile: a run of each of the five values ends where the next tile has another.
    private struct TileRuns(MapGrid grid)
    {
        private TileState _last;
        private int _type, _look, _flags, _light, _shape; // how long each run is by now

        public void Add(in TileState tile)
        {
            if (tile.TypeIndex != _last.TypeIndex) End(grid.Runs, ref _type, _last.TypeIndex);
            if (tile.Appearance != _last.Appearance) End(grid.AppearanceRuns, ref _look, (int)_last.Appearance);
            if (tile.Flags != _last.Flags) End(grid.FlagRuns, ref _flags, _last.Flags);
            if (tile.BaseLight != _last.BaseLight) End(grid.BaseLightRuns, ref _light, _last.BaseLight);
            if (tile.Shape != _last.Shape) End(grid.ShapeRuns, ref _shape, _last.Shape);
            _last = tile;
            _type++;
            _look++;
            _flags++;
            _light++;
            _shape++;
        }

        public void End()
        {
            End(grid.Runs, ref _type, _last.TypeIndex);
            End(grid.AppearanceRuns, ref _look, (int)_last.Appearance);
            End(grid.FlagRuns, ref _flags, _last.Flags);
            End(grid.BaseLightRuns, ref _light, _last.BaseLight);
            End(grid.ShapeRuns, ref _shape, _last.Shape);
        }

        private static void End(List<TurfRun> runs, ref int count, int value)
        {
            if (count > 0) runs.Add(new TurfRun(count, value));
            count = 0;
        }
    }

    // ---- reading the map ----

    private static bool Fits(MapCells map)
        => map.Width is >= 1 and <= Limits.MaxMapSize && map.Height is >= 1 and <= Limits.MaxMapSize && map.Levels is >= 1 and <= Limits.MaxMapLevels
            && map.Fields <= Limits.MaxMapFields && map.Grids.Count <= Limits.MaxMapGrids;

    // rebuild: a later one (UpdateCells, the first map of a world attached before it had one) drops the cells marked for the old size. No client holds a cell of it
    // yet, so what it adds to the tables goes out with a joiner's MapGrid, which has them whole, and not in the Delta of the tick: a station has more new shapes than
    // one Delta may bring.
    private void BuildCells(bool rebuild = false)
    {
        _spaceBuilt = false; // the interest's indexes are built again from the new cells
        _dirtyCells.Clear();
        _dirtyOpen.Clear();
        _gas.Clear();
        _light.Clear();
        _cellCursor = 0;
        _tiles = null;
        _marks = null;
        MapCells world = MapView.CellsOf(_world);
        _cells = Fits(world) ? new MapCells(world.Width, world.Height, world.Levels, world.Grids) : new MapCells(0, 0, 0);
        if (_cells.Levels == 0) return;
        _tiles = new Cells<TileState>(_cells);
        _marks = new Cells<TileMark>(_cells);
        ShapeIndex.Of(_world).TakeReshaped(); // (every cell is read below)
        ShapeIndex.Of(_world).TakeStirred(); // (and every entity has been read)
        if (_gasKindIndex.Count == 0)
        {
            IReadOnlyList<string> kinds = CellState.GasKinds();
            for (int k = 0; k < kinds.Count && k < Limits.MaxGasKinds; k++)
            {
                _gasKinds.Add(kinds[k]);
                _gasKindIndex[kinds[k]] = k + 1;
            }
        }
        if (!rebuild) _starlight = CellState.Starlight(_world); // a rebuild leaves the change to BuildDelta's StarlightChanged
        for (int i = 0; i < _cells.FieldCells; i++)
            ReadCell(i);
        if (_cells.Grids.Count > 0)
        {
            _plain = ReadPlain();
            foreach (BlockAt block in OpenBlocks(0))
                ReadBlock(block);
        }
        if (_turfTypePaths.Count == 0) _turfTypePaths.Add(AtomShapes.PathOf(typeof(turf)));
        TakeTables();
    }

    // What the tables have now the clients get whole, with a MapGrid: the next Delta goes on from here.
    private void TakeTables()
    {
        _baseLightsBefore = _baseLights.Count;
        _turfTypesBefore = _turfTypePaths.Count;
        _shapesBefore = _shapes.Count;
    }

    // Reads a tile that the clients do not have yet into the tables.
    private void ReadCell(int i)
    {
        (int x, int y, int z) = _cells.At(i);
        TileReading now = Read(x, y, z);
        _tiles[i] = now.State.TypeIndex < 0 ? now.State with { TypeIndex = 0 } : now.State;
        KeepGas(i, now.Gas);
        KeepLight(i, now.Light);
    }

    private void KeepGas(int i, GasLevel[] gas)
    {
        if (gas != null) (_gas[i], _marks.Ref(i)) = (gas, _marks[i] | TileMark.Gas);
        else if (_gas.Remove(i)) _marks.Ref(i) &= ~TileMark.Gas;
    }

    private void KeepLight(int i, LightState light)
    {
        if (!light.IsNone) (_light[i], _marks.Ref(i)) = (light, _marks[i] | TileMark.Lit);
        else if (_light.Remove(i)) _marks.Ref(i) &= ~TileMark.Lit;
    }

    private TileReading Read(int x, int y, int z)
    {
        turf cell = MapView.Ask(_world, x, y, z);
        bool solid = _locomotion.IsSolid(_world, x, y, z);
        ushort flags = FlagsOf(cell, x, y, z);
        uint appearance = cell == null ? 0 : _public.InternTop(cell, true); // (a turf has no Dir field of its own: its appearance keeps it)
        return new TileReading(new TileState(TurfTypeIndexOf(cell?.GetType() ?? typeof(turf)), appearance, flags, (ushort)BaseLightIndexOf(CellState.BaseLightOf(cell)),
            ShapeNumberOf(_locomotion.ShapeAt(_world, x, y, z), solid, flags), solid), GasOf(cell), TurfLightOf(cell));
    }

    // Plain space, as every tile of open space reads that nothing is on or round, whether a turf is there or not: through it one gets to the level below.
    private TileState ReadPlain()
    {
        turf space = MapView.PlainSpace(_world);
        return new TileState(Math.Max(0, TurfTypeIndexOf(space.GetType())), _public.InternTop(space, true), 0, (ushort)BaseLightIndexOf(CellState.BaseLightOf(space)),
            ShapeNumberOf(new WalkTile([], through: true)), false);
    }

    private bool IsPlain(in TileReading tile, int z) => tile.Gas == null && tile.Light.IsNone && tile.State == _plain.On(z, _cells);

    // The blocks of the grids from number `first` on in which a tile may be other than plain: those where a turf is, and the ones right over a turf or a field, as it is for
    // what lies under a tile to say whether one gets through it.
    private IEnumerable<BlockAt> OpenBlocks(int first)
    {
        var blocks = new HashSet<BlockAt>();
        void Take(BlockAt block)
        {
            if (_cells.IsOpen(block) && _cells.Grids.Skip(first).Any(g => g.Holds(block.Z))) blocks.Add(block);
        }
        foreach (turf t in MapView.OpenTurfs(_world))
        {
            BlockAt at = BlockAt.Of((int)t.x, (int)t.y, (int)t.z);
            Take(at);
            if (_cells.IsLinkedBelow(at.Z + 1)) Take(at with { Z = at.Z + 1 });
        }
        foreach (TileGrid grid in _cells.Grids.Skip(first))
            for (int z = grid.FieldLow; z <= grid.FieldHigh; z++)
                for (int y = 0; y <= BlockAt.Of(_cells.Height); y++)
                    for (int x = 0; x <= BlockAt.Of(_cells.Width); x++)
                        if (_cells.IsLinkedBelow(z + 1)) Take(new BlockAt(x, y, z + 1));
        return blocks.OrderBy(b => b.Z).ThenBy(b => b.Y).ThenBy(b => b.X);
    }

    // Reads the tiles of a block of open space that the clients do not have yet; the block is added when one of them is not plain.
    private void ReadBlock(BlockAt block)
    {
        for (int cell = 0; cell < BlockAt.Cells; cell++)
        {
            (int x, int y, int z) = block.At(cell);
            if (_cells.IsOpen(x, y, z) && !IsPlain(Read(x, y, z), z) && TryKeep(x, y, z, out int i))
                ReadCell(i);
        }
    }

    // Where the tables have a tile of open space; from now on they have its block, which the clients add with the first change in it, all its tiles plain until then.
    private bool TryKeep(int x, int y, int z, out int i)
    {
        i = _cells.IndexOf(x, y, z);
        if (i >= 0) return true;
        if (_cells.Blocks.Count >= Limits.MaxMapBlocks) return false;
        i = _cells.AddBlock(BlockAt.Of(x, y, z)) + BlockAt.CellOf(x, y);
        _tiles.AddBlock(_plain.On(z, _cells));
        _marks.AddBlock();
        if (_spaceBuilt) _tileArea.AddBlock(_plainArea);
        return true;
    }

    // Version 110: the world grew in the round (tg's SSmapping.add_new_zlevel, an admin's Load Away Mission; world.increase_max_x/y for a
    // map wider than the world; levels of open space) and the tables have cells the clients hold. tg never takes a level away (a reservation reuses its own), so
    // the map only grows; a size that shrank, or the first map of a world attached before it had one, is read again whole (BuildCells).
    private bool CanGrowCells()
    {
        MapCells world = MapView.CellsOf(_world);
        return _tiles != null && Fits(world) && world.Width >= _cells.Width && world.Height >= _cells.Height && world.Levels >= _cells.Levels
            && world.Grids.Take(_cells.Grids.Count).SequenceEqual(_cells.Grids);
    }

    // Version 110: the tables keep every cell the clients hold, laid out for the new size with its pending marks, and read the new cells
    // from the world; the growth MapGrid of the new cells (with the tables whole) goes to the joined clients before this tick's Delta,
    // which then carries only what changes after it, and what is there already in new levels of open space.
    private void GrowCells()
    {
        MapCells old = _cells, world = MapView.CellsOf(_world);
        _cells = old.Grown(world.Width, world.Height, world.Levels, world.Grids);
        var growth = new MapGrowth(old.Width, old.Height, old.Levels, _cells.Width, _cells.Height, _cells.Levels) { OldFields = old.Fields, Fields = _cells.Fields };
        _tiles.ReplaceFields(growth.Relay(_tiles.Fields));
        _marks.ReplaceFields(growth.Relay(_marks.Fields));
        if (growth.Relaid)
        {
            int Moved(int index) => old.At(index) is var (x, y, z) ? _cells.IndexOf(x, y, z) : -1;
            Relocate(_gas, Moved);
            Relocate(_light, Moved);
            for (int k = 0; k < _dirtyCells.Count; k++)
                _dirtyCells[k] = Moved(_dirtyCells[k]);
            _cellCursor = 0;
        }
        foreach (int i in growth.NewCells())
            ReadCell(i);
        if (_cells.Grids.Count > old.Grids.Count)
        {
            if (old.Grids.Count == 0) _plain = ReadPlain();
            foreach (BlockAt block in OpenBlocks(old.Grids.Count))
                for (int cell = 0; cell < BlockAt.Cells; cell++)
                    if (block.At(cell) is var (x, y, z) && _cells.IsOpen(x, y, z)) MarkCell(x, y, z);
        }
        _spaceBuilt = false; // the interest's indexes are built again for the new size
        _growthBytes = _encoder.EncodeMapGrid(ReadMap(growth)); // (its tick is the Delta's: BuildDelta set the state tick before the cells)
        TakeTables(); // the growth carries the tables whole, so the Delta adds only what comes after it
    }

    private static void Relocate<T>(Dictionary<int, T> byCell, Func<int, int> moved)
    {
        KeyValuePair<int, T>[] all = [.. byCell];
        byCell.Clear();
        foreach ((int index, T value) in all)
            byCell.Add(moved(index), value);
    }

    // ---- what a tile is like ----

    // The flags of a tile (CellFlags): the faces LocomotionSeam gives the controller, tg's opacity, starlight.
    private ushort FlagsOf(turf cell, int x, int y, int z)
    {
        int flags = (int)_locomotion.FacesOf(_world, x, y, z) & CellFlags.Faces;
        if (CellState.IsOpaque(cell)) flags |= CellFlags.Opaque;
        if (CellState.IsStarlit(cell)) flags |= CellFlags.Starlight;
        return (ushort)flags;
    }

    // Version 5: the gas a tile shows (CellState.GasOf: tg's gas overlays of the turf), null for none.
    private GasLevel[] GasOf(turf cell)
    {
        CellState.GasOf(cell, _gasScratch);
        if (_gasScratch.Count == 0) return null;
        int n = Math.Min(_gasScratch.Count, Limits.MaxGasesPerCell);
        var gases = new GasLevel[n];
        int used = 0;
        for (int k = 0; k < n; k++)
        {
            if (!_gasKindIndex.TryGetValue(_gasScratch[k].State, out int kind)) continue;
            gases[used++] = new GasLevel((byte)kind, (byte)_gasScratch[k].Level);
        }
        if (used == 0) return null;
        return used == n ? gases : gases[..used];
    }

    private static bool SameGas(GasLevel[] a, GasLevel[] b)
    {
        if (a == null || b == null) return a == b;
        return a.AsSpan().SequenceEqual(b);
    }

    // The base-light table index (1-based, 0 for none) of an rgba; a new value extends the table (false at the cap: 0, no light).
    private int BaseLightIndexOf(uint rgba)
    {
        if (rgba == 0) return 0;
        if (_baseLightIndex.TryGetValue(rgba, out int index)) return index;
        if (_baseLights.Count >= Limits.MaxBaseLightEntries) return 0;
        _baseLights.Add(new BaseLight(rgba));
        index = _baseLights.Count;
        _baseLightIndex.Add(rgba, index);
        return index;
    }

    // The number of a tile's shape: 0 for one that is as its solid bit and its faces say (most tiles), and once the table is full.
    private ushort ShapeNumberOf(WalkTile shape, bool solid, ushort flags)
        => shape.Equals(WalkTile.Of(solid, CellFlags.FacesOf(flags))) ? (ushort)0 : ShapeNumberOf(shape);

    private ushort ShapeNumberOf(WalkTile shape)
    {
        if (_shapeNumbers.TryGetValue(shape, out ushort number)) return number;
        if (_shapes.Count >= Limits.MaxShapeEntries) return 0;
        _shapes.Add(shape);
        number = (ushort)_shapes.Count;
        _shapeNumbers.Add(shape, number);
        return number;
    }

    // The turf type table index of a tile's runtime type; a new type extends the table (-1 at the cap).
    private int TurfTypeIndexOf(Type type)
    {
        if (_turfTypeIndex.TryGetValue(type, out int index)) return index;
        if (_turfTypePaths.Count >= Limits.MaxTurfTypeEntries) return -1;
        index = _turfTypePaths.Count;
        _turfTypePaths.Add(AtomShapes.PathOf(type));
        _turfTypeIndex.Add(type, index);
        return index;
    }

    // ---- the changes of a tick ----

    private void MarkCell(int x, int y, int z)
    {
        if (_tiles == null) return;
        int i = _cells.IndexOf(x, y, z);
        if (i >= 0) MarkCell(i);
        else if (_cells.IsOpen(x, y, z)) _dirtyOpen.Add((x, y, z));
    }

    private void MarkCell(int i)
    {
        ref TileMark mark = ref _marks.Ref(i);
        if ((mark & TileMark.Dirty) != 0) return;
        mark |= TileMark.Dirty;
        _dirtyCells.Add(i);
    }

    private void MarkTurf(turf t)
    {
        (int x, int y, int z) = ((int)t.x, (int)t.y, (int)t.z);
        _mapChanged |= !_cells.IsOpen(x, y, z); // (a tile of open space changes the map once it is found to be other than plain)
        MarkCell(x, y, z);
    }

    // M3 R4: the map's size as the tables have it no longer matches the world's (a map loaded after Attach: SSmapping loads
    // the station in the Master's init, after the host attached the replicator to the booted world, so Attach saw no map;
    // or a level added later). The tables are rebuilt from the world; the table entries they add go into this Delta.
    private bool MapSizeChanged()
        => MapView.CellsOf(_world) is var map && (map.Width, map.Height, map.Levels) != (_cells.Width, _cells.Height, _cells.Levels);

    /// <summary>
    /// M3 R4: re-read every cell of the map at the next <see cref="BuildDelta"/> (<see cref="IReplicator.RereadMap"/>): each
    /// cell is marked, so its differences from the tables go out in the Deltas (capped as hinted cells are) and the join map
    /// follows them.
    /// </summary>
    public void RereadMap() => _rereadPending = true;

    private bool _rereadPending;

    // Re-reads the marked cells and a slice of the cell sweep; returns the number of cell changes put into the Delta.
    private int UpdateCells()
    {
        if (MapSizeChanged())
        {
            if (CanGrowCells())
                GrowCells(); // version 110: the joined clients get the new cells in a growth MapGrid before this Delta
            else
                BuildCells(rebuild: true);
            _mapChanged = true;
            _rereadPending = false;
        }
        if (_tiles == null) return 0;
        if (_rereadPending)
        {
            _rereadPending = false;
            for (int row = 0; row < _tiles.Count; row++)
                MarkCell(_cells.IndexAt(row));
        }
        foreach ((int x, int y, int z) in ShapeIndex.Of(_world).TakeReshaped())
            MarkCell(x, y, z);
        int changes = 0;
        foreach ((int x, int y, int z, WalkTile shape, long tick) in ShapeIndex.Of(_world).TakeComing())
            if (tick - _delta.Tick is > 0 and <= byte.MaxValue and var ahead && _shapes.Count - _shapesBefore < Limits.MaxNewShapesPerDelta && ShapeNumberOf(shape) is > 0 and var number)
            {
                _delta.CellShapeChanged.Add(new CellShapeChange(x, y, z, number, (byte)ahead));
                changes++;
            }
        for (int n = 0; n < _cellSweep; n++)
        {
            if (_cellCursor >= _tiles.Count) _cellCursor = 0;
            MarkCell(_cells.IndexAt(_cellCursor++));
        }
        if (_dirtyOpen.Count > 0) ReadOpen();
        if (_dirtyCells.Count == 0) return changes;
        _dirtyCells.Sort();
        int done = 0;
        for (; done < _dirtyCells.Count && changes < Limits.MaxCellChangesPerDelta - 8 && HasTableRoom(); done++)
            changes += UpdateCell(_dirtyCells[done]);
        _dirtyCells.RemoveRange(0, done); // what did not fit this Delta stays marked for the next
        if (changes > 0) _mapChanged = true;
        return changes;
    }

    // Whether the Delta has room for one more tile's new table entries.
    private bool HasTableRoom()
        => _turfTypePaths.Count - _turfTypesBefore < Limits.MaxNewTurfTypesPerDelta && _shapes.Count - _shapesBefore < Limits.MaxNewShapesPerDelta;

    // Reads the marked tiles that the clients have as plain space: nothing is said of those that still are.
    private void ReadOpen()
    {
        (int X, int Y, int Z)[] marked = [.. _dirtyOpen.OrderBy(p => p.Z).ThenBy(p => p.Y).ThenBy(p => p.X)];
        foreach ((int x, int y, int z) in marked)
        {
            if (!HasTableRoom()) return;
            _dirtyOpen.Remove((x, y, z));
            if (_cells.IndexOf(x, y, z) < 0 && IsPlain(Read(x, y, z), z)) continue;
            if (TryKeep(x, y, z, out int i)) MarkCell(i);
        }
    }

    // Reads a marked tile and puts what is not as the clients have it into the Delta; returns how many changes that were.
    private int UpdateCell(int i)
    {
        _marks.Ref(i) &= ~TileMark.Dirty;
        (int x, int y, int z) = _cells.At(i);
        TileReading read = Read(x, y, z);
        TileState was = _tiles[i], now = read.State.TypeIndex < 0 ? read.State with { TypeIndex = was.TypeIndex } : read.State;
        int changes = 0;
        if (now != was)
        {
            _tiles[i] = now;
            if (now.Solid != was.Solid)
            {
                _delta.SolidChanged.Add(new CellSolidChange(x, y, z, now.Solid));
                changes++;
            }
            if (now.Appearance != was.Appearance)
            {
                _delta.TurfAppearanceChanged.Add(new CellAppearanceChange(x, y, z, TableRef.Public(now.Appearance)));
                changes++;
            }
            if (now.Flags != was.Flags)
            {
                if (((now.Flags ^ was.Flags) & CellFlags.Opaque) != 0) OnOpacityChanged(x, y, z, i); // the rooms' links
                _delta.CellFlagsChanged.Add(new CellFlagsChange(x, y, z, now.Flags));
                changes++;
            }
            if (now.BaseLight != was.BaseLight)
            {
                _delta.BaseLightChanged.Add(new CellBaseLightChange(x, y, z, now.BaseLight));
                changes++;
            }
            if (now.TypeIndex != was.TypeIndex)
            {
                _delta.TurfTypeChanged.Add(new CellTurfTypeChange(x, y, z, now.TypeIndex));
                changes++;
            }
            if (now.Shape != was.Shape)
            {
                _delta.CellShapeChanged.Add(new CellShapeChange(x, y, z, now.Shape));
                changes++;
            }
        }

        TileMark marks = _marks[i];
        if ((read.Gas != null || (marks & TileMark.Gas) != 0) && !SameGas(read.Gas, _gas.GetValueOrDefault(i)))
        {
            KeepGas(i, read.Gas);
            _delta.CellGasChanged.Add(new CellGasChange(x, y, z, read.Gas ?? Array.Empty<GasLevel>()));
            changes++;
        }
        if ((!read.Light.IsNone || (marks & TileMark.Lit) != 0) && read.Light != _light.GetValueOrDefault(i, LightState.None))
        {
            KeepLight(i, read.Light);
            _delta.TurfLightChanged.Add(new TurfLightChange(x, y, z, false, read.Light));
            changes++;
        }
        return changes;
    }
}
