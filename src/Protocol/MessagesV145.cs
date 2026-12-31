using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Protocol version 145 (docs/ai/specs/protocol.md section 149; the codec: Codec.V145.cs): open space.
// - Levels may belong to a grid of open space (TileGrid). It goes on past the 1 to 255 of a level that is stored whole (a field), below zero too, and most of its levels
//   have no field at all. What a tile there is like that nobody built on is said once (MapGrid.Plain).
// - A MapGrid has the tiles of the fields, level by level as ever, and then those of the blocks of 16 x 16 tiles of open space in which some tile is not plain.
// - In the round a block needs no message of its own: the first change of one of its tiles (Delta) adds it, all its other tiles plain. The Deltas are reliable and in order,
//   so a client always has a tile before a body meets what is built there.

/// <summary>Version 145: what the server says about one tile of the map; a replica keeps one for every tile (<see cref="ReplicaWorld.TileAt"/>).</summary>
/// <param name="TypeIndex">Its turf type, an index into <see cref="MapGrid.TurfTypes"/> as extended by the Deltas.</param>
/// <param name="Appearance">Its turf's picture, an index into the public appearance table; 0 for none.</param>
/// <param name="Flags">Its flags (<see cref="CellFlags"/>).</param>
/// <param name="BaseLight">Its base light, an index into <see cref="MapGrid.BaseLights"/>; 0 for none.</param>
/// <param name="Shape">What bodies collide with there, a number in <see cref="MapGrid.Shapes"/>; 0: as <paramref name="Solid"/> and the flags' faces say.</param>
/// <param name="Solid">Whether something fixed blocks it whole (<see cref="MapGrid.SolidBits"/>).</param>
public readonly record struct TileState(int TypeIndex, uint Appearance, ushort Flags, ushort BaseLight, ushort Shape, bool Solid)
{
    /// <summary>
    /// Plain space (<see cref="MapGrid.Plain"/>) as it is on level <paramref name="z"/>: on the lowest level of a grid nobody gets through it to the level below, which is another
    /// grid's or none.
    /// </summary>
    public TileState On(int z, MapCells map) => map.IsLinkedBelow(z) ? this : this with { Shape = 0 };
}

/// <summary>Version 145 of <see cref="MapGrid"/>: open space.</summary>
public sealed partial class MapGrid
{
    private MapCells _cells;

    /// <summary>The grids of open space, from the lowest levels up; none for a map whose levels are all stored whole.</summary>
    public List<TileGrid> Grids { get; } = new();

    /// <summary>The blocks of open space the message has tiles of (<see cref="Cells"/>); none in a growth, whose receiver keeps its own.</summary>
    public List<BlockAt> Blocks { get; } = new();

    /// <summary>What every tile of open space is like that the message does not have (<see cref="TileState.On"/>).</summary>
    public TileState Plain { get; set; }

    /// <summary>Whether level <paramref name="z"/> stands on the one below it: one of open space, or a level the message links (<see cref="LinkedBelowLevels"/>).</summary>
    public bool IsLinkedBelow(int z) => Cells.IsLinkedBelow(z) || LinkedBelowLevels.Contains(z);

    /// <summary>How many levels are stored whole.</summary>
    public int FieldCount => FieldsUpTo(Levels);

    /// <summary>Where each tile of a whole map is among the <see cref="CellCount"/> that the runs and bits cover (<see cref="MapCells.RowOf"/>).</summary>
    public MapCells Cells
    {
        get
        {
            if (_cells != null && (_cells.Width, _cells.Height, _cells.Levels, _cells.Grids.Count, _cells.Blocks.Count) == (Width, Height, Levels, Grids.Count, Blocks.Count))
                return _cells;
            _cells = new MapCells(Width, Height, Levels, Grids);
            foreach (BlockAt block in Blocks)
                _cells.AddBlock(block);
            return _cells;
        }
    }

    // How many of the levels up to this one are stored whole.
    private int FieldsUpTo(int level)
    {
        int fields = level;
        foreach (TileGrid g in Grids)
            if (g.Low <= level)
                fields -= Math.Min(g.High, level) - g.Low + 1 - Math.Max(0, Math.Min(g.FieldHigh, level) - g.FieldLow + 1);
        return fields;
    }
}
