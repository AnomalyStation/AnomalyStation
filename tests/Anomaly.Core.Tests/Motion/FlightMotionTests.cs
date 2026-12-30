using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>How one moves who is not on its feet: in all three directions, past what is at its height, and from level to level where there is no floor.</summary>
public class FlightMotionTests
{
    private const int Radius = 45, Tile = 256, Table = GridView.TableTop, Body = MotionStep.BodyHeight;

    private static readonly MotionParams Weightless = Run with { TilesPerTick = 1f / 6f };
    private static readonly MotionParams Winged = Run with { TilesPerTick = 1f / 6f, Floats = true, Feel = new MoveFeel(4, 3, 0f, 0f) };
    private static readonly MotionParams Ghost = Winged with { NoClip = true, Floats = false };

    private static MotionState At(int x, int y, int z = 1, int height = 0, MotionDriver driver = MotionDriver.ZeroG)
    {
        MotionState s = MotionState.AtTile(0, 0, z);
        (s.X, s.Y, s.Height, s.Driver) = (x, y, height, driver);
        return s;
    }

    private static MotionInput Wish(int x, int y, int up) => new(0, (sbyte)x, (sbyte)y, 0, MotionInputFlags.None, (sbyte)up);

    private static int World(in MotionState s, ICollisionView view) => s.Z * view.LevelHeight + s.Height;

    private static MotionEvents Tick(ref MotionState s, int x, int y, int up, ICollisionView view, in MotionParams parameters)
    {
        var events = new MotionEvents();
        MotionStep.Step(ref s, Wish(x, y, up), in parameters, view, events);
        MotionStep.ChangeLevel(ref s, events, 0, in parameters, view);
        return events;
    }

    [Theory]
    [InlineData(true)] // a hole one falls through
    [InlineData(false)] // open space
    public void UpAndDownItGoesFromLevelToLevelInOneMotion(bool hole)
    {
        LevelsView view = hole ? new LevelsView().Hole(5, 5, 2).Hole(5, 5, 3) : new LevelsView().Space(5, 5, 2).Space(5, 5, 3);
        MotionState s = At(5 * Tile, 5 * Tile);
        int up = 0, last = World(in s, view);
        for (int i = 0; i < 30; i++)
        {
            MotionEvents events = Tick(ref s, 0, 0, 127, view, in Weightless);
            for (int e = 0; e < events.Count; e++)
            {
                Assert.Equal((MotionEventKind.Level, MotionDir.Up, 5, 5), (events[e].Kind, events[e].Dir, events[e].FromX, events[e].FromY));
                up++;
            }
            int now = World(in s, view);
            Assert.True(now - last is 42 or 43 || i > 11, $"{now - last} at tick {i}");
            last = now;
        }
        Assert.Equal((2, 3, 5 * Tile, 5 * Tile), (up, s.Z, s.X, s.Y));
        Assert.Equal(Tile - Body, s.Height); // the head under the roof of the highest level
        for (int i = 0; i < 30; i++)
            Tick(ref s, 0, 0, -127, view, in Weightless);
        Assert.Equal((1, 0), (s.Z, s.Height));
    }

    [Fact]
    public void AFloorAndACeilingStopIt()
    {
        var view = new LevelsView();
        MotionState s = At(5 * Tile, 5 * Tile, z: 2, height: 10);
        for (int i = 0; i < 10; i++)
            Assert.Equal(0, Tick(ref s, 0, 0, 127, view, in Weightless).Count);
        Assert.Equal((2, Tile - Body), (s.Z, s.Height));
        for (int i = 0; i < 10; i++)
            Assert.Equal(0, Tick(ref s, 0, 0, -127, view, in Weightless).Count);
        Assert.Equal((2, 0), (s.Z, s.Height));
    }

