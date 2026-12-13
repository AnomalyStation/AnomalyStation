using Anomaly.Client.Shared.Icons;

namespace Anomaly.Server.Tests.Client.Render;

// A thing's filter animation is evaluated a few times a second, not every frame (its picture is recomposed on the CPU each time).
public class FilterSteppingTests
{
    [Fact]
    public void TheTickStepsAFewTimesASecondNeverAheadOfTheFrame()
    {
        const int tps = 20;
        double step = (double)tps / FilterPlayback.StepsPerSecond;
        var seen = new HashSet<double>();
        for (double t = 100; t < 120; t += 1.0 / 3) // 60 frames a second for a second
        {
            double stepped = FilterPlayback.SteppedTick(t, tps, 7);
            Assert.InRange(t - stepped, 0, step);
            seen.Add(stepped);
        }
        Assert.InRange(seen.Count, FilterPlayback.StepsPerSecond, FilterPlayback.StepsPerSecond + 1);
    }

    [Fact]
    public void ThingsStepAtTheirOwnPhase()
    {
        var steps = Enumerable.Range(0, 8).Select(id => FilterPlayback.SteppedTick(100.95, 20, id * 32)).Distinct().Count();
        Assert.True(steps > 1);
    }
}
