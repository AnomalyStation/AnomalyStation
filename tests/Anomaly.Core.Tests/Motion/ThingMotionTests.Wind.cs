using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

// How the wind, a pull or its own way without weight carries a loose thing: evenly, by its box, with what it can push before it.
public partial class ThingMotionTests
{
    // A client knows what carries a thing by its arc alone (FlightArc.FlowAt), in whatever tick of it the word comes, and goes on from there as the server does.
    [Theory]
    [InlineData(0, 0, 25.5, 0)]
    [InlineData(12.2, -3.1, -12.0, 8.5)]
    [InlineData(25.5, 25.5, 25.5, 25.5)]
    [InlineData(-30.3, 0.4, 0, 0)]
    public void AnArcSaysWhatCarriesAThing(double fromX, double fromY, double toX, double toY)
    {
        const double tile = MotionMath.SubunitsPerTile;
        Flow flow = Flow.Turn((fromX, fromY, 0), (toX, toY, 0));
        ((double goalX, double goalY, _), int x, int y) = (flow.Goal, 0, 0);
        var arc = new FlightArc(100, 10f, 10f, 1, 0f, (float)(fromX / tile), (float)(fromY / tile), 0f, 0f, (float)(goalX / tile), (float)(goalY / tile), Flow.Period);
        for (int heard = 100; heard < 112; heard++)
        {
            Flow told = arc.FlowAt(heard);
            Assert.True(told.Active || flow is { Active: false } || Math.Abs(flow.Now.X) + Math.Abs(flow.Now.Y) < 0.1, $"tick {heard}: {flow}");
            (int hisX, int hisY, Flow his, int hersX, int hersY, Flow hers) = (0, 0, flow, 0, 0, told);
            for (int t = 0; t < 12; t++)
            {
                (int dx, int dy, _) = his.StepOf();
                (hisX, hisY, his) = (hisX + dx, hisY + dy, his.Next());
                (dx, dy, _) = hers.StepOf();
                (hersX, hersY, hers) = (hersX + dx, hersY + dy, hers.Next());
                Assert.InRange(hersX - hisX, -3, 3);
                Assert.InRange(hersY - hisY, -3, 3);
            }
            (int stepX, int stepY, _) = flow.StepOf();
            (x, y, flow) = (x + stepX, y + stepY, flow.Next());
            Assert.Equal(arc.At(heard + 1).X * tile, 10 * tile + x, 2.0);
            Assert.Equal(arc.At(heard + 1).Y * tile, 10 * tile + y, 2.0);
        }
    }

    // Friction slows it down over more than a period: it is followed from knot to knot.
    [Fact]
    public void AnArcThatBrakesLongerThanAPeriodIsFollowedAsFarAsAPeriod()
    {
        var arc = new FlightArc(100, 10f, 10f, 1, 0f, 0.1f, 0f, 0f, 0f, 0f, 0f, 18f);
        for (int heard = 100; heard < 118; heard++)
        {
            Flow told = arc.FlowAt(heard);
            Assert.Equal(arc.VelocityAt(heard).VX * 256, told.Now.X, 0.3);
            Assert.Equal(arc.VelocityAt(Math.Min(118, heard + Flow.Period)).VX * 256, told.Goal.X, 0.3);
        }
        Assert.False(arc.FlowAt(118).Active);
    }

    // Tg's wind takes a thing a tile along in half a second.
    private const double Wind = 25.6;

    private static void Blow(LevelsView view, long id, double east, double north, double up = 0)
    {
        MotionState state = StateOf(view, id);
        state.Flow = Flow.Turn(state.Flow.Now, (east, north, up));
        view.PutThing(id, in state);
    }

