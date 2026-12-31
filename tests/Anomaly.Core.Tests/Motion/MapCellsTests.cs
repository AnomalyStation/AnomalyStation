using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// The layout that the server's turfs, the wire and the client's copy share: fields (whole levels) in the order they always had, and
/// blocks of open space added one by one, whose tiles may lie below 1 and past the field.
/// </summary>
public class MapCellsTests
{
    // Levels 1 and 2 are fields with edges, 3 to 7 a grid of open space whose level 5 holds a field.
    private static readonly TileGrid Space = new(3, 7, 5, 5, -40, -40, 60, 60);

    [Fact]
    public void WholeLevelsKeepTheOrderTheyAlwaysHad()
    {
        var map = new MapCells(5, 4, 3);
        Assert.Equal(5 * 4 * 3, map.FieldCells);
        for (int z = 1; z <= 3; z++)
            for (int y = 1; y <= 4; y++)
                for (int x = 1; x <= 5; x++)
                {
                    int index = (z - 1) * 5 * 4 + (y - 1) * 5 + x - 1;
                    Assert.Equal(index, map.IndexOf(x, y, z));
                    Assert.Equal((x, y, z), map.At(index));
                }
        foreach ((int x, int y, int z) in new[] { (0, 1, 1), (6, 1, 1), (1, 0, 1), (1, 5, 1), (1, 1, 0), (1, 1, 4), (-3, 2, 2) })
        {
            Assert.Equal(-1, map.IndexOf(x, y, z));
            Assert.False(map.Holds(x, y, z));
        }
    }

