namespace Anomaly.Client.Shared.Light;

// Engine-free. D325: tg lights each level of a multi-z stack on its own grid, so a room two levels high (open space over its floor) has a
// dark upper half on the grid, and the lamps' bounce (the grid's share of the light, LightLayer's fill) steps at the line between the
// levels. Where a level's open space continues the room below, its corners and the ones under them take the brighter of the two, so
// the room's light is one from its floor to its top, whichever level its lamps hang on.

/// <summary>The light grid of a multi-z stack, shared through open space by the levels of a tall room.</summary>
public static class TallRoomLight
{
    /// <summary>Fills <paramref name="mask"/> (a byte per tile, texel (x, y) is tile (x, y)) with 1 where the cell of level <paramref name="z"/> <see cref="ILightCells.OpensBelow"/>, 0 elsewhere.</summary>
    public static void FillMask(byte[] mask, ILightCells cells, int z)
    {
        int w = cells.MaxX + 1;
        Array.Clear(mask);
        for (int y = 1; y <= cells.MaxY; y++)
            for (int x = 1; x <= cells.MaxX; x++)
                if (cells.OpensBelow(x, y, z))
                    mask[y * w + x] = 1;
    }

    /// <summary>The corners (their texels' indices in a level <paramref name="width"/> texels a row and <paramref name="height"/> rows) that touch a tile of <paramref name="mask"/>.</summary>
    public static int[] Corners(byte[] mask, int width, int height)
    {
        var corners = new List<int>();
        for (int j = 0; j < height; j++)
            for (int c = 0; c < width; c++)
                if (Touches(mask, width, height, c, j))
                    corners.Add(j * width + c);
        return corners.ToArray();
    }

    /// <summary>
    /// Raises the <paramref name="corners"/> of a level's RGBA16F grid <paramref name="texels"/> to the same corners of the level under or over it
    /// (<paramref name="other"/>), colour by colour. Done from the bottom up and then from the top down, a room three levels high has the light of
    /// its brightest level on every one (<see cref="StackLight"/>). A lamp hung high in a tall room is on the upper level's grid alone, and carried
    /// only upward the light left the floor's level darker than the one above, with a step at the line between them.
    /// </summary>
    public static void Carry(byte[] texels, byte[] other, int[] corners)
    {
        foreach (int corner in corners)
        {
            for (int k = corner * 8, end = k + 6; k < end; k += 2) // R, G and B; a light is never negative, and non-negative halfs order as their bits do
            {
                if ((other[k] | other[k + 1] << 8) > (texels[k] | texels[k + 1] << 8))
                {
                    texels[k] = other[k];
                    texels[k + 1] = other[k + 1];
                }
            }
        }
    }

    // Corner (c, j) is the south-west corner of tile (c + 1, j + 1): it touches tiles (c, j), (c + 1, j), (c, j + 1) and (c + 1, j + 1).
    private static bool Touches(byte[] mask, int width, int height, int c, int j)
    {
        for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
                if (c + dx < width && j + dy < height && mask[(j + dy) * width + c + dx] != 0)
                    return true;
        return false;
    }
}
