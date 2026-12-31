using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>The search for a way through real gaps, up stairs and down holes (docs/ai/specs/real-3d-ways.md).</summary>
public class WaySearchTests
{
    private const int T = MotionMath.SubunitsPerTile;

    private sealed class Walker : IWayfarer
    {
        public MotionParams Body { get; init; } = Run;
        public bool Flies { get; init; }
        public bool Drops { get; init; }
        public Func<int, int, int, bool> Enters { get; init; } = (_, _, _) => true;
        public Func<int, int, int, byte, bool> Opens { get; init; } = (_, _, _, _) => false;
        public bool MayEnter(int x, int y, int z) => Enters(x, y, z);
        public bool LetsThrough(int x, int y, int z, byte thing) => Opens(x, y, z, thing);
    }

    private static MotionParams Wide(int radius) => Run with { Radius = radius / (float)T };

    private static WayPoint At(double x, double y, int z = 1) => new((int)(x * T), (int)(y * T), z);

    private static WaySearch Search(ICollisionView view, IWayfarer who, WayPoint from, WayGoal goal, int budget = int.MaxValue, int most = 100 * T, int visits = 100_000)
    {
        var search = new WaySearch(new WayGrid(view), who, from, 0, goal, most, visits);
        for (int left = budget; !search.Go(ref left); left = budget)
        {
        }
        return search;
    }

    private static WayGoal To(double x, double y, int z = 1, int until = 0, int near = 0) => new((int)(x * T), (int)(y * T), z, until, near);

    // Walks a body along the way, as fast as a runner; returns where it is in the end, or fails where it gets stuck.
    private static MotionState Walk(LevelsView view, WayPoint from, List<WayPoint> way, in MotionParams body)
    {
        var s = new MotionState { X = from.X, Y = from.Y, Z = from.Z };
        for (int i = 0; i < way.Count; i++)
        {
            WayPoint to = way[i];
            int ticks = 0;
            while (Math.Abs(s.X - to.X) > 6 || Math.Abs(s.Y - to.Y) > 6 || s.Z != to.Z)
            {
                Assert.True(ticks++ < 200, $"stuck at {s.X / (double)T:0.00},{s.Y / (double)T:0.00},{s.Z} on the way to point {i}: {to.X / (double)T:0.00},{to.Y / (double)T:0.00},{to.Z} {to.Kind}");
                double east = to.X - s.X, north = to.Y - s.Y, far = Math.Sqrt(east * east + north * north), pace = far < 1 ? 0 : Math.Min(127, far * 127 / 85) / far;
                var events = new MotionEvents();
                MotionStep.Step(ref s, Frame((sbyte)(east * pace), (sbyte)(north * pace)), in body, view, events);
                MotionStep.ChangeLevel(ref s, events, 0, in body, view);
            }
        }
        return s;
    }

    private static void AssertArrives(LevelsView view, Walker who, WayPoint from, WayGoal goal)
    {
        WaySearch search = Search(view, who, from, goal);
        Assert.True(search.Found);
        MotionState end = Walk(view, from, search.Way, who.Body);
        Assert.Equal((goal.X, goal.Y, goal.Z), (end.X + Off(goal.X, end.X), end.Y + Off(goal.Y, end.Y), end.Z));
    }

    // Six subunits off is there.
    private static int Off(int wanted, int is_) => Math.Abs(wanted - is_) <= 6 ? wanted - is_ : 0;

    [Fact]
    public void WithNothingInBetweenItGoesStraight()
    {
        WaySearch search = Search(new LevelsView(), new Walker(), At(3, 3), To(4.3, 3.7));
        Assert.Equal([new WayPoint((int)(4.3 * T), (int)(3.7 * T), 1)], search.Way);
        Assert.Equal(0, search.Visited);
    }

