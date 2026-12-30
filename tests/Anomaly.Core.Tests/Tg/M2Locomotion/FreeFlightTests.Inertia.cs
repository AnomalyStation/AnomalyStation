using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Tg.M2Locomotion;

// Inertia: without weight every push adds to the speed that a body has, so many weak ones make it fast, and it takes as much to stop it.
public partial class FreeFlightTests
{
    // The speed that one newton gives from rest, subunits a tick: a tile in 5 deciseconds.
    private const double Newton = 25.6;

    // The way (of length 1) of a look: east, north, up.
    private static (double X, double Y, double Z) Way(double yaw, double pitch)
    {
        (yaw, pitch) = (yaw * Math.PI / 180, pitch * Math.PI / 180);
        return (Math.Sin(yaw) * Math.Cos(pitch), Math.Cos(yaw) * Math.Cos(pitch), Math.Sin(pitch));
    }

    // It drifts that way, so many times as fast as one newton sends it off (0: it hangs still).
    private static void AssertDrifts(T2Room r, mob_living who, (double X, double Y, double Z) way, double pace, int ticks = 16)
    {
        List<MotionState> went = Fly(r, who, 0, 0, 0, ticks, fastest: 300);
        MotionState from = went[0], to = went[^1];
        double speed = pace * Newton * ticks;
        Assert.True(Math.Abs(to.X - from.X - way.X * speed) < 2 && Math.Abs(to.Y - from.Y - way.Y * speed) < 2 && Math.Abs(High(in to) - High(in from) - way.Z * speed) < 2,
            $"expected ({way.X * speed:0.0}, {way.Y * speed:0.0}, {way.Z * speed:0.0}) subunits in {ticks} ticks\n{Trace(went)}");
    }

    private static void Fire(T2Room r, mob_living shooter, obj_item weapon, double yaw, double pitch) => r.In(() =>
    {
        (double x, double y, _) = Way(yaw, 0);
        turf target = locate((int)shooter.x + (int)Math.Round(4 * x), (int)shooter.y + (int)Math.Round(4 * y), (int)shooter.z);
        string aim = "icon-x=16;icon-y=16;" + ClientSeam.AimParam(Dm.num(shooter.x) * 32, Dm.num(shooter.y) * 32, 48, yaw, pitch);
        (shooter.next_move, shooter.next_click) = (-1, -1);
        FlightSeam.NoteAim(shooter, params2list(aim) as DmList);
        if (weapon is obj_item_gun gun)
            Waiting.Detach(gun.try_fire_gun(target, shooter, aim));
        else
            Waiting.Detach(((obj_item_pneumatic_cannon)weapon).Fire(shooter, target));
    });

