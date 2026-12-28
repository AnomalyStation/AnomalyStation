using System.Linq;
using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 127 (MessagesV127.cs): the boxes the own body collides with, by cell; and what the client takes a cell for by its own guess until the server has answered.

public sealed partial class ReplicaWorld
{
    private readonly List<WalkTile> _shapes = new();
    private ushort[] _shapeCells;

    /// <summary>The table of shapes so far (number 1 is element 0).</summary>
    public IReadOnlyList<WalkTile> Shapes => _shapes;

    /// <summary>The height of a level in subunits, as the server's (<see cref="MotionMath.LevelHeight"/>).</summary>
    public int LevelHeight => MotionMath.LevelHeight(_map?.WallHeightMillimetres ?? MapGrid.MinWallHeightMillimetres);

    /// <summary>What is in the way of bodies on the cell: a guess that holds for <see cref="GuessFrame"/>, else the server's word; outside the map a wall.</summary>
    public WalkTile ShapeAt(int x, int y, int z)
    {
        if (!InMap(x, y, z))
            return WalkTile.Wall;
        int cell = CellIndex(x, y, z);
        if (GuessAt(cell) is { } guess)
            return guess.Shape;
        if (_coming.Count > 0 && _coming.TryGetValue(cell, out (WalkTile Shape, long Tick) coming) && TickOfFrame(GuessFrame) >= coming.Tick)
            return coming.Shape;
        return _shapeCells != null && _shapeCells[cell] > 0 ? _shapes[_shapeCells[cell] - 1] : WalkTile.Of(IsSolidServer(x, y, z), FacesOf(x, y, z));
    }

    private void TakeShapes(MapGrid grid)
    {
        _shapeCells = ShapesOf(grid, grid.CellCount);
        _shapes.Clear();
        _shapes.AddRange(grid.Shapes);
    }

    private static ushort[] ShapesOf(MapGrid grid, int cells)
    {
        if (grid.Shapes.Count > Limits.MaxShapeEntries)
            throw Bad("a map's table of shapes over " + Limits.MaxShapeEntries + " entries");
        ushort[] numbers;
        try
        {
            numbers = grid.ShapeRuns.Count == 0 ? new ushort[cells] : grid.ExpandShapes();
        }
        catch (InvalidOperationException e)
        {
            throw Bad(e.Message);
        }
        foreach (ushort number in numbers)
            if (number > grid.Shapes.Count)
                throw Bad("a map cell's shape outside the table");
        return numbers;
    }

    private void ApplyShapeChanges(Delta delta)
    {
        if (delta.NewShapes.Count > 0)
        {
            if (delta.FirstNewShape != _shapes.Count + 1)
                throw Bad("a Delta adds shapes from number " + delta.FirstNewShape + " to a table of " + _shapes.Count);
            if (_shapes.Count + delta.NewShapes.Count > Limits.MaxShapeEntries)
                throw Bad("a Delta grows the table of shapes past " + Limits.MaxShapeEntries);
            _shapes.AddRange(delta.NewShapes);
        }
        foreach (CellShapeChange c in delta.CellShapeChanged)
        {
            CheckCell(c.X, c.Y, c.Z);
            if (c.Shape > _shapes.Count || c is { In: > 0, Shape: 0 })
                throw Bad("a cell's shape is one the table does not have");
            if (c.In == 0)
            {
                _shapeCells[CellIndex(c.X, c.Y, c.Z)] = c.Shape;
                continue;
            }
            _coming[CellIndex(c.X, c.Y, c.Z)] = (_shapes[c.Shape - 1], delta.Tick + c.In);
            ClearPassable(c.X, c.Y, c.Z); // the server knows better than a guess when a door opens
        }
        if (_coming.Count > 0)
            foreach (int cell in _coming.Where(c => c.Value.Tick <= delta.Tick).Select(c => c.Key).ToArray())
                _coming.Remove(cell);
    }

    // What the server says cells will be, and from which tick on: until the Delta of that tick, which has what they are.
    private readonly Dictionary<int, (WalkTile Shape, long Tick)> _coming = new();

    // ---- guesses ----

    // What the client takes a cell for from a frame on: a door it opens, a crate it pushes away or onto it.
    private readonly record struct CellGuess(uint From, WalkTile Shape, bool Solid);

    private readonly Dictionary<int, List<CellGuess>> _cellGuess = new();

    private void GuessCell(int x, int y, int z, in CellGuess guess)
    {
        int cell = CellIndex(x, y, z);
        if (!_cellGuess.TryGetValue(cell, out List<CellGuess> guesses))
            _cellGuess.Add(cell, guesses = new List<CellGuess>());
        guesses.Add(guess);
    }

    private void DropCellGuesses(int x, int y, int z, Predicate<CellGuess> which)
    {
        int cell = CellIndex(x, y, z);
        if (_cellGuess.TryGetValue(cell, out List<CellGuess> guesses) && guesses.RemoveAll(which) > 0 && guesses.Count == 0)
            _cellGuess.Remove(cell);
    }

    // The newest guess that holds at GuessFrame: a cell that a pushed thing left and then came back onto is what the later push made it.
    private CellGuess? GuessAt(int cell)
    {
        CellGuess? newest = null;
        if (_cellGuess.Count > 0 && _cellGuess.TryGetValue(cell, out List<CellGuess> guesses))
            foreach (CellGuess guess in guesses)
                if (GuessFrame >= guess.From && (newest == null || guess.From >= newest.Value.From))
                    newest = guess;
        return newest;
    }
}
