using System.Buffers.Binary;

namespace Anomaly.Client.Shared;

/// <summary>
/// A pixel font drawn in a scaled window: its font pixel has to be a whole number of screen pixels, or its strokes blur, drop out or double. The engine
/// rasterizes a font at a whole number of screen pixels and stretches the letters to the size asked for, so a font size times the window's scale has to
/// be whole: the window's scale snaps to such a fraction (<see cref="Snap"/>, at most a few percent off), and the window's copy of the font file gets
/// the em at which that size is exactly 16 screen pixels (<see cref="Fit"/>).
/// </summary>
public static class PixelFontGrid
{
    /// <summary>The least size on the screen: one font pixel per screen pixel is Grand9K's map size, too small to read.</summary>
    public const int LeastPixels = 16;

    /// <summary>
    /// How far the whole canvas is moved, screen pixels: at such a scale a letter often starts at exactly half a pixel, where rounding noise picks which of
    /// its pixels show; a hair to the side none does.
    /// </summary>
    public const float CanvasShift = 1f / 128f;

    // the whole font sizes about 16 screen pixels large at a scale, the nearest first
    private static int[] Steps(float scale)
    {
        int near = Math.Max(1, (int)MathF.Round(LeastPixels / scale));
        return near == 1 ? new[] { 1, 2 } : new[] { near, near - 1, near + 1 };
    }

    /// <summary>The scale nearest to <paramref name="scale"/>, no larger than <paramref name="limit"/>, at which a pixel font is drawn pixel for pixel.</summary>
    public static float Snap(float scale, float limit = float.MaxValue)
    {
        float best = 0f;
        foreach (int step in Steps(scale))
        {
            float whole = MathF.Round(scale * step);
            if (whole / step > limit)
                whole--;
            if (whole >= 1f && (best == 0f || MathF.Abs(whole / step - scale) < MathF.Abs(best - scale) - 1e-5f))
                best = whole / step;
        }
        return best > 0f ? best : scale;
    }

    // the font size that is 16 screen pixels at a snapped scale in a fitted file, and the size the engine rasterizes it at
    private static (int Step, int Raster) StepOf(float scale)
    {
        int best = 0;
        float off = float.MaxValue;
        int near = Steps(scale)[0];
        foreach (int step in new[] { near, near - 1, near + 1, near - 2, near + 2 }) // (snapping moves the scale: its step can be one past those Snap tried)
        {
            if (step < 1)
                continue;
            float by = MathF.Abs(scale * step - MathF.Round(scale * step));
            if (by < off - 1e-3f)
                (best, off) = (step, by);
        }
        return (best, Math.Max(1, (int)MathF.Round(scale * best)));
    }

    /// <summary>
    /// The font size nearest in proportion to <paramref name="pixels"/> whose font pixels are whole screen pixels at the snapped <paramref name="scale"/>,
    /// at least <see cref="LeastPixels"/> on the screen. <paramref name="grid"/>: the em in font pixels (Grand9K 8, Pixellari 16).
    /// </summary>
    public static int Size(int pixels, int grid, float scale)
    {
        (int step, int raster) = StepOf(scale);
        int unit = LeastPixels;
        if (grid == 8 && step % 2 == 0 && raster % 2 == 0) // sizes of 8 screen pixels are whole too
            (unit, step) = (8, step / 2);
        float asked = pixels * scale / unit;
        int units = Math.Max(1, (int)asked);
        if (asked * asked > units * (units + 1))
            units++;
        return Math.Max(units, LeastPixels / unit) * step;
    }

    /// <summary>
    /// The font file for a window drawn at the snapped <paramref name="scale"/>, for half-pixel glyph positioning. Its em (the head table's unitsPerEm) is
    /// changed, and its letters start a sixteenth of a pixel to the left (the hmtx table's side bearings): that positioning keeps the letters' widths exact
    /// (without it the engine rounds them before scaling, and the gaps come out uneven) but may draw a letter half a pixel to the right, and from a little
    /// left of the pixel's edge both ways cover the same pixels.
    /// </summary>
    public static byte[] Fit(byte[] file, float scale)
    {
        byte[] fitted = (byte[])file.Clone();
        int head = Table(file, "head"u8) + 18, metrics = Table(file, "hmtx"u8);
        int em = Word(file, head), glyphs = Word(file, Table(file, "maxp"u8) + 4), full = Word(file, Table(file, "hhea"u8) + 34);
        BinaryPrimitives.WriteUInt16BigEndian(fitted.AsSpan(head), (ushort)Math.Clamp(em * StepOf(scale).Raster / LeastPixels, 16, 16384)); // the format's range
        for (int glyph = 0; glyph < glyphs; glyph++)
        {
            // the first glyphs have a width and a bearing, the rest a bearing alone
            int bearing = metrics + (glyph < full ? glyph * 4 + 2 : full * 4 + (glyph - full) * 2);
            BinaryPrimitives.WriteInt16BigEndian(fitted.AsSpan(bearing), (short)(BinaryPrimitives.ReadInt16BigEndian(file.AsSpan(bearing)) - em / LeastPixels / 16));
        }
        return fitted;
    }

    private static int Word(byte[] file, int at) => BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(at));

    private static int Table(byte[] file, ReadOnlySpan<byte> name)
    {
        for (int i = 0, tables = Word(file, 4); i < tables; i++)
            if (file.AsSpan(12 + 16 * i, 4).SequenceEqual(name))
                return (int)BinaryPrimitives.ReadUInt32BigEndian(file.AsSpan(12 + 16 * i + 8));
        throw new System.IO.InvalidDataException($"The font has no {System.Text.Encoding.ASCII.GetString(name)} table.");
    }
}
