using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>A flight straight up or down is no jump between levels: at any speed and frame rate a thing is drawn where it is, and one that is put somewhere else is not drawn as falling there.</summary>
public class LevelRiseFlightTests
{
    private static readonly float Level = TileSpace.LevelHeight;

    // The thing drawn at a height (levels): on the level that is there, so high over its floor. How far from the height the drawing is.
    private static double Off(LevelRise rise, double height, double clock)
    {
        int z = (int)Math.Floor(height);
        float over = (float)((height - z) * Level);
        return rise.Rise(5, 5, z, over, RideState.None, clock * 20, (long)(clock * 20) + 2, clock) / Level;
    }

    [Theory]
    [InlineData(4.2, 1 / 60.0)] // a jetpack
    [InlineData(4.2, 1 / 12.0)]
    [InlineData(12.5, 1 / 60.0)]
    [InlineData(12.5, 1 / 20.0)]
    [InlineData(40, 1 / 144.0)]
    [InlineData(40, 1 / 60.0)]
    [InlineData(-40, 1 / 30.0)]
    public void Whoever_speeds_up_flies_on_and_stops_is_drawn_where_they_are(double speed, double frame)
    {
        var rise = new LevelRise();
        double height = 100, clock = 0, worst = 0;
        foreach ((double From, double To, double Seconds) leg in new (double, double, double)[] { (0, 0, 0.2), (0, speed, 0.5), (speed, speed, 4), (speed, 0, 0.5), (0, 0, 0.5) })
            for (double t = 0; t < leg.Seconds; t += frame)
            {
                height += (leg.From + (leg.To - leg.From) * Math.Min(1, t / leg.Seconds)) * frame;
                clock += frame;
                worst = Math.Max(worst, Math.Abs(Off(rise, height, clock)));
            }
        Assert.InRange(worst, 0, 1e-3);
    }

    [Fact]
    public void Frames_of_unequal_length_do_not_make_a_flight_a_jump()
    {
        var rise = new LevelRise();
        var random = new Random(5);
        double height = 100, clock = 0;
        for (int i = 0; i < 600; i++)
        {
            double frame = i % 50 == 49 ? 0.2 : 0.004 + random.NextDouble() * 0.03; // (a long frame now and then)
            height += 10 * Math.Min(1, clock) * frame;
            clock += frame;
            Assert.InRange(Math.Abs(Off(rise, height, clock)), 0, 1e-3);
        }
    }

    [Theory]
    [InlineData(20)]
    [InlineData(-30)]
    public void A_push_of_a_blast_is_caught_up_with_in_a_moment(double speed)
    {
        var rise = new LevelRise();
        const double frame = 1 / 60.0;
        double height = 100, clock = 0, off = 0;
        for (int i = 0; i < 20; i++)
            Assert.Equal(0, Off(rise, height, clock += frame), 3);
        for (int i = 0; i < 60; i++)
        {
            off = Math.Abs(Off(rise, height += speed * frame, clock += frame));
            Assert.InRange(off, 0, Math.Abs(speed) * frame + 1e-3); // a frame's way behind at most, never more and more
        }
        Assert.Equal(0, off, 3);
    }

    [Fact]
    public void One_who_is_put_on_a_level_after_another_does_not_fall_behind()
    {
        // a level at a time, five times a second, as something that is moved in steps
        var rise = new LevelRise();
        const double frame = 1 / 60.0;
        double clock = 0, worst = 0;
        for (int i = 0; i < 600; i++)
            worst = Math.Max(worst, Math.Abs(rise.Rise(5, 5, 10 + i / 12, 0, RideState.None, clock * 20, (long)(clock * 20) + 2, clock += frame) / Level));
        Assert.InRange(worst, 0.9, 2.1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void Across_the_ends_of_space_one_goes_on_from_the_other_side(double speed)
    {
        var rise = new LevelRise();
        const double frame = 1 / 60.0;
        double height = 4001, clock = 0;
        for (int i = 0; i < 120; i++)
        {
            height += speed * frame * Math.Min(1, i / 30.0);
            Assert.Equal(0, Off(rise, i < 60 ? height : height - 3998, clock += frame), 3);
        }
    }
}
