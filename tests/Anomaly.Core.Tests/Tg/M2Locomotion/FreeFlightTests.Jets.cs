using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion;

// Jets: a held key gives speed for as long as it is held, and only stabilizers take it away again. A speed is in sixteenths of a subunit a tick here (Flow.Unit).
public partial class FreeFlightTests
{
    // What a jetpack of 1.5 newtons adds in a tick.
    private const int Burn = 38;

    private static obj_item_tank_jetpack Jetpack(T2Room r, mob_living_carbon_human who, bool stabilizers)
    {
        obj_item_tank_jetpack jet = r.In(() =>
        {
            var j = Dm.@new<obj_item_tank_jetpack_carbondioxide>(who.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(who.equip_to_slot_or_del(j, ITEM_SLOT_BACK))));
            Assert.True(Dm.truthy(Waiting.NoSleep(j.turn_on(who))));
            if (stabilizers)
                Waiting.NoSleep(j.configure_jetpack(TRUE, who));
            return j;
        });
        r.Step(5);
        return jet;
    }

    private static (int X, int Y, int Z) Speed(T2Room r, mob_living who) => r.In(() => LocomotionSeam.DriftOf(who));

    private static int TopSpeed(T2Room r, mob_living who) => (int)Math.Round((double)r.Params(who).TilesPerTick * C * Flow.Unit);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheLongerAKeyIsHeldTheFasterAJetpackFlies(bool stabilizers)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 4, 8, z: 2);
        Jetpack(r, bob, stabilizers);
        for (int tick = 1; tick <= 12; tick++)
        {
            int from = r.State(bob).X;
            Fly(r, bob, 127, 0, 0, 1);
            Assert.Equal((tick * Burn, 0, 0), Speed(r, bob));
            Assert.InRange(r.State(bob).X - from, tick * Burn / 16, tick * Burn / 16 + 1);
        }
        for (int tick = 11; tick >= 0; tick--)
        {
            Fly(r, bob, 0, 0, 0, 1);
            Assert.Equal(((stabilizers ? tick : 12) * Burn, 0, 0), Speed(r, bob));
        }
        Assert.Equal(stabilizers, r.In(() => bob.drift_handler == null));

        // the other way: without stabilizers it takes as long to stop as it took to get so fast
        Fly(r, bob, -127, 0, 0, 12);
        Assert.Equal((stabilizers ? -12 * Burn : 0, 0, 0), Speed(r, bob));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AJetpackFliesNoFasterThanItsWearerCanMove(bool stabilizers)
    {
        T2Room r = Station(gravity: false, hall: true);
        r.In(() => LocomotionSeam.SetSpeedScale(World.Current, 0.5f)); // the game's
        mob_living_carbon_human bob = Bob(r, 3, 4, z: 2);
        Jetpack(r, bob, stabilizers);
        int top = TopSpeed(r, bob);
        Assert.InRange(top, 800, 900); // 8.3 metres a second
        Fly(r, bob, 127, 0, 0, top / Burn);
        Assert.InRange(Speed(r, bob).X, top - Burn, top);
        Fly(r, bob, 127, 0, 0, 5);
        Assert.Equal((top, 0, 0), Speed(r, bob));

        // a key to the side: only stabilizers take the old speed away
        Fly(r, bob, 0, 127, 0, 40, fastest: 130);
        Assert.Equal((stabilizers ? 0 : top, top, 0), Speed(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ShotsAndPushesAddToTheSpeedOfAJetWithoutStabilizers()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 6, 8, z: 2);
        Jetpack(r, bob, stabilizers: false);
        obj_item gun = Armed(r, bob, typeof(obj_item_gun_ballistic_automatic_tommygun));
        Fly(r, bob, 127, 0, 0, 3);
        Fire(r, bob, gun, 0, 0);
        Fly(r, bob, 127, 0, 0, 3);
        Assert.Equal((6 * Burn, -41, 0), Speed(r, bob)); // (0.1 newtons)
        r.In(() => Waiting.NoSleep(bob.newtonian_move(180, drift_force: 0.5f)));
        Assert.Equal((6 * Burn, -246, 0), Speed(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void StabilizersHoldAgainstShotsAndPushes()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 6, 8, z: 2);
        Jetpack(r, bob, stabilizers: true);
        obj_item gun = Armed(r, bob, typeof(obj_item_gun_ballistic_automatic_tommygun));
        Fly(r, bob, 127, 0, 0, 3);
        Fire(r, bob, gun, 0, 0);
        r.In(() => Waiting.NoSleep(bob.newtonian_move(180, drift_force: 0.5f)));
        Fly(r, bob, 127, 0, 0, 3);
        Assert.Equal((6 * Burn, 0, 0), Speed(r, bob));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoseJetGoesOutFliesOn(bool stabilizers)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 4, 8, z: 2);
        obj_item_tank_jetpack jet = Jetpack(r, bob, stabilizers);
        Fly(r, bob, 127, 0, 0, 10);
        r.In(() => jet.turn_off(bob));
        (int X, int Y, int Z) speed = Speed(r, bob);
        Assert.Equal((10 * Burn, 0, 0), speed);
        int from = r.State(bob).X;
        Fly(r, bob, -127, 0, 0, 40); // (and there is nothing to push off)
        Assert.Equal(speed, Speed(r, bob));
        Assert.InRange(r.State(bob).X - from, 40 * 10 * Burn / 16 - 1, 40 * 10 * Burn / 16 + 1);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatDrawsOneWithAJetAddsToTheirSpeed()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 4, 4, z: 2);
        Jetpack(r, bob, stabilizers: false);
        Fly(r, bob, 0, 127, 0, 4);
        (int X, int Y, int Z) own = (0, 4 * Burn, 0);
        turf centre = r.In(() => locate(15, 5, 2));
        for (int i = 0; i < 60; i++)
        {
            if (i % 20 == 0)
                r.In(() => Assert.True(LocomotionSeam.Pull(bob, centre)));
            Fly(r, bob, 0, 0, 0, 1);
            Assert.Equal(own, Speed(r, bob));
        }
        Assert.True(r.State(bob).Flow.Active);
        List<MotionState> way = Fly(r, bob, 0, 0, 0, 60);
        Assert.False(r.State(bob).Flow.Active); // the pull is over
        (int X, int Y, int Z) after = Speed(r, bob);
        Assert.True(after.X > 200, after.ToString());
        for (int i = 2; i < way.Count; i++) // and nothing jerks as it goes over into the drift
            Assert.InRange(way[i].X - way[i - 1].X, after.X / 16 - 2, after.X / 16 + 2);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWallTakesOnlyTheSpeedTowardsIt()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 7, 4, z: 2);
        r.In(() =>
        {
            for (int y = 2; y <= 15; y++)
                Waiting.NoSleep(locate(9, y, 2).ChangeTurf(typeof(turf_closed_wall)));
        });
        Jetpack(r, bob, stabilizers: false);
        Fly(r, bob, 90, 90, 0, 14);
        (int X, int Y, int Z) speed = Speed(r, bob);
        Assert.True(speed is { X: > 300, Y: > 300 }, speed.ToString());
        Fly(r, bob, 0, 0, 0, 20);
        Assert.Equal((0, speed.Y, 0), Speed(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ADriftIsKeptAsItIsSet()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, z: 2);
        var random = new Random(5);
        r.In(() =>
        {
            foreach ((short, short, short) small in new (short, short, short)[] { (1, 0, 0), (0, -1, 0), (0, 0, 1), (-1, 1, -1), (0, 0, 0), (3, 0, 0) })
            {
                LocomotionSeam.DriftOn(bob, small);
                Assert.Equal(small, LocomotionSeam.DriftOf(bob));
            }
            for (int i = 0; i < 2000; i++)
            {
                int most = i % 2 == 0 ? 60 : 2300;
                var speed = ((short)random.Next(-most, most + 1), (short)random.Next(-most, most + 1), (short)random.Next(-most, most + 1));
                LocomotionSeam.DriftOn(bob, speed);
                Assert.Equal(speed, LocomotionSeam.DriftOf(bob));
            }
        });
        r.AssertNoRuntimes();
    }

    // What works like a jetpack flies like one: how hard it thrusts (newtons), and whether it has stabilizers.
    [Theory]
    [InlineData("boots", 2, false)]
    [InlineData("wings", 2.25, true)]
    [InlineData("moth wings", 1, true)]
    [InlineData("thrusters", 1.5, false)]
    public void WhatWorksLikeAJetpackFliesLikeOne(string what, double newtons, bool stabilizers)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 5, 8, z: 2);
        r.In(() =>
        {
            for (int z = 1; z <= 3; z++)
                foreach (turf_open t in Dm.each<turf_open>(block(locate(1, 1, z), locate(world.maxx, world.maxy, z))))
                    t.air = SSair.parse_gas_string(OPENTURF_DEFAULT_ATMOS) as datum_gas_mixture; // (wings and boots fly in air)
        });
        r.Command(() => Waiting.Detach(Light()));
        r.Step(5);
        Assert.Equal((0, 0, 0), Speed(r, bob));
        Fly(r, bob, 127, 0, 0, 5);
        int burn = (int)Math.Round(newtons * 16 * Newton / 16);
        Assert.Equal((5 * burn, 0, 0), Speed(r, bob));
        Fly(r, bob, 0, 0, 0, 5);
        Assert.Equal((stabilizers ? 0 : 5 * burn, 0, 0), Speed(r, bob));
        r.AssertNoRuntimes();

        async DmTask Light()
        {
            if (what == "boots")
            {
                var boots = Dm.@new<obj_item_clothing_shoes_bhop_rocket_jet>(bob.loc);
                Assert.True(Dm.truthy(await bob.equip_to_slot_or_del(boots, ITEM_SLOT_FEET)));
                await Dm.each<datum_action_item_action_toggle_flight>(boots.actions).First().switch_flight();
            }
            else if (what == "thrusters")
            {
                var thrusters = Dm.@new<obj_item_organ_cyberimp_chest_thrusters>(bob.loc);
                await thrusters.Insert(bob);
                await thrusters.activate();
            }
            else
            {
                obj_item_organ_wings wings = what == "wings" ? Dm.@new<obj_item_organ_wings_angel>(bob.loc) : Dm.@new<obj_item_organ_wings_moth>(bob.loc);
                await wings.Insert(bob);
                if (what == "wings")
                    await wings.toggle_flight(bob);
            }
        }
    }

    [Fact]
    public void ACyborgsIonThrustersFlyLikeAJetpack()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_silicon_robot borg = r.Join<mob_living_silicon_robot>(5, 8, "borg");
        r.In(() =>
        {
            ADD_TRAIT(borg, TRAIT_GODMODE, "test");
            (borg.cell, borg.ionpulse) = (Dm.@new<obj_item_stock_parts_power_store_cell_high>(borg), TRUE);
            borg.toggle_ionpulse();
        });
        r.Step(5);
        Fly(r, borg, 127, 0, 0, 5);
        Assert.Equal((5 * 26, 0, 0), Speed(r, borg));
        Fly(r, borg, 0, 0, 0, 5);
        Assert.Equal((0, 0, 0), Speed(r, borg));
        r.AssertNoRuntimes();
    }
}
