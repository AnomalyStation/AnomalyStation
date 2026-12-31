using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>How the others are drawn between two samples when they go from level to level: one who flies there goes on evenly at any speed, one who is put there is there at once.</summary>
public class InterpolationClimbTests
{
    private const int Tile = 256;

    // A flight of so many subunits a tick, a sample every tick, newest first.
    private static PoseSample[] Climb(int perTick, long first, int count)
        => Enumerable.Range(0, count).Select(i => new PoseSample(first + count - 1 - i, 5 * Tile, 5 * Tile, 10 + perTick * (count - 1 - i) / Tile, 0, 0, perTick * (count - 1 - i) % Tile)).ToArray();

    private static double Height(PoseSample[] samples, double tick)
    {
        Assert.True(SampleInterpolator.TryEvaluate(samples, tick, samples[0].Tick, null, out SampledPose pose));
        return pose.Z + pose.Height;
    }

    [Theory]
    [InlineData(53)] // a jetpack
    [InlineData(160)]
    [InlineData(230)]
    [InlineData(256)] // a level a tick, always as high over its floor
    [InlineData(500)]
    public void A_fast_climb_is_drawn_evenly(int perTick)
    {
        PoseSample[] samples = Climb(perTick, 100, 12);
        double before = Height(samples, 102);
        for (double tick = 102.25; tick <= 111; tick += 0.25)
        {
            double now = Height(samples, tick);
            Assert.Equal(perTick / 256.0 * 0.25, now - before, 3);
            before = now;
        }
    }

    [Fact]
    public void One_who_is_put_on_the_next_level_is_there_at_once()
    {
        PoseSample[] samples =
        {
            new(13, 5 * Tile, 5 * Tile, 2, 0, 0, 20),
            new(12, 5 * Tile, 5 * Tile, 2, 0, 0, 20),
            new(11, 5 * Tile, 5 * Tile, 1, 0, 0, 20),
            new(10, 5 * Tile, 5 * Tile, 1, 0, 0, 20),
        };
        Assert.Equal(1 + 20 / 256.0, Height(samples, 11.9), 3);
        Assert.Equal(2 + 20 / 256.0, Height(samples, 12), 3);
    }
}
