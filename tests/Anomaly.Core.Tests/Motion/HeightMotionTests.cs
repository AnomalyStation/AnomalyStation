using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>How high a body is (docs/ai/specs/real-3d-bodies.md, part B): on and off tables, up and down stairs, through holes, under rims.</summary>
public class HeightMotionTests
{
    private const int Radius = 45, Tile = 256, Table = GridView.TableTop;

    // A player's run at the server's usual speed, with its ramp.
    private static readonly MotionParams Player = Run with { TilesPerTick = 1f / 6f, Feel = new MoveFeel(4, 3, 0f, 0f) };

    private static MotionState At(int x, int y, int z = 1, int height = 0)
    {
        MotionState s = MotionState.AtTile(0, 0, z);
        (s.X, s.Y, s.Height) = (x, y, height);
        return s;
    }

    // How high in the world.
    private static int World(in MotionState s, ICollisionView view) => s.Z * view.LevelHeight + s.Height;

    // A client's tick: the step and its change of level.
    private static MotionEvents Tick(ref MotionState s, sbyte x, sbyte y, ICollisionView view, MotionParams? parameters = null)
    {
        var events = new MotionEvents();
        MotionParams p = parameters ?? Player;
        MotionStep.Step(ref s, Frame(x, y), in p, view, events);
        MotionStep.ChangeLevel(ref s, events, 0, in p, view);
        return events;
    }

    [Fact]
    public void OffATableItFallsAsThingsFallAndRunsOnWithItsSpeed()
    {
        var view = new LevelsView().Table(5, 5);
        MotionState s = At(5 * Tile, 5 * Tile, height: Table);
        int inTheAir = 0, last = s.X;
        for (int i = 0; i < 30; i++)
        {
            Tick(ref s, 127, 0, view);
            if (s.VelH != 0)
            {
                inTheAir++;
                Assert.True(s.X >= 5 * Tile + 128 + Radius, "it left the table with its whole width");
                Assert.InRange(s.X - last, 42, 43); // its speed is kept
            }
            last = s.X;
        }
        Assert.InRange(inTheAir, 7, 9); // 0.85 m at 9.8 m/s2: 0.42 s
        Assert.Equal(0, s.Height);
    }

    [Fact]
    public void InTheAirItCannotSteer()
    {
        var view = new LevelsView().Table(5, 5);
        MotionState s = At(5 * Tile, 5 * Tile, height: Table);
        while (s.VelH == 0)
            Tick(ref s, 127, 0, view);
        (int y, int speed) = (s.Y, s.VelX);
        do
        {
            Assert.Equal((y, speed), (s.Y, s.VelX));
            Tick(ref s, -127, 127, view);
        }
        while (s.VelH != 0);
        for (int i = 0; i < 6; i++)
            Tick(ref s, -127, 127, view);
        Assert.True(s.Y > y && s.VelX < 0, "on the ground it can again");
    }

    [Theory]
    [InlineData(Table + MotionStep.StepUp, true)] // a crate a step higher
    [InlineData(Table - 60, true)] // a low thing beside the table: down onto it
    [InlineData(Table + MotionStep.StepUp + 1, false)]
    public void FromATableItStepsOntoWhatIsAboutAsHigh(int top, bool on)
    {
        var view = new LevelsView().Table(5, 5).Box(6, 5, 1, top);
        MotionState s = At(5 * Tile, 5 * Tile, height: Table);
        for (int i = 0; i < 20; i++)
            Tick(ref s, s.X < 6 * Tile - 100 ? (sbyte)60 : (sbyte)0, 0, view);
        Assert.Equal(on, s.X > 6 * Tile - 100);
        Assert.Equal(on ? top : Table, s.Height);
        if (!on)
            Assert.Equal(5 * Tile + 128 - Radius, s.X);
    }

