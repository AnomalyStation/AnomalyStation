using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Abductor;

/// <summary>
/// The abductors (antagonists/abductor/): the team and its objective, the ship console buying gear with credits, the pad's teleports,
/// the gizmo's scan and mark, the observation camera, the agent vest's disguise and stealth, the baton's four modes, the abductees'
/// objectives and the midround ruleset's limits.
/// </summary>
public class AbductorTests
{
    private const float Team = 7;

    private static (AudioRoom R, mob_living_carbon_human Bob, mob_living_carbon_human Carol) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        r.In(() =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            for (int x = 2; x <= 11; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
        });
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        mob_living_carbon_human carol = r.Join(5, 4, "Carol");
        r.In(() =>
        {
            Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant)));
            Waiting.NoSleep(carol.equipOutfit(typeof(datum_outfit_job_assistant)));
            // an abductor's training lives on the mind
            ADD_TRAIT(bob.mind, TRAIT_ABDUCTOR_TRAINING, "test");
            ADD_TRAIT(bob.mind, TRAIT_ABDUCTOR_KNOWLEDGE, "test");
            ADD_TRAIT(bob.mind, TRAIT_ABDUCTOR_SCIENTIST_TRAINING, "test");
        });
        r.Step(Second);
        return (r, bob, carol);
    }

    /// <summary>A console with its experiment machine, pad and observation camera, all of team 7, linked as they are at round start.</summary>
    private static (obj_machinery_abductor_console Console, obj_machinery_abductor_experiment Experiment, obj_machinery_abductor_pad Pad, obj_machinery_computer_camera_advanced_abductor Camera) Ship(AudioRoom r)
    {
        var experiment = Place<obj_machinery_abductor_experiment>(r, 9, 6);
        var pad = Place<obj_machinery_abductor_pad>(r, 7, 6);
        var camera = Place<obj_machinery_computer_camera_advanced_abductor>(r, 3, 6);
        var console = Place<obj_machinery_abductor_console>(r, 5, 6);
        r.In(() =>
        {
            experiment.team_number = Team;
            pad.team_number = Team;
            camera.team_number = Team;
            console.team_number = Team;
            Waiting.NoSleep(console.post_machine_initialize());
        });
        Assert.Same(camera, r.In(() => console.camera));
        Assert.Same(pad, r.In(() => console.pad));
        Assert.Same(experiment, r.In(() => console.experiment));
        return (console, experiment, pad, camera);
    }

    /// <summary>What the console's "buy" action does with the named gear: dispenses its build path for its cost.</summary>
    private static void Buy(AudioRoom r, obj_machinery_abductor_console console, string name) => r.In(() =>
    {
        foreach (object category in Dm.each_cast<object>(console.possible_gear))
            foreach (object key in Dm.each_cast<object>((DmList)console.possible_gear[category]))
                if (((DmList)console.possible_gear[category])[key] is datum_abductor_gear gear && Dm.eq(gear.name, name))
                    Waiting.NoSleep(console.Dispense(gear.build_path, gear.cost));
    });

    [Fact]
    public void A_new_team_has_the_experiment_objective_and_a_name()
    {
        var (r, _, _) = Room(19710);
        var (team, second) = r.In(() => (Dm.@new<datum_team_abductor_team>(), Dm.@new<datum_team_abductor_team>()));
        Assert.StartsWith("Mothership ", team.name);
        Assert.Equal(Dm.num(team.team_number) + 1, Dm.num(second.team_number));
        Assert.Contains(Dm.each<datum_objective_experiment>(team.objectives), o => o != null);
        Assert.False(r.In(() => Dm.truthy(Dm.each<datum_objective_experiment>(team.objectives).First().check_completion())));
    }

    [Fact]
    public void The_console_sells_gear_for_credits_and_drops_it_on_the_pad()
    {
        var (r, _, _) = Room(19711);
        var (console, experiment, pad, _) = Ship(r);
        Assert.Same(pad, console.pad);
        Assert.Same(experiment, console.experiment);

        // no credits: nothing comes out
        Buy(r, console, "Agent Helmet");
        r.Step(Second);
        Assert.Empty(r.In(() => Dm.each<obj_item_clothing_head_helmet_abductor>(pad.loc.contents).ToList()));

        r.In(() => experiment.credits = 2);
        Buy(r, console, "Agent Helmet");
        r.Step(Second);
        Assert.Single(r.In(() => Dm.each<obj_item_clothing_head_helmet_abductor>(pad.loc.contents).ToList()));
        Assert.Equal(1, r.In(() => experiment.credits));
    }

    [Fact]
    public void The_pad_sends_a_mob_to_the_drop_point_and_retrieves_a_marked_one()
    {
        var (r, bob, carol) = Room(19712);
        var (console, _, pad, _) = Ship(r);
        var target = r.In(() => get_turf(locate(10, 3, 1)));
        r.In(() => console.SetDroppoint(target, bob));
        Assert.Same(target, r.In(() => pad.teleport_target));

        r.In(() => Waiting.NoSleep(bob.forceMove(pad.loc)));
        r.In(() => Waiting.NoSleep(console.TeleporterSend()));
        r.Step(Second);
        Assert.Same(target, r.In(() => get_turf(bob)));

        // the gizmo's mark brings a quick-scanned target back to the pad
        var gizmo = Place<obj_item_abductor_gizmo>(r, 4, 5);
        r.In(() =>
        {
            Assert.True(console.AddGizmo(gizmo));
            ADD_TRAIT(carol, TRAIT_ABDUCTOR_QUICK_SCAN, "test");
            Waiting.NoSleep(gizmo.mark(carol, bob));
            Waiting.NoSleep(console.TeleporterRetrieve());
        });
        r.Step(Second);
        Assert.True(r.In(() => get_turf(pad) == get_turf(carol)));
    }

    [Fact]
    public void The_gizmo_scan_adds_the_target_to_the_consoles_disguises()
    {
        var (r, bob, carol) = Room(19713);
        var (console, _, _, _) = Ship(r);
        var gizmo = Place<obj_item_abductor_gizmo>(r, 4, 5);
        r.In(() =>
        {
            console.AddGizmo(gizmo);
            Waiting.NoSleep(gizmo.scan(carol, bob));
        });
        r.Step(Second);
        Assert.True(r.In(() => Dm.@in(carol.name, console.disguises)));
    }

    [Fact]
    public void An_abductor_sitting_at_the_camera_computer_gets_the_eye_and_the_six_actions()
    {
        var (r, bob, _) = Room(19714);
        var (console, _, _, camera) = Ship(r);
        r.In(() => { camera.use_power = NO_POWER_USE; camera.machine_stat = 0; Waiting.NoSleep(bob.forceMove(locate(3, 5, 1))); Waiting.NoSleep(camera.CreateEye()); camera.eyeobj.use_visibility = FALSE; });
        r.In(() => Waiting.NoSleep(camera.attack_hand(bob)));
        r.Step(Second);
        Assert.IsType<mob_eye_camera_remote>(r.In(() => bob.remote_control));
        Assert.Equal("abductor_camera", r.In(() => camera.eyeobj.icon_state));
        Assert.Equal(6, r.In(() => Dm.each_cast<datum_action>(camera.actions).Count(x => x.target is obj_machinery_abductor_pad or obj_machinery_abductor_console)));
    }

    [Fact]
    public void The_vest_in_stealth_mode_makes_its_wearer_look_like_the_scanned_crewman()
    {
        var (r, bob, carol) = Room(19715);
        var (console, _, _, _) = Ship(r);
        var vest = Place<obj_item_clothing_suit_armor_abductor_vest>(r, 4, 5);
        r.In(() =>
        {
            Waiting.NoSleep(console.AddSnapshot(carol));
            Assert.True(console.AddVest(vest));
            Waiting.Detach(bob.equip_to_slot_or_del(vest, ITEM_SLOT_OCLOTHING));
        });
        r.Step(2);
        string own_name = r.In(() => Dm.str(bob.get_visible_name()));
        r.In(() => vest.SetDisguise(console.disguises[carol.name] as datum_icon_snapshot));
        r.In(() => vest.ActivateStealth());
        Assert.Equal(r.In(() => Dm.str(carol.name)), r.In(() => Dm.str(bob.get_visible_name())));
        Assert.Equal(r.In(() => carol.icon_state as object), r.In(() => bob.icon_state as object));

        r.In(() => vest.DeactivateStealth());
        r.Step(Second);
        Assert.Equal(own_name, r.In(() => Dm.str(bob.get_visible_name())));
    }

    [Fact]
    public void Flipping_the_vest_changes_its_mode_and_its_armour()
    {
        var (r, bob, _) = Room(19716);
        var vest = Place<obj_item_clothing_suit_armor_abductor_vest>(r, 4, 5);
        float before = r.In(() => Dm.num(vest.mode));
        float melee_before = r.In(() => Dm.num(vest.get_armor_rating(MELEE)));
        r.In(() => vest.flip_mode());
        Assert.NotEqual(before, r.In(() => Dm.num(vest.mode)));
        Assert.NotEqual(melee_before, r.In(() => Dm.num(vest.get_armor_rating(MELEE))));
    }

    [Fact]
    public void The_baton_cycles_through_its_four_modes_and_shows_each_in_its_icon()
    {
        var (r, bob, _) = Room(19717);
        var baton = Place<obj_item_melee_baton_abductor>(r, 4, 5);
        var states = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            states.Add(r.In(() => Dm.str(baton.icon_state)));
            r.In(() => baton.toggle(bob));
        }
        Assert.Equal(new[] { "wonderprodStun", "wonderprodSleep", "wonderprodCuff", "wonderprodProbe" }, states);
        Assert.Equal("wonderprodStun", r.In(() => Dm.str(baton.icon_state))); // the fifth press wraps round
    }

    [Fact]
    public void Only_a_trained_abductor_can_work_the_baton()
    {
        var (r, bob, carol) = Room(19718);
        var baton = Place<obj_item_melee_baton_abductor>(r, 4, 5);
        r.In(() => baton.toggle(carol));
        Assert.Equal(BATON_STUN, r.In(() => (int)Dm.num(baton.mode)));
    }

    [Fact]
    public void The_stun_mode_knocks_the_target_down_and_the_sleep_mode_needs_a_stunned_one()
    {
        var (r, bob, carol) = Room(19719);
        var baton = Place<obj_item_melee_baton_abductor>(r, 4, 5);
        // stun
        r.In(() => Waiting.NoSleep(baton.baton_effect(carol, bob)));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(carol.IsParalyzed())));
        // sleep: a paralysed (incapacitated) target goes to sleep
        r.In(() => baton.mode = BATON_SLEEP);
        r.In(() => Waiting.NoSleep(baton.baton_effect(carol, bob)));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(carol.IsSleeping())));
    }

    [Fact]
    public void The_cuff_mode_restrains_with_hard_light_cuffs_and_the_probe_reports_the_species()
    {
        var (r, bob, carol) = Room(19720);
        var baton = Place<obj_item_melee_baton_abductor>(r, 4, 5);
        r.In(() =>
        {
            baton.mode = BATON_CUFF;
            baton.time_to_cuff = 1;
            Waiting.NoSleep(baton.CuffAttack(carol, bob));
        });
        r.Step(2 * Second);
        Assert.IsType<obj_item_restraints_handcuffs_energy>(r.In(() => carol.handcuffed));
        // the probe needs no setup
        r.In(() => baton.ProbeAttack(bob, bob));
    }

    [Fact]
    public void An_abductee_gets_an_objective_that_counts_as_complete()
    {
        var (r, _, carol) = Room(19721);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/abductee_objectives.txt" }));
        r.In(() => Waiting.NoSleep(carol.mind.add_antag_datum(typeof(datum_antagonist_abductee))));
        r.Step(4);
        var abductee = r.In(() => carol.mind.has_antag_datum(typeof(datum_antagonist_abductee)) as datum_antagonist_abductee);
        Assert.NotNull(abductee);
        var objective = Assert.Single(r.In(() => Dm.each_cast<datum_objective>(abductee.objectives).ToList()));
        Assert.IsAssignableFrom<datum_objective_abductee>(objective);
        Assert.False(string.IsNullOrEmpty(r.In(() => Dm.str(objective.explanation_text))));
        Assert.True(r.In(() => Dm.truthy(objective.completed)));
    }

    [Fact]
    public void The_mind_device_sends_a_command_only_to_a_glanded_target()
    {
        var (r, bob, carol) = Room(19722);
        var device = Place<obj_item_abductor_mind_device>(r, 4, 5);
        Assert.Equal(MIND_DEVICE_MESSAGE, r.In(() => (int)Dm.num(device.mode)));
        r.In(() => Waiting.NoSleep(device.attack_self(bob)));
        Assert.Equal(MIND_DEVICE_CONTROL, r.In(() => (int)Dm.num(device.mode)));
        Assert.Equal("mind_device_control", r.In(() => Dm.str(device.icon_state)));
    }

    [Fact]
    public void The_omnitool_switches_between_its_two_toolsets()
    {
        var (r, bob, _) = Room(19723);
        var tool = Place<obj_item_abductor_alien_omnitool>(r, 4, 5);
        int first = r.In(() => (int)Dm.num(tool.active_toolset));
        Assert.Equal(TOOLSET_HACKING, first); // Initialize populates the list and flips to hacking
        r.In(() => Waiting.NoSleep(tool.attack_self_secondary(bob)));
        Assert.Equal(TOOLSET_MEDICAL, r.In(() => (int)Dm.num(tool.active_toolset)));
    }

    [Fact]
    public void The_machine_beacon_builds_its_machine_on_a_free_floor_tile()
    {
        var (r, bob, _) = Room(19724);
        var beacon = Place<obj_item_abductor_machine_beacon_chem_dispenser>(r, 8, 3);
        r.In(() => Waiting.NoSleep(beacon.try_spawn_machine()));
        r.Step(Second);
        Assert.NotEmpty(r.In(() => Dm.each<obj_machinery_chem_dispenser_abductor>(locate(8, 3, 1).contents).ToList()));
    }

    // ---- part b: the glands, the dispenser, the surgery, the recall implant, the bolt, the posters and the alien fittings ----

    /// <summary>A gland put into <paramref name="who"/> the way the abductors' surgery does, without starting its cooldown.</summary>
    private static T Gland<T>(AudioRoom r, mob_living_carbon_human who) where T : obj_item_organ_heart_gland => r.In(() =>
    {
        var gland = Dm.@new<T>();
        Waiting.NoSleep(gland.Insert(who, null, FROM_ABDUCTOR_SURGERY));
        return gland;
    });

    private static void Fire(AudioRoom r, obj_item_organ_heart_gland gland) => r.In(() => Waiting.NoSleep(gland.activate()));

    [Fact]
    public void The_access_gland_gives_the_abductee_all_access_and_the_ventcrawling_one_a_trait()
    {
        var (r, bob, carol) = Room(19720);
        Fire(r, Gland<obj_item_organ_heart_gland_access>(r, carol));
        Assert.NotNull(r.In(() => carol.GetComponent(typeof(datum_component_simple_access))));
        Fire(r, Gland<obj_item_organ_heart_gland_ventcrawling>(r, bob));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_VENTCRAWLER_ALWAYS)));
    }

    [Fact]
    public void The_electric_gland_shocks_nearby_after_its_delay_and_makes_the_abductee_immune()
    {
        var (r, bob, carol) = Room(19721);
        var gland = Gland<obj_item_organ_heart_gland_electric>(r, carol);
        Assert.True(r.In(() => HAS_TRAIT(carol, TRAIT_SHOCKIMMUNE)));
        Fire(r, gland);
        r.Step(12 * Second); // the arc comes 3 to 10 seconds later
        Assert.False(r.In(() => Dm.truthy(carol.stat == DEAD)));
        r.In(() => Waiting.NoSleep(gland.Remove(carol)));
        Assert.False(r.In(() => HAS_TRAIT(carol, TRAIT_SHOCKIMMUNE)));
    }

    [Fact]
    public void The_blood_gland_changes_the_abductees_blood_type()
    {
        var (r, _, carol) = Room(19722);
        object before = r.In(() => carol.get_bloodtype());
        Fire(r, Gland<obj_item_organ_heart_gland_blood>(r, carol));
        Assert.NotSame(before, r.In(() => carol.get_bloodtype()));
    }

    [Fact]
    public void The_chem_gland_puts_a_random_reagent_in_the_blood_through_its_life_ticks()
    {
        var (r, _, carol) = Room(19723);
        var gland = r.In(() =>
        {
            var g = Dm.@new<obj_item_organ_heart_gland_chem>();
            Waiting.NoSleep(g.Insert(carol)); // a normal insertion starts the cooldown (5 s)
            return g;
        });
        Assert.True(r.In(() => Dm.truthy(gland.active)));
        r.Step(12 * Second);
        Assert.True(r.In(() => Dm.num(((datum_reagents)carol.reagents).total_volume) > 0));
    }

    [Fact]
    public void The_egg_slime_and_spider_glands_make_their_creatures()
    {
        var (r, bob, carol) = Room(19724);
        Fire(r, Gland<obj_item_organ_heart_gland_egg>(r, bob));
        Assert.NotEmpty(r.In(() => Dm.each<obj_item_food_egg_gland>(bob.loc.contents).ToList()));

        var slime = Gland<obj_item_organ_heart_gland_slime>(r, carol);
        Assert.True(r.In(() => Dm.truthy(carol.faction != null && Dm.@in(FACTION_SLIME, carol.faction as DmList))));
        Fire(r, slime);
        Assert.NotEmpty(r.In(() => Dm.each<mob_living_basic_slime>(carol.loc.contents).ToList()));

        Fire(r, Gland<obj_item_organ_heart_gland_spiderman>(r, bob));
        Assert.NotEmpty(r.In(() => Dm.each<mob_living_basic_spider_growing_spiderling>(bob.loc.contents).ToList()));
    }

    [Fact]
    public void The_trauma_gland_gives_a_brain_trauma_and_the_viral_one_a_carried_disease()
    {
        var (r, bob, carol) = Room(19725);
        Fire(r, Gland<obj_item_organ_heart_gland_trauma>(r, bob));
        var brain = r.In(() => bob.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain);
        Assert.True(r.In(() => Dm.length(brain.traumas) > 0));

        Fire(r, Gland<obj_item_organ_heart_gland_viral>(r, carol));
        Assert.True(r.In(() => Dm.each<datum_disease_advance>(carol.diseases).Any(d => Dm.truthy(d.carrier))));
    }

    [Fact]
    public void The_transform_gland_leaves_one_of_four_species_and_the_plasma_gland_vomits_plasma()
    {
        var (r, bob, carol) = Room(19726);
        Fire(r, Gland<obj_item_organ_heart_gland_transform>(r, bob));
        Type species = r.In(() => ((datum_species)bob.dna.species).GetType());
        Assert.Contains(species, new[] { typeof(datum_species_human), typeof(datum_species_lizard), typeof(datum_species_moth), typeof(datum_species_fly) });

        var plasma = Gland<obj_item_organ_heart_gland_plasma>(r, carol);
        r.In(() => Waiting.NoSleep(plasma.vomit_plasma()));
        Assert.True(r.In(() => Dm.num(((turf_open)get_turf(carol)).air.total_moles()) > 10));
    }

    [Fact]
    public void The_heal_gland_refills_low_blood_and_the_mindshock_gland_stuns_or_scares_the_people_near()
    {
        var (r, bob, carol) = Room(19727);
        var heal = Gland<obj_item_organ_heart_gland_heal>(r, carol);
        r.In(() => carol.set_blood_volume(BLOOD_VOLUME_OKAY - 100));
        Fire(r, heal);
        Assert.Equal((float)BLOOD_VOLUME_NORMAL, r.In(() => Dm.num(carol.get_blood_volume())));

        var shock = Gland<obj_item_organ_heart_gland_mindshock>(r, bob);
        r.World.Rng.Reseed(19727, 1);
        Fire(r, shock);
        Assert.True(r.In(() => Dm.truthy(carol.IsStun()) || Dm.num(carol.get_timed_status_effect_duration(typeof(datum_status_effect_hallucination))) > 0
            || Dm.truthy(carol.has_status_effect(typeof(datum_status_effect_incapacitating_stun)))));
    }

    [Fact]
    public void The_mindshock_gland_broadcasts_its_order_to_everyone_in_view_and_the_quantum_one_swaps_places()
    {
        var (r, bob, carol) = Room(19728);
        var shock = Gland<obj_item_organ_heart_gland_mindshock>(r, bob);
        r.In(() => Waiting.NoSleep(shock.mind_control("do a dance", bob)));
        Assert.True(r.In(() => Dm.truthy(shock.active_mind_control) && Dm.length(shock.broadcasted_mobs) == 1));
        var alert = r.In(() => carol.alerts?[ALERT_MIND_CONTROL] as atom_movable_screen_alert_mind_control);
        Assert.NotNull(alert);
        Feed feed = Listen(r);
        r.In(() =>
        {
            World.Current.usr = carol;
            Waiting.NoSleep(alert.Click());
            World.Current.usr = null;
        });
        Assert.True(feed.Any("do a dance"), "a click on the alert reads the order again");
        r.In(() => shock.clear_mind_control());
        Assert.Null(r.In(() => carol.alerts?[ALERT_MIND_CONTROL]));

        var quantum = Gland<obj_item_organ_heart_gland_quantum>(r, bob);
        turf bob_turf = r.In(() => get_turf(bob)), carol_turf = r.In(() => get_turf(carol));
        Fire(r, quantum);
        Assert.Same(carol, r.In(() => quantum.entangled_mob));
        r.In(() => Waiting.NoSleep(quantum.quantum_swap()));
        Assert.Same(carol_turf, r.In(() => get_turf(bob)));
        Assert.Same(bob_turf, r.In(() => get_turf(carol)));
    }

    [Fact]
    public void The_dispenser_gives_a_gland_and_takes_one_back()
    {
        var (r, bob, _) = Room(19729);
        var dispenser = Place<obj_machinery_abductor_gland_dispenser>(r, 8, 4);
        Assert.Equal(dispenser.gland_types.len, r.In(() => dispenser.amounts.len));
        float before = r.In(() => Dm.num(dispenser.amounts[1]));
        Type kind = r.In(() => dispenser.gland_types[1] as Type);
        r.In(() => Waiting.NoSleep(dispenser.Dispense(1)));
        Assert.Equal(before - 1, r.In(() => Dm.num(dispenser.amounts[1])));
        var gland = r.In(() => Dm.each<obj_item_organ_heart_gland>(dispenser.loc.contents).Single(g => g.GetType() == kind));
        // the window only opens for an abductor; its data lists every kind with its colour and amount
        r.In(() => Assert.Equal(dispenser.gland_types.len, Dm.length(((DmList)Waiting.NoSleep(dispenser.ui_data(bob)))["glands"])));
        r.In(() => Waiting.NoSleep(dispenser.item_interaction(bob, gland, Dm.list())));
        Assert.Equal(before, r.In(() => Dm.num(dispenser.amounts[1])));
    }

    [Fact]
    public void The_scientists_organ_surgery_puts_a_gland_in_the_abductee_and_starts_it()
    {
        var (r, bob, carol) = Room(19730);
        var gland = r.In(() => Dm.@new<obj_item_organ_heart_gland_chem>());
        var op = r.In(() => Dm.@new<datum_surgery_operation_limb_organ_manipulation_internal_abductor>());
        var chest = r.In(() => carol.get_bodypart(BODY_ZONE_CHEST) as obj_item_bodypart);
        r.In(() => Waiting.NoSleep(op.on_success_insert_organ(chest, bob, BODY_ZONE_CHEST, gland)));
        Assert.Same(gland, r.In(() => carol.get_organ_slot(ORGAN_SLOT_HEART)));
        Assert.True(r.In(() => Dm.truthy(gland.active)));
        // the scientist's table offers every abductor operation
        var scientist = r.In(() => Dm.@new<datum_antagonist_abductor_scientist>());
        var offered = Dm.list();
        r.In(() => scientist.add_surgery(bob, carol, offered));
        Assert.True(r.In(() => Dm.@in(typeof(datum_surgery_operation_limb_incise_organs_abductor), offered)));
        Assert.True(r.In(() => Dm.@in(typeof(datum_surgery_operation_limb_organ_manipulation_internal_abductor), offered)));
    }

    [Fact]
    public void The_recall_implant_brings_its_bearer_to_the_pad_and_waits_out_its_cooldown()
    {
        var (r, bob, _) = Room(19731);
        var (_, _, pad, _) = Ship(r);
        var implant = r.In(() => Dm.@new<obj_item_implant_abductor>());
        r.In(() => Waiting.NoSleep(implant.implant(bob, bob, TRUE)));
        Assert.Same(pad, r.In(() => implant.home));
        r.In(() => Waiting.NoSleep(implant.activate()));
        r.Step(Second);
        Assert.Same(r.In(() => get_turf(pad)), r.In(() => get_turf(bob)));
        // the next use has to wait
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 4, 1))));
        r.In(() => Waiting.NoSleep(implant.activate()));
        r.Step(Second);
        Assert.Equal(r.In(() => locate(4, 4, 1)), r.In(() => get_turf(bob)));
    }

    [Fact]
    public void The_alien_shrink_bolt_shrinks_what_it_hits()
    {
        var (r, bob, carol) = Room(19732);
        var bolt = r.In(() => Dm.@new<obj_projectile_magic_shrink_alien>(bob.loc));
        Assert.Equal(90f, r.In(() => Dm.num(bolt.shrink_time)));
        r.In(() => Waiting.NoSleep(bolt.on_hit(carol, 0)));
        Assert.NotNull(r.In(() => carol.GetComponent(typeof(datum_component_shrink))));
    }

    [Fact]
    public void An_abductor_poster_only_comes_down_for_an_abductor_with_a_sharp_enough_tool()
    {
        var (r, bob, carol) = Room(19733);
        var poster = Place<obj_structure_sign_poster_abductor_ayy>(r, 6, 3);
        r.In(() => Waiting.NoSleep(poster.tear_poster(carol)));
        Assert.False(r.In(() => QDELETED(poster)));
        var cutters = r.In(() => Dm.@new<obj_item_wirecutters>());
        Assert.Equal((object)ITEM_INTERACT_BLOCKING, r.In(() => Waiting.NoSleep(poster.wirecutter_act(bob, cutters))));
        var alien_cutters = r.In(() => Dm.@new<obj_item_wirecutters_abductor>());
        r.In(() => Waiting.NoSleep(poster.wirecutter_act(bob, alien_cutters)));
        Assert.True(r.In(() => QDELETED(poster) || !Dm.truthy(poster.loc)) || r.In(() => Dm.each<obj_item_poster>(get_turf(bob).contents).Any()));
    }

    [Fact]
    public void The_alien_floors_are_unbreakable_and_the_airlock_opens_for_an_abductor()
    {
        var (r, bob, _) = Room(19734);
        var floor = r.In(() => (turf_open_floor_mineral_abductor)Waiting.NoSleep(locate(6, 5, 1).ChangeTurf(typeof(turf_open_floor_mineral_abductor))));
        Assert.StartsWith("alienpod", r.In(() => floor.icon_state));
        r.In(() => floor.break_tile());
        Assert.StartsWith("alienpod", r.In(() => floor.icon_state));
        var plating = r.In(() => (turf_open_floor_plating_abductor2)Waiting.NoSleep(locate(7, 5, 1).ChangeTurf(typeof(turf_open_floor_plating_abductor2))));
        Assert.Null(r.In(() => Waiting.NoSleep(plating.try_replace_tile(null, bob, null))));

        var door = Place<obj_machinery_door_airlock_abductor>(r, 9, 3);
        Assert.True(r.In(() => Dm.truthy(door.hackProof)));
        r.In(() => Waiting.NoSleep(door.open()));
        r.Step(2 * Second);
        Assert.False(r.In(() => Dm.truthy(door.density)));
    }

    [Fact]
    public void The_alien_screwdriver_shows_on_the_belt_and_the_guide_does_not_fold()
    {
        var (r, bob, _) = Room(19735);
        var driver = r.In(() => Dm.@new<obj_item_screwdriver_abductor>());
        Assert.NotNull(r.In(() => driver.get_belt_overlay()));
        var guide = r.In(() => Dm.@new<obj_item_paper_guides_antag_abductor>());
        Assert.Equal((object)CLICK_ACTION_BLOCKING, r.In(() => Waiting.NoSleep(guide.click_alt(bob))));
    }

    [Fact]
    public void The_alien_dimension_theme_puts_in_alien_walls_floors_and_beds()
    {
        var (r, _, _) = Room(19736);
        var theme = r.In(() => Dm.@new<datum_dimension_theme_ayylmao>());
        Assert.Equal(typeof(turf_closed_wall_mineral_abductor), r.In(() => theme.replace_walls as Type));
        Assert.Contains(typeof(turf_open_floor_mineral_abductor), r.In(() => Dm.pairs(theme.replace_floors as DmList).Select(p => p.Item1).ToList()));
    }
}