    private static obj_item Armed(T2Room r, mob_living_carbon_human who, Type type)
    {
        obj_item weapon = r.In(() =>
        {
            var made = (obj_item)Dm.@new(type, who.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(who.put_in_active_hand(made))));
            if (made is obj_item_gun_grenadelauncher launcher)
                Dm.append(ref launcher.grenades, Dm.@new<obj_item_grenade_smokebomb>(launcher));
            if (made is obj_item_gun_blastcannon cannon)
                (cannon.bombcheck, cannon.debug_power) = (FALSE, 1);
            if (made is obj_item_pneumatic_cannon pies)
                Waiting.Detach(pies.fill_with_type(typeof(obj_item_food_pie_cream), 3));
            return made;
        });
        r.Step(2);
        return weapon;
    }

    [Theory]
    [InlineData(typeof(obj_item_gun_ballistic_automatic_tommygun), 0.1, 3)]
    [InlineData(typeof(obj_item_gun_ballistic_automatic_pistol), 0.075, 3)]
    [InlineData(typeof(obj_item_gun_energy_laser), 0.05, 3)]
    [InlineData(typeof(obj_item_pneumatic_cannon_pie), 0.1, 2)]
    // the launchers: 8.5, 6.25, 5.5 and 8.5 m/s
    [InlineData(typeof(obj_item_gun_ballistic_rocketlauncher_unrestricted), 2.125, 1)]
    [InlineData(typeof(obj_item_gun_ballistic_revolver_grenadelauncher_unrestricted), 1.5625, 1)]
    [InlineData(typeof(obj_item_gun_grenadelauncher), 1.375, 1)]
    [InlineData(typeof(obj_item_gun_blastcannon), 2.125, 1)]
    public void EveryRoundPushesTheShooterStraightBackAndAddsToTheSpeed(Type type, double pace, int rounds)
    {
        const double yaw = 30, pitch = -20;
        (double x, double y, double z) = Way(yaw, pitch);
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, z: 2);
        obj_item weapon = Armed(r, bob, type);
        AssertDrifts(r, bob, default, 0);
        for (int round = 1; round <= rounds; round++)
        {
            Fire(r, bob, weapon, yaw, pitch);
            r.Step(MotionPredictor.PushSteps);
            AssertDrifts(r, bob, (-x, -y, -z), round * pace, pace > 1 ? 5 : 16);
        }
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ShotsTheOtherWayTakeTheSpeedAwayAgain()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, z: 2);
        obj_item gun = Armed(r, bob, typeof(obj_item_gun_ballistic_automatic_tommygun));
        for (int round = 0; round < 6; round++)
        {
            Fire(r, bob, gun, round < 3 ? 90 : 270, 0);
            r.Step(10);
        }
        AssertDrifts(r, bob, default, 0);
        Assert.Null(r.In(() => bob.drift_handler));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhoHasWeightStandsFastWhenHeFires()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 4);
        obj_item gun = Armed(r, bob, typeof(obj_item_gun_ballistic_automatic_tommygun));
        Fire(r, bob, gun, 90, 0);
        r.Step(10);
        MotionState from = r.State(bob);
        float rounds = r.In(() => ((obj_item_gun_ballistic)gun).get_ammo());
        for (int round = 0; round < 3; round++)
        {
            Fire(r, bob, gun, 90, 0);
            r.Step(10);
        }
        Assert.Equal((from.X, from.Y, from.Height), (r.State(bob).X, r.State(bob).Y, r.State(bob).Height));
        Assert.Equal(rounds - 3, r.In(() => ((obj_item_gun_ballistic)gun).get_ammo())); // (it did fire)
        r.AssertNoRuntimes();
    }

    [Fact]
    public void PushesAddUpWhicheverWayTheyGo()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 5, 5, z: 2);
        void Push(double angle, double newtons, double rise = 0) => r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.newtonian_move((float)angle, drift_force: (float)newtons, dm_rise: (float)rise)))));
        Push(90, 0.3);
        AssertDrifts(r, bob, (1, 0, 0), 0.3);
        Push(0, 0.4);
        AssertDrifts(r, bob, (0.6, 0.8, 0), 0.5);
        Push(0, 0.5, rise: 1); // straight up
        AssertDrifts(r, bob, (0.3, 0.4, 0.5), 1);
        Push(0, 0.5, rise: -1);
        Push(180 + Math.Atan2(0.3, 0.4) * 180 / Math.PI, 0.5);
        AssertDrifts(r, bob, default, 0);
        Assert.Null(r.In(() => bob.drift_handler));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhoDriftsSlowlyIsMovedByATileAsQuicklyAsAnybody()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 5, 5, z: 2);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.newtonian_move(90, instant: TRUE, drift_force: 0.05f))))); // (its loop makes its first move at once)
        r.Step(5);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 5, 2))));
        r.Step(8);
        Assert.False(r.State(bob).Slide.Active);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APushFromOneNewtonOnGivesTgsSpeedAndNothingGoesFasterThanItsStrongest()
    {
        (double X, double Y, double Z) east = (1, 0, 0), v = LocomotionSeam.Pushed(default, east, 1, null);
        Assert.Equal(1, v.X, 6);
        Assert.Equal(1 + 0.375 * 3, LocomotionSeam.Pushed(default, east, 4, null).X, 6); // INERTIA_SPEED_COEF
        for (int i = 0; i < 100; i++)
            v = LocomotionSeam.Pushed(v, east, 4, null);
        Assert.Equal(LocomotionSeam.PaceOf(INERTIA_FORCE_CAP), v.X, 6);
        // no faster than the cap by such a push, and one the other way is not held up by it
        Assert.Equal(1, LocomotionSeam.Pushed(LocomotionSeam.Pushed(default, east, 1, 1), east, 1, 1).X, 6);
        Assert.Equal(3, LocomotionSeam.Pushed((3, 0, 0), east, 1, 1).X, 6);
        Assert.Equal(2, LocomotionSeam.Pushed((3, 0, 0), (-1, 0, 0), 1, 1).X, 6);
        Assert.Equal(7.5, LocomotionSeam.PaceOf(LocomotionSeam.NewtonsFor(7.5)), 4);
        Assert.Equal(0.25, LocomotionSeam.PaceOf(LocomotionSeam.NewtonsFor(0.25)), 4);
    }

    [Fact]
    public void AnExosuitIsPushedAFifthAsMuch()
    {
        T2Room r = Station(gravity: false, hall: true);
        r.In(() =>
        {
            var suit = Dm.@new<obj_vehicle_sealed_mecha_ripley_mk2>(locate(8, 8, 2));
            Assert.True(Dm.truthy(Waiting.NoSleep(suit.newtonian_move(90))));
            Assert.Equal(0.2f, suit.drift_handler.drift_force, 4);
            Assert.True(Dm.truthy(Waiting.NoSleep(suit.newtonian_move(90))));
            Assert.Equal(0.4f, suit.drift_handler.drift_force, 4);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatHitsOneWhoFloatsPushesThemOn()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, z: 2);
        obj_item box = r.In(() => Dm.@new<obj_item_storage_toolbox>(locate(5, 8, 2))); // (tg: a small item is too light to push anything)
        r.In(() => Waiting.Detach(box.throw_at(bob, 7, 2)));
        r.Step(20);
        AssertDrifts(r, bob, (1, 0, 0), r.In(() => LocomotionSeam.PaceOf(LocomotionSeam.ThrowForce(box))));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(typeof(obj_item_pen), 0.4)]     // 2.4 m/s, tiny
    [InlineData(typeof(obj_item_wrench), 0)]    // 4, small
    [InlineData(typeof(obj_item_storage_toolbox), -0.3)] // 5.2, bulky
    public void OneThrowAheadStopsWhoDriftsOffFromAWall(Type type, double left)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 4, 8, z: 2);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand((obj_item)Dm.@new(type, bob.loc))))));
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.newtonian_move(90)))));
        AssertDrifts(r, bob, (1, 0, 0), 1, 4);
        r.Command(() => Waiting.Detach(bob.throw_item(locate(14, 8, 2))));
        r.Step();
        AssertDrifts(r, bob, (1, 0, 0), 1, 1); // the client shows this step already when one throws
        AssertDrifts(r, bob, (1, 0, 0), left);
        r.AssertNoRuntimes();
    }
}
