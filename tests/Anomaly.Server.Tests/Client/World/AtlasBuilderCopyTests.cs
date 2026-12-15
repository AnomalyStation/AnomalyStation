using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>The atlas copies a picture a row at a time (performance.md P3): the same pixels as the pixel by pixel copy it replaced.</summary>
public sealed class AtlasBuilderCopyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARowCopyLaysThePixelsAndTheBorderAsThePixelByPixelCopy(bool trim)
    {
        var random = new Random(7);
        var image = new Raster(37, 23);
        random.NextBytes(image.Pixels);
        for (int i = 3; i < image.Pixels.Length; i += 4)
            if (i / 4 % 37 < 3 || i / 4 / 37 > 19)
                image.Pixels[i] = 0; // clear columns and rows for the trim to cut
        var atlas = new AtlasBuilder();
        atlas.Add(Raster.Solid(5, 5, 0xFF0000FFu), 0, 0, trim: false); // something before it, so it is not at the corner
        int id = atlas.Add(image, 0, 0, trim);

        AtlasEntry entry = atlas.Entries[id];
        int tx = 0, ty = 0, tw = image.Width, th = image.Height;
        if (trim)
            AtlasBuilder.TrimBounds(image, out tx, out ty, out tw, out th);
        Assert.Equal((tw, th), (entry.Width, entry.Height));
        // the replaced copy: each pixel of the rectangle and its one pixel border from the nearest edge pixel, the border's alpha 0
        for (int y = -1; y <= th; y++)
        {
            int sy = Math.Clamp(ty + y, ty, ty + th - 1);
            for (int x = -1; x <= tw; x++)
            {
                int sx = Math.Clamp(tx + x, tx, tx + tw - 1);
                uint want = image.Get(sx, sy);
                if (x < 0 || y < 0 || x >= tw || y >= th)
                    want &= 0xFFFFFF00u;
                Assert.Equal(want, atlas.Get(entry.X + x, entry.Y + y));
            }
        }
    }

    [Fact]
    public void AnEmissionMaskIsStoredCutAsItsPictureTakesNoIdAndIsTheThirdMetric()
    {
        var image = new Raster(32, 32);
        var mask = new Raster(32, 32);
        for (int x = 10; x < 20; x++)
            for (int y = 4; y < 8; y++)
            {
                image.Set(x, y, 0x808080FFu);
                mask.Set(x, y, x == 12 ? 0xFF0000FFu : 0x000000FFu);
            }
        var atlas = new AtlasBuilder();
        int lit = atlas.Add(image, 0, 0, trim: true, mask);
        int plain = atlas.Add(image, 0, 0, trim: true);

        Assert.Equal(lit + 1, plain); // a direction frame after it keeps the next id
        AtlasEntry entry = atlas.Entries[lit];
        Assert.Equal((10, 4), (entry.Width, entry.Height));
        (int mx, int my) = atlas.MaskOf(lit).Value;
        Assert.Equal(0xFF0000FFu, atlas.Get(mx + 2, my)); // the picture's column 12 is the trimmed rectangle's third
        Assert.Equal(0x000000FFu, atlas.Get(mx + 3, my + 3));
        Assert.Null(atlas.MaskOf(plain));
        float[] metrics = atlas.Metrics();
        int o = lit * AtlasBuilder.MetricTexels * 4;
        Assert.Equal(new float[] { mx, my, 10, 4 }, metrics[(o + 8)..(o + 12)]);
        Assert.Equal(new float[] { 0, 0, 0, 0 }, metrics[(plain * AtlasBuilder.MetricTexels * 4 + 8)..(plain * AtlasBuilder.MetricTexels * 4 + 12)]);
    }
}
