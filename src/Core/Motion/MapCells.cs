namespace Anomaly.Core.Motion;

/// <summary>
/// A grid of tiles in open space: a row of levels that stand on each other, where a tile that nobody made is space and only the bounds end
/// it. The world's grid holds the station and whatever is built round it; a ship has one of its own. Some of the levels may hold a
/// field of the map's own size as well (the station's levels), whose tiles are all there.
/// </summary>
/// <param name="Low">The lowest level of the grid.</param>
/// <param name="High">The highest level of the grid.</param>
/// <param name="FieldLow">The lowest level with a field.</param>
/// <param name="FieldHigh">The highest level with a field; below <paramref name="FieldLow"/> when none has one.</param>
/// <param name="MinX">How far the grid goes west; it may lie below 1.</param>
/// <param name="MinY">How far it goes south.</param>
/// <param name="MaxX">How far it goes east.</param>
/// <param name="MaxY">How far it goes north.</param>
/// <param name="Rim">How many tiles round something built are kept (the server's store).</param>
public readonly record struct TileGrid(int Low, int High, int FieldLow, int FieldHigh, int MinX, int MinY, int MaxX, int MaxY, int Rim = 8)
{
    /// <summary>Whether level <paramref name="z"/> is one of the grid's.</summary>
    public bool Holds(int z) => z >= Low && z <= High;

    /// <summary>Whether the tile lies in the grid, made or not.</summary>
    public bool Holds(int x, int y, int z) => z >= Low && z <= High && x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

    /// <summary>Whether level <paramref name="z"/> of the grid has a field.</summary>
    public bool HasField(int z) => z >= FieldLow && z <= FieldHigh;
}

/// <summary>
/// A block of <see cref="Tiles"/> by <see cref="Tiles"/> tiles of one level: the one way the world is cut into pieces (what open space
/// keeps, what is sent, what is drawn as one mesh). The block (0, 0) holds the tiles 1 to 16 of both axes, the one before it -15 to 0.
/// </summary>
public readonly record struct BlockAt(int X, int Y, int Z)
{
    /// <summary>The side of a block in tiles.</summary>
    public const int Tiles = 1 << Shift;

    /// <summary>The tiles of a block.</summary>
    public const int Cells = Tiles * Tiles;

    private const int Shift = 4;

    /// <summary>The block's number along an axis of the tile at <paramref name="tile"/>.</summary>
    public static int Of(int tile) => (tile - 1) >> Shift;

    /// <summary>The block that holds the tile.</summary>
    public static BlockAt Of(int x, int y, int z) => new(Of(x), Of(y), z);

    /// <summary>The block's westmost tile.</summary>
    public int West => X * Tiles + 1;

    /// <summary>The block's southmost tile.</summary>
    public int South => Y * Tiles + 1;

    /// <summary>The number of a tile in its block, from the south-west one, x fastest.</summary>
    public static int CellOf(int x, int y) => ((x - 1) & (Tiles - 1)) | (((y - 1) & (Tiles - 1)) << Shift);

    /// <summary>The block's eastmost tile.</summary>
    public int East => West + Tiles - 1;

    /// <summary>The block's northmost tile.</summary>
    public int North => South + Tiles - 1;

    /// <summary>The place of the block's tile number <paramref name="cell"/> (<see cref="CellOf"/>).</summary>
    public (int X, int Y, int Z) At(int cell) => (West + (cell & (Tiles - 1)), South + (cell >> Shift), Z);
}

/// <summary>The place of a tile, or of a chunk of them, as one number, for tables of a few places. The numbers go in the order of a map's tiles: by level, then y, then x.</summary>
public static class TileKey
{
    private const int Middle = 1 << 15;

    /// <summary>The number of a place; x and y may lie below zero, no farther than a grid of open space reaches.</summary>
    public static long Of(int x, int y, int z) => (long)z << 32 | (long)(y + Middle) << 16 | (long)(x + Middle);

    /// <summary>The place that has this number.</summary>
    public static (int X, int Y, int Z) PlaceOf(long key) => ((int)(key & 0xFFFF) - Middle, (int)(key >> 16 & 0xFFFF) - Middle, (int)(key >> 32));
}