    [Fact]
    public void RoundAWallToItsOtherSide()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 15; y++)
            view.Wall(8, y);
        AssertArrives(view, new Walker(), At(6, 4), To(10, 4));
    }

    [Theory]
    [InlineData(45, true)] // a man: 0.7 m
    [InlineData(64, true)]
    [InlineData(66, false)] // the gap is 1 m wide
    [InlineData(100, false)]
    public void ThroughAGapThatIsWideEnoughAndNoOther(int radius, bool through)
    {
        var who = new Walker { Body = Wide(radius) };
        WaySearch search = Search(TurnedGap(), who, At(5, 9), To(11, 9));
        Assert.Equal(through, search.Found);
        if (through)
            Walk(TurnedGap(), At(5, 9), search.Way, who.Body);
    }

    // A wall along x = 8 whose one opening, at y = 9, is a metre wide and lies off the middle.
    private static LevelsView TurnedGap()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 20; y++)
            if (y != 9)
                view.Wall(8, y);
        return view.Box(8, 9, 1, T, north: -98).Box(8, 9, 1, T, south: 30);
    }

    [Fact]
    public void WithoutAWayItGoesAsNearAsItGets()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 20; y++)
            view.Wall(8, y);
        WaySearch search = Search(view, new Walker(), At(3, 3), To(12, 10));
        Assert.False(search.Found);
        Assert.Equal((7, 10), (MotionMath.TileOf(search.Way[^1].X), MotionMath.TileOf(search.Way[^1].Y)));
    }

    [Fact]
    public void ToOneWhoStandsBesideALockerOnItsTile()
    {
        // the locker stands against the east side of the tile, the one it is after west of it
        LevelsView view = new LevelsView().Box(10, 10, 1, 230, west: -20);
        var goal = new WayGoal(10 * T - 80, 10 * T, 1, Until: 100);
        WaySearch search = Search(view, new Walker(), At(14, 10), goal);
        Assert.True(search.Found);
        // it ends beside him, not on the locker's side
        WayPoint last = search.Way.Count > 1 ? search.Way[^2] : search.Way[^1];
        Assert.True(MotionStep.IsFree(view, last.X, last.Y, goal.X, goal.Y, 1, Run) || search.Way.Count == 1, $"{last}");
        Assert.True(last.X < 10 * T, $"{last}");
    }

    [Fact]
    public void OnlyThroughTheDoorsItMayOpen()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 20; y++)
            if (y is not (5 or 15))
                view.Wall(8, y);
        view.Box(8, 5, 1, T, west: -20, east: 20, kind: BoxKind.Door).Box(8, 15, 1, T, west: -20, east: 20, kind: BoxKind.Door);
        Assert.False(Search(view, new Walker(), At(4, 5), To(12, 5)).Found);
        WaySearch search = Search(view, new Walker { Opens = (_, y, _, _) => y == 15 }, At(4, 5), To(12, 5));
        Assert.True(search.Found);
        Assert.Contains(search.Way, p => MotionMath.TileOf(p.Y) == 15);
        Assert.DoesNotContain(search.Way, p => (MotionMath.TileOf(p.X), MotionMath.TileOf(p.Y)) == (8, 5));
    }

    [Fact]
    public void AroundWhatItMustNotStepInto()
    {
        var who = new Walker { Enters = (x, y, _) => x != 8 || y > 12 };
        WaySearch search = Search(new LevelsView(), who, At(6, 4), To(10, 4));
        Assert.True(search.Found);
        Assert.All(search.Way, p => Assert.True(who.MayEnter(MotionMath.TileOf(p.X), MotionMath.TileOf(p.Y), 1)));
        Assert.Contains(search.Way, p => MotionMath.TileOf(p.X) == 8);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void UpAndDownAFlightOfStairs(int fromLevel, int toLevel)
    {
        // it rises to the north, and only its two ends lead onto it
        LevelsView view = new LevelsView().Stairs(10, 10, 1, MotionDir.North);
        AssertArrives(view, new Walker(), At(4, 13, fromLevel), To(15, 6, toLevel));
    }

    [Fact]
    public void FromTheMiddleOfAFlight()
    {
        LevelsView view = new LevelsView().Stairs(10, 10, 1, MotionDir.North);
        Assert.Equal(WayKind.Stairs, Search(view, new Walker(), At(10, 10), To(10, 14, 2)).Way[0].Kind);
        Assert.Equal(1, Search(view, new Walker(), At(10, 10), To(4, 14)).Way[0].Z);
        Assert.Equal(2, Search(view, new Walker(), At(10, 10), To(10, 14, 2)).Way[0].Z);
    }

    [Fact]
    public void DownAHoleOnlyIfItDaresAndNoStairsAreNear()
    {
        LevelsView view = new LevelsView().Hole(10, 10, 2);
        Assert.False(Search(view, new Walker(), At(6, 10, 2), To(4, 4)).Found);
        WaySearch search = Search(view, new Walker { Drops = true }, At(6, 10, 2), To(4, 4));
        Assert.True(search.Found);
        Assert.Contains(search.Way, p => p.Kind == WayKind.Drop && p.Z == 1);
        // it falls, and goes on below
        Assert.Equal(1, Walk(view, At(6, 10, 2), search.Way, Run).Z);
        // a hole on its own level is walked round
        Assert.DoesNotContain(Search(view, new Walker { Drops = true }, At(6, 10, 2), To(14, 10, 2)).Way, p => (MotionMath.TileOf(p.X), MotionMath.TileOf(p.Y)) == (10, 10));
        // and stairs six tiles on are better than a fall
        view.Stairs(15, 10, 1, MotionDir.West);
        Assert.DoesNotContain(Search(view, new Walker { Drops = true }, At(6, 10, 2), To(16, 4)).Way, p => p.Kind == WayKind.Drop);
    }

    [Fact]
    public void OnWingsThroughAHole()
    {
        LevelsView view = new LevelsView().Hole(10, 10, 2).Hole(10, 10, 3);
        WaySearch up = Search(view, new Walker { Flies = true }, At(4, 4), To(16, 16, 3)), across = Search(view, new Walker { Flies = true }, At(8, 10, 2), To(12, 10, 2));
        Assert.True(up.Found);
        Assert.Equal(2, up.Way.Count(p => p.Kind == WayKind.Flight));
        Assert.Contains(across.Way, p => MotionMath.TileOf(p.X) is 10 or 12);
        Assert.False(Search(view, new Walker(), At(4, 4), To(16, 16, 3)).Found);
    }

    [Fact]
    public void InterruptedItFindsTheSameWay()
    {
        LevelsView view = Clutter(7);
        WaySearch whole = Search(view, new Walker(), At(2, 2), To(18, 18)), parts = Search(view, new Walker(), At(2, 2), To(18, 18), budget: 5);
        Assert.Equal(whole.Way, parts.Way);
        Assert.Equal(whole.Visited, parts.Visited);
    }

    [Fact]
    public void AfterSoManyVisitsItGivesUp()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 20; y++)
            view.Wall(12, y);
        WaySearch search = Search(view, new Walker(), At(3, 3), To(16, 10), visits: 20);
        Assert.False(search.Found);
        Assert.InRange(search.Visited, 5, 20);
        Assert.NotEmpty(search.Way);
    }

    [Fact]
    public void WhatChangedIsSeenOnceItIsTold()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 20; y++)
            if (y != 4)
                view.Wall(8, y);
        var grid = new WayGrid(view);
        bool Finds()
        {
            var search = new WaySearch(grid, new Walker(), At(6, 4), 0, To(10, 4), 100 * T, 100_000);
            int budget = int.MaxValue;
            search.Go(ref budget);
            return search.Found;
        }
        Assert.True(Finds());
        view.Box(8, 4, 1, T, south: -60, north: 60);
        grid.Forget(8, 4, 1);
        Assert.False(Finds());
        view[8, 4, 1] = WalkTile.Empty;
        // nobody told of it: seen after five seconds
        Assert.False(Finds());
        grid.Tick(101);
        Assert.True(Finds());
    }

    // The same things elsewhere.
    private sealed class Moved(ICollisionView view, int east, int north, int up) : ICollisionView
    {
        public int LevelHeight => view.LevelHeight;
        public bool IsSolid(int x, int y, int z) => view.IsSolid(x - east, y - north, z - up);
        public bool IsOutsideMap(int x, int y, int z) => view.IsOutsideMap(x - east, y - north, z - up);
        public WalkTile ShapeAt(int x, int y, int z) => view.ShapeAt(x - east, y - north, z - up);
        public bool IsLinkedBelow(int z) => view.IsLinkedBelow(z - up);
        public TileEdges EdgesOf(int x, int y, int z) => view.EdgesOf(x - east, y - north, z - up);

        // (a way leads past everything that stands still, and not past bodies)
        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
        {
        }
    }

    [Theory]
    [InlineData(-300, -7, 0)]
    [InlineData(-16_383, 16_360, 4_000)]
    [InlineData(5_000, -9, 16_380)]
    public void FarOffTheWaysAreTheSame(int east, int north, int up)
    {
        int found = 0;
        for (int seed = 0; seed < 12; seed++)
        {
            LevelsView view = Clutter(seed);
            view[2, 2, 1] = view[2, 2, 3] = view[18, 18, 1] = view[10, 10, 1] = WalkTile.Empty;
            view[10, 10, 2] = view[10, 10, 3] = new WalkTile([], open: true);
            // one flies up through the holes, the other jumps down
            bool flies = seed % 2 == 0;
            (int from, int to) = flies ? (1, 3) : (3, 1);
            view[18, 18, to] = WalkTile.Empty;
            var who = new Walker { Flies = flies, Drops = true };
            WaySearch near = Search(view, who, At(2, 2, from), To(18, 18, to)), far = Search(new Moved(view, east, north, up), who, At(2 + east, 2 + north, from + up), To(18 + east, 18 + north, to + up));
            Assert.Equal((near.Found, near.Visited), (far.Found, far.Visited));
            Assert.Equal(near.Way.Select(p => p with { X = p.X + east * T, Y = p.Y + north * T, Z = p.Z + up }), far.Way);
            found += far.Found ? 1 : 0;
        }
        Assert.InRange(found, 6, 12);
    }

    [Fact]
    public void WhatIsBuiltInOpenSpaceIsSeenAtOnceAndWhatWasThereIsForgotten()
    {
        var view = new LevelsView();
        for (int z = 1; z <= 3; z++)
            for (int y = 1; y <= 20; y++)
                for (int x = 1; x <= 20; x++)
                    view.Space(x, y, z);
        var grid = new WayGrid(view);
        List<WayPoint> Way()
        {
            var search = new WaySearch(grid, new Walker { Flies = true }, At(6, 4, 2), 0, To(10, 4, 2), 100 * T, 100_000);
            int budget = int.MaxValue;
            search.Go(ref budget);
            Assert.True(search.Found);
            return search.Way;
        }
        Assert.All(Way(), p => Assert.Equal(4 * T, p.Y)); // straight
        for (int y = 1; y <= 8; y++)
            for (int z = 1; z <= 3; z++)
                view.Wall(8, y, z);
        Assert.Contains(Way(), p => MotionMath.TileOf(p.Y) > 8); // round the end of the wall
        // a gap in it, half a tile wide, whose sides are kept with the places beside them
        view[8, 4, 2] = new WalkTile([], through: true);
        view.Box(8, 4, 2, T, south: 0);
        grid.Forget(8, 4, 2);
        Assert.DoesNotContain(Way(), p => MotionMath.TileOf(p.Y) > 8);
        // the box goes, and nothing is left there
        view[8, 4, 2] = new WalkTile([], through: true);
        grid.Forget(8, 4, 2);
        Assert.All(Way(), p => Assert.Equal(4 * T, p.Y));
    }

    // A room full of things of all sizes, some of them on one tile, with walls, stairs and holes on three levels.
    private static LevelsView Clutter(int seed, int walls = 10, int things = 25)
    {
        var random = new Random(seed);
        var view = new LevelsView();
        for (int z = 1; z <= 3; z++)
            for (int y = 1; y <= 20; y++)
                for (int x = 1; x <= 20; x++)
                {
                    int what = random.Next(100);
                    if (what < walls)
                        view.Wall(x, y, z);
                    else if (what < walls + things)
                    {
                        int west = random.Next(-128, 100), south = random.Next(-128, 100);
                        view.Box(x, y, z, random.Next(60, 256), west, south, random.Next(west + 10, 129), random.Next(south + 10, 129));
                    }
                }
        return view;
    }

    // Whether there is a way at all, for a body a little wider: every point of a fine grid it can stand on, one step from the next.
    private static bool IsThereAWay(LevelsView view, WayPoint from, WayPoint to, int radius)
    {
        const int step = 16, side = 20 * T / step;
        var free = new bool[side * side];
        for (int i = 0; i < free.Length; i++)
        {
            (int x, int y) = (T / 2 + i % side * step, T / 2 + i / side * step);
            bool fits = true;
            for (int ty = MotionMath.TileOf(y - radius); ty <= MotionMath.TileOf(y + radius) && fits; ty++)
                for (int tx = MotionMath.TileOf(x - radius); tx <= MotionMath.TileOf(x + radius) && fits; tx++)
                    foreach (WalkBox box in view[tx, ty, 1].Boxes)
                    {
                        long dx = x - tx * T - Math.Clamp(x - tx * T, box.West, box.East), dy = y - ty * T - Math.Clamp(y - ty * T, box.South, box.North);
                        fits &= dx * dx + dy * dy >= (long)radius * radius;
                    }
            free[i] = fits;
        }
        int At(WayPoint p) => (p.Y - T / 2) / step * side + (p.X - T / 2) / step;
        var open = new Stack<int>([At(from)]);
        while (open.TryPop(out int at))
        {
            if (at == At(to))
                return true;
            foreach (int next in new[] { at - 1, at + 1, at - side, at + side })
                if (next >= 0 && next < free.Length && free[next])
                {
                    free[next] = false;
                    open.Push(next);
                }
        }
        return false;
    }

    [Fact]
    public void EveryWayAFewCentimetresWiderIsFound()
    {
        int there = 0, missed = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            LevelsView view = Clutter(seed, walls: 12, things: 60);
            view[2, 2, 1] = view[18, 18, 1] = WalkTile.Empty;
            foreach (int radius in new[] { 26, 45, 80 })
            {
                bool way = IsThereAWay(view, At(2, 2), At(18, 18), radius + 4), found = Search(view, new Walker { Body = Wide(radius) }, At(2, 2), To(18, 18)).Found;
                there += way ? 1 : 0;
                missed += way && !found ? 1 : 0;
            }
        }
        Assert.InRange(there, 60, 165); // (some rooms have a way, some have none)
        Assert.Equal(0, missed);
    }

    [Fact]
    public void AWayItFindsCanBeWalked()
    {
        int found = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            LevelsView view = Clutter(seed);
            view[2, 2, 1] = view[18, 18, 1] = WalkTile.Empty;
            foreach (int radius in new[] { 26, 45, 80 })
            {
                var who = new Walker { Body = Wide(radius) };
                WaySearch search = Search(view, who, At(2, 2), To(18, 18));
                found += search.Found ? 1 : 0;
                Walk(view, At(2, 2), search.Way, who.Body);
            }
        }
        Assert.InRange(found, 60, 180);
    }
}
