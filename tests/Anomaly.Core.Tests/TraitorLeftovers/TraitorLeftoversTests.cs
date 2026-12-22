using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.TraitorLeftovers;

/// <summary>
/// The traitor's leftovers: the clown car and the speedwagon (vehicles/cars/), its uplink entry, and the other items the traitor's
/// objectives and uplink reach.
/// </summary>
public class TraitorLeftoversTests
{
    private static AudioRoom Room(ulong seed) => new(11, 9, seed: seed);

    private static void MakeClown(mob_living_carbon_human who)
    {
        if (who.mind == null)
            Waiting.NoSleep(who.mind_initialize());
        who.mind.assigned_role = Dm.@new<datum_job_clown>();
    }

    private static obj_vehicle_sealed_car_clowncar SpawnCar(AudioRoom r, int x, int y) => r.In(() =>
    {
        var car = Dm.@new<obj_vehicle_sealed_car_clowncar>(locate(x, y, 1));
        return car;
    });

    [Fact]
    public void A_clown_who_climbs_in_drives_and_anyone_else_is_kidnapped()
    {
        var r = Room(19450);
        var clown = r.Join(4, 4, "Clown");
        var bob = r.Join(5, 4, "Bob");
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.mob_enter(bob));
            Assert.True(car.is_driver(clown));
            Assert.False(car.is_driver(bob));
            Assert.True(Dm.truthy(Dm.bitand(car.occupants[bob], VEHICLE_CONTROL_KIDNAPPED)));
            Assert.Equal(2f, car.occupant_amount());
        });
    }

    [Fact]
    public void Ramming_a_living_mob_sucks_it_into_the_trunk()
    {
        var r = Room(19451);
        var clown = r.Join(4, 4, "Clown");
        var victim = r.Dummy(4, 6);
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.Bump(victim));
            Assert.True(ReferenceEquals(victim.loc, car));
            Assert.True(Dm.truthy(Dm.bitand(car.occupants[victim], VEHICLE_CONTROL_KIDNAPPED)));
        });
    }

    [Fact]
    public void Crashing_into_a_wall_dumps_every_passenger()
    {
        var r = Room(19452);
        var clown = r.Join(4, 4, "Clown");
        var victim = r.Dummy(5, 6);
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.mob_forced_enter(victim));
            var wall = Waiting.NoSleep(locate(5, 5, 1).ChangeTurf(typeof(turf_closed_wall))) as turf;
            Waiting.NoSleep(car.Bump(wall));
            Assert.Equal(0f, car.occupant_amount());
        });
    }

    [Fact]
    public void The_driver_moves_the_car_with_the_horn_key_and_not_without_it()
    {
        var r = Room(19453);
        var clown = r.Join(4, 4, "Clown");
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() => Waiting.NoSleep(car.mob_enter(clown)));
        r.In(() =>
        {
            Waiting.NoSleep(car.relaymove(clown, (float)SOUTH));
            Assert.Equal(5f, Dm.num(car.y));
        });
        r.In(() =>
        {
            var horn = Dm.@new<obj_item_bikehorn>(car);
            car.inserted_key = horn;
        });
        r.Step(20);
        r.In(() =>
        {
            Waiting.NoSleep(car.relaymove(clown, (float)NORTH));
            Assert.Equal(6f, Dm.num(car.y));
        });
    }

    [Fact]
    public void The_trunk_is_opened_by_hand_and_the_kidnapped_tumble_out()
    {
        var r = Room(19454);
        var clown = r.Join(4, 4, "Clown");
        var bob = r.Join(7, 4, "Bob");
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.mob_forced_enter(bob));
            Assert.Equal(1f, car.return_amount_of_controllers_with_flag(VEHICLE_CONTROL_KIDNAPPED));
            Waiting.NoSleep(car.dump_specific_mobs(VEHICLE_CONTROL_KIDNAPPED));
            Assert.False(car.is_occupant(bob));
            Assert.True(car.is_driver(clown));
        });
    }

    [Fact]
    public void The_cannon_fires_a_kidnapped_passenger_where_the_driver_clicks()
    {
        var r = Room(19455);
        var clown = r.Join(4, 4, "Clown");
        var bob = r.Join(7, 4, "Bob");
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.mob_forced_enter(bob));
            car.cannonmode = CLOWN_CANNON_READY;
            var target = locate(8, 5, 1);
            Waiting.NoSleep(car.fire_cannon_at(clown, target, Dm.list()));
            Assert.False(car.is_occupant(bob));
        });
    }

    [Fact]
    public void The_emag_turns_on_the_dice_panel_and_the_cannon_switch()
    {
        var r = Room(19456);
        var clown = r.Join(4, 4, "Clown");
        r.In(() => MakeClown(clown));
        var car = SpawnCar(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(car.mob_enter(clown));
            Waiting.NoSleep(car.emag_act(clown, null));
            Assert.True(Dm.truthy(Dm.bitand(car.obj_flags, EMAGGED)));
            var held = (DmList)car.occupant_actions[clown];
            Assert.True(held.Contains(typeof(datum_action_vehicle_sealed_roll_the_dice)));
            Assert.True(held.Contains(typeof(datum_action_vehicle_sealed_cannon)));
        });
    }

    [Fact]
    public void The_speedwagon_flattens_a_human_it_crashes_into()
    {
        var r = Room(19457);
        var driver = r.Join(4, 4, "Driver");
        var victim = r.Dummy(4, 6);
        var wagon = r.In(() =>
        {
            var w = Dm.@new<obj_vehicle_sealed_car_speedwagon>(locate(4, 5, 1));
            return w;
        });
        r.In(() =>
        {
            Waiting.NoSleep(wagon.mob_enter(driver));
            Waiting.NoSleep(wagon.Bump(victim));
            Assert.True(Dm.num(victim.get_brute_loss()) >= 20);
        });
    }

    [Fact]
    public void The_clown_cars_uplink_entry_hands_out_a_car_anyone_can_drive()
    {
        var r = Room(19458);
        var bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            var entry = Dm.@new<datum_uplink_item_role_restricted_clowncar>();
            var car = Waiting.NoSleep(entry.spawn_item_for_generic_use(bob)) as obj_vehicle_sealed_car_clowncar;
            Assert.NotNull(car);
            Assert.False(Dm.truthy(car.enforce_clown_role));
            Waiting.NoSleep(car.mob_enter(bob));
            Assert.True(car.is_driver(bob));
        });
    }

    [Fact]
    public void Every_steal_target_registers_itself_under_its_own_type()
    {
        var r = Room(19459);
        r.In(() =>
        {
            Type[] targets =
            {
                typeof(obj_item_gun_ballistic_shotgun_doublebarrel), typeof(obj_item_clothing_accessory_lawyers_badge),
                typeof(obj_item_gun_energy_e_gun_hos), typeof(obj_item_gun_ballistic_shotgun_automatic_combat_compact),
                typeof(obj_item_clothing_accessory_medal_gold_captain), typeof(obj_item_pipe_dispenser),
                typeof(obj_item_gun_energy_laser), typeof(obj_item_gun_ballistic_shotgun_riot),
                typeof(obj_item_gun_energy_temperature_security), typeof(obj_item_defibrillator_compact_loaded_cmo),
                typeof(obj_item_melee_baton_telescopic), typeof(obj_item_melee_baton),
            };
            foreach (var t in targets)
            {
                var item = (obj_item)Dm.@new(t, locate(4, 4, 1));
                Assert.Equal(t, item.add_stealing_item_objective());
            }
        });
    }

    [Fact]
    public void A_head_of_personnels_objective_is_to_kill_the_captain_and_take_the_id()
    {
        var r = Room(19460);
        var cap = r.Join(4, 4, "Cap");
        var hop = r.Join(5, 4, "Hop");
        r.In(() =>
        {
            foreach (var (who, job) in new[] { (cap, (datum_job)Dm.@new<datum_job_captain>()), (hop, Dm.@new<datum_job_head_of_personnel>()) })
            {
                if (who.mind == null)
                    Waiting.NoSleep(who.mind_initialize());
                who.mind.assigned_role = job;
            }
            GLOB.manifest.inject(cap); // the crew manifest is where get_crewmember_minds looks for the heads
            var objective = hop.mind.assigned_role is datum_job_head_of_personnel j
                ? j.generate_traitor_objective() as datum_objective_assassinate_captain_replacement : null;
            Assert.NotNull(objective);
            Assert.Same(cap.mind, objective.target);
            Assert.StartsWith("Assassinate", Dm.str(objective.explanation_text));
        });
    }

    [Fact]
    public void The_round_start_hides_weakpoints_under_station_floors()
    {
        var r = Room(19461);
        r.In(() =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            // the room's floor is plating, which is not hidden; only iron tiles are suitable
            for (int x = 3; x <= 7; x++)
                Waiting.NoSleep(locate(x, 3, 1).ChangeTurf(typeof(turf_open_floor_iron)));
            SSminor_mapping.place_weakpoints(3f);
            Assert.Equal(3, Dm.length(GLOB.weakpoints_spawned));
            foreach (var point in Dm.each<obj_effect_weakpoint>(GLOB.weakpoints_spawned))
                Assert.True(point.loc is turf_open_floor_iron);
        });
    }

    [Fact]
    public void A_chameleon_stamp_morphs_into_the_stamp_the_paperwork_asks_for()
    {
        var r = Room(19462);
        var bob = r.Join(4, 4, "Bob");
        r.In(() =>
        {
            var stamp = Dm.@new<obj_item_stamp_chameleon>(bob.loc);
            var paperwork = Dm.@new<obj_item_paperwork_cargo>(bob.loc);
            Assert.NotNull(Dm.locate<datum_action_item_action_chameleon_change_stamp>(stamp.actions));
            Assert.Equal(ITEM_INTERACT_SUCCESS, Waiting.NoSleep(paperwork.item_interaction(bob, stamp)));
            Assert.True(Dm.truthy(paperwork.stamped));
            var wanted = (Type)paperwork.stamp_requested;
            Assert.Equal(Dm.initial(wanted, (obj_item_stamp s) => s.name), stamp.name);
            Assert.NotEqual(Dm.initial(typeof(obj_item_stamp_chameleon), (obj_item_stamp s) => s.name), stamp.name);
        });
    }

    [Fact]
    public void A_blow_to_the_head_deconverts_a_revolutionary()
    {
        var r = Room(19463);
        var bob = r.Join(4, 4, "Bob");
        var alice = r.Join(5, 4, "Alice");
        r.In(() =>
        {
            GLOB.revolution_handler ??= Dm.@new<datum_revolution_handler>();
            Waiting.NoSleep(alice.mind.add_antag_datum(Dm.@new<datum_antagonist_rev>(), GLOB.revolution_handler.revs));
            Assert.True(Dm.truthy(alice.mind.has_antag_datum(typeof(datum_antagonist_rev))));
            var crowbar = Dm.@new<obj_item_crowbar>(bob.loc);
            // damage 100 makes tg's prob() roll certain
            Waiting.NoSleep(alice.attack_effects(100f, BODY_ZONE_HEAD, 0f, crowbar, bob));
            Assert.False(Dm.truthy(alice.mind.has_antag_datum(typeof(datum_antagonist_rev))));
        });
    }

    [Fact]
    public void The_syndicate_mmi_and_the_detomatix_are_sold_to_their_roles()
    {
        var r = Room(19464);
        r.In(() =>
        {
            foreach (var entry in new datum_uplink_item[] { Dm.@new<datum_uplink_item_role_restricted_syndimmi>(), Dm.@new<datum_uplink_item_explosives_detomatix>() })
                Assert.False(uplink_item_hidden(entry), entry.GetType().Name);
            Assert.Contains("Roboticist", Dm.each<string>(Dm.@new<datum_uplink_item_role_restricted_syndimmi>().restricted_roles));
        });
    }
}
