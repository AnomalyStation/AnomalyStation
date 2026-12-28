using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>
/// DV397: a ladder's rails (<see cref="LadderBody"/>) stand across the north side of its tile, or across the side behind its dir: a capsule walking onto
/// the tile against them stops before them, touching, at <see cref="LadderBody.Front"/>; one walking along that side is stopped too; the rest of the tile
/// is free to cross.
/// </summary>
public class LadderMotionTests
{
    private const int Radius = 45; // MotionMath.DefaultRadius in subunits

    [Fact]
    public void WalkingNorthStopsBeforeTheRailsAtTheClimbingSpot()
    {
        GridView view = new GridView().Ladder(5, 6);
        MotionState s = MotionState.AtTile(5, 5, 1);
        for (int i = 0; i < 30; i++)
            Step(ref s, Frame(0, 127), Run, view);
        Assert.Equal(LadderBody.Front(5, 6, 2, Radius), (s.X, s.Y));
    }

    [Fact]
    public void WalkingAlongTheRailsIsStoppedAndTheSouthOfTheTileIsFree()
    {
        GridView view = new GridView().Ladder(6, 5);
        // along the rails' line, from the tile west of the ladder: stopped before the west rail
        MotionState along = MotionState.AtTile(4, 5, 1);
        along.Y += LadderBody.Line;
        for (int i = 0; i < 30; i++)
            Step(ref along, Frame(127, 0), Run, view);
        Assert.True(along.X <= 6 * 256 - LadderBody.HalfSpan - Radius, $"stopped at {along.X}");
        // across the tile's south half: no obstacle
        MotionState south = MotionState.AtTile(4, 5, 1);
        south.Y -= 40;
        for (int i = 0; i < 30; i++)
            Step(ref south, Frame(127, 0), Run, view);
        Assert.True(south.TileX >= 8, $"reached tile {south.TileX}");
    }

    [Fact]
    public void ACapsuleSqueezedIntoTheRailsIsPushedOutAndNoContactIsRaised()
    {
        GridView view = new GridView().Ladder(5, 5);
        MotionState s = MotionState.AtTile(5, 5, 1);
        s.Y += LadderBody.Line - 20;
        List<MotionEvent> events = Step(ref s, Frame(0, 0), Run, view);
        (int fx, int fy) = LadderBody.Front(5, 5, 2, Radius);
        Assert.Equal(fx, s.X);
        Assert.True(s.Y <= fy, $"pushed to {s.Y}");
        Assert.DoesNotContain(events, e => e.Kind == MotionEventKind.Contact);
    }

    // the rails and the climbing spot of a ladder without a dir, as they were before its dir counted
    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void ALadderWithoutADirStandsWhereItAlwaysDid(byte dir)
    {
        var rails = new List<CapsuleObstacle>();
        LadderBody.Gather(new GridView().Ladder(5, 6), 5, 6, 1, rails);
        const float thin = 8f / 256f;
        Assert.Equal(new CapsuleObstacle[] { new(-1, 1220, 1646, thin), new(-1, 1280, 1646, thin), new(-1, 1340, 1646, thin) }, rails);
        Assert.Equal((1280, 1593), LadderBody.Front(5, 6, dir, Radius));
        Assert.Equal((0.25, -0.5), LadderBody.Unturned(dir, 0.25, -0.5));
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(2, 0, -1)]
    [InlineData(4, 1, 0)]
    [InlineData(8, -1, 0)]
    public void ATurnedLadderIsClimbedFromTheSideItsDirNamesAndLeftThere(byte dir, int x, int y)
    {
        GridView view = new GridView().Ladder(10, 10, dir);
        // from the tile before it, against the rails
        MotionState s = MotionState.AtTile(10 + x, 10 + y, 1);
        for (int i = 0; i < 30; i++)
            Step(ref s, Frame((sbyte)(-127 * x), (sbyte)(-127 * y)), Run, view);
        Assert.Equal(LadderBody.Front(10, 10, dir, Radius), (s.X, s.Y));
        // from the tile behind it: stopped by them too
        MotionState behind = MotionState.AtTile(10 - x, 10 - y, 1);
        for (int i = 0; i < 30; i++)
            Step(ref behind, Frame((sbyte)(127 * x), (sbyte)(127 * y)), Run, view);
        int past = (behind.X - 10 * 256) * x + (behind.Y - 10 * 256) * y;
        Assert.True(past <= -LadderBody.Line - Radius, $"came {past} past the tile's centre");
        // across the tile before the rails: free
        MotionState across = MotionState.AtTile(10 - 2 * y, 10 + 2 * x, 1);
        (across.X, across.Y) = (across.X + 40 * x, across.Y + 40 * y);
        for (int i = 0; i < 30; i++)
            Step(ref across, Frame((sbyte)(127 * y), (sbyte)(-127 * x)), Run, view);
        Assert.True((across.TileX - 10) * y - (across.TileY - 10) * x >= 2, $"reached tile {across.TileX}, {across.TileY}");
        // and away again
        for (int i = 0; i < 30; i++)
            Step(ref s, Frame((sbyte)(127 * x), (sbyte)(127 * y)), Run, view);
        Assert.True((s.TileX - 10) * x + (s.TileY - 10) * y >= 2, $"left to tile {s.TileX}, {s.TileY}");
    }

    // a niche open to the north: between the rails at its open side and the wall behind there is no way out, turned north there is
    [Theory]
    [InlineData(2, false)]
    [InlineData(1, true)]
    public void AClimberInANicheGetsOutOnlyWhenTheLadderLooksAtItsOpenSide(byte dir, bool leaves)
    {
        GridView view = new GridView().Ladder(5, 5, dir).Solid(4, 5).Solid(6, 5).Solid(5, 4).Solid(4, 4).Solid(6, 4);
        MotionState s = MotionState.AtTile(5, 5, 1);
        (s.X, s.Y) = LadderBody.Front(5, 5, dir, Radius);
        foreach (sbyte side in new sbyte[] { 0, 127, -127 })
        {
            for (int i = 0; i < 20; i++)
                Step(ref s, Frame(side, 127), Run, view);
        }
        Assert.Equal(leaves, s.TileY > 5);
    }
}
