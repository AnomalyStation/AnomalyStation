using System.IO;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// The static props' atlas never empties, and in a long round its pages are used up: it then says so and keeps what it has. Equal pictures share a place.
/// </summary>
public sealed class AtlasBuilderFullTests
{
    private const int Side = 254; // with its border an eighth of the atlas's width: 64 fill a page

    private static Raster Square(int colour) => Raster.Solid(Side, Side, ((uint)(colour + 1) << 8) | 0xFF);

    private static AtlasBuilder Filled(int pictures)
    {
        var atlas = new AtlasBuilder(maxPages: 1);
        for (int i = 0; i < pictures; i++)
            Assert.Equal(i, atlas.Add(Square(i), 0, 0, trim: false));
        return atlas;
    }

    [Fact]
    public void AFullAtlasRefusesANewPictureAndKeepsTheOnesItHas()
    {
        AtlasBuilder atlas = Filled(64);
        int version = atlas.Version;
        AtlasEntry[] before = atlas.Entries.ToArray();
        for (int again = 0; again < 3; again++)
            Assert.Equal(-1, atlas.Add(Square(64), 0, 0, trim: false));

        Assert.Single(atlas.Pages);
        Assert.Equal(version, atlas.Version); // nothing to upload
        Assert.Equal(before, atlas.Entries);
        for (int i = 0; i < before.Length; i++)
        {
            uint colour = Square(i).Get(0, 0);
            Assert.Equal(colour, atlas.Get(before[i].X, before[i].Y));
            Assert.Equal(colour, atlas.Get(before[i].X + Side - 1, before[i].Y + Side - 1));
        }
    }

    [Fact]
    public void ADoorsNewFramesAreRefusedTogetherAndItsOldPictureIsStillThere()
    {
        AtlasBuilder atlas = Filled(62);
        int closed = 0, pictures = atlas.Entries.Count;
        (Raster, int, int, Raster)[] opening = Enumerable.Range(62, 4).Select(i => (Square(i), 0, 0, (Raster)null)).ToArray();

        // two of the four frames would fit: an animation's ids follow each other, so none is given
        Assert.Equal(-1, atlas.AddAll(opening, trim: false));
        Assert.Equal(pictures, atlas.Entries.Count);
        Assert.True(StaticPropRule.TakesOldLookBack(drawn: true, noRoom: true, waits: false));

        // shut again, it asks for the picture it had: that takes no room, in a full atlas too
        int shut = atlas.Add(Square(closed), 0, 0, trim: false);
        Assert.Equal(pictures, shut);
        Assert.Equal((atlas.Entries[closed].X, atlas.Entries[closed].Y), (atlas.Entries[shut].X, atlas.Entries[shut].Y));
        Assert.Equal(-1, atlas.AddAll(opening, trim: false)); // and asked for again, the frames are refused again
    }

    [Fact]
    public void AThingThatArrivesWithoutRoomForItsPictureTakesNothingFromTheOthers()
    {
        AtlasBuilder atlas = Filled(63);
        int pictures = atlas.Entries.Count;
        // the last place takes its picture but not its emission mask: neither is given
        Assert.Equal(-1, atlas.Add(Square(63), 0, 0, trim: false, mask: Square(64)));
        Assert.Equal(pictures, atlas.Entries.Count);
        Assert.False(StaticPropRule.TakesOldLookBack(drawn: false, noRoom: true, waits: false)); // it had no look to keep
        Assert.False(StaticPropRule.TakesOldLookBack(drawn: true, noRoom: false, waits: false));
        // the next thing, whose picture is there, is drawn
        Assert.Equal(pictures, atlas.Add(Square(5), 0, 0, trim: false));
    }

    [Fact]
    public void ARefusedLargePictureLeavesTheRoomForSmallOnes()
    {
        var atlas = new AtlasBuilder(maxPages: 1);
        atlas.Add(Raster.Solid(2000, 1800, 0xFF0000FFu), 0, 0, trim: false);
        Assert.Equal(-1, atlas.Add(Raster.Solid(500, 500, 0x00FF00FFu), 0, 0, trim: false));
        int small = atlas.Add(Raster.Solid(100, 100, 0x0000FFFFu), 0, 0, trim: false);
        Assert.Equal(1, small);
        Assert.Equal(0x0000FFFFu, atlas.Get(atlas.Entries[small].X, atlas.Entries[small].Y));
    }

    [Fact]
    public void ACardWithoutRoomForAnotherPageMakesTheAtlasFullAtItsSize()
    {
        bool room = false;
        var asked = new List<int>();
        var atlas = new AtlasBuilder { RoomForPages = pages => { asked.Add(pages); return room; } };
        int Add(int width, int height, uint colour) => atlas.Add(Raster.Solid(width, height, colour), 0, 0, trim: false);
        int first = Add(2000, 1500, 0xFF0000FFu);
        Assert.Empty(asked); // the first page is there from the start

        Assert.Equal(-1, Add(2000, 1500, 0x00FF00FFu));
        Assert.Equal(new[] { 2 }, asked);
        Assert.Single(atlas.Pages);
        Assert.True(Add(32, 32, 0x0000FFFFu) > first); // there is room for a small one, and no need to ask
        Assert.Single(asked);

        room = true;
        int second = Add(2000, 1500, 0x00FF00FFu);
        Assert.Equal(1, atlas.Entries[second].Y / AtlasBuilder.PageHeight);
        Assert.Equal(2, atlas.Pages.Count);
    }