    [Fact]
    public void AFlowTurnsToASpeedAsAnArcThatClientsDraw()
    {
        var random = new Random(5);
        double Any() => random.Next(4) == 0 ? 0 : random.NextDouble() * 120 - 60;
        for (int i = 0; i < 2000; i++)
        {
            ((double X, double Y, double Z) from, (double X, double Y, double Z) to) = ((Any(), Any(), 0), (Any(), Any(), 0));
            Flow flow = Flow.Turn(from, to);
            var arc = new FlightArc(0, 0f, 0f, 1, 0f, (float)from.X, (float)from.Y, 0f, 0f, (float)flow.Goal.X, (float)flow.Goal.Y, Flow.Period);
            (int x, int y) = (0, 0);
            for (int tick = 1; tick <= 200; tick++)
            {
                (int dx, int dy, _) = flow.StepOf();
                flow = flow.Next();
                (x, y) = (x + dx, y + dy);
                (double drawnX, double drawnY, _) = arc.At(tick);
                Assert.True(Math.Abs(drawnX - x) < 2 && Math.Abs(drawnY - y) < 2, $"{from} to {to}, tick {tick}: ({x}, {y}), drawn ({drawnX:F2}, {drawnY:F2})");
                Assert.True(tick < Flow.Period || Math.Abs(flow.Now.X - to.X) <= 0.25 && Math.Abs(flow.Now.Y - to.Y) <= 0.25, $"{from} to {to}: {flow}");
            }
        }
    }

    [Fact]
    public void TheWindCarriesACrateEvenlyUpToTheWall()
    {
        LevelsView view = WithCrate(new LevelsView().Wall(12, 5), 5 * Tile + 30, 5 * Tile + 20);
        Blow(view, Crate, Wind, 0);
        double last = 0;
        var met = new List<(long Id, MotionEvent Press)>();
        for (int i = 0; i < 100; i++)
        {
            MotionState was = StateOf(view, Crate);
            MotionStep.Coast(view, Crate, met);
            MotionState now = StateOf(view, Crate);
            AssertClear(view, Crate);
            Assert.Equal(5 * Tile + 20, now.Y);
            int way = now.X - was.X;
            if (met.Count > 0)
                break;
            Assert.InRange(way - last, -1, 5); // (it sets off in 0.3 s)
            last = way;
        }
        Assert.InRange(last, 25, 26);
        (long id, MotionEvent press) = Assert.Single(met);
        Assert.Equal((Crate, MotionDir.East, 0L), (id, press.Dir, press.OtherId));
        Assert.InRange(12 * Tile - 128 - 70 - StateOf(view, Crate).X, 0, 1);
    }

    [Fact]
    public void ACrateInTheWindTakesAChairAlongAndStopsAtAnotherCrate()
    {
        LevelsView view = WithCrate(new LevelsView(), 5 * Tile, 5 * Tile);
        view.Loose.Put(Chair, At(7 * Tile, 5 * Tile), Thing(Chair, -36, -36, 36, 36, 60, BoxKind.Things, 0));
        const int other = 12;
        view.Loose.Put(other, At(12 * Tile, 5 * Tile), Thing(other, -70, -48, 70, 48));
        Blow(view, Crate, Wind, 0);
        var met = new List<(long Id, MotionEvent Press)>();
        for (int i = 0; i < 100; i++)
        {
            MotionStep.Coast(view, Crate, met);
            AssertClear(view, Crate);
            AssertClear(view, Chair);
        }
        (int crate, int chair) = (StateOf(view, Crate).X, StateOf(view, Chair).X);
        Assert.InRange(12 * Tile - 70 - 36 - chair, 0, 1);
        Assert.InRange(chair - crate - 106, 0, 1);
        Assert.Equal(12 * Tile, StateOf(view, other).X);
        Assert.Contains(met, m => m.Id == Crate && m.Press.OtherId == Chair);
    }

    [Fact]
    public void ItSlipsIntoAGapThatItIsBlownAt()
    {
        var view = new LevelsView();
        for (int y = 1; y <= 9; y++)
            if (y != 5)
                view.Wall(9, y);
        WithCrate(view, 5 * Tile, 5 * Tile + 100); // (0.16 m beside the way through)
        Blow(view, Crate, Wind, 0);
        for (int i = 0; i < 100; i++)
        {
            MotionStep.Coast(view, Crate);
            AssertClear(view, Crate);
        }
        Assert.True(StateOf(view, Crate).X > 11 * Tile, $"{StateOf(view, Crate).X / 256.0:F2}");
    }

