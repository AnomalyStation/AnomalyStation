using System.Runtime.CompilerServices;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.M7x;

/// <summary>The shot of a gun held in a hand starts at the gun, not at the eye, and flies to the point under the crosshair (HeldGun, GunStart).</summary>
public class HeldGunTests
{
    private const int LineY = 5, From = 3, Mid = 8, Width = 16;
    private const double Eye = 1.3, Wall = (Width - 0.5 - From) * 2;

    private static (AudioRoom R, mob_living_carbon_human Shooter, obj_item_gun Gun) Room(bool left)
    {
        var r = new AudioRoom(Width, 9, seed: 9301);
        r.Step(20);
        return r.In(() =>
        {
            var shooter = Dm.@new<mob_living_carbon_human>(locate(From, LineY, 1));
            var gun = Dm.@new<obj_item_gun_energy_laser>(locate(From, LineY, 1));
            Waiting.NoSleep(shooter.put_in_hand(gun, left ? 1 : 2));
            return (r, shooter, (obj_item_gun)gun);
        });
    }

    // A shot aimed from an eye so many metres north of and ahead of the middle of the shooter's tile, `far` metres to the point under the crosshair (0: the client did not say).
    private static obj_projectile Aim(mob source, obj_item_gun gun, double far, double aside = 0, double ahead = 0, double yaw = 90, double pitch = 0)
    {
        var p = Dm.@new<obj_projectile_beam_emitter_hitscan>(source.loc);
        (p.firer, p.fired_from) = (source, gun);
        Waiting.NoSleep(p.aim_projectile(locate(Width, LineY, 1), source, params2list("icon-x=16;icon-y=16;left=1;button=left;"
            + ClientSeam.AimParam(From * 32 + ahead * 16, LineY * 32 + aside * 16, Eye * 16, yaw, pitch) + (far > 0 ? ";" + ClientSeam.FarParam(far) : ""))));
        return p;
    }

    private static void Start(obj_projectile p, double ahead, double aside, double up, [CallerArgumentExpression(nameof(p))] string shot = null)
        => Assert.True(Math.Abs(p.dm_origin_x / 16 - From * 2 - ahead) < 0.005 && Math.Abs(p.dm_origin_y / 16 - LineY * 2 - aside) < 0.005 && Math.Abs(p.dm_origin_h / 16 - up) < 0.005,
            $"{shot} starts {p.dm_origin_x / 16 - From * 2:0.00} m ahead, {p.dm_origin_y / 16 - LineY * 2:0.00} m north and {p.dm_origin_h / 16:0.00} m up");

    [Theory]
    [InlineData(90, 0, 12)]
    [InlineData(37, 11, 5)]
    [InlineData(200, -25, 2.5)]
    public void TheShotGoesFromTheGunThroughThePointUnderTheCrosshair(double yaw, double pitch, double far)
    {
        (AudioRoom r, mob_living_carbon_human shooter, obj_item_gun gun) = Room(left: false);
        r.In(() =>
        {
            obj_projectile p = Aim(shooter, gun, far, yaw: yaw, pitch: pitch);
            (double x, double y) = ShotGeometry.Heading(yaw);
            double flat = Math.Cos(pitch * Math.PI / 180) * far * 16;
            (double toX, double toY, double toH) = (From * 32 + x * flat, LineY * 32 + y * flat, Eye * 16 + Math.Sin(pitch * Math.PI / 180) * far * 16);
            (double startX, double startY) = (p.dm_origin_x - From * 32, p.dm_origin_y - LineY * 32);
            Assert.Equal(0.2 * 16, startX * y - startY * x, 0.05); // to the right of the view
            double way = Math.Sqrt((toX - p.dm_origin_x) * (toX - p.dm_origin_x) + (toY - p.dm_origin_y) * (toY - p.dm_origin_y));
            (double lineX, double lineY) = ShotGeometry.Heading(Dm.num(p.angle));
            Assert.Equal(toX, p.dm_origin_x + lineX * way, 0.1);
            Assert.Equal(toY, p.dm_origin_y + lineY * way, 0.1);
            Assert.Equal(toH, p.dm_origin_h + p.dm_slope * way, 0.1);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ItStartsAtTheEyeAtACloseTargetWithoutAGunInHandAndWhenTheClientDoesNotSayHowFar()
    {
        (AudioRoom r, mob_living_carbon_human shooter, obj_item_gun gun) = Room(left: false);
        r.In(() =>
        {
            Start(Aim(shooter, gun, Wall), 0.5, -0.2, Eye - 0.25);
            Start(Aim(shooter, gun, 0.5), 0, 0, Eye);
            Start(Aim(shooter, gun, 0), 0, 0, Eye);
            Start(Aim(shooter, null, Wall), 0, 0, Eye); // a spell, spit
            Waiting.NoSleep(shooter.dropItemToGround(gun));
            Start(Aim(shooter, gun, Wall), 0, 0, Eye);
            Assert.Equal((0, 0, 0), GunStart.FromEye(90, 0, 0.6, Eye, left: true));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ItStartsAtTheEyeWhenSomethingIsBetweenTheEyeAndTheGun()
    {
        (AudioRoom r, mob_living_carbon_human shooter, obj_item_gun gun) = Room(left: false);
        r.In(() =>
        {
            // a person whose shoulder the gun would be in
            var other = Dm.@new<mob_living_carbon_human>(locate(From, LineY - 1, 1));
            Start(Aim(shooter, gun, Wall, aside: -1.5, ahead: -0.5), -0.5, -1.5, Eye);
            qdel(other);
            Start(Aim(shooter, gun, Wall, aside: -1.5, ahead: -0.5), 0, -1.7, Eye - 0.25);
            // a locker that the gun would be in
            var locker = Dm.@new<obj_structure_closet>(locate(From, LineY - 1, 1));
            Start(Aim(shooter, gun, Wall, aside: -1.55, ahead: -0.5), -0.5, -1.55, Eye);
            qdel(locker);
            // a wall
            Waiting.NoSleep(((turf)locate(From, LineY - 1, 1)).ChangeTurf(typeof(turf_closed_wall)));
            Start(Aim(shooter, gun, Wall, aside: -0.9), 0, -0.9, Eye);
        });
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingBesideTheEyesLineIsHitByTheGunOnItsSide(bool left)
    {
        (AudioRoom r, mob_living_carbon_human shooter, obj_item_gun gun) = Room(left);
        obj_structure_closet locker = r.In(() => Dm.@new<obj_structure_closet>(locate(Mid, LineY - 1, 1)));
        bool Hits(double aside, double far)
        {
            r.In(() => Waiting.NoSleep(Aim(shooter, gun, far, aside).fire()));
            r.Step(1);
            return r.In(() =>
            {
                bool hurt = Dm.num(locker.atom_integrity) < locker.max_integrity;
                locker.atom_integrity = locker.max_integrity;
                return hurt;
            });
        }
        double beside = -1.8; // the eye's line just misses the locker's north side
        while (Hits(beside, 0) && beside < 0)
            beside += 0.04;
        Assert.InRange(beside, -1.7, -0.1);
        Assert.Equal(!left, Hits(beside, Wall)); // the right hand is on the locker's side
        r.AssertNoRuntimes();
    }
}
