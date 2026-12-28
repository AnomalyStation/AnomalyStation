using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>A round body against the boxes of things (docs/ai/specs/real-3d-bodies.md, part A): corners, joints, gaps, thin boxes, and boxes it is already in.</summary>
public class BoxMotionTests
{
    private const int Radius = 45, C5 = 5 * 256;

    private static MotionState At(int x, int y)
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        (s.X, s.Y) = (x, y);
        return s;
    }

    [Fact]
    public void ABoxStopsTheBodyAtItsOwnSideNotAtItsTiles()
    {
        GridView view = new GridView().Box(6, 5, -20, -128, 20, 128, thing: 7); // a thing 40 wide in the middle of its tile
        MotionState s = MotionState.AtTile(5, 5, 1);
        var events = new List<MotionEvent>();
        for (int i = 0; i < 6; i++)
            events.AddRange(Step(ref s, Frame(127, 0), Run, view));
        Assert.Equal(6 * 256 - 20 - Radius, s.X);
        MotionEvent press = events.First(e => e.Kind == MotionEventKind.Pressing);
        Assert.Equal((6, 5, MotionDir.East, (byte)7), (press.ToX, press.ToY, press.Dir, press.Thing));
    }

    [Fact]
    public void AlongTwoBoxesWithAJointItSlidesAtItsFullSpeed()
    {
        GridView whole = new GridView(), split = new GridView();
        for (int x = 1; x <= 20; x++)
        {
            whole.Box(x, 6, -128, -60, 128, 60);
            split.Box(x, 6, -128, -60, -3, 60).Box(x, 6, -3, -60, 128, 60, thing: 2);
        }
        MotionState a = MotionState.AtTile(3, 5, 1), b = a;
        for (int i = 0; i < 20; i++)
        {
            Step(ref a, Frame(110, 60), Run, whole);
            Step(ref b, Frame(110, 60), Run, split);
        }
        Assert.Equal((a.X, a.Y), (b.X, b.Y));
        Assert.Equal(6 * 256 - 60 - Radius, a.Y);
        Assert.True(a.X > 3 * 256 + 20 * 70, $"slid to {a.X}");
    }

    [Theory]
    [InlineData(92, true)] // 0.72 m: a body of 0.7 m gets through
    [InlineData(90, true)] // to the subunit
    [InlineData(87, false)] // 0.68 m
    public void AGapLetsTheBodyThroughWhenItIsAsWide(int gap, bool passes)
    {
        GridView view = new GridView().Box(6, 5, -40, gap / 2, 40, 128).Box(6, 5, -40, -128, 40, gap / 2 - gap, thing: 2);
        MotionState s = At(C5, C5 + 7); // a little beside the middle of it
        for (int i = 0; i < 12; i++)
        {
            Step(ref s, Frame(127, 0), Run, view);
            Assert.False(view.CircleInSolid(s.X, s.Y, Radius));
        }
        Assert.Equal(passes, s.X > 6 * 256 + 40);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.333f)]
    public void NoSpeedJumpsOverAThinBox(float tilesPerTick)
    {
        GridView view = new GridView().Edge(5, 5, TileEdges.East);
        for (int from = C5; from <= 1408 - Radius; from += 7)
        {
            MotionState s = At(from, C5);
            for (int i = 0; i < 3; i++)
                Step(ref s, Frame(127, 0), Run with { TilesPerTick = tilesPerTick }, view);
            Assert.Equal(1408 - Radius, s.X);
        }
    }

    [Fact]
    public void ABoxOverTheMiddleOfTheBodyIsNotThereUntilItLeft()
    {
        GridView view = new GridView().Box(5, 5, -60, -60, 60, 60); // a door shut on it
        MotionState s = MotionState.AtTile(5, 5, 1);
        Step(ref s, Frame(0, 0), Run, view);
        Assert.Equal((C5, C5), (s.X, s.Y));
        for (int i = 0; i < 2; i++)
            Step(ref s, Frame(127, 0), Run, view);
        Assert.True(s.X >= C5 + 60 + Radius, $"it left to {s.X}");
        for (int i = 0; i < 6; i++)
            Step(ref s, Frame(-127, 0), Run, view);
        Assert.Equal(C5 + 60 + Radius, s.X); // and does not come back in
    }

    [Fact]
    public void ABodyAlreadyInABoxDoesNotJumpOutOfItAndGetsNoDeeper()
    {
        GridView view = new GridView().Box(6, 5, -100, -128, 100, 128); // its west side at 1436
        const int start = 1436 - 20;
        MotionState s = At(start, C5);
        Step(ref s, Frame(0, 0), Run, view);
        Assert.Equal((start, C5), (s.X, s.Y));
        Step(ref s, Frame(127, 0), Run, view);
        Assert.Equal((start, C5), (s.X, s.Y));
        Step(ref s, Frame(0, 127), Run, view);
        Assert.Equal((start, C5 + 85), (s.X, s.Y)); // along it at its full speed
        Step(ref s, Frame(-127, 0), Run, view);
        Assert.Equal(start - 85, s.X);
        for (int i = 0; i < 3; i++)
            Step(ref s, Frame(127, 0), Run, view);
        Assert.Equal(1436 - Radius, s.X); // once out, it stays out
    }

    [Fact]
    public void AThingThatLetsTheBodyThroughIsNotInItsWay()
    {
        var view = new Lenient(new GridView().Box(6, 5, -60, -128, 60, 128, thing: 3).Box(7, 5, -60, -128, 60, 128, thing: 4), 3);
        MotionState s = MotionState.AtTile(5, 5, 1);
        for (int i = 0; i < 12; i++)
            Step(ref s, Frame(127, 0), Run, view);
        Assert.Equal(7 * 256 - 60 - Radius, s.X);
    }

    [Fact]
    public void APassFlagGoesThroughTheBoxesThatCarryIt()
    {
        var grille = new WalkTile([new WalkBox(-128, -10, 128, 10, 0, 256, Passes: 4 | 2, Thing: 1)]);
        Assert.False(MotionStep.Holds(in grille.Boxes[0], Run with { Passes = 4 }, false));
        Assert.True(MotionStep.Holds(in grille.Boxes[0], Run with { Passes = 1 }, false));
    }

    [Fact]
    public void AmongRandomBoxesTheBodyNeverGetsDeeperIntoOneAndNeverJumps()
    {
        var rng = new Random(20281228);
        int presses = 0, crossings = 0, inside = 0;
        for (int path = 0; path < 4_000; path++)
        {
            var view = new GridView(10, 10);
            for (int x = 1; x <= 10; x++)
                for (int y = 1; y <= 10; y++)
                    for (int box = rng.Next(-3, 3); box > 0; box--)
                    {
                        int west = rng.Next(-128, 120), south = rng.Next(-128, 120);
                        view.Box(x, y, west, south, rng.Next(west, 129), rng.Next(south, 129), thing: (byte)box);
                    }
            MotionState s = At(rng.Next(3 * 256, 8 * 256), rng.Next(3 * 256, 8 * 256));
            for (int step = 0; step < 30; step++)
            {
                MotionParams p = MotionPropertyTests.RandomParams(rng);
                MotionInput frame = MotionPropertyTests.RandomFrame(rng, (uint)step);
                MotionState before = s;
                double near = view.Nearest(s.X, s.Y, Radius);
                List<MotionEvent> events = Step(ref s, frame, p, view);

                double after = view.Nearest(s.X, s.Y, Radius);
                if (near > 0) // (with its middle in a box, that box is not there for it, and others it is in are)
                    Assert.True(after > near - 1.0, $"path {path} step {step}: from {near:F1} to {after:F1} of the nearest box, at {before.X},{before.Y} -> {s.X},{s.Y}");
                else
                    inside++;
                double way = Math.Sqrt(Math.Pow(s.X - before.X, 2) + Math.Pow(s.Y - before.Y, 2)), wish = 256 * p.TilesPerTick;
                Assert.True(way <= wish * 1.25 + 4, $"path {path} step {step}: went {way:F0} of {wish:F0}");
                (int cx, int cy) = (before.TileX, before.TileY);
                foreach (MotionEvent e in events)
                {
                    if (e.Kind == MotionEventKind.Pressing)
                    {
                        presses++;
                        continue;
                    }
                    crossings++;
                    Assert.Equal((cx, cy), (e.FromX, e.FromY));
                    (cx, cy) = (e.ToX, e.ToY);
                }
                Assert.Equal((s.TileX, s.TileY), (cx, cy));
            }
        }
        Assert.True(presses > 1_000 && crossings > 5_000 && inside > 100, $"the paths exercised little: {presses} presses, {crossings} crossings, {inside} from inside a box");
    }

    // A view in which one of the things lets the body through by a rule of its own.
    private sealed class Lenient(GridView inner, byte thing) : ICollisionView
    {
        public bool IsSolid(int x, int y, int z) => inner.IsSolid(x, y, z);

        public WalkTile ShapeAt(int x, int y, int z) => inner.ShapeAt(x, y, z);

        public TileEdges EdgesOf(int x, int y, int z) => inner.EdgesOf(x, y, z);

        public bool LetsThrough(int x, int y, int z, byte of) => of == thing;

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into) => inner.GatherCapsules(x, y, z, range, exclude, into);
    }
}