/// <summary>
/// Which tiles of a map are kept, and where in the tables that hold something for every tile (<see cref="Cells{T}"/>): the server's
/// turfs, what the replicator last sent, the client's copy. The levels with a field come first, level by level, x fastest, then y; that
/// is the whole map as long as nothing is open space. Of open space only blocks are kept that somebody added, numbered in that order from
/// <see cref="FirstOfBlocks"/> on, so a tile's index never changes when a level or a block is added.
/// </summary>
public sealed class MapCells
{
    /// <summary>The index of the first block's first tile. No field reaches as far.</summary>
    public const int FirstOfBlocks = 1 << 30;

    // for each level: the number of its field among the fields, the number of its grid; -1 for none
    private readonly int[] _field;
    private readonly int[] _gridOf;
    private readonly int[] _levelOf;
    private readonly TileGrid[] _grids;
    private readonly Dictionary<BlockAt, int> _numbers;
    private readonly List<BlockAt> _blocks;

    // the levels of the blocks that lie over each other, from below, by the place of the lowest level of their grid
    private readonly Dictionary<BlockAt, List<int>> _columns = new();

    /// <summary>The cells of a map of <paramref name="width"/> by <paramref name="height"/> tiles and <paramref name="levels"/> levels; every level outside <paramref name="grids"/> has a field.</summary>
    public MapCells(int width, int height, int levels, IReadOnlyCollection<TileGrid> grids = null)
        : this(width, height, levels, grids, new Dictionary<BlockAt, int>(), new List<BlockAt>())
    {
    }

    private MapCells(int width, int height, int levels, IReadOnlyCollection<TileGrid> grids, Dictionary<BlockAt, int> numbers, List<BlockAt> blocks)
    {
        (Width, Height, Levels, _numbers, _blocks) = (width, height, levels, numbers, blocks);
        _grids = grids == null ? [] : [.. grids];
        _field = new int[levels + 1];
        _gridOf = new int[levels + 1];
        _field[0] = _gridOf[0] = -1;
        for (int z = 1; z <= levels; z++)
        {
            _gridOf[z] = Array.FindIndex(_grids, g => g.Holds(z));
            _field[z] = _gridOf[z] < 0 || _grids[_gridOf[z]].HasField(z) ? Fields++ : -1;
        }
        _levelOf = new int[Fields];
        for (int z = 1; z <= levels; z++)
            if (_field[z] >= 0)
                _levelOf[_field[z]] = z;
        foreach (BlockAt block in _blocks)
            AddToColumn(block);
    }

    /// <summary>The size of a field.</summary>
    public int Width { get; }

    /// <summary>The size of a field.</summary>
    public int Height { get; }

    /// <summary>The highest level.</summary>
    public int Levels { get; }

    /// <summary>How many levels have a field.</summary>
    public int Fields { get; }

    /// <summary>The tiles of all fields: their indexes are 0 to this, without it.</summary>
    public int FieldCells => Width * Height * Fields;

    /// <summary>The grids of open space.</summary>
    public IReadOnlyList<TileGrid> Grids => _grids;

    /// <summary>The blocks of open space, in the order they were added.</summary>
    public IReadOnlyList<BlockAt> Blocks => _blocks;

    /// <summary>The cells of the map once it grew, with the same blocks: a field's tile keeps its index as long as the width and the height do.</summary>
    public MapCells Grown(int width, int height, int levels, IReadOnlyCollection<TileGrid> grids = null)
        => new(width, height, levels, grids ?? _grids, new Dictionary<BlockAt, int>(_numbers), new List<BlockAt>(_blocks));

    /// <summary>The level of the field number <paramref name="field"/>.</summary>
    public int LevelOf(int field) => _levelOf[field];

    /// <summary>Whether level <paramref name="z"/> has a field.</summary>
    public bool HasField(int z) => (uint)z < (uint)_field.Length && _field[z] >= 0;

