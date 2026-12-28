using Anomaly.Core.DmShim;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Tg.M2Integration;

/// <summary>
/// The way a shove drives a body (DV2013): straight away from the shover's middle, at any angle. Where tg's step moves the target (DV17), it goes by the bridge's 8-sector rule at 22.5 degrees.
/// </summary>
public class ShoveDirectionTests
{
    private static void RightClick(T2Room r, mob_living_carbon_human who, atom target)
    {
        r.Command(() => ClientSeam.Click(who.client, target, ClientSeam.ClickParams(RIGHT_CLICK)));
        r.Step();
    }

    [Theory]
    [InlineData(1)]  // 85 subunits south of the tile's middle: the target is 18 degrees north of east
    [InlineData(2)]  // 170 south (on the tile below): 34 degrees
    public void ABodyIsShovedStraightAwayFromTheShover(int ticksSouth)
    {
        var r = new T2Room(1501);
        mob_living_carbon_human a = r.Join(8, 8, "Alice", name: "shover");
        mob_living_carbon_human b = r.Dummy(9, 8, name: "target");
        r.Go(a, 0, (sbyte)-MotionInput.MaxMove, T2Room.Yaw(SOUTH), ticksSouth);
        r.Go(a, 0, 0, T2Room.Yaw(EAST), 1); // stand still, facing the target
        MotionState sa = r.State(a), sb = r.State(b);
        long dx = sb.X - sa.X, dy = sb.Y - sa.Y;
        Assert.True(dx > 0 && dy > 0, $"the offset is not north of east: ({dx},{dy})");
        RightClick(r, a, b);
        r.Step(Lurch.Ticks);
        MotionState to = r.State(b);
        double length = Math.Sqrt(dx * dx + dy * dy);
        Assert.InRange(to.X - sb.X - 256 * dx / length, -3, 3);
        Assert.InRange(to.Y - sb.Y - 256 * dy / length, -3, 3);
        r.AssertOnLoc(b);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSectorRuleIsTheWishRule()
    {
        Assert.Equal(MotionDir.East, LocomotionSeam.SectorDir(256, 85));
        Assert.Equal((byte)(MotionDir.North | MotionDir.East), LocomotionSeam.SectorDir(256, 170));
        Assert.Equal(MotionDir.South, LocomotionSeam.SectorDir(-10, -256));
        Assert.Equal(MotionDir.None, LocomotionSeam.SectorDir(0, 0));
        for (sbyte x = -127; x < 127; x += 7)
            for (sbyte y = -127; y < 127; y += 11)
                Assert.Equal(LocomotionSeam.WishDir(x, y), LocomotionSeam.SectorDir(x, y));
    }
}
