namespace Anomaly.Client.Shared.Light;

// Engine-free. D325: tg lights each level of a multi-z stack on its own grid, so a room two levels high (open space over its floor) has a
// dark upper half on the grid, and the lamps' bounce (the grid's share of the light, LightLayer's fill) steps at the line between the
// levels. Where a level's open space continues the room below, its corners and the ones under them take the brighter of the two, so
// the room's light is one from its floor to its top, whichever level its lamps hang on.

/// <summary>The light grid of a multi-z stack, carried up through open space into the upper levels of a tall room.</summary>
public static class TallRoomLight
{
    /// <summary>
    /// Fills <paramref name="mask"/> (a byte per tile and level, laid out as the stacked grid: block i is level <paramref name="low"/> + i, texel
    /// (x, y) of a block is tile (x, y)) with 1 where the cell <see cref="ILightCells.OpensBelow"/>, 0 elsewhere.
    /// </summary>
    public static void FillMask(byte[] mask, ILightCells cells, int low, int levels)
    {
        int w = cells.MaxX + 1, h = cells.MaxY + 1;
        Array.Clear(mask);
        for (int i = 1; i < levels; i++)
            for (int y = 1; y <= cells.MaxY; y++)
                for (int x = 1; x <= cells.MaxX; x++)
                    if (cells.OpensBelow(x, y, low + i))
                        mask[(i * h + y) * w + x] = 1;
    }

    /// <summary>
    /// Makes each corner of the stacked RGBA16F grid <paramref name="texels"/> (<paramref name="width"/> texels a row, <paramref name="height"/>
    /// rows a level, <paramref name="levels"/> levels, lowest first) that touches a tile of <paramref name="mask"/>, and the corner under it,
    /// the brighter of the two, colour by colour: first from the bottom up, then from the top down, so a room three levels high has the
    /// light of its brightest level on every one. A lamp hung high in a tall room is on the upper level's grid alone, and carried only
    /// upward the light left the floor's level darker than the one above, with a step at the line between them.
    /// </summary>
    public static void Share(byte[] texels, byte[] mask, int width, int height, int levels)
    {
        for (int i = 1; i < levels; i++)
            Carry(texels, mask, width, height, i, up: true);
        for (int i = levels - 1; i >= 1; i--)
            Carry(texels, mask, width, height, i, up: false);
    }

    // Level i and the one under it: where level i's corners touch its open space, the darker of each pair takes the other's light (the
    // upper one's, going up; the lower one's, coming down).
    private static void Carry(byte[] texels, byte[] mask, int width, int height, int i, bool up)
    {
        int level = width * height;
        for (int j = 0; j < height; j++)
            for (int c = 0; c < width; c++)
            {
                if (!Touches(mask, i * level, width, height, c, j))
                    continue;
                int upper = (i * level + j * width + c) * 8, lower = upper - level * 8;
                (int from, int to) = up ? (lower, upper) : (upper, lower);
                for (int k = 0; k < 6; k += 2) // R, G and B; a light is never negative, and non-negative halfs order as their bits do
                {
                    if ((texels[from + k] | texels[from + k + 1] << 8) > (texels[to + k] | texels[to + k + 1] << 8))
                    {
                        texels[to + k] = texels[from + k];
                        texels[to + k + 1] = texels[from + k + 1];
                    }
                }
            }
    }

    // Corner (c, j) is the south-west corner of tile (c + 1, j + 1): it touches tiles (c, j), (c + 1, j), (c, j + 1) and (c + 1, j + 1).
    private static bool Touches(byte[] mask, int block, int width, int height, int c, int j)
    {
        for (int dy = 0; dy <= 1; dy++)
            for (int dx = 0; dx <= 1; dx++)
                if (c + dx < width && j + dy < height && mask[block + (j + dy) * width + c + dx] != 0)
                    return true;
        return false;
    }
}
