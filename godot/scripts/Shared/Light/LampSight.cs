namespace Anomaly.Client.Shared.Light;

/// <summary>
/// Which lamps somebody outside sees anything of. A lamp of a closed room lights nothing they see, and yet its shadows cost as much as if they stood in the room; under the
/// station every lamp near them is of that kind.
/// </summary>
public static class LampSight
{
    /// <summary>Lamps nearer than so many tiles are to be drawn whatever is in between: close by one sees through a gap that the few lines tried here miss.</summary>
    public const float Near = 6f;

    // how many tiles of a lamp's light are looked at each way
    private const int Spread = 6;

    private static readonly (int X, int Y)[] Ways = [(0, 1), (1, 1), (1, 0), (1, -1), (0, -1), (-1, -1), (-1, 0), (-1, 1)];

    /// <summary>
    /// Whether the eye has a free line to the lamp's tile or to one of the tiles it lights. Of those the last one and the one halfway are tried in each of eight directions, and
    /// the last one up and down. The eye's place is in tiles and levels, whole numbers being the middle of a tile.
    /// </summary>
    public static bool Shows(ILightCells cells, float eyeX, float eyeY, float eyeZ, int x, int y, int z, float range)
    {
        if (Sees(cells, x, y, z, eyeX, eyeY, eyeZ))
            return true;
        int spread = Math.Clamp((int)range, 1, Spread);
        foreach ((int dx, int dy) in Ways)
        {
            int last = 0;
            while (last < spread && !cells.IsOpaque(x + dx * (last + 1), y + dy * (last + 1), z))
                last++;
            if (last > 0 && Sees(cells, x + dx * last, y + dy * last, z, eyeX, eyeY, eyeZ))
                return true;
            if (last > 2 && Sees(cells, x + dx * (last / 2), y + dy * (last / 2), z, eyeX, eyeY, eyeZ))
                return true;
        }
        int low = z, high = z;
        while (low > z - spread && cells.ShowsBelow(x, y, low) && !cells.IsOpaque(x, y, low - 1))
            low--;
        while (high < z + spread && cells.ShowsBelow(x, y, high + 1) && !cells.IsOpaque(x, y, high + 1))
            high++;
        return low < z && Sees(cells, x, y, low, eyeX, eyeY, eyeZ) || high > z && Sees(cells, x, y, high, eyeX, eyeY, eyeZ);
    }

    // From the tile to the eye, one tile or level after the other: a closed room ends the line after a few.
    private static bool Sees(ILightCells cells, int x, int y, int z, float eyeX, float eyeY, float eyeZ)
    {
        float dx = eyeX - x, dy = eyeY - y, dz = eyeZ - z;
        (int east, int north, int up) = (Math.Sign(dx), Math.Sign(dy), Math.Sign(dz));
        (float stepX, float stepY, float stepZ) = (1f / Math.Abs(dx), 1f / Math.Abs(dy), 1f / Math.Abs(dz)); // (endless along a way it does not go)
        (float nextX, float nextY, float nextZ) = (stepX / 2, stepY / 2, stepZ / 2);
        while (Math.Min(nextX, Math.Min(nextY, nextZ)) < 1f)
        {
            if (nextZ <= nextX && nextZ <= nextY)
            {
                if (!cells.ShowsBelow(x, y, up > 0 ? z + 1 : z))
                    return false;
                z += up;
                nextZ += stepZ;
            }
            else if (nextX <= nextY)
            {
                x += east;
                nextX += stepX;
            }
            else
            {
                y += north;
                nextY += stepY;
            }
            if (cells.IsOpaque(x, y, z))
                return false;
        }
        return true;
    }
}