    [Fact]
    public void WhatIsPushedWithoutWeightFliesOn()
    {
        var view = new LevelsView();
        view.Loose.Put(Crate, At(7 * Tile, 5 * Tile), Thing(Crate, -70, -48, 70, 48, weight: 0) with { Floats = true });
        MotionState man = At(5 * Tile, 5 * Tile);
        for (int i = 0; i < 16; i++)
            Tick(view, ref man, 127, 0, in Runner);
        MotionState left = StateOf(view, Crate);
        Assert.InRange(left.Flow.Now.X, 42, 43);
        int nearest = left.X - man.X;
        for (int i = 0; i < 40; i++)
        {
            Tick(view, ref man, 0, 0, in Runner);
            Assert.True(StateOf(view, Crate).X - man.X > nearest);
            nearest = StateOf(view, Crate).X - man.X;
        }
        Assert.InRange(StateOf(view, Crate).X - left.X, 40 * 42, 40 * 43);

        // one who takes hold of it has it
        MotionState crate = StateOf(view, Crate);
        man = At(crate.X + 100, crate.Y + 60);
        for (int i = 0; i < 3; i++)
            Tick(view, ref man, 127, 0, Dragger);
        Assert.InRange(StateOf(view, Crate).X, crate.X, crate.X + 140);
        Tick(view, ref man, 127, 0, Dragger);
        Assert.False(StateOf(view, Crate).Flow.Active && StateOf(view, Crate).X < man.X - 160);
    }

    [Fact]
    public void BlownOverAnEdgeItFallsOnItsWay()
    {
        LevelsView view = new LevelsView().Hole(9, 5, 2);
        for (int x = 10; x <= 14; x++)
            view.Hole(x, 5, 2);
        WithCrate(view, 6 * Tile, 5 * Tile, 2);
        Blow(view, Crate, Wind, 0);
        int last = 0;
        for (int i = 0; i < 60; i++)
        {
            MotionState was = StateOf(view, Crate);
            MotionStep.Coast(view, Crate);
            MotionState now = StateOf(view, Crate);
            Assert.InRange(now.X - was.X, Math.Max(0, last - 1), 26 + 16); // (never twice as fast; the edge that it falls past pushes it clear)
            last = Math.Min(now.X - was.X, 26);
            Assert.InRange((was.Z - now.Z) * view.LevelHeight + was.Height - now.Height, 0, 60);
        }
        MotionState landed = StateOf(view, Crate);
        Assert.Equal((1, 0, 0), (landed.Z, landed.Height, landed.VelH));
        Assert.True(landed.Flow.Active && last >= 25);
    }

    // The wind blows a crate and a chair about at random: they stay out of the walls and of each other, and the same happens every time.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void BlownAboutAtRandomTheyStayOutOfWallsAndOfEachOther(int seed)
    {
        Assert.Equal(Storm(seed), Storm(seed));

        static (int, int, int, int) Storm(int seed)
        {
            var random = new Random(seed);
            var view = new LevelsView();
            for (int i = 0; i < 60; i++)
            {
                (int x, int y) = (random.Next(2, 20), random.Next(2, 20));
                if (Math.Abs(x - 10) <= 1 && Math.Abs(y - 10) <= 1)
                    continue;
                if (random.Next(2) == 0)
                    view.Wall(x, y);
                else
                    view.Box(x, y, 1, 100, random.Next(-128, 0), random.Next(-128, 0), random.Next(1, 128), random.Next(1, 128), random.Next(3) == 0 ? BoxKind.Things : BoxKind.None);
            }
            WithCrate(view, 10 * Tile, 10 * Tile);
            view.Loose.Put(Chair, At(11 * Tile, 11 * Tile), Thing(Chair, -36, -36, 36, 36, 60, BoxKind.Things, 0));
            for (int i = 0; i < 4000; i++)
            {
                if (random.Next(20) == 0)
                    Blow(view, random.Next(2) == 0 ? Crate : Chair, random.Next(-60, 61), random.Next(-60, 61));
                foreach (long id in (long[])[Crate, Chair])
                {
                    MotionStep.Coast(view, id);
                    AssertClear(view, Crate);
                    AssertClear(view, Chair);
                }
            }
            (MotionState crate, MotionState chair) = (StateOf(view, Crate), StateOf(view, Chair));
            return (crate.X, crate.Y, chair.X, chair.Y);
        }
    }
}
