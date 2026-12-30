using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>How high and how wide a body is where it is (MotionStep.SizeAt): under low ceilings, up stairs, through holes, on tables, lying.</summary>
public class BodySizeTests
{
    private const int Tile = MotionMath.SubunitsPerTile, Queen = 384, Small = Tile - MotionStep.HeadGap, Wide = 115;

    private static readonly MotionParams Run = MotionParams.DefaultRun with { TilesPerTick = 0.1f }, Weightless = Run with { TilesPerTick = 1f / 6f };

    private static int SizeAt(LevelsView view, int x, int y, int z = 1, int height = 0, int tall = Queen, int radius = Wide) => MotionStep.SizeAt(view, x, y, z, height, radius, tall);

    // Rooms of one level west of x = 10, a hall of two levels east of it.
    private static LevelsView Hall()
    {
        var view = new LevelsView();
        for (int x = 10; x <= 20; x++)
            for (int y = 1; y <= 20; y++)
                view.Hole(x, y, 2);
        return view;
    }

    [Fact]
    public void AHighBodyShrinksUnderALowCeilingAndGrowsInAHall()
    {
        LevelsView view = Hall();
        Assert.Equal(Small, SizeAt(view, 5 * Tile, 5 * Tile));
        Assert.Equal(Queen, SizeAt(view, 14 * Tile, 5 * Tile));
        int border = 10 * Tile - 128;
        Assert.Equal(Queen, SizeAt(view, border + Wide, 5 * Tile)); // it is over the hall's floor only
        Assert.Equal(Small, SizeAt(view, border + Wide - 1, 5 * Tile)); // its side is in the low room
        Assert.Equal(Queen, SizeAt(Hall().Wall(9, 5), border + Wide - 1, 5 * Tile)); // nothing of it is in a wall
        Assert.Equal(510, SizeAt(view, 14 * Tile, 5 * Tile, tall: 510)); // two levels hold it
        Assert.Equal(2 * Tile - 100 - MotionStep.HeadGap, SizeAt(view, 14 * Tile, 5 * Tile, height: 100, tall: 510)); // the hall's own ceiling
        foreach (int tall in new[] { 2, 60, MotionStep.BodyHeight, Small })
            Assert.Equal(tall, SizeAt(view, 5 * Tile, 5 * Tile, height: 90, tall: tall)); // any room holds these
        Assert.Equal(Tile, SizeAt(view, 5 * Tile, 5 * Tile, tall: Tile)); // an exosuit just fits
        Assert.Equal(Small, SizeAt(view, 5 * Tile, 5 * Tile, height: 4, tall: Tile));
    }

    [Fact]
    public void WhereALevelIsHigherItIsHigher()
    {
        var view = new LevelsView { LevelHeight = 2 * Tile };
        Assert.Equal(Queen, SizeAt(view, 5 * Tile, 5 * Tile));
        CapsuleObstacle pressed = MotionStep.Fitted(view, new CapsuleObstacle(9, 5 * Tile, 5 * Tile, 0.45f, 200, Queen), 1, out int size);
        Assert.Equal((Queen, 2 * Tile - 200, 0.45f), (size, pressed.Tall, pressed.Radius));
    }

    [Fact]
    public void OnAFlightOfStairsItIsAsSmallAsAtTheTwoEnds()
    {
        LevelsView view = new LevelsView().Stairs(5, 5, 1, MotionDir.North);
        void Is(int size)
        {
            for (int height = 0; height < Tile; height += 15)
                Assert.Equal(size, SizeAt(view, 5 * Tile, 5 * Tile - 128 + height, height: height));
        }
        Is(Small);
        view.Hole(5, 4, 2).Hole(5, 5, 3); // out of a hall
        Is(Small);
        view.Hole(5, 6, 3); // onto a landing in a hall
        Is(Queen);
        view.Wall(4, 5); // a wall beside the flight
        Is(Queen);
    }

    [Fact]
    public void ItsWidthFollowsItsHeight()
    {
        LevelsView view = Hall().Wall(5, 7).Wall(14, 7);
        MotionParams queen = Run with { Radius = MotionMath.ToTiles(Wide), Tall = Queen };
        MotionState low = At(5 * Tile, 5 * Tile), high = At(14 * Tile, 5 * Tile);
        for (int i = 0; i < 60; i++)
        {
            Tick(ref low, 0, 127, view, in queen);
            Tick(ref high, 0, 127, view, in queen);
        }
        Assert.InRange(7 * Tile - 128 - Wide * Small / Queen - low.Y, 0, 1);
        Assert.InRange(7 * Tile - 128 - Wide - high.Y, 0, 1);
        CapsuleObstacle there = MotionStep.Fitted(view, new CapsuleObstacle(9, 5 * Tile, 5 * Tile, 0.45f, 0, Queen), 1, out _);
        Assert.Equal((Small, MotionMath.ToTiles(MotionMath.Quantize(0.45f) * Small / Queen)), (there.Tall, there.Radius)); // (in whole subunits: a client knows no other width)
    }

