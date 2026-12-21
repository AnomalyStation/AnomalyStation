using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// tg's blob tiles (<see cref="ICollisionView.IsBlob"/>, <c>pass_flags_self = PASSBLOB</c>) stop a capsule as a wall; one with
/// <see cref="MotionParams.PassesBlob"/> (a blob creature) walks through them, lying or standing, and a wall stays a wall for it.
/// </summary>
public class BlobMotionTests
{
    private static int WalkEast(ref MotionState s, MotionParams p, ICollisionView view, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            Step(ref s, Frame(127, 0), p, view);
        return s.TileX;
    }

    [Fact]
    public void BlobTilesStopTheCrewAndLetABlobCreatureThrough()
    {
        GridView view = new GridView().Blob(6, 5).Blob(7, 5);
        MotionState crew = MotionState.AtTile(5, 5, 1);
        Assert.Equal(5, WalkEast(ref crew, Run, view, 10));

        MotionState lying = MotionState.AtTile(5, 5, 1);
        lying.Posture = Posture.Lying;
        lying.Driver = MotionDriver.Prone;
        Assert.Equal(5, WalkEast(ref lying, Run, view, 10));

        MotionState spore = MotionState.AtTile(5, 5, 1);
        Assert.True(WalkEast(ref spore, Run with { PassesBlob = true }, view, 15) >= 8);

        GridView walled = new GridView().Solid(6, 5);
        MotionState blocked = MotionState.AtTile(5, 5, 1);
        Assert.Equal(5, WalkEast(ref blocked, Run with { PassesBlob = true }, walled, 10));
    }
}