    /// <summary>The grid of open space that level <paramref name="z"/> belongs to; null for a level that is a field with edges.</summary>
    public TileGrid? GridOf(int z) => (uint)z < (uint)_gridOf.Length && _gridOf[z] >= 0 ? _grids[_gridOf[z]] : null;

    /// <summary>The level that people count from: the lowest of the station's own, or 1 on a map without open space round a station.</summary>
    public int GroundLevel
    {
        get
        {
            foreach (TileGrid grid in _grids)
                if (grid.FieldLow <= grid.FieldHigh)
                    return grid.FieldLow;
            return 1;
        }
    }

    /// <summary>The number of level <paramref name="z"/> as people read it: 1 is the station's lowest, and the space under it has 0 and less. A level that is not round a station keeps its own.</summary>
    public int ShownLevel(int z) => GridOf(z) is { } grid && grid.FieldLow <= grid.FieldHigh ? z - grid.FieldLow + 1 : z;

    /// <summary>The level that stands for level <paramref name="z"/>: all the space under and over a station counts as the nearest of the station's own levels, any other level as itself.</summary>
    public int DeckOf(int z) => GridOf(z) is { } grid && grid.FieldLow <= grid.FieldHigh ? Math.Clamp(z, grid.FieldLow, grid.FieldHigh) : z;

    /// <summary>Whether level <paramref name="z"/> stands on the one below it because both are of one grid of open space.</summary>
    public bool IsLinkedBelow(int z) => GridOf(z) is { } grid && z > grid.Low;

    /// <summary>Where the tables keep the tile, or -1: it lies outside the map, or it is open space that nobody added (<see cref="Holds"/> tells which).</summary>
    public int IndexOf(int x, int y, int z)
    {
        if ((uint)z >= (uint)_field.Length)
            return -1;
        int field = _field[z];
        if (field >= 0 && (uint)(x - 1) < (uint)Width && (uint)(y - 1) < (uint)Height)
            return x - 1 + (y - 1 + field * Height) * Width;
        return _gridOf[z] >= 0 && _numbers.TryGetValue(BlockAt.Of(x, y, z), out int block) && _grids[_gridOf[z]].Holds(x, y, z)
            ? FirstOfBlocks + block * BlockAt.Cells + BlockAt.CellOf(x, y) : -1;
    }

    /// <summary>Whether the tile is a part of the map: one of a field's or of open space, kept or not.</summary>
    public bool Holds(int x, int y, int z)
    {
        if ((uint)z >= (uint)_field.Length)
            return false;
        return _field[z] >= 0 && (uint)(x - 1) < (uint)Width && (uint)(y - 1) < (uint)Height || _gridOf[z] >= 0 && _grids[_gridOf[z]].Holds(x, y, z);
    }

    /// <summary>The first and the last tile of level <paramref name="z"/> both ways, kept or not: a field's, or the bounds of the grid of open space it belongs to.</summary>
    public (int West, int South, int East, int North) BoundsOf(int z)
        => GridOf(z) is { } grid ? (grid.MinX, grid.MinY, grid.MaxX, grid.MaxY) : (1, 1, Width, Height);

    /// <summary>Whether the tile is open space outside every field, kept or not.</summary>
    public bool IsOpen(int x, int y, int z)
        => (uint)z < (uint)_gridOf.Length && _gridOf[z] >= 0 && _grids[_gridOf[z]].Holds(x, y, z) && !(_field[z] >= 0 && (uint)(x - 1) < (uint)Width && (uint)(y - 1) < (uint)Height);

    /// <summary>Whether a tile of the block is open space: one within its grid's bounds that no field has.</summary>
    public bool IsOpen(BlockAt block)
    {
        if (GridOf(block.Z) is not { } grid)
            return false;
        int west = Math.Max(block.West, grid.MinX), south = Math.Max(block.South, grid.MinY), east = Math.Min(block.East, grid.MaxX), north = Math.Min(block.North, grid.MaxY);
        return west <= east && south <= north && !(_field[block.Z] >= 0 && west >= 1 && south >= 1 && east <= Width && north <= Height);
    }