    /// <summary>
    /// The array on the card is given up only for a bigger one that is there: without an array the shader samples Godot's default, and every prop is a
    /// white square. (Read from the source: the renderer needs the engine.)
    /// </summary>
    [Fact]
    public void TheArrayOnTheCardIsGivenUpOnlyForOneThatIsThere()
    {
        string source = File.ReadAllText(RepoFile("godot", "scripts", "Render", "PropAtlas.cs")).Replace("\r\n", "\n");
        int start = source.IndexOf("private bool Grow(", StringComparison.Ordinal);
        string grow = source[start..source.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
        int check = grow.IndexOf("if (!bigger.IsValid)\n            return false;", StringComparison.Ordinal);
        Assert.True(check > 0);
        Assert.True(check < grow.IndexOf("TextureRdRid = bigger", StringComparison.Ordinal));
        Assert.True(check < grow.IndexOf("FreeRid(_rdAtlas)", StringComparison.Ordinal));
        Assert.Contains("_builder.RoomForPages = HasRoomForPages;", source);
    }

    private static string RepoFile(params string[] parts)
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null)
        {
            string candidate = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        throw new FileNotFoundException(string.Join("/", parts));
    }

    [Fact]
    public void ALowerRowGoesBackToTheRestOfAnEarlierPage()
    {
        var atlas = new AtlasBuilder();
        AtlasEntry Add(int height, uint colour) => atlas.Entries[atlas.Add(Raster.Solid(1200, height, colour), 0, 0, trim: false)]; // one fills a row
        AtlasEntry first = Add(1100, 0xFF0000FFu), second = Add(1100, 0x00FF00FFu), low = Add(900, 0x0000FFFFu), other = Add(900, 0xFFFF00FFu);

        Assert.Equal(new[] { 0, 1, 0, 1 }, new[] { first, second, low, other }.Select(e => e.Y / AtlasBuilder.PageHeight));
        Assert.Equal(2, atlas.Pages.Count);
        Assert.True(low.Y > first.Y + first.Height && other.Y > second.Y + second.Height);
        Assert.Equal(0xFF0000FFu, atlas.Get(first.X, first.Y + first.Height - 1)); // under it, not over it
        Assert.Equal(0x0000FFFFu, atlas.Get(low.X, low.Y));
    }

    [Fact]
    public void EqualPicturesAndMasksShareOnePlaceAndKeepTheirOwnQuads()
    {
        var random = new Random(3);
        var picture = new Raster(20, 12);
        random.NextBytes(picture.Pixels);
        for (int i = 3; i < picture.Pixels.Length; i += 4)
            picture.Pixels[i] = 255;
        // the same drawn pixels at two places of their icon squares
        Raster In(int left, int top)
        {
            var square = new Raster(32, 32);
            for (int y = 0; y < picture.Height; y++)
                for (int x = 0; x < picture.Width; x++)
                    square.Set(left + x, top + y, picture.Get(x, y));
            return square;
        }
        var atlas = new AtlasBuilder();
        int first = atlas.Add(In(0, 0), 0, 0, trim: true, mask: In(0, 0));
        atlas.TakeDirtyRects();
        int second = atlas.Add(In(12, 20), 0, 0, trim: true, mask: In(12, 20));

        Assert.Equal(first + 1, second);
        AtlasEntry a = atlas.Entries[first], b = atlas.Entries[second];
        Assert.Equal((a.X, a.Y, a.Width, a.Height), (b.X, b.Y, b.Width, b.Height));
        Assert.NotEqual((a.CenterX, a.BottomY), (b.CenterX, b.BottomY));
        Assert.Equal((a.X, a.Y), atlas.MaskOf(first)); // a mask like its picture lies there as well
        Assert.Equal((a.X, a.Y), atlas.MaskOf(second));
        Assert.Empty(atlas.TakeDirtyRects()); // no pixels to upload

        // one pixel's alpha differs: a picture of its own
        Raster other = In(0, 0);
        other.Set(7, 5, other.Get(7, 5) & 0xFFFFFF00u | 0xFE);
        AtlasEntry c = atlas.Entries[atlas.Add(other, 0, 0)];
        Assert.NotEqual((a.X, a.Y), (c.X, c.Y));
        Assert.Equal(other.Get(7, 5), atlas.Get(c.X + 7, c.Y + 5));
        // the same pixels in another shape are another picture
        AtlasEntry wide = atlas.Entries[atlas.Add(Raster.Solid(8, 2, 0x112233FFu), 0, 0, trim: false)];
        AtlasEntry high = atlas.Entries[atlas.Add(Raster.Solid(2, 8, 0x112233FFu), 0, 0, trim: false)];
        Assert.NotEqual((wide.X, wide.Y), (high.X, high.Y));
    }
}
