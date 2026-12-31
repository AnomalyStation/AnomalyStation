using System.Linq;
using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 110 (MessagesV110.cs): a growth MapGrid. The world grew in the round (tg's add_new_zlevel, increase_max_x/y); the replica lays the
// cells it holds out for the new size, untouched, and takes the new cells from the message, as a join's MapGrid gives them. Nothing else it
// holds is reset: not the entities, the windows, the menus, the sounds, the guesses of the predicted movement. MapGrown is raised with the
// next Delta's events (before its spawns), once that Delta has added the appearances the new cells name.

public sealed partial class ReplicaWorld
{
    private MapGrowth? _grownPending;

    /// <summary>
    /// Raised once after the map grew (a growth MapGrid, version 110), with the events of the Delta that follows it and before its
    /// spawns: the renderers grow their own tables and build the new cells. <see cref="Map"/> already has the new size.
    /// </summary>
    public event Action<MapGrowth> MapGrown;

    private void Grow(MapGrid grid)
    {
        MapGrid old = _map ?? throw Bad("a map growth before the map");
        if (grid.GrownFromWidth != old.Width || grid.GrownFromHeight != old.Height || grid.GrownFromLevels != old.Levels)
            throw Bad("a map growth from " + grid.GrownFromWidth + "x" + grid.GrownFromHeight + "x" + grid.GrownFromLevels
                + ", the replica holds " + old.Width + "x" + old.Height + "x" + old.Levels);
        if (_hasSnapshot && grid.Tick <= _tick)
            throw Bad("a map growth of tick " + grid.Tick + " arrives after tick " + _tick);

        // The message first, whole, so a bad one leaves the replica as it was.
        if (grid.TurfTypes.Count < _turfTypes.Count || grid.TurfTypes.Count > Limits.MaxTurfTypeEntries)
            throw Bad("a map growth's turf type table does not extend the replica's");
        for (int i = 0; i < _turfTypes.Count; i++)
            if (grid.TurfTypes[i] != _turfTypes[i])
                throw Bad("a map growth's turf type table does not extend the replica's");
        if (grid.BaseLights.Count < _baseLights.Count)
            throw Bad("a map growth's base-light table does not extend the replica's");
        if (grid.Shapes.Count < _shapes.Count)
            throw Bad("a map growth's table of shapes does not extend the replica's");
        if (grid.GasKinds.Count < _gasKinds.Count || grid.GasKinds.Count > Limits.MaxGasKinds)
            throw Bad("a map growth's gas kinds table does not extend the replica's");
        MapCells cells = _cells.Grown(grid.Width, grid.Height, grid.Levels, grid.Grids);
        if (!grid.Grids.Take(old.Grids.Count).SequenceEqual(old.Grids) || old.Grids.Count > 0 && grid.Plain != old.Plain || cells.FieldCells - _cells.FieldCells != grid.SentCellCount)
            throw Bad("a map growth changes the open space that the replica has");
        TileState[] fresh = TilesOf(grid);
        foreach (CellGasChange c in grid.GasCells) CheckNewCell(grid, c.X, c.Y, c.Z);
        foreach (TurfLightChange c in grid.TurfLights) CheckNewCell(grid, c.X, c.Y, c.Z);
        foreach (CeilingChange c in grid.Ceilings) CheckNewCell(grid, c.X, c.Y, c.Z);

        // Then the cells: the held ones laid out for the new size, the new ones from the message in cell order. What the replica holds by place stays where it is.
        var growth = new MapGrowth(old.Width, old.Height, old.Levels, grid.Width, grid.Height, grid.Levels) { OldFields = _cells.Fields, Fields = cells.Fields };
        TileState[] tiles = growth.Relay(_tiles.Fields);
        int next = 0;
        foreach (int i in growth.NewCells())
            tiles[i] = fresh[next++];
        _tiles.ReplaceFields(tiles);
        _cells = cells;
        _maxTurfAppearance = Math.Max(_maxTurfAppearance, MaxAppearance(grid));
        TakeTables(grid);
        _gasKinds.Clear();
        _gasKinds.AddRange(grid.GasKinds);

        // The map the replica holds now: the new size, the levels' traits as the message has them, the old look and wall height.
        _map = new MapGrid
        {
            Tick = grid.Tick, Width = grid.Width, Height = grid.Height, Levels = grid.Levels,
            Look = old.Look, WallHeightMillimetres = old.WallHeightMillimetres, Plain = grid.Plain,
        };
        _map.Grids.AddRange(grid.Grids);
        _map.Blocks.AddRange(cells.Blocks);
        _map.NoParallaxLevels.AddRange(grid.NoParallaxLevels);
        _map.LinkedBelowLevels.AddRange(grid.LinkedBelowLevels);
        foreach (CellGasChange c in grid.GasCells) SetGas(c);
        foreach (TurfLightChange c in grid.TurfLights) SetTurfLight(c);
        foreach (CeilingChange c in grid.Ceilings)
        {
            if (!c.State.Exists) continue;
            _ceilings[(c.X, c.Y, c.Z)] = c.State;
            _ceilingLooks[(c.X, c.Y, c.Z)] = c.Look;
        }
        FillHeldMap(_map);

        _grownPending = _grownPending is MapGrowth earlier
            ? growth with { OldWidth = earlier.OldWidth, OldHeight = earlier.OldHeight, OldLevels = earlier.OldLevels, OldFields = earlier.OldFields }
            : growth;
    }

    // A cell a growth sends must be new: one of the new map's whole levels, outside the box the replica holds.
    private static void CheckNewCell(MapGrid grid, int x, int y, int z)
    {
        if (grid.Cells.IndexOf(x, y, z) < 0 || grid.WasHeld(x, y, z))
            throw Bad("a map growth sends the cell " + x + "," + y + "," + z + ", which is not a new one");
    }

    // The MapGrid the replica's Map gives after a growth: every cell as the replica holds it now, in a join's form.
    private void FillHeldMap(MapGrid map)
    {
        map.TurfTypes.AddRange(_turfTypes);
        AddRuns(map.Runs, tile => tile.TypeIndex);
        if (_maxTurfAppearance > 0) AddRuns(map.AppearanceRuns, tile => (int)tile.Appearance);
        map.SolidBits = new byte[(_tiles.Count + 7) / 8];
        for (int i = 0; i < _tiles.Count; i++)
            if (_tiles.InRow(i).Solid)
                map.SolidBits[i >> 3] |= (byte)(1 << (i & 7));
        AddRuns(map.FlagRuns, tile => tile.Flags);
        map.BaseLights.AddRange(_baseLights);
        AddRuns(map.BaseLightRuns, tile => tile.BaseLight);
        map.Starlight = _starlight;
        map.Shapes.AddRange(_shapes);
        AddRuns(map.ShapeRuns, tile => tile.Shape);
        map.GasKinds.AddRange(_gasKinds);
        map.GasCells.AddRange(GasCells.OrderBy(c => c.Z).ThenBy(c => c.Y).ThenBy(c => c.X).Select(c => new CellGasChange(c.X, c.Y, c.Z, c.Gases)));
        foreach (var c in _ceilings.OrderBy(e => e.Key.Item3).ThenBy(e => e.Key.Item2).ThenBy(e => e.Key.Item1))
            map.Ceilings.Add(new CeilingChange(c.Key.Item1, c.Key.Item2, c.Key.Item3, c.Value, _ceilingLooks.GetValueOrDefault(c.Key)));
        map.TurfLights.AddRange(TurfLights.OrderBy(c => c.Z).ThenBy(c => c.Y).ThenBy(c => c.X).ThenBy(c => c.Ceiling));
    }

    private void AddRuns(List<TurfRun> runs, Func<TileState, int> valueOf)
    {
        int count = 0, value = 0;
        for (int i = 0; i < _tiles.Count; i++)
        {
            int next = valueOf(_tiles.InRow(i));
            if (count > 0 && next != value)
            {
                runs.Add(new TurfRun(count, value));
                count = 0;
            }
            (count, value) = (count + 1, next);
        }
        if (count > 0)
            runs.Add(new TurfRun(count, value));
    }

    private void RaiseMapGrown()
    {
        if (_grownPending is not MapGrowth growth) return;
        _grownPending = null;
        MapGrown?.Invoke(growth);
    }
}