    [Fact]
    public void FromTheFloorItStepsOntoNothing()
    {
        var view = new LevelsView().Box(6, 5, 1, 20);
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 8; i++)
            Tick(ref s, 127, 0, view);
        Assert.Equal((5 * Tile + 128 - Radius, 0), (s.X, s.Height));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(43)]
    [InlineData(85)]
    public void OverABedItGoesUpAndDownAndNothingHoldsItUp(int speed)
    {
        var view = new LevelsView().Box(6, 5, 1, 72, west: -48, east: 48, kind: BoxKind.Low | BoxKind.Things);
        MotionParams player = Player with { TilesPerTick = (float)speed / Tile };
        MotionState s = At(5 * Tile, 5 * Tile);
        int highest = 0;
        for (int i = 0; i < 40; i++)
        {
            MotionState before = s;
            Tick(ref s, 127, 0, view, player);
            Assert.Equal(0, s.VelH); // it does not leave the ground
            Assert.InRange(s.Height - before.Height, -18, 18);
            if (i > 5)
                Assert.InRange(s.X - before.X, speed - 1, speed + 1);
            highest = Math.Max(highest, s.Height);
        }
        Assert.InRange(highest, speed == 20 ? 72 : 18, 72);
        Assert.Equal(0, s.Height);
    }

    [Fact]
    public void WhoIsPutOnABedStandsOnItAndWhoStandsBesideItDoesNot()
    {
        var view = new LevelsView().Box(6, 5, 1, 72, west: -48, east: 48, kind: BoxKind.Low);
        Assert.Equal(72, MotionStep.RestHeight(view, 6 * Tile, 5 * Tile, 1, in Player));
        Assert.Equal(0, MotionStep.RestHeight(view, 6 * Tile - 48 - Radius + 5, 5 * Tile, 1, in Player));
        MotionState falls = At(6 * Tile, 5 * Tile, height: 200);
        for (int i = 0; i < 12; i++)
            Tick(ref falls, 0, 0, view);
        Assert.Equal((72, 0), (falls.Height, falls.VelH));
    }

    [Fact]
    public void UpSmallStepsItRunsOntoAPlatformWithoutAStop()
    {
        var view = new LevelsView().Box(6, 5, 1, 48, west: -2, east: 63, kind: BoxKind.Low).Box(6, 5, 1, 96, west: 63, east: 128, kind: BoxKind.Low).Table(7, 5, top: 96).Table(8, 5, top: 96)
            .Table(9, 5, top: 96);
        foreach (int speed in new[] { 15, 43, 85 })
            for (int from = 0; from < speed; from += 3)
            {
                MotionParams player = Player with { TilesPerTick = (float)speed / Tile };
                MotionState s = At(5 * Tile + from, 5 * Tile);
                while (s.X < 8 * Tile)
                {
                    int before = s.X;
                    Tick(ref s, 127, 0, view, player);
                    Assert.True(s.X - before >= speed - 1 || before < 5 * Tile + 4 * speed, $"at {speed} from {from} it is held up at {before - 7 * Tile}");
                }
                Assert.Equal((96, 0), (s.Height, s.VelH));
            }
    }

    [Fact]
    public void FromABedItStepsOntoATableBesideIt()
    {
        var view = new LevelsView().Box(6, 5, 1, 72, kind: BoxKind.Low).Table(7, 5, top: 96);
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 20; i++)
            Tick(ref s, s.X < 7 * Tile ? (sbyte)127 : (sbyte)0, 0, view);
        Assert.True(s.X >= 7 * Tile);
        Assert.Equal(96, s.Height);
    }

    [Fact]
    public void ACrateThatShutsOrOpensUnderItTakesItUpAndDown()
    {
        var view = new LevelsView();
        MotionState s = At(5 * Tile, 5 * Tile);
        foreach (int top in new[] { 16, 80, 16 })
        {
            view[5, 5, 1] = new WalkTile([new WalkBox(-64, -50, 64, 50, 0, (short)top, Kind: BoxKind.Climbed, Thing: 1)]);
            for (int i = 0; i < 4; i++)
            {
                Tick(ref s, 0, 0, view);
                Assert.Equal(0, s.VelH);
            }
            Assert.Equal(top, s.Height);
        }
    }

    [Fact]
    public void WhoRunsUnderATableIsNotLiftedOntoIt()
    {
        var view = new LevelsView();
        view[5, 5, 1] = new WalkTile([new WalkBox(-128, -128, 128, 128, 0, 96, Passes: 1, BoxKind.Climbed, 1)]);
        MotionParams mouse = Player with { Radius = 0.1f, Passes = 1 };
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 5; i++)
            Tick(ref s, 60, 0, view, mouse);
        Assert.Equal(0, s.Height);
        Assert.Equal(0, MotionStep.RestHeight(view, 5 * Tile, 5 * Tile, 1, in mouse));
    }

    [Fact]
    public void ThroughWhatStopsOnlyThingsItWalksOnTheFloor()
    {
        var view = new LevelsView().Box(6, 5, 1, 120, west: -48, east: 48, south: -48, north: 48, kind: BoxKind.Things);
        Assert.True(view[6, 5, 1].StopsThings && view[6, 5, 1].Boxes.Length == 0 && view[6, 5, 1].All.Length == 1);
        MotionState s = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 12; i++)
        {
            Tick(ref s, 127, 0, view);
            Assert.Equal(0, s.Height);
        }
        Assert.True(s.X > 6 * Tile + 100);
    }

    [Fact]
    public void WhatIsOverTheHeadIsNotInTheWay()
    {
        var view = new LevelsView().Box(6, 5, 1, Tile, bottom: MotionStep.BodyHeight).Table(5, 5);
        MotionState low = At(5 * Tile, 6 * Tile), high = At(5 * Tile, 5 * Tile, height: Table);
        low.Y = 5 * Tile + 300; // beside the table
        view.Box(6, 6, 1, Tile, bottom: MotionStep.BodyHeight);
        for (int i = 0; i < 12; i++)
        {
            Tick(ref low, 127, 0, view);
            Tick(ref high, 127, 0, view);
        }
        Assert.True(low.X > 6 * Tile);
        Assert.Equal(5 * Tile + 128 - Radius, high.X); // one on the table meets it
    }

    [Fact]
    public void WhenTheTableUnderItIsGoneItFalls()
    {
        var view = new LevelsView().Table(5, 5);
        MotionState s = At(5 * Tile, 5 * Tile, height: Table);
        Tick(ref s, 0, 0, view);
        Assert.Equal(Table, s.Height);
        view[5, 5, 1] = WalkTile.Empty;
        int ticks = 0;
        for (; s.Height > 0; ticks++)
            Tick(ref s, 0, 0, view);
        Assert.InRange(ticks, 7, 9);
        Assert.Equal((5 * Tile, 5 * Tile, 0), (s.X, s.Y, s.VelH));
    }

    [Theory]
    [InlineData(MotionDir.North, 256)]
    [InlineData(MotionDir.East, 256)]
    [InlineData(MotionDir.South, 384)]
    [InlineData(MotionDir.West, 512)]
    public void UpAndDownTheStairsItNeverJumpsNorFalls(byte up, int level)
    {
        // the flight ends at a wall, as tg's do; over that wall is the floor of the level above
        var view = new LevelsView { LevelHeight = level }.Stairs(8, 8, 1, up);
        (int tx, int ty) = TileFaces.Neighbour(8, 8, up);
        view.Wall(tx, ty);
        (int dx, int dy) = (tx - 8, ty - 8);
        MotionState s = At((8 - 2 * dx) * Tile, (8 - 2 * dy) * Tile);
        int last = World(in s, view), most = 43 * level / Tile + 2;
        for (int i = 0; i < 26; i++)
        {
            Tick(ref s, (sbyte)(127 * dx), (sbyte)(127 * dy), view);
            Assert.InRange(World(in s, view) - last, 0, most);
            Assert.Equal(0, s.VelH);
            last = World(in s, view);
        }
        Assert.Equal((2, 0), (s.Z, s.Height));
        Assert.True((s.X - 8 * Tile) * dx + (s.Y - 8 * Tile) * dy > Tile, "it walked on upstairs");
        for (int i = 0; i < 30; i++)
        {
            Tick(ref s, (sbyte)(-127 * dx), (sbyte)(-127 * dy), view);
            Assert.InRange(World(in s, view) - last, -most, 0);
            Assert.Equal(0, s.VelH);
            last = World(in s, view);
        }
        Assert.Equal((1, 0), (s.Z, s.Height));
        Assert.True((s.X - 8 * Tile) * dx + (s.Y - 8 * Tile) * dy < -Tile, "and downstairs off the flight");
    }

    [Fact]
    public void AFlightIsClosedAtItsSidesAndItsBack()
    {
        var view = new LevelsView().Stairs(8, 8, 1, MotionDir.North);
        MotionState side = At(7 * Tile, 8 * Tile), back = At(8 * Tile, 10 * Tile), low = At(7 * Tile, 7 * Tile);
        for (int i = 0; i < 12; i++)
        {
            Tick(ref side, 127, 0, view);
            Tick(ref back, 0, -127, view);
            Tick(ref low, 127, 0, view);
        }
        Assert.Equal((8 * Tile - 128 - Radius, 0), (side.X, side.Height));
        Assert.Equal((8 * Tile + 128 + Radius, 0), (back.Y, back.Height));
        Assert.True(low.X > 8 * Tile + 128 && low.Height == 0, "past its low end one walks by");
    }

    [Fact]
    public void OnTwoFlightsSideBySideOneChangesOver()
    {
        var view = new LevelsView().Stairs(8, 8, 1, MotionDir.North).Stairs(9, 8, 1, MotionDir.North);
        MotionState s = At(8 * Tile, 7 * Tile + 100);
        for (int i = 0; i < 9; i++)
            Tick(ref s, 100, 78, view);
        Assert.Equal(9, s.TileX);
        Assert.Equal((s.Y - (8 * Tile - 128), 0), (s.Height, s.VelH));
        Assert.InRange(s.Height, 60, 250);
    }

    [Fact]
    public void OffTheSideOfAFlightItFallsBesideIt()
    {
        var view = new LevelsView().Stairs(8, 8, 1, MotionDir.North);
        MotionState low = At(8 * Tile, 8 * Tile - 28), high = At(8 * Tile, 8 * Tile + 60);
        Tick(ref low, 0, 0, view);
        Tick(ref high, 0, 0, view);
        Assert.Equal((100, 188), (low.Height, high.Height));
        for (int i = 0; i < 20; i++)
        {
            Tick(ref low, 127, 0, view);
            Tick(ref high, 127, 0, view);
        }
        Assert.Equal((1, 0), (low.Z, low.Height));
        Assert.True(low.X > 9 * Tile);
        Assert.Equal((8 * Tile + 128 - Radius, 188), (high.X, high.Height)); // the floor above is beside its chest
    }

    [Fact]
    public void ThroughAHoleItFallsToTheLevelBelow()
    {
        var view = new LevelsView().Hole(8, 5, 3).Hole(8, 5, 2);
        MotionState s = At(7 * Tile, 5 * Tile, 3);
        int last = World(in s, view), ticks = 0;
        for (int i = 0; i < 42; i++)
        {
            Tick(ref s, 20, 0, view);
            int fell = last - World(in s, view);
            Assert.InRange(fell, 0, 80); // no jump, and no stop at the level in between
            if (s.VelH != 0)
                ticks++;
            last = World(in s, view);
        }
        Assert.Equal((1, 0), (s.Z, s.Height));
        Assert.InRange(ticks, 17, 19); // 4 m at 9.8 m/s2: 0.9 s
        Assert.True(s.X > 8 * Tile, "it kept its speed");
    }

    [Fact]
    public void AFallTakesAsLongAsItShouldAndTheRimLetsGoOfTheBody()
    {
        var view = new LevelsView().Hole(8, 5, 2);
        MotionState s = At(8 * Tile - 128 + 2, 5 * Tile, 2); // its middle has just come over the hole
        s.Z = 1;
        s.Height = Tile;
        int ticks = 0;
        do
        {
            Tick(ref s, 0, 0, view);
            ticks++;
            if (2 * s.Height < Tile)
                Assert.True(s.X - (8 * Tile - 128) >= Radius, "half way down it is clear of the floor it stood on");
        }
        while (s.VelH != 0);
        Assert.InRange(ticks, 12, 14); // 2 m: 0.64 s
        Assert.Equal((1, 0), (s.Z, s.Height));
    }

    [Fact]
    public void ANarrowHoleHoldsTheBodyInItsShaft()
    {
        var view = new LevelsView().Hole(8, 5, 2);
        MotionState s = At(8 * Tile, 5 * Tile, 1, Tile);
        (s.VelX, s.VelY) = (200 * 256, 90 * 256); // thrown at its side faster than any run
        Tick(ref s, 0, 0, view, Player with { CanMove = false });
        Assert.InRange(s.X, 8 * Tile, 8 * Tile + 128 - Radius);
        Assert.InRange(s.Y, 5 * Tile, 5 * Tile + 128 - Radius);
    }

    [Fact]
    public void WhatFloatsStaysOverAHoleAndWhatTgHoldsStandsThere()
    {
        var view = new LevelsView().Hole(8, 5, 2);
        MotionState flyer = At(7 * Tile, 5 * Tile, 2);
        for (int i = 0; i < 6; i++)
            Tick(ref flyer, 127, 0, view, Player with { Floats = true });
        Assert.Equal((2, 0, 8), (flyer.Z, flyer.Height, flyer.TileX));

        MotionState held = At(8 * Tile, 5 * Tile, 2, 20);
        held.VelH = -9 * MotionStep.Gravity;
        MotionStep.Step(ref held, Frame(0, 0), in Player, view, null);
        Assert.True(held.Height < 0 && held.VelH < 0, "it is on its way through the floor that is not there");
        MotionStep.Step(ref held, Frame(127, 0), in Player, view, null); // and nobody took it down
        Assert.Equal((2, 0, 0), (held.Z, held.Height, held.VelH));
        Assert.True(held.VelX > 0);
    }

    [Fact]
    public void ALiftOrALadderPutsItOntoTheFloor()
    {
        var view = new LevelsView().Hole(5, 5, 2).Table(6, 5, 2);
        MotionState up = At(5 * Tile + 30, 5 * Tile, 1, Table), down = At(5 * Tile, 5 * Tile, 2), onto = At(5 * Tile, 5 * Tile, 1);
        MotionStep.Displace(ref up, 5, 5, 2, 3, view, in Player);
        MotionStep.Displace(ref down, 5, 5, 1, 3, view, in Player);
        MotionStep.Displace(ref onto, 6, 5, 2, 3, view, in Player);
        Assert.Equal((5 * Tile + 30, 2, 0), (up.X, up.Z, up.Height));
        Assert.Equal((1, 0, 0), (down.Z, down.Height, down.VelH));
        Assert.Equal((2, Table), (onto.Z, onto.Height));
    }

    [Fact]
    public void AnotherBodyIsInTheWayOnlyAtItsHeight()
    {
        var view = new LevelsView().Table(5, 5).Table(6, 5).Table(7, 5);
        view.Bodies.Add((1, new CapsuleObstacle(9, 6 * Tile, 5 * Tile, MotionMath.DefaultRadius, 0))); // under the tables
        MotionState s = At(5 * Tile, 5 * Tile, height: Table);
        for (int i = 0; i < 8; i++)
            Tick(ref s, 127, 0, view);
        Assert.Equal(6 * Tile - 2 * Radius, s.X); // half their heights overlap
        view.Bodies[0] = (1, view.Bodies[0].Body with { Height = Table - MotionStep.BodyHeight - MotionStep.StepUp });
        for (int i = 0; i < 8; i++)
            Tick(ref s, 127, 0, view);
        Assert.True(s.X > 6 * Tile + Radius);
    }

    // What the server does with a step: tg moves the mob by the crossings, one by one, and the body follows it (LocomotionSeam).
    private static void Follow(ref MotionState s, MotionEvents events, in MotionParams parameters, LevelsView view)
    {
        for (int i = 0; i < events.Count; i++)
        {
            MotionEvent e = events[i];
            if (e.Kind != MotionEventKind.Crossed)
                continue;
            if (view[e.FromX, e.FromY, s.Z].Rise == e.Dir && view[e.FromX, e.FromY, s.Z + 1].Open)
            {
                MotionStep.Displace(ref s, e.ToX, e.ToY, s.Z + 1, 3, view, in parameters); // its stairs' zMove
                return;
            }
            if (s.VelH == 0 && view[e.ToX, e.ToY, s.Z].Open)
            {
                MotionStep.Displace(ref s, e.ToX, e.ToY, s.Z - 1, 3, view, in parameters, falls: true); // its zFall
                return;
            }
        }
        if (s.VelH < 0 && s.Height <= 0 && view[s.TileX, s.TileY, s.Z].Open)
            MotionStep.Displace(ref s, s.TileX, s.TileY, s.Z - 1, 3, view, in parameters, falls: true);
    }

    [Fact]
    public void OnRandomMapsTheServersWayIsTheClientsGuessAndNothingJumps()
    {
        var rng = new Random(20281229);
        int levels = 0, falls = 0, tops = 0, steps = 0;
        for (int map = 0; map < 300; map++)
        {
            var view = new LevelsView(3, 8) { LevelHeight = map % 3 == 0 ? 384 : 256 };
            for (int i = 0; i < 22; i++)
            {
                (int x, int y, int z) = (rng.Next(1, 9), rng.Next(1, 9), rng.Next(1, 4));
                if (view[x, y, z] is { Open: true } or { Rise: > 0 } || view[x, y, z].Boxes.Length > 0)
                    continue;
                switch (rng.Next(6))
                {
                    case 0: view.Table(x, y, z, rng.Next(80, 140)); break;
                    case 1: view.Box(x, y, z, rng.Next(40, 257), rng.Next(-128, 0), rng.Next(-128, 0), rng.Next(1, 129), rng.Next(1, 129)); break;
                    case 2: view.Wall(x, y, z); break;
                    case 3 when z > 1: view.Hole(x, y, z); break;
                    case 4 or 5 when z < 3 && view[x, y, z + 1].Boxes.Length == 0: view.Stairs(x, y, z, new[] { MotionDir.North, MotionDir.South, MotionDir.East, MotionDir.West }[rng.Next(4)]); break;
                }
            }
            for (int walk = 0; walk < 6; walk++)
            {
                MotionState server = MotionState.AtTile(rng.Next(1, 9), rng.Next(1, 9), 3);
                server.Height = MotionStep.RestHeight(view, server.X, server.Y, 3, in Player);
                MotionState client = server;
                (sbyte mx, sbyte my) = (0, 0);
                for (int tick = 0; tick < 120; tick++)
                {
                    if (tick % 15 == 0)
                        (mx, my) = ((sbyte)rng.Next(-127, 128), (sbyte)rng.Next(-127, 128));
                    MotionState before = server;
                    var events = new MotionEvents();
                    MotionStep.Step(ref server, Frame(mx, my), in Player, view, events);
                    Follow(ref server, events, in Player, view);
                    Tick(ref client, mx, my, view);
                    Assert.Equal(server, client);

                    steps++;
                    levels += server.Z != before.Z ? 1 : 0;
                    falls += server.VelH != 0 ? 1 : 0;
                    tops += server.Height > 0 && server.VelH == 0 ? 1 : 0;
                    int moved = World(in server, view) - World(in before, view);
                    Assert.InRange(moved, (server.VelH >> 8) - 45 * view.LevelHeight / Tile - MotionStep.StepUp, 45 * view.LevelHeight / Tile + MotionStep.StepUp);
                    Assert.InRange(server.X, Tile / 2, 8 * Tile + 127);
                    Assert.InRange(server.Y, Tile / 2, 8 * Tile + 127);
                }
            }
        }
        Assert.True(levels > 400 && falls > 2000 && tops > 2000, $"{steps} steps: {levels} changes of level, {falls} in the air, {tops} on top of something");
    }
}
