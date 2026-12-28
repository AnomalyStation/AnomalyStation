using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>Tables for a body on the floor and for one that stands on them: a wall to the one, a floor to the other (docs/ai/specs/real-3d-bodies.md, part B).</summary>
public class ClimbMotionTests
{
    private const int C5 = 5 * 256;

    // A body in the middle of the table at (5, 5).
    private static MotionState OnTable()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Height = GridView.TableTop;
        return s;
    }

    // Walks east for the ticks; returns the crossings' target tiles.
    private static List<int> WalkEast(ref MotionState s, ICollisionView view, int ticks, sbyte moveY = 0)
    {
        var crossed = new List<int>();
        for (int i = 0; i < ticks; i++)
        {
            foreach (MotionEvent e in Step(ref s, Frame(127, moveY), Run, view))
            {
                if (e.Kind == MotionEventKind.Crossed)
                    crossed.Add(e.ToX);
            }
        }
        return crossed;
    }

    [Fact]
    public void WalkingPastARowOfTablesIsTheSameAsPastWalls()
    {
        // Regression: the row y = 6 is tables; a capsule walks along y = 5 next to them, and one presses diagonally into them.
        GridView tables = new GridView().Table(6, 6).Table(7, 6).Table(8, 6);
        GridView walls = new GridView().Solid(6, 6).Solid(7, 6).Solid(8, 6);
        foreach (sbyte up in new sbyte[] { 0, 60 })
        {
            MotionState a = MotionState.AtTile(4, 5, 1), b = MotionState.AtTile(4, 5, 1);
            List<int> ca = WalkEast(ref a, tables, 20, up);
            List<int> cb = WalkEast(ref b, walls, 20, up);
            Assert.Equal((b.X, b.Y), (a.X, a.Y));
            Assert.Equal(cb, ca);
            Assert.False(tables.CircleInSolid(a.X, a.Y, 45));
        }
    }

    [Fact]
    public void ABodyOnTheFloorStopsAtATablesFace()
    {
        GridView view = new GridView().Table(6, 5);
        MotionState s = MotionState.AtTile(5, 5, 1);
        Assert.Empty(WalkEast(ref s, view, 6));
        Assert.Equal((C5 + 128 - 45, 0), (s.X, s.Height));
    }

    [Fact]
    public void OneOnATableWalksFromTableToTableAndStepsDown()
    {
        GridView view = new GridView().Table(5, 5).Table(6, 5).Table(7, 5);
        MotionState s = OnTable();
        List<int> crossed = WalkEast(ref s, view, 7);
        Assert.Equal(new[] { 6, 7 }, crossed);
        Assert.Equal(GridView.TableTop, s.Height);
        Assert.Equal(8, WalkEast(ref s, view, 10).First());
        Assert.Equal(0, s.Height);
    }

    [Fact]
    public void OneOnATableIsStillStoppedByAWall()
    {
        GridView view = new GridView().Table(5, 5).Solid(6, 5);
        MotionState s = OnTable();
        Assert.Empty(WalkEast(ref s, view, 6));
        Assert.Equal((C5 + 128 - 45, GridView.TableTop), (s.X, s.Height));
    }

    [Fact]
    public void OneThatTgPutsOntoATableStandsOnIt()
    {
        GridView view = new GridView().Table(6, 5);
        MotionState s = MotionState.AtTile(5, 5, 1);
        MotionStep.Displace(ref s, 6, 5, 1, 4, view, in Run); // the end of a climb
        for (int last = 0, i = 0; i < 4; i++, last = s.Height)
        {
            Step(ref s, Frame(0, 0), Run, view);
            Assert.InRange(s.Height - last, 27, 28); // evenly up, as it goes there
        }
        Assert.Equal((6 * 256, GridView.TableTop), (s.X, s.Height));

        MotionState mouse = MotionState.AtTile(5, 5, 1);
        var under = new WalkTile([new WalkBox(-128, -128, 128, 128, 0, 109, Passes: 1, BoxKind.Climbed, 1)]);
        MotionStep.Displace(ref mouse, 6, 5, 1, 0, new LevelsView { [6, 5, 1] = under }, Run with { Passes = 1 });
        Assert.Equal((6 * 256, 0), (mouse.X, mouse.Height)); // tg's PASSTABLE goes under it
    }

    [Fact]
    public void OneInsideASolidTileCanStillLeaveIt()
    {
        GridView view = new GridView().Solid(5, 5).Solid(6, 5);
        MotionState s = MotionState.AtTile(5, 5, 1);
        Assert.Empty(WalkEast(ref s, view, 6));
        MotionState w = MotionState.AtTile(5, 5, 1);
        for (int i = 0; i < 6; i++)
            Step(ref w, Frame(-127, 0), Run, view);
        Assert.True(w.X < C5 - 128);
    }
}
