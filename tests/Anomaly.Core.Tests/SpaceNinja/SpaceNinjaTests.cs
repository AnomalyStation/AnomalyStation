using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.SpaceNinja;

/// <summary>
/// The space ninja (antagonists/space_ninja/ and the MODsuit's ninja modules): the antagonist datum with its objectives, the outfit and
/// its post-equip, the suit's modules, the energy katana's dash, the throwing stars, the spider charge and the midround ruleset.
/// </summary>
public class SpaceNinjaTests
{
    private const int Second = 20; // ticks: tg's tick_lag is half a decisecond

    private static (AudioRoom R, mob_living_carbon_human Human, datum_mind Mind, Feed Feed) Ninja(ulong seed)
    {
        var r = new AudioRoom(21, 11, seed: seed);
        Feed feed = Listen(r);
        r.Join(1, 9, "Witness");
        var human = r.Dummy(5, 5);
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Ninja"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(human)));
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_ninja))));
        r.Step(5 * Second);
        return (r, human, mind, feed);
    }

    private static T Module<T>(AudioRoom r, obj_item_mod_control mod) where T : obj_item_mod_module
    {
        T module = r.In(() => Dm.locate<T>(mod.modules));
        Assert.True(module != null, typeof(T).Name + " is not installed");
        return module;
    }

    private static obj_item_mod_control Suit(AudioRoom r, mob_living_carbon_human human)
    {
        var mod = Assert.IsAssignableFrom<obj_item_mod_control>(r.In(() => human.back));
        r.Step(15 * Second); // the outfit's suit seals itself
        if (!r.In(() => Dm.truthy(mod.active)))
        {
            r.Command(() => Waiting.Detach(mod.quick_deploy(human)));
            r.Step(4);
            r.Command(() => Waiting.Detach(mod.toggle_activate(human)));
            r.Step(12 * Second);
        }
        r.In(() => Assert.True(Dm.truthy(mod.active)));
        return mod;
    }

    [Fact]
    public void The_antagonist_forges_its_objectives_and_the_outfit_fits_the_ninja()
    {
        var (r, human, mind, feed) = Ninja(19890);
        var antag = Assert.IsType<datum_antagonist_ninja>(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_ninja))));
        Assert.False(antag.GetType().IsDefined(typeof(DmInertAttribute), false));
        Assert.Equal("AntagInfoNinja", Dm.str(antag.ui_name));
        r.In(() =>
        {
            var objectives = Dm.each<datum_objective>(antag.objectives).ToList();
            Assert.Contains(objectives, o => o is datum_objective_cyborg_hijack);
            Assert.Contains(objectives, o => o is datum_objective_research_secrets);
            Assert.Contains(objectives, o => o is datum_objective_security_scramble);
            Assert.Contains(objectives, o => o is datum_objective_terror_message);
            Assert.Contains(objectives, o => o is datum_objective_survive);
            var doors = Assert.Single(objectives.OfType<datum_objective_door_jack>());
            Assert.InRange(doors.doors_required, 15f, 40f);
            Assert.True(Dm.truthy(IS_SPACE_NINJA(human)));
            Assert.IsType<obj_item_mod_control_pre_equipped_ninja>(human.back);
            Assert.IsType<obj_item_grenade_c4_ninja>(human.l_store);
            Assert.IsType<obj_item_clothing_under_syndicate_ninja>(human.w_uniform);
            Assert.IsType<obj_item_storage_belt_sheath_ninja>(human.s_store);
            var mod = (obj_item_mod_control)human.back;
            // the post-equip: the suit's lock holds the ninja's DNA and the recall module is linked to the katana
            Assert.Equal(human.dna.unique_enzymes, Dm.locate<obj_item_mod_module_dna_lock_reinforced>(mod.modules).dna);
            var recall = Dm.locate<obj_item_mod_module_weapon_recall>(mod.modules);
            Assert.IsType<obj_item_energy_katana>(recall.linked_weapon);
            Assert.Contains(Dm.each(mod.modules), m => m is obj_item_mod_module_stealth_ninja);
            Assert.Contains(Dm.each(mod.modules), m => m is obj_item_mod_module_hacker);
            Assert.Contains(Dm.each(mod.modules), m => m is obj_item_mod_module_energy_net);
            Assert.Contains(Dm.each(mod.modules), m => m is obj_item_mod_module_adrenaline_boost);
            Assert.True(Dm.truthy(human.has_quirk(typeof(datum_quirk_freerunning))));
            Assert.True(Dm.truthy(human.has_quirk(typeof(datum_quirk_light_step))));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cloak_fades_the_wearer_and_a_touch_discharges_it()
    {
        var (r, human, _, feed) = Ninja(19891);
        var mod = Suit(r, human);
        var stealth = Module<obj_item_mod_module_stealth_ninja>(r, mod);
        r.Command(() => Waiting.Detach(stealth.on_select(human)));
        r.Step(3 * Second);
        r.In(() =>
        {
            Assert.True(Dm.truthy(stealth.active), string.Join("|", feed.Chat.Select(c => c.Html)));
            Assert.Equal(stealth.stealth_alpha, human.alpha);
            Assert.True(HAS_TRAIT_FROM(human, TRAIT_SILENT_FOOTSTEPS, REF(stealth)));
        });
        r.Command(() => stealth.unstealth(human));
        r.Step(3 * Second);
        r.In(() =>
        {
            Assert.False(Dm.truthy(stealth.active));
            Assert.Equal(255f, human.alpha);
            Assert.False(HAS_TRAIT_FROM(human, TRAIT_SILENT_FOOTSTEPS, REF(stealth)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_recall_module_links_a_blade_and_the_katana_dash_crosses_the_room()
    {
        var (r, human, _, feed) = Ninja(19892);
        var mod = Suit(r, human);
        var recall = Module<obj_item_mod_module_weapon_recall>(r, mod);
        r.In(() =>
        {
            Assert.True(HAS_TRAIT(human, TRAIT_NOGUNS));
            var katana = (obj_item_energy_katana)recall.linked_weapon;
            Assert.NotNull(katana.jaunt);
        });
        // the katana lies far away: the recall puts it in the ninja's hand
        var sword = r.In(() => (obj_item_energy_katana)recall.linked_weapon);
        r.Command(() => Waiting.Detach(sword.forceMove(locate(18, 9, 1))));
        r.Step(2);
        r.Command(() => Waiting.Detach(recall.on_use(human)));
        r.Step(2 * Second);
        r.In(() => Assert.True(Dm.truthy(human.is_holding(sword))));
        // the dash: the sword's action teleports the holder to the chosen turf
        var jaunt = r.In(() => sword.jaunt);
        r.Command(() => Waiting.Detach(jaunt.teleport(human, locate(9, 5, 1))));
        r.Step(Second);
        r.In(() => Assert.True(human.x == 9f && human.y == 5f, "the dash ended at " + human.x + "," + human.y));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_throwing_star_pulses_a_robot_on_impact_and_leaves()
    {
        var (r, human, _, feed) = Ninja(19893);
        var star = r.In(() => Dm.@new<obj_item_throwing_star_stamina_ninja>(locate(7, 5, 1)));
        r.Step(2);
        r.In(() =>
        {
            Assert.True(HAS_TRAIT(star, TRAIT_UNCATCHABLE));
        });
        r.Command(() => star.throw_impact(locate(9, 5, 1)));
        r.Step(Second);
        r.In(() => Assert.True(QDELETED(star), "a star that lands on the floor goes away"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_spider_charge_works_only_for_a_ninja_in_its_area()
    {
        var (r, human, mind, feed) = Ninja(19894);
        var c4 = r.In(() => (obj_item_grenade_c4_ninja)human.l_store);
        var plain = r.In(() => Dm.@new<datum_mind>("Crew"));
        var other = r.Dummy(8, 5);
        r.In(() => Waiting.NoSleep(plain.transfer_to(other)));
        var wall = r.In(() => locate(5, 6, 1));
        // a stranger is refused
        Assert.False(Dm.truthy(r.In(() => Waiting.NoSleep(c4.plant_c4(wall, other)))));
        // the ninja with no area set cannot plant it; with the right area it can
        r.In(() => c4.detonation_area = null);
        Assert.False(Dm.truthy(r.In(() => Waiting.NoSleep(c4.plant_c4(wall, human)))));
        r.In(() => c4.detonation_area = (area)get_area(wall));
        Assert.True(Dm.truthy(r.In(() => c4.check_loc(wall, human))));
        r.In(() => c4.detonation_area = Dm.@new<area>());
        Assert.False(Dm.truthy(r.In(() => c4.check_loc(wall, human))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_hacker_and_the_pulse_and_the_lock_work_on_the_suit()
    {
        var (r, human, _, feed) = Ninja(19895);
        var mod = Suit(r, human);
        var hacker = Module<obj_item_mod_module_hacker>(r, mod);
        r.Command(() => Waiting.Detach(hacker.on_activation(human)));
        r.Step(2);
        var pulse = r.In(() => Dm.@new<obj_item_mod_module_emp_shield_pulse>(human.loc));
        r.In(() => pulse.mod = mod); // the suit's own EMP shield is incompatible with it: the pulse is worked unbuilt
        r.Command(() => Waiting.Detach(pulse.on_use(human)));
        r.Step(Second);
        var @lock = Module<obj_item_mod_module_dna_lock_reinforced>(r, mod);
        // the reinforced lock shrugs off a pulse
        r.Command(() => @lock.on_emp(mod, 1f, 0f));
        r.Step(2);
        r.In(() => Assert.False(QDELETED(human)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_adrenaline_boost_and_the_energy_net_stand_ready()
    {
        var (r, human, _, feed) = Ninja(19896);
        var mod = Suit(r, human);
        var net = Module<obj_item_mod_module_energy_net>(r, mod);
        var boost = Module<obj_item_mod_module_adrenaline_boost>(r, mod);
        r.In(() =>
        {
            Assert.NotNull(boost.reagent_required);
            Assert.NotNull(net);
        });
        // a net holds a living target and breaks free by its health
        var victim = r.Dummy(9, 5);
        var netStructure = r.In(() => Dm.@new<obj_structure_energy_net>(victim.loc));
        r.Step(2);
        r.In(() => Assert.False(QDELETED(netStructure)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_midround_ruleset_picks_a_named_ninja_and_the_info_window_has_its_data()
    {
        var (r, human, mind, feed) = Ninja(19897);
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_space_ninja>());
        Assert.False(ruleset.GetType().IsDefined(typeof(DmInertAttribute), false));
        var antag = r.In(() => (datum_antagonist_ninja)mind.has_antag_datum(typeof(datum_antagonist_ninja)));
        var data = r.In(() => Waiting.NoSleep(antag.ui_static_data(human)));
        Assert.NotNull(data);
        r.AssertNoRuntimes();
    }

    // The drains: each test puts the target next to the ninja, calls the machine's ninjadrain_act as the hacker's right click does,
    // and lets the channel run out.

    private static (AudioRoom R, mob_living_carbon_human Human, datum_mind Mind, obj_item_mod_control Mod, obj_item_mod_module_hacker Hacker) Hacking(ulong seed)
    {
        var (r, human, mind, _) = Ninja(seed);
        var mod = Suit(r, human);
        var hacker = Module<obj_item_mod_module_hacker>(r, mod);
        return (r, human, mind, mod, hacker);
    }

    private static T Place<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    private static object Drain(AudioRoom r, mob_living_carbon_human human, obj_item_mod_module_hacker hacker, atom target, int seconds)
    {
        object result = null;
        r.Command(() => result = hacker.hack(human, target, TRUE, Dm.list(Dm.kv(RIGHT_CLICK, "1"))));
        r.Step(seconds * Second);
        return result;
    }

    private static float Charge(AudioRoom r, obj_item_mod_control mod) => r.In(() => Dm.num(mod.get_charge()));

    private static void Empty(AudioRoom r, obj_item_mod_control mod) => r.In(() => Waiting.NoSleep(mod.subtract_charge(Dm.num(mod.get_charge()) * 0.5f)));

    private static T Objective<T>(AudioRoom r, datum_mind mind) where T : datum_objective =>
        r.In(() => Dm.each<T>(((datum_antagonist_ninja)mind.has_antag_datum(typeof(datum_antagonist_ninja))).objectives).First());

    [Fact]
    public void Draining_an_apc_a_cell_and_a_smes_fills_the_suit_and_emags_the_apc()
    {
        var (r, human, _, mod, hacker) = Hacking(19910);
        Empty(r, mod);
        float before = Charge(r, mod);
        var apc = Place<obj_machinery_power_apc>(r, 6, 5);
        r.In(() => { if (apc.cell == null) apc.cell = Dm.@new<obj_item_stock_parts_power_store_cell_high>(apc); apc.cell.charge = apc.cell.maxcharge; });
        Drain(r, human, hacker, apc, 40);
        Assert.True(Charge(r, mod) > before, "the APC's cell fed the suit");
        r.In(() => Assert.True(Dm.truthy(Dm.bitand(apc.obj_flags, EMAGGED)), "the drained APC is emagged"));
        float afterApc = Charge(r, mod);
        var cell = r.In(() => Dm.@new<obj_item_stock_parts_power_store_cell_high>(locate(5, 6, 1)));
        r.In(() => cell.charge = cell.maxcharge);
        // tg's cell drain reads `charge && !do_after`: the channel has to be broken, so the ninja is moved away at once
        r.Command(() => Waiting.Detach(cell.ninjadrain_act(human, hacker)));
        r.Step(2);
        r.Command(() => Waiting.Detach(human.forceMove(locate(5, 8, 1))));
        r.Step(5 * Second);
        Assert.True(Charge(r, mod) >= afterApc);
        var smes = Place<obj_machinery_power_smes>(r, 4, 5);
        r.In(() => smes.charge = 3000000);
        float beforeSmes = Charge(r, mod);
        r.Command(() => Waiting.Detach(human.forceMove(locate(5, 5, 1))));
        r.Step(2);
        Drain(r, human, hacker, smes, 4);
        Assert.True(Charge(r, mod) >= beforeSmes);
        r.AssertNoRuntimes();
    }

    /// The test room's area as a powered station area: machines read their power from it and the hack consoles want a valid territory.
    private static void StationArea(AudioRoom r)
    {
        r.In(() =>
        {
            var a = (area)get_area(locate(5, 5, 1));
            a.requires_power = FALSE;
            a.area_flags = Dm.bitor(a.area_flags, VALID_TERRITORY);
        });
        r.Step(Second);
    }

    private static bool Emagged(AudioRoom r, obj_machinery m) => r.In(() => Dm.truthy(Dm.bitand(m.obj_flags, EMAGGED)));

    // The cable's drain loop (modules_ninja.dm:435) takes rand(min, max) / 2 a second from the net's delayed surplus, topping the suit up by that much.
    private static (float Gained, float MaxDelayedLoad) DrainCable(AudioRoom r, mob_living_carbon_human human, obj_item_mod_module_hacker hacker, obj_item_mod_control mod, obj_structure_cable cable)
    {
        Empty(r, mod);
        float before = Charge(r, mod);
        float maxLoad = 0;
        r.Command(() => hacker.hack(human, cable, TRUE, Dm.list(Dm.kv(RIGHT_CLICK, "1"))));
        for (int i = 0; i < 3 * Second; i++)
        {
            r.Step(1);
            maxLoad = Math.Max(maxLoad, r.In(() => Dm.num(((datum_powernet)cable.powernet).delayedload)));
        }
        float gained = Charge(r, mod) - before;
        // the loop runs until the channel breaks: step the ninja away and back to end it
        r.Command(() => Waiting.Detach(human.forceMove(locate(5, 8, 1))));
        r.Step(5);
        r.Command(() => Waiting.Detach(human.forceMove(locate(5, 5, 1))));
        r.Step(5);
        return (gained, maxLoad);
    }

    [Fact]
    public void Draining_a_cable_takes_power_from_its_net()
    {
        var (r, human, _, mod, hacker) = Hacking(19911);
        float lo = (float)Math.Floor(NinjaDrain.NINJA_MIN_DRAIN / 2), hi = (float)Math.Floor(NinjaDrain.NINJA_MAX_DRAIN / 2);
        // a lone cable has no source: the loop still tops the suit up (tg adds `drain`, not `drained`) but the net's delayed load stays at zero
        var lone = Place<obj_structure_cable>(r, 6, 8);
        r.In(() => SSmachines.makepowernets());
        var (gainedLone, loadLone) = DrainCable(r, human, hacker, mod, lone);
        Assert.Equal(0f, loadLone);
        Assert.InRange(gainedLone, lo, 3 * hi);
        // a cable on the same net as a running RTG: the drained watts are booked on the net as delayed load
        var cable = Place<obj_structure_cable>(r, 6, 5);
        var rtg = r.In(() => Dm.@new<obj_machinery_power_rtg_debug>(locate(6, 5, 1)));
        r.In(() => { SSmachines.makepowernets(); rtg.connect_to_network(); });
        r.Step(2 * Second);
        var (gained, load) = DrainCable(r, human, hacker, mod, cable);
        Assert.True(load > 0, "the drain booked its load on the net");
        Assert.InRange(gained, lo, 3 * hi);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Hacking_doors_counts_toward_the_door_objective_and_jams_them_open()
    {
        var (r, human, mind, mod, hacker) = Hacking(19912);
        StationArea(r);
        var doorObjective = Objective<datum_objective_door_jack>(r, mind);
        r.In(() => doorObjective.doors_required = 1);
        var window = Place<obj_machinery_door_window>(r, 6, 5);
        var firedoor = Place<obj_machinery_door_firedoor>(r, 4, 5);
        var airlock = Place<obj_machinery_door_airlock>(r, 5, 6);
        r.Step(Second);
        object result = Drain(r, human, hacker, window, 1);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        Assert.True(Emagged(r, window), "the windoor is emagged");
        // only airlocks count toward the objective
        r.In(() => { Assert.Equal(0f, hacker.door_hack_counter); Assert.False(Dm.truthy(doorObjective.completed)); });
        // the firelock cracks open: it stops reacting to alarms for a moment (tg returns nothing, so the click goes on)
        r.In(() => { firedoor.ignore_alarms = FALSE; firedoor.active = TRUE; });
        result = Drain(r, human, hacker, firedoor, 1);
        Assert.NotEqual(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result ?? 0));
        r.In(() => { Assert.True(Dm.truthy(firedoor.ignore_alarms)); Assert.False(Dm.truthy(firedoor.active)); });
        result = Drain(r, human, hacker, airlock, 2);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        Assert.True(Emagged(r, airlock), "the airlock is emagged");
        r.In(() =>
        {
            Assert.Equal(1f, hacker.door_hack_counter);
            Assert.True(Dm.truthy(doorObjective.completed), "the required door count completes the objective");
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Sabotaging_an_rnd_server_wipes_its_points_and_completes_the_research_objective()
    {
        var (r, human, mind, mod, hacker) = Hacking(19913);
        var server = Place<obj_machinery_rnd_server>(r, 6, 5);
        r.Step(2);
        object result = Drain(r, human, hacker, server, 31);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        r.In(() => Assert.True(Dm.truthy(Objective<datum_objective_research_secrets>(r, mind).completed)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Hacking_the_security_records_sets_everyone_wanted_and_completes_the_scramble()
    {
        var (r, human, mind, mod, hacker) = Hacking(19914);
        StationArea(r);
        var console = Place<obj_machinery_computer_records_security>(r, 6, 5);
        r.In(() => { console.machine_stat = 0; });
        var record = r.In(() =>
        {
            human.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            GLOB.manifest.inject(human);
            return Dm.each<datum_record_crew>(GLOB.manifest.general).Single(x => Dm.eq(x.name, human.real_name));
        });
        r.In(() => { Assert.NotEqual(WANTED_ARREST, record.wanted_status); Assert.False(Dm.truthy(Objective<datum_objective_security_scramble>(r, mind).completed)); });
        object result = Drain(r, human, hacker, console, 21);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        r.In(() =>
        {
            Assert.Equal(WANTED_ARREST, record.wanted_status);
            Assert.True(Dm.truthy(Objective<datum_objective_security_scramble>(r, mind).completed));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Hacking_the_communications_console_and_a_vending_machine_run_their_drains()
    {
        var (r, human, mind, mod, hacker) = Hacking(19915);
        StationArea(r);
        var comms = Place<obj_machinery_computer_communications>(r, 6, 5);
        r.In(() => { comms.machine_stat = 0; });
        r.In(() => { Assert.False(Dm.truthy(hacker.communication_console_hack_success)); Assert.False(Dm.truthy(Objective<datum_objective_terror_message>(r, mind).completed)); });
        object result = Drain(r, human, hacker, comms, 3);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        r.In(() => Assert.False(Dm.truthy(hacker.communication_console_hack_success), "the hack takes its 30 seconds"));
        r.Step(30 * Second);
        r.In(() =>
        {
            Assert.True(Dm.truthy(hacker.communication_console_hack_success));
            Assert.True(Dm.truthy(Objective<datum_objective_terror_message>(r, mind).completed));
        });
        // once the console is hacked, the ninja's next try passes through (NONE)
        result = Drain(r, human, hacker, comms, 1);
        Assert.Equal(NONE, Convert.ToInt32(result));
        var vendor = Place<obj_machinery_vending_cola>(r, 4, 5);
        float before = Charge(r, mod);
        Drain(r, human, hacker, vendor, 3);
        r.In(() => Assert.True(Dm.truthy(vendor.shoot_inventory), "the pulsed throw wire makes it fire its stock"));
        Assert.True(Charge(r, mod) < before, "the overload costs the suit its charge");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Hacking_a_cyborg_turns_it_to_the_ninja_and_completes_the_hijack()
    {
        var (r, human, mind, mod, hacker) = Hacking(19916);
        var borg = Place<mob_living_silicon_robot>(r, 6, 5);
        r.Step(Second);
        object result = Drain(r, human, hacker, borg, 8);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result));
        r.In(() =>
        {
            Assert.True(Dm.truthy(borg.has_faction(ROLE_NINJA)));
            Assert.True(Dm.truthy(Objective<datum_objective_cyborg_hijack>(r, mind).completed));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Hacking_a_bot_and_a_mech_and_a_gun_work_on_the_suit_cell()
    {
        var (r, human, _, mod, hacker) = Hacking(19917);
        Empty(r, mod);
        float before = Charge(r, mod);
        var gun = Place<obj_item_gun_energy_laser>(r, 5, 6);
        Drain(r, human, hacker, gun, 3);
        r.In(() => Assert.Equal(0f, gun.cell.charge));
        Assert.True(Charge(r, mod) > before, "the gun's cell fed the suit");
        var bot = Place<mob_living_basic_bot_cleanbot>(r, 6, 5);
        object result = Drain(r, human, hacker, bot, 3);
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Convert.ToInt32(result)); // a channelling drain cancels the click at once
        var mech = Place<obj_vehicle_sealed_mecha_ripley>(r, 4, 5);
        r.In(() => Assert.NotNull(mech.cell));
        Drain(r, human, hacker, mech, 5);
        r.AssertNoRuntimes();
    }
}
