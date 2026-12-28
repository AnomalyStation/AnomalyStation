using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 127 (docs/ai/specs/protocol.md section 131): the boxes bodies collide with, so that the client predicts its own body against what the server's body meets.
// A station's tiles look alike, so a MapGrid has a table of them (WalkTile), append-only for the run, and every cell's number in it; a Delta adds to the table and
// changes cells. The own parameters carry tg's pass flags of the mob (MotionParams.Passes, Codec.V2.cs) in place of version 124's bit, and the cell flags for flaps
// (version 73) and blobs (version 124) are gone: the boxes say it.

/// <summary>
/// What is in the way of bodies on a cell changed (a door, a crate): its number in the table of shapes, 0 for a cell that is as its solid bit and its faces say. Version 131: or it
/// will change <paramref name="In"/> ticks after the Delta's, as far as the server knows (a door that begins to open): the change itself comes with that tick's Delta all the same.
/// </summary>
public readonly record struct CellShapeChange(int X, int Y, int Z, ushort Shape, byte In = 0);

/// <summary>Version 127 of <see cref="MapGrid"/>: the cells' shapes.</summary>
public sealed partial class MapGrid
{
    /// <summary>The table of shapes (number 1 is the first), append-only for the run (<see cref="Delta.NewShapes"/>).</summary>
    public List<WalkTile> Shapes { get; } = new();

    /// <summary>Every cell's number in <see cref="Shapes"/>, as runs over the cells in the order of <see cref="Runs"/>; 0: as its solid bit and its faces say (<see cref="WalkTile.Of"/>).</summary>
    public List<TurfRun> ShapeRuns { get; } = new();

    /// <summary>The runs of numbers expanded, one per cell (an empty list of runs is all zero). Throws <see cref="InvalidOperationException"/> when they do not fit.</summary>
    public ushort[] ExpandShapes()
    {
        var cells = new ushort[SentCellCount];
        Expand(ShapeRuns, cells.Length, ushort.MaxValue, (start, count, value) => Array.Fill(cells, (ushort)value, start, count), "shape");
        return cells;
    }
}

/// <summary>Version 127 of <see cref="Delta"/>: the shapes of the tick.</summary>
public sealed partial class Delta
{
    /// <summary>Body: the number of <c>NewShapes[0]</c> (the table's length before this Delta, plus one).</summary>
    public uint FirstNewShape { get; set; }

    /// <summary>Body: the shapes this tick added to the table, in order.</summary>
    public List<WalkTile> NewShapes { get; } = new();

    /// <summary>Body: cells whose shape changed this tick.</summary>
    public List<CellShapeChange> CellShapeChanged { get; } = new();
}