    [Fact]
    public void ALevelOfOpenSpaceTakesNoRoomUntilABlockIsAdded()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        Assert.Equal(3, map.Fields); // levels 1, 2 and 5
        Assert.Equal(1200, map.FieldCells);
        Assert.Equal((1, 1, 5), map.At(800));
        Assert.Equal(-1, map.IndexOf(3, 3, 4));
        Assert.True(map.Holds(3, 3, 4));
        Assert.True(map.IsOpen(3, 3, 4));
        Assert.True(map.IsOpen(-40, 60, 5));
        Assert.False(map.IsOpen(3, 3, 5)); // the field's
        Assert.True(map.Holds(3, 3, 5));
        Assert.False(map.Holds(-41, 0, 4)); // past the bounds
        Assert.False(map.Holds(21, 3, 1)); // a level with edges has nothing past them
        Assert.False(map.HasField(4));
        Assert.True(map.HasField(5));
        Assert.Equal(Space, map.GridOf(4));
        Assert.Null(map.GridOf(2));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(16, 0)]
    [InlineData(17, 1)]
    [InlineData(0, -1)]
    [InlineData(-15, -1)]
    [InlineData(-16, -2)]
    public void BlocksGoOnBelowOne(int tile, int block) => Assert.Equal(block, BlockAt.Of(tile));

    [Fact]
    public void EveryTileOfABlockHasItsOwnIndexAndComesBackFromIt()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        map.AddBlock(BlockAt.Of(0, 0, 4));
        int first = map.AddBlock(BlockAt.Of(-20, 33, 6));
        Assert.Equal(MapCells.FirstOfBlocks + BlockAt.Cells, first);
        var seen = new HashSet<int>();
        for (int number = 0; number < 2; number++)
            for (int cell = 0; cell < BlockAt.Cells; cell++)
            {
                Assert.True(map.TryPlace(number, cell, out int x, out int y, out int z));
                int index = map.IndexOf(x, y, z);
                Assert.Equal(MapCells.FirstOfBlocks + number * BlockAt.Cells + cell, index);
                Assert.Equal((x, y, z), map.At(index));
                Assert.True(seen.Add(index));
            }
        Assert.Equal(-1, map.IndexOf(-16, 0, 4)); // the next block
        Assert.Equal(1, map.NumberOf(new BlockAt(-2, 2, 6)));
        Assert.Equal(-1, map.NumberOf(new BlockAt(-2, 2, 5)));
    }

    [Fact]
    public void ABlockAcrossAFieldsEdgeOrTheBoundsKeepsOnlyWhatIsNotTheirs()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        map.AddBlock(BlockAt.Of(21, 5, 5)); // tiles 17 to 32: the field ends at 20
        Assert.Equal(800 + 4 * 20 + 19, map.IndexOf(20, 5, 5));
        Assert.True(map.IndexOf(21, 5, 5) >= MapCells.FirstOfBlocks);
        Assert.False(map.TryPlace(0, BlockAt.CellOf(20, 5), out _, out _, out _));
        Assert.True(map.TryPlace(0, BlockAt.CellOf(21, 5), out _, out _, out _));

        map.AddBlock(BlockAt.Of(60, 0, 4)); // tiles 49 to 64: the grid ends at 60
        Assert.True(map.IndexOf(60, 0, 4) >= 0);
        Assert.Equal(-1, map.IndexOf(61, 0, 4));
        Assert.False(map.TryPlace(1, BlockAt.CellOf(61, 0), out _, out _, out _));
    }

    [Fact]
    public void AMapThatGrowsKeepsItsIndexesAndItsBlocks()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        int block = map.AddBlock(BlockAt.Of(0, 0, 4));
        MapCells grown = map.Grown(20, 20, 9);
        Assert.Equal(5, grown.Fields); // 8 and 9 are new
        Assert.Equal(map.IndexOf(7, 7, 5), grown.IndexOf(7, 7, 5));
        Assert.Equal((1, 1, 8), grown.At(1200));
        Assert.Equal(block, grown.IndexOf(-15, -15, 4));
        grown.AddBlock(BlockAt.Of(0, 0, 6));
        Assert.Single(map.Blocks); // the old one is a layout of its own
    }

    [Fact]
    public void ABlockIsOpenWhenItHasATileThatNoFieldHas()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        Assert.True(map.IsOpen(new BlockAt(0, 0, 4)));
        Assert.False(map.IsOpen(new BlockAt(0, 0, 5))); // all of it the field's
        Assert.True(map.IsOpen(new BlockAt(1, 0, 5))); // tiles 17 to 32, the field ends at 20
        Assert.True(map.IsOpen(new BlockAt(3, 3, 4))); // tiles 49 to 64, the grid ends at 60
        Assert.False(map.IsOpen(new BlockAt(4, 0, 4))); // past it
        Assert.False(map.IsOpen(new BlockAt(-4, 0, 4)));
        Assert.False(map.IsOpen(new BlockAt(0, 0, 2))); // a level with edges
        Assert.False(map.IsOpen(new BlockAt(0, 0, 8)));
        Assert.False(map.IsLinkedBelow(3));
        Assert.True(map.IsLinkedBelow(4));
        Assert.True(map.IsLinkedBelow(7));
        Assert.False(map.IsLinkedBelow(2)); // (for MapGrid's list of linked levels to say)
    }

    [Fact]
    public void TheNextKeptTileOfAColumnIsFoundWithoutGoingThroughTheLevels()
    {
        var map = new MapCells(20, 20, 4000, [new TileGrid(3, 4000, 2000, 2001, -100, -100, 100, 100)]);
        Assert.Equal(2000, map.NextKept(5, 5, 10, up: true)); // the field
        Assert.Equal(2001, map.NextKept(5, 5, 2000, up: true));
        Assert.Equal(0, map.NextKept(5, 5, 2001, up: true));
        Assert.Equal(2001, map.NextKept(5, 5, 3999, up: false));
        Assert.Equal(0, map.NextKept(50, 5, 10, up: true));
        foreach (int z in new[] { 1000, 40, 3000 })
        {
            map.AddBlock(BlockAt.Of(5, 5, z));
            map.AddBlock(BlockAt.Of(50, 5, z));
        }
        Assert.Equal(40, map.NextKept(5, 5, 10, up: true));
        Assert.Equal(1000, map.NextKept(5, 5, 40, up: true));
        Assert.Equal(2000, map.NextKept(5, 5, 1000, up: true));
        Assert.Equal(3000, map.NextKept(5, 5, 2001, up: true));
        Assert.Equal(2001, map.NextKept(5, 5, 3000, up: false));
        Assert.Equal(1000, map.NextKept(50, 5, 3000, up: false));
        Assert.Equal(0, map.NextKept(50, 5, 40, up: false));
        Assert.Equal(0, map.NextKept(5, 5, 2, up: true)); // a level of no grid

        MapCells grown = map.Grown(20, 20, 4000);
        grown.AddBlock(BlockAt.Of(5, 5, 20));
        Assert.Equal(20, grown.NextKept(5, 5, 10, up: true));
        Assert.Equal(40, map.NextKept(5, 5, 10, up: true));
    }

    [Fact]
    public void APlaceIsOneNumberThatSortsByLevelThenYThenX()
    {
        (int X, int Y, int Z)[] places = [(-16383, -16383, 1), (0, -16383, 1), (16384, -16383, 1), (-5, 0, 1), (4, 0, 1), (-16383, 16384, 1), (3, -3, 2), (1, 1, 16384), (2, 1, 16384)];
        Assert.Equal(places, places.Select(p => TileKey.PlaceOf(TileKey.Of(p.X, p.Y, p.Z))));
        Assert.Equal(places, places.Reverse().OrderBy(p => TileKey.Of(p.X, p.Y, p.Z)));
    }

    [Fact]
    public void AllKeptTilesStandInOneRow()
    {
        var map = new MapCells(4, 4, 3, [new TileGrid(2, 3, 1, 0, -100, -100, 100, 100)]);
        map.AddBlock(BlockAt.Of(-5, -5, 3));
        map.AddBlock(BlockAt.Of(40, 7, 2));
        var table = new Cells<int>(map);
        Assert.Equal(16 + 2 * 256, table.Count);
        table.Take(Enumerable.Range(0, table.Count).ToArray());
        for (int row = 0; row < table.Count; row++)
        {
            int index = map.IndexAt(row);
            Assert.Equal(row, map.RowOf(index));
            Assert.Equal(row, table[index]);
            Assert.Equal(row, table.InRow(row));
            (int x, int y, int z) = map.At(index);
            Assert.Equal(index, map.IndexOf(x, y, z));
        }
        table.Ref(map.IndexOf(40, 7, 2)) += 1000;
        Assert.Equal(1000 + map.RowOf(map.IndexOf(40, 7, 2)), table[map.IndexOf(40, 7, 2)]);
        map.AddBlock(BlockAt.Of(0, 0, 2));
        table.Follow(map, -1);
        table.Follow(map, -2);
        Assert.Equal(3, table.BlockCount);
        Assert.Equal(-1, table[map.IndexOf(0, 0, 2)]);
    }

    [Fact]
    public void AllGoesOverEveryKeptTileOnceInTheOrderOfTheRow()
    {
        // the field of 20 by 20 on level 5 ends inside a block, whose other tiles go on past it
        var map = new MapCells(20, 20, 7, [Space]);
        map.AddBlock(BlockAt.Of(21, 3, 5));
        map.AddBlock(BlockAt.Of(-40, -40, 3));
        List<(int X, int Y, int Z, int Index)> all = [.. map.All()];
        Assert.All(all, t => Assert.Equal((t.X, t.Y, t.Z, t.Index), (map.At(t.Index).X, map.At(t.Index).Y, map.At(t.Index).Z, map.IndexOf(t.X, t.Y, t.Z))));
        Assert.Equal(all.Select(t => map.RowOf(t.Index)), all.Select(t => map.RowOf(t.Index)).Distinct().Order());
        Assert.Equal(1200 + 12 * 16 + 9 * 9, all.Count); // columns 21 to 32 of the one block, -40 to -32 of the other
    }

    [Fact]
    public void ALevelEndsWhereItsFieldOrItsGridDoes()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        Assert.Equal((1, 1, 20, 20), map.BoundsOf(1));
        Assert.Equal((-40, -40, 60, 60), map.BoundsOf(4));
        Assert.Equal((-40, -40, 60, 60), map.BoundsOf(5));
    }

    [Fact]
    public void ABlockIsKeptOnceItIsAddedOrAFieldReachesIntoIt()
    {
        var map = new MapCells(20, 20, 7, [Space]);
        Assert.True(map.Keeps(BlockAt.Of(20, 20, 1)));
        Assert.True(map.Keeps(BlockAt.Of(30, 1, 5))); // the field's last tiles are in it
        Assert.False(map.Keeps(BlockAt.Of(33, 1, 5)));
        Assert.False(map.Keeps(BlockAt.Of(0, 1, 5)));
        Assert.False(map.Keeps(BlockAt.Of(5, 5, 4)));
        Assert.False(map.Keeps(BlockAt.Of(5, 5, 8)));
        map.AddBlock(BlockAt.Of(0, 1, 5));
        map.AddBlock(BlockAt.Of(5, 5, 4));
        Assert.True(map.Keeps(BlockAt.Of(0, 1, 5)));
        Assert.True(map.Keeps(BlockAt.Of(5, 5, 4)));
    }

    [Fact]
    public void ATableHoldsSomethingForEveryTileThatIsKept()
    {
        var map = new MapCells(4, 4, 3, [new TileGrid(2, 3, 1, 0, -100, -100, 100, 100)]);
        var table = new Cells<int>(map, 7);
        Assert.Equal(16, table.Fields.Length);
        map.AddBlock(BlockAt.Of(-5, -5, 3));
        table.AddBlock(9);
        table[map.IndexOf(2, 2, 1)] = 1;
        table[map.IndexOf(-5, -5, 3)] = 2;
        Assert.Equal(1, table[map.IndexOf(2, 2, 1)]);
        Assert.Equal(7, table[map.IndexOf(3, 2, 1)]);
        Assert.Equal(2, table[map.IndexOf(-5, -5, 3)]);
        Assert.Equal(9, table.Block(0)[0]);
        Assert.Equal(1, table.BlockCount);
        Assert.Equal(1, new Cells<bool>(map).BlockCount);
    }
}
