using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DV2013: a shove (<see cref="Lurch.Shove"/>) carries a body two metres straight the way it points, fast at first and slower and slower, by the step that walks it: round corners, up to a wall,
/// over an edge.
/// </summary>
public class ShoveMotionTests
{
    private const int C5 = 5 * 256;
    private static readonly MotionParams Held = Run with { CanMove = false };

    private static MotionState Shoved(double east, double north, int z = 1)
    {
        MotionState s = MotionState.AtTile(5, 5, z);
        s.Lurch = Lurch.Shove(east, north);
        return s;
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, -1)]
    [InlineData(3, 4)]
    [InlineData(-1, 0.2)]
    public void ItGoesTwoMetresThatWayAtOnceAndSlowsDown(double east, double north)
    {
        MotionState s = Shoved(east, north);
        double length = Math.Sqrt(east * east + north * north), last = double.MaxValue;
        for (int i = 0; i < Lurch.Ticks; i++)
        {
            (int x, int y) = (s.X, s.Y);
            Step(ref s, Frame(0, 0), Held, new GridView()); // (one who cannot move is shoved as well)
            double way = Math.Sqrt((s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y));
            Assert.InRange(way, 3, i == 0 ? 48 : last + 2);
            last = way;
        }
        Assert.False(s.Lurch.Active);
        Assert.InRange(s.X - C5 - 256 * east / length, -2.5, 2.5);
        Assert.InRange(s.Y - C5 - 256 * north / length, -2.5, 2.5);
    }

    [Fact]
    public void AWallStopsItAndIsPressed()
    {
        var view = new GridView().Solid(6, 5);
        MotionState s = Shoved(1, 0);
        var pressed = new List<MotionEvent>();
        for (int i = 0; i < Lurch.Ticks; i++)
            pressed.AddRange(Step(ref s, Frame(0, 0), Held, view).Where(e => e.Kind == MotionEventKind.Pressing));
        Assert.Equal(C5 + 128 - 45, s.X); // its side at the wall
        Assert.NotEmpty(pressed);
        Assert.All(pressed, e => Assert.Equal((6, 5, MotionDir.East), (e.ToX, e.ToY, e.Dir)));
    }

    [Fact]
    public void ItSlidesAlongAWallItHitsAslant()
    {
        var view = new GridView().Solid(6, 4).Solid(6, 5).Solid(6, 6).Solid(6, 7);
        MotionState s = Shoved(1, 2);
        for (int i = 0; i < Lurch.Ticks; i++)
            Assert.DoesNotContain(Step(ref s, Frame(0, 0), Held, view), e => e.Kind == MotionEventKind.Pressing);
        Assert.Equal(C5 + 128 - 45, s.X);
        Assert.InRange(s.Y, C5 + 220, C5 + 235); // all of its way north
    }

    [Fact]
    public void OverAnEdgeItGoesOnWhileItFalls()
    {
        var view = new LevelsView().Hole(6, 5, 2);
        MotionState s = Shoved(1, 0, z: 2);
        int fallsFrom = 0;
        for (int i = 0; i < 40; i++)
        {
            var events = new MotionEvents();
            MotionParams held = Held;
            MotionStep.Step(ref s, Frame(0, 0), in held, view, events);
            MotionStep.ChangeLevel(ref s, events, 0, in held, view);
            if (s.VelH != 0 && fallsFrom == 0)
                fallsFrom = s.X;
        }
        Assert.Equal((1, 0), (s.Z, s.Height));
        Assert.InRange(fallsFrom, C5 + 128, C5 + 215);
        Assert.InRange(s.X, C5 + 254, C5 + 258); // the whole way
    }

    [Fact]
    public void TheViewOfTheOneWhoIsShovedCatchesUpAtAboutARunsSpeed()
    {
        var view = new GridView();
        MotionState server = MotionState.AtTile(5, 5, 1);
        var predictor = new MotionPredictor(server);
        const int latency = 3; // each way: 0.15 s
        var inFlight = new Queue<MotionInput>();
        var acks = new Queue<(MotionState, uint)>();
        (float seen, float fastest) = (5f, 0f);
        for (int tick = 0; tick < 60; tick++)
        {
            inFlight.Enqueue(predictor.Push(0, 0, 0, MotionInputFlags.None, Run, view));
            if (inFlight.Count > latency)
            {
                if (tick == 20)
                    server.Lurch = Lurch.Shove(1, 0);
                MotionInput step = inFlight.Dequeue();
                MotionStep.Step(ref server, in step, Run, view, new MotionEvents());
                acks.Enqueue((server, step.Seq));
            }
            if (acks.Count > latency)
            {
                (MotionState state, uint seq) = acks.Dequeue();
                Assert.NotEqual(CorrectionKind.Snapped, predictor.Reconcile(state, seq, Run, view).Kind);
            }
            float now = MotionMath.ToTiles(predictor.Predicted.X) + predictor.VisualOffset.X;
            fastest = Math.Max(fastest, now - seen);
            seen = now;
            predictor.Decay(0.05f);
        }
        Assert.Equal(6f, seen, 2);
        Assert.InRange(fastest, 0.1f, 0.25f); // 0.5 m a tick at the most, where the jump of its position was 1.4 m
        Assert.Equal((0, 0, 0), ((int)predictor.Counters.Corrections, (int)predictor.Counters.Mismatches, (int)predictor.Counters.Snaps));
        Assert.Equal(server.X, predictor.Predicted.X);
    }
}
