using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DV915: a capsule walking at an angle into a closed door (<see cref="BoxKind.Door"/>) is held in front of it, drawn to the
/// doorway's middle, and walks in once it opens; against a wall the same walk still slides along it.
/// </summary>
public class DoorPressTests
{
    private static GridView Corridor(bool door)
    {
        var view = new GridView();
        for (int x = 1; x <= 20; x++)
            if (x != 5)
                view.Solid(x, 8);
        return door ? view.Door(5, 8) : view.Solid(5, 8);
    }

    [Fact]
    public void AnAngledWalkIntoAClosedDoorWaitsAtItAndEntersWhenItOpens()
    {
        GridView view = Corridor(door: true);
        MotionState s = MotionState.AtTile(4, 6, 1); // reaches the door's face in its column
        for (int i = 0; i < 40; i++)
            Step(ref s, Frame(70, 110), Run, view); // about 30 degrees east of north
        Assert.Equal(5, s.TileX);
        Assert.Equal(7, s.TileY);
        Assert.Equal(5 * MotionMath.SubunitsPerTile, s.X); // in the doorway's middle

        view.Open(5, 8);
        for (int i = 0; i < 10; i++)
            Step(ref s, Frame(70, 110), Run, view);
        Assert.True(s.TileY >= 8);
    }

    [Fact]
    public void TheSameWalkSlidesAlongAWall()
    {
        GridView view = Corridor(door: false);
        MotionState s = MotionState.AtTile(4, 6, 1); // reaches the door's face in its column
        for (int i = 0; i < 40; i++)
            Step(ref s, Frame(70, 110), Run, view);
        Assert.True(s.TileX > 6);
        Assert.Equal(7, s.TileY);
    }

    // Two open fire doors side by side in a wall along y 8, with their frames at both edges of the tiles: a post 0.4 m wide between them.
    private static GridView OpenFireDoors()
    {
        var view = new GridView();
        for (int x = 1; x <= 20; x++)
            if (x is not (5 or 6))
                view.Solid(x, 8);
        foreach (int x in new[] { 5, 6 })
            foreach ((int south, int north) in new[] { (-128, -95), (95, 128) })
            {
                view.Box(x, 8, -128, south, -102, north, BoxKind.GateNorthSouth, (byte)x);
                view.Box(x, 8, 102, south, 128, north, BoxKind.GateNorthSouth, (byte)x);
            }
        return view;
    }

    [Theory]
    [InlineData(5 * 256 + 128)] // straight at the post
    [InlineData(5 * 256 + 100)]
    [InlineData(5 * 256 + 170)]
    [InlineData(5 * 256 - 90)] // at the outer jamb
    [InlineData(6 * 256 + 90)]
    public void TheFrameOfAnOpenDoorDrawsOneInAndAsksNobody(int x)
    {
        GridView view = OpenFireDoors();
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.X = x;
        int ticks = 0;
        for (; ticks < 40 && s.TileY < 10; ticks++)
        {
            (int fromX, int fromY) = (s.X, s.Y);
            List<MotionEvent> events = Step(ref s, Frame(0, 127), Run, view);
            Assert.DoesNotContain(events, e => e.Kind == MotionEventKind.Pressing);
            Assert.Equal(0, s.PressTimer);
            Assert.True(Math.Abs(s.X - fromX) <= 86 && Math.Abs(s.Y - fromY) <= 86, $"a jump from {fromX}, {fromY} to {s.X}, {s.Y}");
        }
        Assert.Equal(10, s.TileY);
        Assert.InRange(ticks, 13, 19); // (five tiles at a run are 15)
    }

    [Theory]
    [InlineData(0)]
    [InlineData(70)]
    [InlineData(-110)]
    public void ABodyWiderThanTheOpeningGetsThroughTheMiddleOfIt(int aside)
    {
        GridView view = OpenFireDoors();
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.X += aside;
        int ticks = 0;
        for (; ticks < 40 && s.TileY < 11; ticks++)
        {
            Step(ref s, Frame(0, 127), Run with { Radius = 0.45f }, view); // 1.8 m, the opening has 1.6 m
            if (s.TileY == 8)
                Assert.InRange(s.X, 5 * 256 - 5, 5 * 256 + 5);
        }
        Assert.Equal(11, s.TileY);
        Assert.InRange(ticks, 15, 26);
    }

    [Fact]
    public void WhoWalksSidewaysInsideADoorwayStopsAtItsFrame()
    {
        GridView view = OpenFireDoors();
        MotionState s = MotionState.AtTile(5, 8, 1);
        s.Y = 8 * 256 - 100; // beside the frame at the tile's south edge
        for (int i = 0; i < 20; i++)
            Assert.DoesNotContain(Step(ref s, Frame(127, 0), Run, view), e => e.Kind == MotionEventKind.Pressing);
        Assert.Equal((5, 8 * 256 - 100), (s.TileX, s.Y));
    }
}
