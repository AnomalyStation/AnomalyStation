using Anomaly.Core.Motion;

namespace Anomaly.Core.Tests.Motion;

/// <summary>DV534: what a body without weight holds on to is told by the real distance to it, along the floor and in height.</summary>
public class HandReachTests
{
    private const int C = MotionMath.SubunitsPerTile;
    private static readonly MotionParams Person = MotionParams.DefaultRun;
    private static readonly int Side = MotionMath.Quantize(Person.Radius);

    private static bool Holds(int x, int y, int height, WalkTile shape, bool lattice, int tileX, int tileY, bool drifts = false)
        => MotionStep.CanHold(MotionState.AtTile(1, 1, 1) with { X = x, Y = y, Height = (short)height }, in Person, shape, lattice, tileX, tileY, drifts);

    [Fact]
    public void AWallIsInReachAMetreFromTheMiddleOfAPerson()
    {
        Assert.True(Holds(15 * C, 10 * C, 0, WalkTile.Wall, false, 16, 10));
        Assert.False(Holds(15 * C - 1, 10 * C, 0, WalkTile.Wall, false, 16, 10));
        Assert.True(Holds(15 * C, 10 * C, 500, WalkTile.Wall, false, 16, 10)); // however high one floats
        Assert.True(Holds(15 * C, 10 * C, 0, WalkTile.Wall, false, 16, 11)); // before a doorway, the wall on either side of it
        Assert.False(Holds(15 * C - 1, 10 * C, 0, WalkTile.Wall, false, 16, 11));
    }

    [Fact]
    public void ADriftEndsOnlyAtWhatItAllButTouches()
    {
        int touch = 16 * C - C / 2 - Side - MotionStep.DriftTouch;
        Assert.True(Holds(touch, 10 * C, 0, WalkTile.Wall, false, 16, 10, drifts: true));
        Assert.False(Holds(touch - 1, 10 * C, 0, WalkTile.Wall, false, 16, 10, drifts: true));
        Assert.False(Holds(touch, 10 * C + C / 2 - 1 - Side - MotionStep.DriftTouch + 1, 0, WalkTile.Wall, false, 16, 11, drifts: true)); // a corner is as far as it is
    }

    // a crate: half a metre high, less than half a tile wide
    [Fact]
    public void ASmallThingIsHeldByItsOwnSidesNotByItsTile()
    {
        var crate = new WalkTile([new WalkBox(-50, -50, 50, 50, 0, 64)]);
        int near = 16 * C - 50 - Side - MotionStep.ArmReach;
        Assert.True(Holds(near, 10 * C, 0, crate, false, 16, 10));
        Assert.False(Holds(near - 1, 10 * C, 0, crate, false, 16, 10));
        Assert.True(Holds(16 * C, 10 * C, 64 + MotionStep.ArmLift, crate, false, 16, 10));
        Assert.False(Holds(16 * C, 10 * C, 64 + MotionStep.ArmLift + 1, crate, false, 16, 10));
        Assert.True(Holds(16 * C, 10 * C, 64 + MotionStep.DriftTouch, crate, false, 16, 10, drifts: true));
        Assert.False(Holds(16 * C, 10 * C, 64 + MotionStep.DriftTouch + 1, crate, false, 16, 10, drifts: true));
        var lamp = new WalkTile([new WalkBox(-50, -50, 50, 50, 300, 340)]);
        Assert.True(Holds(16 * C, 10 * C, 300 - Person.Tall - MotionStep.ArmLift, lamp, false, 16, 10));
        Assert.False(Holds(16 * C, 10 * C, 300 - Person.Tall - MotionStep.ArmLift - 1, lamp, false, 16, 10));
    }

    [Fact]
    public void ALatticeIsHeldFromJustAboveItAndStopsWhoComesDownOnIt()
    {
        Assert.True(Holds(15 * C, 10 * C, 0, WalkTile.Empty, true, 16, 10)); // from beside it
        Assert.True(Holds(16 * C, 10 * C, MotionStep.ArmLift, WalkTile.Empty, true, 16, 10));
        Assert.False(Holds(16 * C, 10 * C, MotionStep.ArmLift + 1, WalkTile.Empty, true, 16, 10));
        Assert.False(Holds(16 * C - C / 2 - 1, 10 * C, 0, WalkTile.Empty, true, 16, 10, drifts: true)); // not before one is over it
        Assert.True(Holds(16 * C - C / 2, 10 * C, MotionStep.DriftTouch, WalkTile.Empty, true, 16, 10, drifts: true));
        Assert.False(Holds(16 * C, 10 * C, MotionStep.DriftTouch + 1, WalkTile.Empty, true, 16, 10, drifts: true));
    }
}
