using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DV357: the wind and gravity pulls carry a body along by a flow (<see cref="Flow"/>): its speed changes evenly from knot to knot, and every knot is known a period before it acts, so a client
/// that is less than that behind predicts the body to the bit.
/// </summary>
public class FlowTests
{
    private const int C5 = 5 * 256, L = Flow.Period;
    private static readonly MotionParams Still = Run with { CanMove = false };

    // What the server does before a body's step: at a knot it sets the one after the next.
    private static void Set(ref MotionState s, double x, double y)
    {
        if (s.Flow.Tick == 0)
            s.Flow = s.Flow.Toward(x, y);
    }

    [Fact]
    public void ABodyTakesOnKeepsAndLosesTheSpeedEvenly()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        var steps = new List<int>();
        for (int t = 0; t < 10 * L; t++)
        {
            Set(ref s, t < 5 * L ? 24 : 0, 0);
            int x = s.X;
            Step(ref s, Frame(0, 0), Still, new GridView());
            steps.Add(s.X - x);
        }
        Assert.All(steps.Take(L), d => Assert.Equal(0, d)); // the client has to know first
        Assert.All(steps.Skip(2 * L).Take(4 * L), d => Assert.Equal(24, d));
        Assert.All(steps.Skip(7 * L), d => Assert.Equal(0, d));
        for (int t = 1; t < steps.Count; t++)
            Assert.InRange(Math.Abs(steps[t] - steps[t - 1]), 0, 24 / L + 1); // no jerk
        Assert.InRange(s.X - C5, 24 * 5 * L - 4, 24 * 5 * L);
        Assert.Equal(C5, s.Y);
        Assert.Equal(default, s.Flow); // and it costs nothing any more
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AClientBehindPredictsItToTheBit(int way) // ticks each way
    {
        var random = new Random(way);
        var view = new GridView().Solid(9, 5).Solid(5, 9);
        MotionState server = MotionState.AtTile(5, 5, 1);
        var predictor = new MotionPredictor(server);
        var inFlight = new Queue<MotionInput>();
        var acks = new Queue<(MotionState State, uint Seq)>();
        (double x, double y, int farthest) = (0, 0, 0);
        for (int tick = 0; tick < 400; tick++)
        {
            if (tick % 23 == 0)
                (x, y) = tick < 300 ? (random.Next(-40, 41), random.Next(-40, 41)) : (0, 0); // the wind turns when it wants to
            sbyte wish = (sbyte)(tick / 50 % 2 == 0 ? 0 : 90);
            inFlight.Enqueue(predictor.Push(0, wish, 0, MotionInputFlags.None, Run, view));
            if (inFlight.Count > way)
            {
                Set(ref server, x, y);
                MotionInput step = inFlight.Dequeue();
                MotionStep.Step(ref server, in step, Run, view, new MotionEvents());
                acks.Enqueue((server, step.Seq));
                farthest = Math.Max(farthest, Math.Abs(server.X - C5));
            }
            if (acks.Count > way)
            {
                (MotionState state, uint seq) = acks.Dequeue();
                predictor.Reconcile(state, seq, Run, view);
            }
            Assert.Equal((0f, 0f), predictor.VisualOffset);
        }
        Assert.True(farthest > 256, "the wind carried it a good way");
        Assert.Equal((0, 0, 0), ((int)predictor.Counters.Corrections, (int)predictor.Counters.Mismatches, (int)predictor.Counters.Snaps));
    }

