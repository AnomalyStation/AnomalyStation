using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DV1710: a stumble (<see cref="Lurch"/>) pushes a walking capsule to one side by about half a tile over its ticks, easing in and out, is
/// stopped by a wall as a walk is, and the client's prediction takes it from a server state with a smoothed correction, never a snap.
/// </summary>
public class LurchTests
{
    private const int C5 = 5 * 256;

    [Fact]
    public void AStumbleToTheRightOfANorthFacingBodyPushesItEastByAboutHalfATile()
    {
        var view = new GridView();
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Lurch = Lurch.Sideways(0, right: true);
        Assert.Equal((127, 0), ((int)s.Lurch.DirX, (int)s.Lurch.DirY));
        var steps = new List<int>();
        for (uint t = 1; t <= Lurch.Total + 3; t++)
        {
            int before = s.X;
            Step(ref s, Frame(0, 0, t), Run, view);
            steps.Add(s.X - before);
        }
        Assert.False(s.Lurch.Active);
        Assert.Equal(C5, s.Y);
        Assert.InRange(s.X - C5, 110, Lurch.StepReach); // the truncated shares of half a tile
        Assert.All(steps.Take(Lurch.Lead), d => Assert.Equal(0, d)); // it waits for the client to know
        int first = Lurch.Lead;
        Assert.True(steps[first] < steps[first + 4] && steps[first + 9] < steps[first + 5], string.Join(",", steps)); // it eases in and out
        Assert.Equal(0, steps[^1]); // and stops
    }

    [Fact]
    public void ALeftStumbleOfAnEastFacingBodyPushesItNorthAndTheWishIsAdded()
    {
        var view = new GridView();
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Lurch = Lurch.Sideways(16384, right: false);
        for (uint t = 1; t <= Lurch.Total; t++)
            Step(ref s, Frame(127, 0, t, 16384), Run, view);
        Assert.InRange(s.Y - C5, 110, Lurch.StepReach);
        Assert.Equal(C5 + 85 * Lurch.Total, s.X); // the run east goes on as before
    }

    [Fact]
    public void AWallStopsAStumbleAndACapsuleThatCannotMoveIsNotPushed()
    {
        var view = new GridView().Solid(6, 5);
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Lurch = Lurch.Sideways(0, right: true, reach: 255);
        for (uint t = 1; t <= Lurch.Total; t++)
            Step(ref s, Frame(0, 0, t), Run, view);
        Assert.Equal(5, s.TileX); // pressed against the wall, still on its tile

        MotionState frozen = MotionState.AtTile(5, 5, 1);
        frozen.Lurch = Lurch.Sideways(0, right: true);
        for (uint t = 1; t <= Lurch.Total; t++)
            Step(ref frozen, Frame(0, 0, t), Run with { CanMove = false }, view);
        Assert.Equal((C5, C5), (frozen.X, frozen.Y));
        Assert.False(frozen.Lurch.Active); // its time passed all the same
    }

    [Fact]
    public void AMoveOfTgsEndsTheStumble()
    {
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Lurch = Lurch.Sideways(0, right: true);
        MotionStep.Displace(ref s, 5, 6, 1, 2);
        Assert.False(s.Lurch.Active);
    }

    [Fact]
    public void ThePredictionTakesAServerStartedStumbleSmoothly()
    {
        var view = new GridView();
        MotionState start = MotionState.AtTile(5, 5, 1);
        var predictor = new MotionPredictor(start);
        MotionState server = start;
        const int latency = 4;
        var inFlight = new Queue<MotionInput>();
        var acks = new Queue<(MotionState, uint)>();
        float worst = 0f;
        for (int tick = 0; tick < 80; tick++)
        {
            MotionInput frame = predictor.Push(0, 60, 0, MotionInputFlags.None, Run, view);
            inFlight.Enqueue(frame);
            if (inFlight.Count > latency)
            {
                if (tick == 30)
                    server.Lurch = Lurch.Sideways(server.Yaw, right: true); // a drug's Life starts it between two steps
                MotionInput step = inFlight.Dequeue();
                MotionStep.Step(ref server, in step, Run, view, new MotionEvents());
                acks.Enqueue((server, step.Seq));
            }
            if (acks.Count > latency)
            {
                (MotionState state, uint seq) = acks.Dequeue();
                Reconciliation r = predictor.Reconcile(state, seq, Run, view);
                Assert.NotEqual(CorrectionKind.Snapped, r.Kind);
                worst = Math.Max(worst, r.ErrorTiles);
            }
        }
        Assert.InRange(worst, 0f, 0.03f); // the lead brought it before it pushed: at most a tick of the push was guessed wrong
        Assert.Equal(0, predictor.Counters.Snaps);
        Assert.InRange(predictor.Predicted.X - C5, 110, Lurch.StepReach);
    }
}
