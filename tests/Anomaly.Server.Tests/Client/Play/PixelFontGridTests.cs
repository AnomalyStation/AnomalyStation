using System.Buffers.Binary;
using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

public class PixelFontGridTests
{
    private const int Head = 100, Hhea = 160, Maxp = 200, Hmtx = 210;

    // the tables the fit reads: three glyphs, two of them with a width of their own (700), every bearing 30
    private static byte[] FontFile(ushort em)
    {
        var file = new byte[Hmtx + 10];
        void Word(int at, int value) => BinaryPrimitives.WriteUInt16BigEndian(file.AsSpan(at), (ushort)value);
        string[] names = { "head", "hhea", "hmtx", "maxp" };
        int[] offsets = { Head, Hhea, Hmtx, Maxp };
        Word(4, names.Length);
        for (int i = 0; i < names.Length; i++)
        {
            System.Text.Encoding.ASCII.GetBytes(names[i]).CopyTo(file, 12 + 16 * i);
            Word(12 + 16 * i + 10, offsets[i]);
        }
        Word(Head + 18, em);
        Word(Hhea + 34, 2);
        Word(Maxp + 4, 3);
        foreach (int at in new[] { 0, 4 })
            Word(Hmtx + at, 700);
        foreach (int at in new[] { 2, 6, 8 })
            Word(Hmtx + at, 30);
        return file;
    }

    [Fact]
    public void TheFitMovesEveryLetterASixteenthOfAPixelLeftAndKeepsTheWidths()
    {
        byte[] fitted = PixelFontGrid.Fit(FontFile(1024), 1.25f);
        int Word(int at) => BinaryPrimitives.ReadInt16BigEndian(fitted.AsSpan(Hmtx + at));
        Assert.Equal((700, 26, 700, 26, 26), (Word(0), Word(2), Word(4), Word(6), Word(8)));
    }

    [Theory]
    [InlineData(8, 2048)]
    [InlineData(16, 1024)]
    public void AFontPixelIsAWholeNumberOfScreenPixelsAtEveryScale(int grid, ushort em)
    {
        byte[] file = FontFile(em);
        for (int percent = 50; percent <= 400; percent++)
        {
            float wanted = percent / 100f, scale = PixelFontGrid.Snap(wanted);
            Assert.InRange(scale, wanted * 0.969f, wanted * 1.031f);
            Assert.True(PixelFontGrid.Snap(wanted, wanted) <= wanted, $"{wanted}");
            ushort fitted = BinaryPrimitives.ReadUInt16BigEndian(PixelFontGrid.Fit(file, scale).AsSpan(Head + 18));
            foreach (int asked in new[] { 7, 12, 14, 20, 32 })
            {
                float raster = PixelFontGrid.Size(asked, grid, scale) * scale;
                Assert.True(MathF.Abs(raster - MathF.Round(raster)) < 0.001f, $"{asked} px at {scale}: the engine would stretch {raster}");
                float fontPixel = MathF.Round(raster) / fitted * (em / (float)grid);
                Assert.True(fontPixel >= 1f && MathF.Abs(fontPixel - MathF.Round(fontPixel)) < 0.001f, $"{asked} px at {scale}: {fontPixel}");
                Assert.True(fontPixel * grid >= PixelFontGrid.LeastPixels - 0.01f);
            }
        }
        Assert.Equal(em, BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(Head + 18))); // the shared file stays as it was
    }
}