    [Theory]
    [InlineData((short)40, 40, 40)]
    [InlineData((short)140, 140, 140)] // a monkey
    [InlineData((short)236, 236, MotionStep.StoopHeight)]
    [InlineData((short)420, Tile - MotionStep.HeadGap, MotionStep.StoopHeight)] // a dragon shrinks to what the room holds, and stoops where it could not pass otherwise
    public void ItsHeadStopsAtTheCeilingHoweverHighItIs(short tall, int stops, int passes)
    {
        var view = new LevelsView();
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 12; i++)
            Tick(ref s, 0, 0, 127, view, Weightless with { Tall = tall });
        Assert.Equal((1, Tile - stops), (s.Z, s.Height));
        MotionState on = At(5 * Tile, 5 * Tile, driver: MotionDriver.Grounded); // and what hangs over its head is in nobody's way
        view.Box(6, 5, 1, Tile, bottom: passes);
        for (int i = 0; i < 12; i++)
            Tick(ref on, 127, 0, 0, view, Run with { Tall = tall });
        Assert.True(on.X > 6 * Tile, $"{on}");
        view.Box(13, 5, 1, Tile, bottom: passes - 2);
        for (int i = 0; i < 30; i++)
            Tick(ref on, 127, 0, 0, view, Run with { Tall = tall });
        Assert.Equal(13 * Tile - 128 - Radius * stops / tall, on.X);
    }

    [Fact]
    public void ItFliesOverAHeadAsHighAsThatOneIs()
    {
        var view = new LevelsView() { LevelHeight = 512 };
        view.Bodies.Add((1, new CapsuleObstacle(9, 7 * Tile, 5 * Tile, MotionMath.DefaultRadius, 0, 140)));
        MotionState low = At(5 * Tile, 5 * Tile, height: 139), high = At(5 * Tile, 5 * Tile, height: 140);
        for (int i = 0; i < 20; i++)
        {
            Tick(ref low, 127, 0, 0, view, in Weightless);
            Tick(ref high, 127, 0, 0, view, in Weightless);
        }
        Assert.Equal(7 * Tile - 2 * Radius, low.X);
        Assert.True(high.X > 8 * Tile, $"{high}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AtTheRimOfAHoleItSlidesOffAndGetsThrough(int way)
    {
        LevelsView view = new LevelsView().Hole(5, 5, 2);
        MotionState s = At(5 * Tile + 120, 5 * Tile - 100, way > 0 ? 1 : 2);
        int ticks = 0;
        for (; ticks < 40 && s.Z == (way > 0 ? 1 : 2); ticks++)
            Tick(ref s, 0, 0, 127 * way, view, in Weightless);
        Assert.InRange(ticks, 2, 14);
        Assert.InRange(s.X, 5 * Tile + 128 - Radius - 1, 5 * Tile + 128 - Radius); // as far as it had to
        Assert.InRange(s.Y, 5 * Tile - 128 + Radius, 5 * Tile - 128 + Radius + 1);
    }

    [Fact]
    public void WithItsHeadThroughAHoleItDoesNotGetUnderTheFloor()
    {
        LevelsView view = new LevelsView().Hole(5, 5, 2);
        MotionState s = At(5 * Tile, 5 * Tile, height: 120);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 127, 0, 0, view, in Weightless);
        Assert.Equal((5 * Tile + 128 - Radius, 120), (s.X, s.Height));
        while (s.Height > Tile - Body)
            Tick(ref s, 0, 0, -127, view, in Weightless);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 127, 0, 0, view, in Weightless);
        Assert.True(s.X > 6 * Tile, "low enough it goes under it");
    }

    [Fact]
    public void ItFliesOverWhatIsLowerThanItsFeetAndRestsOnIt()
    {
        LevelsView view = new LevelsView() { LevelHeight = 512 }.Table(6, 5);
        MotionState s = At(5 * Tile, 5 * Tile, height: Table - 1);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 127, 0, 0, view, in Weightless);
        Assert.Equal(6 * Tile - 128 - Radius, s.X); // against its side: no step up onto it
        Tick(ref s, 0, 0, 3, view, in Weightless);
        for (int i = 0; i < 6; i++)
            Tick(ref s, 127, 0, 0, view, in Weightless);
        Assert.True(s.X > 6 * Tile - 60);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 0, 0, -127, view, in Weightless);
        Assert.Equal(Table, s.Height);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFlightOfStairsLeadsItUpAndItComesDownOverIt(bool winged)
    {
        LevelsView view = new LevelsView().Stairs(6, 5, 1, MotionDir.East);
        MotionParams parameters = winged ? Winged : Weightless;
        MotionState s = At(5 * Tile, 5 * Tile, driver: winged ? MotionDriver.Grounded : MotionDriver.ZeroG);
        int last = World(in s, view);
        for (int i = 0; i < 14; i++)
        {
            Tick(ref s, 127, 0, 0, view, in parameters);
            Assert.InRange(World(in s, view) - last, 0, 44);
            last = World(in s, view);
        }
        Assert.True(s.Z == 2 && s.Height == 0 && s.X > 7 * Tile - 60, $"{s}");
        for (int i = 0; i < 40; i++)
        {
            Tick(ref s, -100, 0, -78, view, in parameters);
            Assert.InRange(World(in s, view) - last, -44, 0);
            last = World(in s, view);
        }
        Assert.True(s.Z == 1 && s.Height == 0 && s.X < 5 * Tile + 60, $"{s}");
    }

    [Fact]
    public void AGhostGoesThroughFloorsFromTheLowestLevelToTheHighest()
    {
        LevelsView view = new LevelsView().Wall(5, 5, 2);
        MotionState s = At(5 * Tile, 5 * Tile, driver: MotionDriver.Grounded);
        for (int i = 0; i < 40; i++)
            Tick(ref s, 0, 0, 127, view, in Ghost);
        Assert.Equal((3, Tile - 1), (s.Z, s.Height));
        for (int i = 0; i < 40; i++)
            Tick(ref s, 0, 0, -127, view, in Ghost);
        Assert.Equal((1, 0), (s.Z, s.Height));
    }

    [Fact]
    public void WingsGetToFullSpeedInAnyDirectionAndHoldTheirHeight()
    {
        var view = new LevelsView() { LevelHeight = 512 };
        MotionState s = At(3 * Tile, 3 * Tile, driver: MotionDriver.Grounded);
        var speeds = new List<double>();
        for (int i = 0; i < 6; i++)
        {
            MotionState before = s;
            Tick(ref s, 80, 60, 78, view, in Winged);
            speeds.Add(Math.Sqrt(Math.Pow(s.X - before.X, 2) + Math.Pow(s.Y - before.Y, 2) + Math.Pow(s.Height - before.Height, 2)));
        }
        Assert.Equal([10.7, 21.3, 32, 42.7, 42.7, 42.7], speeds, (a, b) => Math.Abs(a - b) < 1.2);
        for (int i = 0; i < 4; i++)
            Tick(ref s, 0, 0, 0, view, in Winged);
        int height = s.Height;
        Assert.True(height > 100);
        for (int i = 0; i < 20; i++)
            Tick(ref s, 0, 0, 0, view, in Winged);
        Assert.Equal(height, s.Height);
        MotionParams grounded = Winged with { Floats = false }; // the wings are gone
        for (int i = 0; i < 20; i++)
            Tick(ref s, 0, 0, 127, view, in grounded);
        Assert.Equal(0, s.Height);
    }

    [Fact]
    public void ADriftGoesUpAndDownToo()
    {
        LevelsView view = new LevelsView().Space(5, 5, 2).Space(6, 5, 2).Space(7, 5, 2).Space(6, 5, 3).Space(7, 5, 3);
        MotionState s = At(5 * Tile, 5 * Tile);
        MotionParams drift = Weightless with { DriftX = 20 * Flow.Unit, DriftZ = 16 * Flow.Unit };
        var events = new MotionEvents();
        for (int i = 0; i < 20; i++)
            MotionStep.Step(ref s, Wish(0, 0, 0), in drift, view, events);
        Assert.Equal((5 * Tile + 400, 2, 64), (s.X, s.Z, s.Height));
    }

    [Fact]
    public void WhatPullsItUpLiftsOneOffItsFeetAndLetsItFall()
    {
        LevelsView view = new LevelsView().Hole(5, 5, 2).Hole(6, 5, 2).Hole(5, 5, 3).Hole(6, 5, 3);
        MotionState s = At(5 * Tile, 5 * Tile, driver: MotionDriver.Grounded);
        MotionParams player = Winged with { Floats = false };
        s.Flow = Flow.Steady(4, 0, 12);
        for (int i = 0; i < 25; i++)
            Tick(ref s, 0, 127, 0, view, in player); // (in the air its feet find nothing)
        Assert.Equal((5 * Tile + 100, 5 * Tile, 2, 44), (s.X, s.Y, s.Z, s.Height));
        s.Flow = default;
        for (int i = 0; i < 40; i++)
            Tick(ref s, 0, 0, 0, view, in player);
        Assert.Equal((1, 0), (s.Z, s.Height));
    }

    [Fact]
    public void OneOnItsFeetDoesNotHeedTheWishUp()
    {
        LevelsView view = new LevelsView().Hole(6, 5, 2).Table(7, 5).Stairs(5, 7, 1, MotionDir.North);
        MotionParams player = Winged with { Floats = false };
        var rng = new Random(7);
        MotionState a = At(5 * Tile, 5 * Tile, driver: MotionDriver.Grounded), b = a;
        for (int i = 0; i < 400; i++)
        {
            (int x, int y) = i % 12 == 0 ? (rng.Next(-127, 128), rng.Next(-127, 128)) : (90, 90);
            Tick(ref a, x, y, 0, view, in player);
            Tick(ref b, x, y, rng.Next(-127, 128), view, in player);
            Assert.Equal(a, b);
        }
    }

    [Fact]
    public void AnotherBodyIsMetAtItsHeightOnTheNextLevelToo()
    {
        LevelsView view = new LevelsView().Hole(5, 5, 2);
        view.Bodies.Add((2, new CapsuleObstacle(9, 5 * Tile, 5 * Tile, 0.175f, 40)));
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 0, 0, 127, view, in Weightless);
        Assert.Equal((1, Tile + 40 - Body), (s.Z, s.Height)); // its head under the other's feet
    }

    // Bodies that fly at random through random levels: never inside a thing or under a floor, no jump, and a client a few ticks behind foretells every step.
    [Fact]
    public void OnRandomMapsNothingJumpsNothingIsEnteredAndTheClientForetellsIt()
    {
        var rng = new Random(20281229);
        int levels = 0, stairs = 0;
        for (int map = 0; map < 200; map++)
        {
            var view = new LevelsView(3, 8) { LevelHeight = map % 3 == 0 ? 384 : 256 };
            for (int i = 0; i < 40; i++)
            {
                (int x, int y, int z) = (rng.Next(1, 9), rng.Next(1, 9), rng.Next(1, 4));
                if (view[x, y, z] is { Through: true } or { Rise: > 0 } || view[x, y, z].Boxes.Length > 0)
                    continue;
                switch (rng.Next(7))
                {
                    case 0: view.Table(x, y, z, rng.Next(80, 140)); break;
                    case 1: view.Box(x, y, z, rng.Next(40, 257), rng.Next(-128, 0), rng.Next(-128, 0), rng.Next(1, 129), rng.Next(1, 129)); break;
                    case 2: view.Wall(x, y, z); break;
                    case 3 when z > 1: view.Hole(x, y, z); break;
                    case 4 or 5 when z > 1: view.Space(x, y, z); break;
                    case 6 when z < 3 && view[x, y, z + 1].Boxes.Length == 0: view.Stairs(x, y, z, new[] { MotionDir.North, MotionDir.South, MotionDir.East, MotionDir.West }[rng.Next(4)]); break;
                }
            }
            for (int flight = 0; flight < 6; flight++)
            {
                int way = flight < 3 ? 45 : 92; // a tick, at the most
                MotionParams parameters = ((flight % 3) switch { 0 => Weightless, 1 => Winged, _ => Ghost }) with { TilesPerTick = flight < 3 ? 1f / 6f : 0.35f };
                MotionState start;
                do
                    start = At(rng.Next(1, 9) * Tile, rng.Next(1, 9) * Tile, rng.Next(1, 4), 0, flight % 3 == 0 ? MotionDriver.ZeroG : MotionDriver.Grounded);
                while (view[start.TileX, start.TileY, start.Z] is { Boxes.Length: > 0 } or { Rise: > 0 });
                MotionState server = start;
                var client = new MotionPredictor(in start);
                var late = new Queue<MotionInput>();
                (int mx, int my, int mz) = (0, 0, 0);
                for (int tick = 0; tick < 120; tick++)
                {
                    if (tick % 12 == 0)
                        (mx, my, mz) = (rng.Next(-127, 128), rng.Next(-127, 128), rng.Next(-127, 128));
                    late.Enqueue(client.Push((sbyte)mx, (sbyte)my, 0, MotionInputFlags.None, in parameters, view, null, (sbyte)mz));
                    if (late.Count < 4)
                        continue;
                    MotionInput frame = late.Dequeue();
                    MotionState before = server;
                    var events = new MotionEvents();
                    MotionStep.Step(ref server, in frame, in parameters, view, events);
                    client.Reconcile(in server, frame.Seq, in parameters, view);
                    levels += server.Z != before.Z ? 1 : 0;
                    stairs += parameters.NoClip || view[server.TileX, server.TileY, server.Z].Rise == 0 ? 0 : 1;
                    Assert.InRange(server.Height, 0, view.LevelHeight - 1);
                    int moved = World(in server, view) - World(in before, view), most = way + way * view.LevelHeight / Tile;
                    Assert.True(Math.Abs(moved) <= most, $"map {map} flight {flight} tick {tick}: {moved} from {(before.X, before.Y, before.Z, before.Height)} to {(server.X, server.Y, server.Z, server.Height)}, wish {(mx, my, mz)}");
                    Assert.InRange(server.X, Tile / 2 + 1, 8 * Tile + 127);
                    Assert.InRange(server.Y, Tile / 2 + 1, 8 * Tile + 127);
                    if (!parameters.NoClip)
                    {
                        // (off the middle of a flight of stairs it ducks, and sinks)
                        if (Fits(in before, view) && view[before.TileX, before.TileY, before.Z].Rise == 0)
                            Assert.True(Fits(in server, view), $"map {map} flight {flight} tick {tick}: its head is in the ceiling, {(server.X, server.Y, server.Z, server.Height)} from {(before.X, before.Y, before.Z, before.Height)}");
                        AssertOutside(in server, view, $"map {map} flight {flight} tick {tick}, from {(before.X, before.Y, before.Z, before.Height)}, wish {(mx, my, mz)}");
                    }
                }
                Assert.Equal((0, 0), (client.Counters.Mismatches, client.Counters.Corrections));
            }
        }
        Assert.True(levels > 1500 && stairs > 500, $"{levels} changes of level, {stairs} ticks over stairs");
    }

    private static bool Fits(in MotionState s, LevelsView view)
        => s.Height + Body <= view.LevelHeight || view[s.TileX, s.TileY, s.Z].Rise != 0 || view[s.TileX, s.TileY, s.Z + 1].Through;

    [Fact]
    public void UnderACeilingItDoesNotFitItSinks()
    {
        var view = new LevelsView();
        MotionState s = At(5 * Tile, 5 * Tile, height: 100);
        Tick(ref s, 0, 0, 0, view, in Weightless);
        Assert.Equal(84, s.Height);
        for (int i = 0; i < 10; i++)
            Tick(ref s, 0, 0, 127, view, in Winged);
        Assert.Equal(Tile - Body, s.Height);
    }

    // The middle of a body is in no box of its height, and over the slope of its stairs.
    private static void AssertOutside(in MotionState s, LevelsView view, string when)
    {
        (int, int, int, int) at = (s.X, s.Y, s.Z, s.Height);
        WalkTile tile = view[s.TileX, s.TileY, s.Z];
        (int x, int y) = (s.X - s.TileX * Tile, s.Y - s.TileY * Tile);
        foreach (WalkBox box in tile.Boxes)
            Assert.False(x > box.West && x < box.East && y > box.South && y < box.North && s.Height < Math.Min((int)box.Top, view.LevelHeight), $"{at} is in {box}: {when}");
        int along = 128 + tile.Rise switch { MotionDir.North => y, MotionDir.South => -y, MotionDir.East => x, MotionDir.West => -x, _ => -128 };
        Assert.True(s.Height >= along * view.LevelHeight / Tile, $"{at} is under the slope: {when}");
    }
}
