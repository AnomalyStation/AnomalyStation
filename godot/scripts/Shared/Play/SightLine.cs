namespace Anomaly.Client.Shared;

/// <summary>
/// A place for <see cref="SightLine"/>: X and Y in tg's tiles (the tile n covers n - 0.5 to n + 0.5), the height in levels (level z from its floor at
/// z to its ceiling at z + 1), so a tile's side and a level's height are one unit each.
/// </summary>
public readonly record struct SightPoint(double X, double Y, double Level)
{
    /// <summary>The place of a point in world metres.</summary>
    public static SightPoint OfWorld(double east, double up, double south)
        => new(east / TileSpace.TileSize + 0.5, -south / TileSpace.TileSize + 0.5, up / TileSpace.LevelHeight + 1.0);

    public (int X, int Y, int Z) Cell => ((int)Math.Floor(X + 0.5), (int)Math.Floor(Y + 0.5), (int)Math.Floor(Level));

    public double DistanceTo(in SightPoint to)
        => Math.Sqrt((to.X - X) * (to.X - X) + (to.Y - Y) * (to.Y - Y) + (to.Level - Level) * (to.Level - Level));
}

/// <summary>What stops a <see cref="SightLine"/>, as the view draws it.</summary>
public interface ISightCells
{
    /// <summary>Whether the cell stops sight from its floor to its ceiling (a wall, a shut door without glass).</summary>
    bool IsOpaque(int x, int y, int z);

    /// <summary>Whether sight goes through the cell's floor, to or from the level under it (open space, a glass floor).</summary>
    bool FloorOpen(int x, int y, int z);

    /// <summary>Whether sight goes through the top of a cell of the highest level.</summary>
    bool CeilingOpen(int x, int y, int z);

    /// <summary>The highest level the view draws of the stack that level <paramref name="z"/> is in.</summary>
    int TopOf(int z);
}

/// <summary>A straight line of sight from cell to cell, through the levels of a stack.</summary>
public static class SightLine
{
    // How far in front of what was pointed at its point is looked for, in tiles: a point on a wall's face or on a floor is on the border of two cells.
    private const double Skin = 0.03;

    /// <summary>Whether nothing stands between the eye and the point. The cells the two are in stop nothing.</summary>
    public static bool Clear(ISightCells cells, in SightPoint eye, in SightPoint at)
    {
        (int x, int y, int z) = eye.Cell;
        (int toX, int toY, int toZ) = at.Cell;
        int top = cells.TopOf(toZ);
        double wayX = at.X - eye.X, wayY = at.Y - eye.Y, wayZ = at.Level - eye.Level;
        int stepX = Math.Sign(wayX), stepY = Math.Sign(wayY), stepZ = Math.Sign(wayZ);
        double nextX = Border(eye.X + 0.5, wayX), nextY = Border(eye.Y + 0.5, wayY), nextZ = Border(eye.Level, wayZ);
        while (x != toX || y != toY || z != toZ)
        {
            if (Math.Min(nextX, Math.Min(nextY, nextZ)) > 1.0)
                return true; // the line ends on the border of its last cell
            if (nextZ < nextX && nextZ < nextY)
            {
                int floor = Math.Max(z, z + stepZ);
                if (floor <= top ? !cells.FloorOpen(x, y, floor) : floor == top + 1 && !cells.CeilingOpen(x, y, top))
                    return false;
                z += stepZ;
                nextZ += Math.Abs(1.0 / wayZ);
            }
            else if (nextX < nextY)
            {
                x += stepX;
                nextX += Math.Abs(1.0 / wayX);
            }
            else
            {
                y += stepY;
                nextY += Math.Abs(1.0 / wayY);
            }
            if (z <= top && (x != toX || y != toY || z != toZ) && cells.IsOpaque(x, y, z))
                return false;
        }
        return true;
    }

    /// <summary>The place just in front of <paramref name="aim"/> as seen from <paramref name="pointer"/>: out of the wall or the shut door it is on or in, on the pointer's side.</summary>
    public static SightPoint InFrontOf(ISightCells cells, in SightPoint aim, in SightPoint pointer)
    {
        double length = aim.DistanceTo(pointer);
        if (length < 1e-6)
            return aim;
        SightPoint near = Along(aim, pointer, Math.Min(Skin / length, 1.0));
        (int x, int y, int z) = near.Cell;
        if (!cells.IsOpaque(x, y, z))
            return near;
        double leaves = Math.Min(Border(near.X + 0.5, pointer.X - aim.X), Border(near.Y + 0.5, pointer.Y - aim.Y));
        return Along(aim, pointer, Math.Min(leaves + 2.0 * Skin / length, 1.0));
    }

    private static SightPoint Along(in SightPoint from, in SightPoint to, double part)
        => new(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part, from.Level + (to.Level - from.Level) * part);

    // How much of the way is gone when it first leaves the unit it starts in.
    private static double Border(double from, double way)
        => way > 0 ? (Math.Floor(from) + 1.0 - from) / way : way < 0 ? (from - Math.Floor(from)) / -way : double.PositiveInfinity;
}