    /// <summary>
    /// The next level over (<paramref name="up"/> true) or under level <paramref name="z"/> of the same grid of open space where the tile at (<paramref name="x"/>, <paramref name="y"/>)
    /// is kept; 0 when there is none, and plain space goes on to the grid's end.
    /// </summary>
    public int NextKept(int x, int y, int z, bool up)
    {
        if (GridOf(z) is not { } grid)
            return 0;
        int next = 0;
        if (grid.FieldHigh >= grid.FieldLow && (uint)(x - 1) < (uint)Width && (uint)(y - 1) < (uint)Height)
        {
            if (up ? z < grid.FieldHigh : z > grid.FieldLow)
                next = up ? Math.Max(z + 1, grid.FieldLow) : Math.Min(z - 1, grid.FieldHigh);
        }
        if (_columns.Count == 0 || !_columns.TryGetValue(BlockAt.Of(x, y, grid.Low), out List<int> levels))
            return next;
        int at = levels.BinarySearch(up ? z + 1 : z - 1);
        if (at < 0)
            at = up ? ~at : ~at - 1;
        if (at < 0 || at >= levels.Count)
            return next;
        return next == 0 ? levels[at] : up ? Math.Min(next, levels[at]) : Math.Max(next, levels[at]);
    }

    /// <summary>The place of the tile with this index.</summary>
    public (int X, int Y, int Z) At(int index)
    {
        if (index >= FirstOfBlocks)
            return _blocks[(index - FirstOfBlocks) / BlockAt.Cells].At(index % BlockAt.Cells);
        (int rest, int x) = Math.DivRem(index, Width);
        (int field, int y) = Math.DivRem(rest, Height);
        return (x + 1, y + 1, _levelOf[field]);
    }

    /// <summary>Where the tile with this index is when all kept tiles stand in one row: the fields', then block after block.</summary>
    public int RowOf(int index) => index < FirstOfBlocks ? index : FieldCells + index - FirstOfBlocks;

    /// <summary>The index of the tile that is at <paramref name="row"/> in that row.</summary>
    public int IndexAt(int row) => row < FieldCells ? row : FirstOfBlocks + row - FieldCells;

    /// <summary>Every tile that is kept with its index, in the order of their row (<see cref="RowOf"/>).</summary>
    public IEnumerable<(int X, int Y, int Z, int Index)> All()
    {
        int index = 0;
        foreach (int z in _levelOf)
            for (int y = 1; y <= Height; y++)
                for (int x = 1; x <= Width; x++)
                    yield return (x, y, z, index++);
        for (int block = 0; block < _blocks.Count; block++)
            for (int cell = 0; cell < BlockAt.Cells; cell++)
                if (TryPlace(block, cell, out int x, out int y, out int z))
                    yield return (x, y, z, FirstOfBlocks + block * BlockAt.Cells + cell);
    }

    /// <summary>Whether any tile of the block is kept.</summary>
    public bool Keeps(BlockAt block) => _numbers.ContainsKey(block) || HasField(block.Z) && block.East >= 1 && block.North >= 1 && block.West <= Width && block.South <= Height;

    /// <summary>The number of a block, or -1 when nobody added it.</summary>
    public int NumberOf(BlockAt block) => _numbers.TryGetValue(block, out int number) ? number : -1;

    /// <summary>Adds a block of open space and returns the index of its first tile; the tables that go by these cells add theirs (<see cref="Cells{T}.AddBlock"/>).</summary>
    public int AddBlock(BlockAt block)
    {
        _numbers.Add(block, _blocks.Count);
        _blocks.Add(block);
        AddToColumn(block);
        return FirstOfBlocks + (_blocks.Count - 1) * BlockAt.Cells;
    }

    private void AddToColumn(BlockAt block)
    {
        if (GridOf(block.Z) is not { } grid)
            return;
        BlockAt column = block with { Z = grid.Low };
        if (!_columns.TryGetValue(column, out List<int> levels))
            _columns.Add(column, levels = new List<int>());
        int at = levels.BinarySearch(block.Z);
        if (at < 0)
            levels.Insert(~at, block.Z);
    }

