using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 145 (MessagesV145.cs): the map's tiles as the replica has them, a copy of the MapGrid's that the Deltas change (the MapGrid object stays as received). Of open
// space it has the blocks the MapGrid brought and each one that a change came for since; all the rest of it is plain (MapGrid.Plain).

public sealed partial class ReplicaWorld
{
    private MapCells _cells = new(0, 0, 0); // (no map yet: every tile is outside)
    private Cells<TileState> _tiles = new(new MapCells(0, 0, 0));

    /// <summary>
    /// Which tiles the map has, and which of them the replica keeps: a table of the client's that has something for every tile goes by it (<see cref="Cells{T}.Follow"/> after
    /// <see cref="CellsChanged"/>, which may have added blocks).
    /// </summary>
    public MapCells Cells => _cells;

    /// <summary>What the server last said about the tile; false outside the map.</summary>
    public bool TryGetTile(int x, int y, int z, out TileState tile)
    {
        int i = _cells.IndexOf(x, y, z);
        if (i >= 0)
        {
            tile = _tiles[i];
            return true;
        }
        bool plain = _cells.IsOpen(x, y, z);
        tile = plain ? _map.Plain.On(z, _cells) : default;
        return plain;
    }

    /// <summary>
    /// The next level over <paramref name="z"/> of the same stack whose tile at (<paramref name="x"/>, <paramref name="y"/>) may be something; between the two is nothing but
    /// plain space. 0 when there is none.
    /// </summary>
    public int NextOver(int x, int y, int z) => _cells.GridOf(z) != null ? _cells.NextKept(x, y, z, true) : IsLinkedBelow(z + 1) ? z + 1 : 0;

    /// <summary>How many levels up something still keeps the light of the sky from a tile: what hangs higher, as a ruin over the station does, leaves nearly all of the sky free.</summary>
    public const int SkyReach = 16;

    /// <summary>The next level under <paramref name="z"/> of the same stack whose tile there may be something, as <see cref="NextOver"/>; 0 when there is none.</summary>
    public int NextUnder(int x, int y, int z) => _cells.GridOf(z) != null ? _cells.NextKept(x, y, z, false) : IsLinkedBelow(z) ? z - 1 : 0;

    /// <summary>Whether the tile is nothing but open space, as all of it is far from anything; never on a level that is stored whole and is no part of open space.</summary>
    public bool IsPlain(int x, int y, int z)
        => _cells.GridOf(z) != null && TryGetTile(x, y, z, out TileState tile) && tile == _map.Plain.On(z, _cells) && !CeilingAt(x, y, z).Exists;

    // The tile's place in the table, for a change: the first one in a block of open space adds the block, its other tiles plain.
    private ref TileState Changed(int x, int y, int z)
    {
        CheckCell(x, y, z);
        int i = _cells.IndexOf(x, y, z);
        if (i < 0)
        {
            if (_cells.Blocks.Count >= Limits.MaxMapBlocks)
                throw Bad("changes in over " + Limits.MaxMapBlocks + " blocks of open space");
            _cells.AddBlock(BlockAt.Of(x, y, z));
            _tiles.AddBlock(_map.Plain.On(z, _cells));
            i = _cells.IndexOf(x, y, z);
        }
        return ref _tiles.Ref(i);
    }

    private void CheckCell(int x, int y, int z)
    {
        if (!_cells.Holds(x, y, z))
            throw Bad("a cell change at " + x + "," + y + "," + z + " is outside the map");
    }

    internal void CheckPosition(int x, int y, int z)
    {
        if (_map != null ? !_cells.Holds(x, y, z) : x < Limits.MinTile || x > Limits.MaxTile || y < Limits.MinTile || y > Limits.MaxTile || z < 1 || z > Limits.MaxMapLevels)
            throw Bad("a position " + x + "," + y + "," + z + " is outside the map");
    }

    private void TakeTiles(MapGrid grid)
    {
        TileState[] tiles = TilesOf(grid);
        _cells = grid.Cells.Grown(grid.Width, grid.Height, grid.Levels);
        _tiles = new Cells<TileState>(_cells);
        _tiles.Take(tiles);
        _maxTurfAppearance = MaxAppearance(grid);
        TakeTables(grid);
        _starlight = grid.Starlight;
    }

    // The tables its tiles go by: a growth's begin with those the replica has.
    private void TakeTables(MapGrid grid)
    {
        _turfTypes.Clear();
        _turfTypes.AddRange(grid.TurfTypes);
        _baseLights.Clear();
        _baseLights.AddRange(grid.BaseLights);
        _shapes.Clear();
        _shapes.AddRange(grid.Shapes);
    }

    private static uint MaxAppearance(MapGrid grid)
    {
        uint max = grid.Plain.Appearance;
        foreach (TurfRun run in grid.AppearanceRuns)
            max = Math.Max(max, (uint)run.TypeIndex);
        return max;
    }

    // What the message says about its cells, in their order: every cell, or the new ones of a growth.
    private static TileState[] TilesOf(MapGrid grid)
    {
        if (grid.BaseLights.Count > Limits.MaxBaseLightEntries)
            throw Bad("a map base-light table over " + Limits.MaxBaseLightEntries + " entries");
        if (grid.Shapes.Count > Limits.MaxShapeEntries)
            throw Bad("a map's table of shapes over " + Limits.MaxShapeEntries + " entries");
        var tiles = new TileState[grid.SentCellCount];
        byte[] solid = grid.SolidBits ?? [];
        if (solid.Length != 0 && solid.Length != (tiles.Length + 7) / 8)
            throw Bad("the map's solidity bits are " + solid.Length + " bytes, its cells need " + (tiles.Length + 7) / 8);
        try
        {
            ushort[] types = grid.ExpandCells(), flags = grid.ExpandFlags(), lights = grid.ExpandBaseLights(), shapes = grid.ExpandShapes();
            uint[] looks = grid.ExpandAppearances();
            for (int i = 0; i < tiles.Length; i++)
            {
                if ((flags[i] & ~CellFlags.All) != 0)
                    throw Bad("a map cell's flags set bits that are not defined");
                if (lights[i] > grid.BaseLights.Count)
                    throw Bad("a map base-light index outside the table");
                if (shapes[i] > grid.Shapes.Count)
                    throw Bad("a map cell's shape outside the table");
                tiles[i] = new TileState(types[i], looks[i], flags[i], lights[i], shapes[i], solid.Length != 0 && (solid[i >> 3] & (1 << (i & 7))) != 0);
            }
        }
        catch (InvalidOperationException e)
        {
            throw Bad(e.Message);
        }
        return tiles;
    }
}