    [Fact]
    public void AWeightlessBodyGoesByItInPlaceOfItsDrift()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Driver = MotionDriver.ZeroG;
        MotionParams drifts = Still with { DriftX = 0, DriftY = 26 * Flow.Unit };
        Step(ref s, Frame(0, 0), drifts, new GridView());
        Assert.Equal((C5, C5 + 26), (s.X, s.Y));
        s.Flow = Flow.Steady(0, 26).Toward(26, 0); // the server takes the drift into it: nothing changes at once
        var events = new MotionEvents();
        MotionStep.Step(ref s, Frame(0, 0), in drifts, new GridView(), events);
        Assert.Equal((C5, C5 + 52), (s.X, s.Y));
        Assert.True(events.Drifting && events.Flows);
        for (int t = 1; t < 3 * L; t++)
            Step(ref s, Frame(0, 0), drifts, new GridView());
        int y = s.Y;
        Step(ref s, Frame(0, 0), drifts, new GridView());
        Assert.Equal(y, s.Y); // it goes east now, and tg's drift is not added
        Assert.True(s.X > C5 + 26 * L);
    }

    [Theory]
    [InlineData(0, 26, false)]
    [InlineData(-26, 0, false)] // it flies as fast as the wind blows against it: it hangs still, and keeps its speed
    [InlineData(-40, 0, false)]
    [InlineData(26, 0, true)] // a wall takes the speed
    public void ItComesOnTopOfAJetsSpeed(int flowX, int flowY, bool wall)
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        (s.Driver, s.Flow) = (MotionDriver.ZeroG, Flow.Steady(flowX, flowY));
        GridView view = wall ? new GridView().Solid(6, 5) : new GridView();
        if (wall)
            s.X += 128 - 45; // (at the wall)
        MotionParams flies = MotionStep.Jetting(Frame(0, 0), Still with { DriftX = 26 * Flow.Unit, Jet = new Jet(38, Steadies: false) });
        MotionState before = s;
        var events = new MotionEvents();
        MotionStep.Step(ref s, Frame(0, 0), in flies, view, events);
        Assert.Equal(wall ? (0, 0) : (26 + flowX, flowY), (s.X - before.X, s.Y - before.Y));
        Assert.False(events.Drifting);
        Assert.Equal(((short)(wall ? 0 : 26 * Flow.Unit), (short)0, (short)0), MotionStep.DriftAfter(in before, in s, in flies, 256));
    }

    [Fact]
    public void AWalkerLeansAgainstItAndRunsOffAWallItPinsHimTo()
    {
        var view = new GridView().Solid(6, 5);
        MotionParams walk = Run with { TilesPerTick = 1f / 6f, Feel = new MoveFeel(4, 3, 0f, 0f) }; // 43 subunits a tick
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Flow = Flow.Steady(32, 0);
        for (int i = 0; i < 10; i++)
            Step(ref s, Frame(0, 0), walk, view);
        int pinned = s.X;
        Assert.Equal(C5 + 128 - 45, pinned);
        for (int i = 0; i < 10; i++)
            Step(ref s, Frame(-127, 0), walk, view); // (his own speed grows though he stands: DV263's stop would take it back every tick)
        Assert.True(s.X <= pinned - 6 * (43 - 32), $"he left the wall against the wind (from {pinned} to {s.X})");
    }

    [Fact]
    public void OneWhoRanAgainstItIntoAWallIsCarriedOffAsSoonAsHeStops()
    {
        var view = new GridView().Solid(4, 5);
        MotionParams run = Run with { Feel = new MoveFeel(4, 3, 0f, 0f) };
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Flow = Flow.Steady(32, 0);
        for (int i = 0; i < 20; i++)
            Step(ref s, Frame(-127, 0), run, view);
        int pinned = s.X;
        Assert.InRange(pinned, C5 - 128, C5 - 64);
        for (int i = 0; i < 3 + 5; i++) // (three to stop)
            Step(ref s, Frame(0, 0), run, view);
        Assert.True(s.X >= pinned + 5 * 32, $"from {pinned} to {s.X}");
    }

    [Fact]
    public void OneItHeldAgainstAWallSetsOffEvenlyOnceThatIsGone()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        for (int t = 0; t < 10 * L; t++)
        {
            Set(ref s, 24, 0);
            Step(ref s, Frame(0, 0), Still, new GridView().Solid(6, 5));
        }
        int x = s.X, last = 0;
        Assert.InRange(x, C5, C5 + 128);
        for (int t = 0; t < 4 * L; t++)
        {
            Set(ref s, 24, 0);
            Step(ref s, Frame(0, 0), Still, new GridView());
            Assert.InRange(s.X - x - last, 0, 24 / L + 1);
            (last, x) = (s.X - x, s.X);
        }
        Assert.Equal(24, last);
    }

    [Fact]
    public void ASlideTgMakesPassesItByAndTheNoclipIsNotCarried()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Flow = Flow.Steady(20, 0);
        s.Slide = new Slide(C5, C5 + 256, 4);
        for (int i = 0; i < 4; i++)
            Step(ref s, Frame(0, 0), Still, new GridView());
        Assert.Equal((C5, C5 + 256), (s.X, s.Y));
        Assert.Equal(4, s.Flow.Tick); // (its time passed)
        Step(ref s, Frame(0, 0), Still, new GridView());
        Assert.Equal(C5 + 20, s.X);
        Step(ref s, Frame(0, 0), Still with { NoClip = true }, new GridView());
        Assert.Equal(C5 + 20, s.X);
    }
}