    /// <summary>
    /// The place of tile number <paramref name="cell"/> of block number <paramref name="block"/>, and whether the block keeps it: the tiles
    /// that a field has (a block across its edge) and those past the grid's bounds are not the block's.
    /// </summary>
    public bool TryPlace(int block, int cell, out int x, out int y, out int z)
    {
        (x, y, z) = _blocks[block].At(cell);
        return IsOpen(x, y, z);
    }
}

/// <summary>A table with something for every tile that a <see cref="MapCells"/> keeps, by its index.</summary>
public sealed class Cells<T>
{
    private T[] _fields;
    private T[][] _blocks = [];
    private int _count;

    /// <summary>A table for the fields' tiles and the blocks of <paramref name="map"/>, every entry <paramref name="fill"/>.</summary>
    public Cells(MapCells map, T fill = default)
    {
        _fields = new T[map.FieldCells];
        if (!EqualityComparer<T>.Default.Equals(fill, default))
            Array.Fill(_fields, fill);
        Follow(map, fill);
    }

    /// <summary>What the table has for the tile with this index (<see cref="MapCells.IndexOf"/>).</summary>
    public T this[int index]
    {
        get => index < MapCells.FirstOfBlocks ? _fields[index] : _blocks[(index - MapCells.FirstOfBlocks) / BlockAt.Cells][index % BlockAt.Cells];
        set
        {
            if (index < MapCells.FirstOfBlocks)
                _fields[index] = value;
            else
                _blocks[(index - MapCells.FirstOfBlocks) / BlockAt.Cells][index % BlockAt.Cells] = value;
        }
    }

    /// <summary>The place of a tile's entry, to change a part of it.</summary>
    public ref T Ref(int index) => ref index < MapCells.FirstOfBlocks ? ref _fields[index] : ref _blocks[(index - MapCells.FirstOfBlocks) / BlockAt.Cells][index % BlockAt.Cells];

    /// <summary>The fields' entries, for a pass over all of them.</summary>
    public T[] Fields => _fields;

    /// <summary>The entries of block number <paramref name="number"/>.</summary>
    public T[] Block(int number) => _blocks[number];

    /// <summary>How many blocks the table has.</summary>
    public int BlockCount => _count;

    /// <summary>How many tiles the table has.</summary>
    public int Count => _fields.Length + _count * BlockAt.Cells;

    /// <summary>Entry number <paramref name="row"/> of all of them in one row (<see cref="MapCells.RowOf"/>).</summary>
    public T InRow(int row) => row < _fields.Length ? _fields[row] : _blocks[(row - _fields.Length) / BlockAt.Cells][(row - _fields.Length) % BlockAt.Cells];

    /// <summary>Takes every entry from a row of them (<see cref="MapCells.RowOf"/>).</summary>
    public void Take(ReadOnlySpan<T> row)
    {
        row[.._fields.Length].CopyTo(_fields);
        for (int i = 0; i < _count; i++)
            row.Slice(_fields.Length + i * BlockAt.Cells, BlockAt.Cells).CopyTo(_blocks[i]);
    }

    /// <summary>Room for the blocks that <paramref name="map"/> has and the table has not yet, every entry <paramref name="fill"/>.</summary>
    public void Follow(MapCells map, T fill = default)
    {
        while (_count < map.Blocks.Count)
            AddBlock(fill);
    }

    /// <summary>Room for the next block, every entry <paramref name="fill"/>.</summary>
    public void AddBlock(T fill = default)
    {
        if (_count == _blocks.Length)
            Array.Resize(ref _blocks, Math.Max(16, _count * 2));
        var cells = new T[BlockAt.Cells];
        if (!EqualityComparer<T>.Default.Equals(fill, default))
            Array.Fill(cells, fill);
        _blocks[_count++] = cells;
    }

    /// <summary>Other entries for the fields' tiles, once the map grew (the blocks keep theirs).</summary>
    public void ReplaceFields(T[] fields) => _fields = fields;
}