    [Fact]
    public void OneThatGrowsBesideAWallIsNotThrownOut()
    {
        LevelsView view = Hall(); // a wall along the way from the low room into the hall, and the corner of the ceiling
        for (int x = 1; x <= 20; x++)
            view.Wall(x, 7);
        MotionParams queen = Run with { Radius = MotionMath.ToTiles(Wide), Tall = Queen };
        MotionState s = At(5 * Tile, 7 * Tile - 128 - Wide * Small / Queen);
        for (int i = 0; i < 120; i++)
        {
            MotionState before = s;
            Tick(ref s, 127, 0, view, in queen);
            Assert.InRange(s.X - before.X, 0, 26);
            Assert.InRange(before.Y - s.Y, 0, 26); // it slides off the next tile of the wall as off any corner, no faster than it walks
        }
        Assert.True(s.X > 14 * Tile, $"{s}");
        Assert.InRange(7 * Tile - 128 - Wide - s.Y, 0, 1);
    }

    [Fact]
    public void OnATableUnderTheCeilingItIsPressed()
    {
        var view = new LevelsView();
        CapsuleObstacle On(int height, int tall) => MotionStep.Fitted(view, new CapsuleObstacle(9, 5 * Tile, 5 * Tile, 0.175f, height, tall), 1, out _);
        Assert.Equal((MotionStep.BodyHeight, 0.175f), (On(60, MotionStep.BodyHeight).Tall, On(60, MotionStep.BodyHeight).Radius));
        Assert.Equal((Tile - 96, 0.175f), (On(96, MotionStep.BodyHeight).Tall, On(96, MotionStep.BodyHeight).Radius)); // as wide as ever
        Assert.Equal((Tile - 96, MotionMath.ToTiles(MotionMath.Quantize(0.175f) * Small / Queen)), (On(96, Queen).Tall, On(96, Queen).Radius));
        Assert.Equal(MotionStep.LeastRoom, On(250, MotionStep.BodyHeight).Tall);
        view.Hole(5, 5, 2);
        Assert.Equal(MotionStep.BodyHeight, On(96, MotionStep.BodyHeight).Tall);
    }

    [Fact]
    public void AHighOneFliesUpThroughAHoleIntoALowRoom()
    {
        LevelsView view = new LevelsView().Hole(5, 5, 2);
        MotionParams dragon = Weightless with { Radius = MotionMath.ToTiles(Wide), Tall = 396 };
        MotionState s = At(5 * Tile + 40, 5 * Tile - 30);
        s.Driver = MotionDriver.ZeroG;
        int top = 0;
        for (int i = 0; i < 60; i++)
        {
            Tick(ref s, 0, 0, view, in dragon, up: 127);
            int now = (s.Z - 1) * Tile + s.Height + SizeAt(view, s.X, s.Y, s.Z, s.Height, dragon.Tall);
            Assert.True(now <= 2 * Tile, $"{now} at {s}"); // its picture is never in the upper room's ceiling
            top = Math.Max(top, now);
        }
        Assert.Equal((2, MotionStep.HeadGap, 2 * Tile), (s.Z, s.Height, top));
    }

    [Fact]
    public void OneWhoLiesIsLow()
    {
        var view = new LevelsView();
        view.Box(6, 5, 1, Tile, bottom: 70);
        MotionState stands = At(5 * Tile, 5 * Tile), lies = stands with { Posture = Posture.Lying, Driver = MotionDriver.Prone };
        for (int i = 0; i < 40; i++)
        {
            Tick(ref stands, 127, 0, view, in Run);
            Tick(ref lies, 127, 0, view, in Run);
        }
        Assert.Equal(6 * Tile - 128 - 45, stands.X);
        Assert.True(lies.X > 7 * Tile, $"{lies}");
        MotionState drifts = At(5 * Tile, 8 * Tile) with { Posture = Posture.Lying, Driver = MotionDriver.ZeroG };
        for (int i = 0; i < 30; i++)
            Tick(ref drifts, 0, 0, view, in Weightless, up: 127);
        Assert.Equal(Tile - MotionStep.BodyHeight / 3, drifts.Height);
        Assert.Equal(Queen / 3, MotionStep.TallOf(Run with { Tall = Queen }, lying: true));
    }

    private static MotionState At(int x, int y) => MotionState.AtTile(1, 1, 1) with { X = x, Y = y };

    private static void Tick(ref MotionState s, sbyte x, sbyte y, LevelsView view, in MotionParams parameters, sbyte up = 0)
    {
        var events = new MotionEvents();
        MotionStep.Step(ref s, new MotionInput(1, x, y, 0, 0, up), in parameters, view, events);
        MotionStep.ChangeLevel(ref s, events, 0, in parameters, view);
    }
}
