using Anomaly.Core.Motion;
using Anomaly.Tools.Bots;

namespace Anomaly.Server.Tests.Bots;

/// <summary>The flying bots of the space load test: the box they fly round, and the rounds.</summary>
public class BotFlightTests
{
    private const int Tile = MotionMath.SubunitsPerTile;

    /// <summary>A map of the given size, all space but for one built box on the levels 2 and 3, which stand on each other.</summary>
    private sealed class BoxMap(int size, int minX, int minY, int maxX, int maxY) : IRouteMap
    {
        public int Width => size;
        public int Height => size;
        public int Levels => 4;
        public bool IsSolid(int x, int y, int z) => IsBuilt(x, y, z);
        public bool IsFaceBlocked(int x, int y, int z, byte dir) => false;
        public bool IsDoor(int x, int y, int z) => false;
        public bool IsSpace(int x, int y, int z) => !IsBuilt(x, y, z) && z != 3;
        public bool IsOpenAir(int x, int y, int z) => !IsBuilt(x, y, z) && z == 3;
        public bool IsBuilt(int x, int y, int z) => z is 2 or 3 && x >= minX && x <= maxX && y >= minY && y <= maxY;
    }

    [Fact]
    public void TheBoxHoldsEverythingBuiltOnTheLinkedLevels()
    {
        var map = new BoxMap(60, 20, 22, 40, 35);
        Assert.Equal(new BuiltBox(20, 22, 40, 35, 2, 3), BuiltBox.Of(map, 3, z => z == 3));
        Assert.Null(BuiltBox.Of(map, 1, z => z == 3));
    }

    [Theory]
    [InlineData(1UL, 0)]
    [InlineData(2UL, 0)]
    [InlineData(3UL, 0)]
    [InlineData(4UL, 6)]
    public void ABotFliesRoundTheBoxAndNeverThroughIt(ulong seed, int past)
    {
        var map = new BoxMap(60, 20, 22, 40, 35);
        BuiltBox box = BuiltBox.Of(map, 2, z => z == 3).Value with { Under = past, Over = past };
        var planner = new FlightPlanner(new BotRandom(seed));
        const int level = Tile + 32;
        int x = 5 * Tile, y = 5 * Tile, height = 40, lowest = int.MaxValue, highest = 0;
        var corners = new HashSet<int>();
        for (int i = 0; i < 3000; i++)
        {
            BotWish wish = planner.Update(box, x, y, height, 60, 60, level);
            // a body's step at full speed: a sixth of a tile an update
            x += wish.MoveX / 3;
            y += wish.MoveY / 3;
            height += wish.MoveZ / 3;
            corners.Add(planner.Corner);
            lowest = Math.Min(lowest, height);
            highest = Math.Max(highest, height);
            Assert.True(Math.Sqrt(wish.MoveX * wish.MoveX + wish.MoveY * wish.MoveY + wish.MoveZ * wish.MoveZ) <= 127.5, "a wish is at most full speed");
            Assert.False(map.IsBuilt(MotionMath.TileOf(x), MotionMath.TileOf(y), 2), $"it flew into the station at ({x / Tile},{y / Tile})");
        }
        Assert.Equal(4, corners.Count);
        Assert.Equal(0, planner.Blocked);
        Assert.InRange(lowest, -past * level, past > 0 ? 0 : 2 * level); // where space goes on it flies under and over the station as well
        Assert.InRange(highest, past > 0 ? 2 * level : level / 2, (2 + past) * level);
    }

    [Fact]
    public void ABlockedBotTakesAWiderRound()
    {
        var box = new BuiltBox(20, 22, 40, 35, 2, 3);
        var planner = new FlightPlanner(new BotRandom(5));
        for (int i = 0; i <= FlightPlanner.BlockedUpdates; i++) planner.Update(box, 17 * Tile, 28 * Tile, 40, 60, 60, Tile);
        Assert.Equal(1, planner.Blocked);
        Assert.True(planner.Update(box, 17 * Tile, 28 * Tile, 40, 60, 60, Tile).MoveX < 0, "outward is west here");
    }
}
