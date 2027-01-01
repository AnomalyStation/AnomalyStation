using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>The figures of the static props' atlas: what is stored, of which kind, and what of it the batches still show.</summary>
public sealed class AtlasUseTests
{
    private const double Page = AtlasBuilder.AtlasWidth * (double)AtlasBuilder.PageHeight;

    private static (Raster, int, int, Raster) Picture(uint colour, Raster mask = null) => (Raster.Solid(30, 30, colour), 0, 0, mask);

    [Fact]
    public void WhatWasAddedTogetherIsInUseTogetherUntilItWasNotShownForAWhile()
    {
        var atlas = new AtlasBuilder();
        var use = new AtlasUse(atlas);
        int door = atlas.AddAll(new[] { Picture(0xFF0000FFu), Picture(0x00FF00FFu), Picture(0x0000FFFFu) }, trim: false, AtlasKind.Frame);
        int box = atlas.AddAll(new[] { Picture(0xFFFF00FFu) }, trim: false);
        Assert.Equal(0, use.Count(0).Sum(k => k.Used));

        use.Mark(door + 1, now: 100); // one frame of it shows
        use.Mark(box, now: 350);
        var counts = use.Count(since: 100);
        Assert.Equal((3, 3), (counts[(int)AtlasKind.Frame].Stored, counts[(int)AtlasKind.Frame].Used));
        Assert.Equal((1, 1), (counts[(int)AtlasKind.Flat].Stored, counts[(int)AtlasKind.Flat].Used));
        Assert.Equal(3 * 32 * 32 / Page, counts[(int)AtlasKind.Frame].Pages, 9);

        counts = use.Count(since: 101);
        Assert.Equal((3, 0), (counts[(int)AtlasKind.Frame].Stored, counts[(int)AtlasKind.Frame].Used));
        Assert.Equal(1, counts[(int)AtlasKind.Flat].Used);
    }

    [Fact]
    public void APictureTwoThingsShareIsOneAndInUseWhileEitherShowsIt()
    {
        var atlas = new AtlasBuilder();
        var use = new AtlasUse(atlas);
        Raster glow = Raster.Solid(30, 30, 0xFFFFFFFFu);
        atlas.AddAll(new[] { Picture(0xFF0000FFu, glow) }, trim: false);
        int other = atlas.AddAll(new[] { Picture(0xFF0000FFu, glow) }, trim: false);
        int texture = atlas.AddAll(new[] { Picture(0x123456FFu) }, trim: false, AtlasKind.Model);
        atlas.AddAll(new[] { Picture(0x654321FFu) }, trim: false, AtlasKind.ModelColored);
        use.Mark(other, now: 10);
        use.Mark(texture, now: 10);
        use.Mark(-1, now: 10); // an instance without a picture

        var counts = use.Count(since: 0);
        Assert.Equal((1, 1), (counts[(int)AtlasKind.Flat].Stored, counts[(int)AtlasKind.Flat].Used));
        Assert.Equal((1, 1), (counts[(int)AtlasKind.Glow].Stored, counts[(int)AtlasKind.Glow].Used));
        Assert.Equal((1, 1), (counts[(int)AtlasKind.Model].Stored, counts[(int)AtlasKind.Model].Used));
        Assert.Equal((1, 0), (counts[(int)AtlasKind.ModelColored].Stored, counts[(int)AtlasKind.ModelColored].Used));

        (string whole, string kinds) = use.Lines(now: 10, maxPages: 16);
        Assert.Contains("1 of 16 pages", whole);
        Assert.Contains("pictures 4 (ids 4)", whole);
        Assert.Contains("used in the last 5 min 3", whole);
        Assert.Contains("colored copies 0/1", kinds);
    }

    [Fact]
    public void AnEmptyPictureIsNoneOfThem()
    {
        var atlas = new AtlasBuilder();
        var use = new AtlasUse(atlas);
        int empty = atlas.Add(new Raster(32, 32), 0, 0);
        use.Mark(empty, now: 1);
        Assert.All(use.Count(since: 0), k => Assert.Equal((0, 0), (k.Stored, k.Used)));
    }
}
