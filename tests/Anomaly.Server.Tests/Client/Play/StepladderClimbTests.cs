using Anomaly.Client.Shared;
using Anomaly.Protocol;
using Xunit;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV1700: a stepladder's climber is drawn on the step side it climbs, and rocks with each rung.</summary>
public class StepladderClimbTests
{
    // a stepladder facing north on tile (5, 5) of level 1
    private static byte Ladder(int x, int y, int z) => x == 5 && y == 5 && z == 1 ? (byte)1 : (byte)0;

    private static (float X, float Y) Settled(LadderPull pull, float x, float y, int z, RideState ride, byte dir)
    {
        (float X, float Y) at = (x, y);
        for (int i = 0; i < 30; i++)
            at = pull.Pull(x, y, z, ride, 100, 101, 0.05, null, Ladder, dir);
        return at;
    }

    [Fact]
    public void GoingUpTheClimberIsDrawnOnTheNearestStepSide()
    {
        var ride = new RideState(1, EndTick: 140, Ticks: 40);
        (float x, float y) = Settled(new LadderPull(), 5.1f, 4f, 1, ride, 1);
        Assert.Equal(5f, x, 3);
        Assert.Equal(5f - LadderPull.StepladderReach, y, 3);
        (x, y) = Settled(new LadderPull(), 4.9f, 6f, 1, ride, 2);
        Assert.Equal(5f + LadderPull.StepladderReach, y, 3);
    }

    [Fact]
    public void GoingDownTheClimberIsDrawnOnTheSideItFacesElseTheFront()
    {
        var ride = new RideState(-1, EndTick: 140, Ticks: 40);
        (_, float y) = Settled(new LadderPull(), 5f, 5f, 2, ride, 2); // faces south: the south side
        Assert.Equal(5f - LadderPull.StepladderReach, y, 3);
        (_, y) = Settled(new LadderPull(), 5f, 5f, 2, ride, 4); // faces east, across it: the ladder's front (north)
        Assert.Equal(5f + LadderPull.StepladderReach, y, 3);
    }

    [Fact]
    public void GoingDownTheClimberIsNotDrawnOnABlockedSide()
    {
        var ride = new RideState(-1, EndTick: 140, Ticks: 40);
        var pull = new LadderPull();
        (float X, float Y) at = (5f, 5f);
        for (int i = 0; i < 30; i++)
            at = pull.Pull(5f, 5f, 2, ride, 100, 101, 0.05, null, Ladder, 2, (x, y, z) => x == 5 && y == 4 && z == 1); // a wall south of it
        Assert.Equal(5f + LadderPull.StepladderReach, at.Y, 3);
    }

    [Fact]
    public void TheShakeFollowsTheClimbAndIsNoneOffTheLadder()
    {
        Assert.Equal(0f, ClimbShake.Sway(0.3, 0f));
        Assert.Equal((0f, 0f), ClimbShake.Eye(0.3, 0f));
        Assert.True(Math.Abs(ClimbShake.Sway(0.2, 1f)) > 0.03f);
        Assert.True(ClimbShake.Eye(0.1, 1f).Up > 0f);
    }
}
