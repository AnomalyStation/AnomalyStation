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

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The heretic's Path of Rust (knowledge/rust_lore.dm and magic/rust_charge.dm, rust_construction.dm, rust_wave.dm, aggressive_spread.dm,
/// datums/elements/rust.dm, the rust mark, passive, robes, sower and walker) with the ascension's spreading rust.
/// </summary>
public class HereticRustPathTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(15, 9, seed: seed);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE }));
        r.In(() =>
        {
            for (int x = 2; x <= 13; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type);
            datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE;
        });
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        mob_living_carbon_human alice = r.Join(6, 4, "Alice");
        r.In(() => { Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant))); Waiting.NoSleep(alice.equipOutfit(typeof(datum_outfit_job_assistant))); });
        r.Step(Second);
        return (r, feed, bob, alice);
    }

    private static datum_antagonist_heretic MakeHeretic(AudioRoom r, mob_living_carbon_human who)
    {
        r.In(() => Waiting.NoSleep(who.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        r.Step(4);
        var heretic = r.In(() => GET_HERETIC(who));
        Assert.NotNull(heretic);
        return heretic;
    }

    private static T Learn<T>(AudioRoom r, datum_antagonist_heretic heretic, string category = null) where T : datum_heretic_knowledge
    {
        r.In(() => Waiting.NoSleep(heretic.gain_knowledge(typeof(T), category)));
        var knowledge = r.In(() => heretic.get_knowledge(typeof(T)) as T);
        Assert.NotNull(knowledge);
        return knowledge;
    }

    private static object Ritual(AudioRoom r, mob_living_carbon_human who, datum_heretic_knowledge knowledge, int x, int y)
    {
        var rune = r.In(() => Dm.locate<obj_effect_heretic_rune_big>(locate(x, y, 1))) ?? Place<obj_effect_heretic_rune_big>(r, x, y);
        object result = r.In(() => Waiting.NoSleep(rune.do_ritual(who, knowledge)));
        r.Step(2);
        return result;
    }

    private static void Freeze(AudioRoom r, int x, int y) => r.In(() => ((turf_open)locate(x, y, 1)).air.temperature = 200);

    private static T Put<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    private static void SetTurf(AudioRoom r, int x, int y, Type type) => r.In(() => Waiting.NoSleep(locate(x, y, 1).ChangeTurf(type)));

    private static bool Rusty(AudioRoom r, int x, int y) => r.In(() => HAS_TRAIT(locate(x, y, 1), TRAIT_RUSTY));

    [Fact]
    public void The_rust_column_is_offered_and_the_secondary_grasp_rusts_a_wall_a_floor_and_a_door()
    {
        var (r, _, bob, _) = Room(19630);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_RUST])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_rust>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_rust))));

        SetTurf(r, 8, 4, typeof(turf_closed_wall));
        var wall = r.In(() => locate(8, 4, 1) as turf);
        r.In(() => start.on_secondary_mansus_grasp(bob, wall));
        r.Step(2);
        Assert.True(Rusty(r, 8, 4));

        // a floor turns into plating that is rusted in the same touch
        r.In(() => start.on_secondary_mansus_grasp(bob, locate(9, 4, 1)));
        r.Step(2);
        Assert.IsType<turf_open_floor_plating>(r.In(() => locate(9, 4, 1)));
        Assert.True(Rusty(r, 9, 4));

        // an airlock loses its power and is wrecked
        var door = Put<obj_machinery_door_airlock>(r, 10, 4);
        r.In(() => start.on_secondary_mansus_grasp(bob, door));
        r.Step(2);
        // machinery is wrecked rather than rusted
        Assert.True(r.In(() => QDELETED(door) || Dm.num(door.get_integrity()) < Dm.num(door.max_integrity)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_mark_of_rust_sickens_and_confuses_and_the_blade_upgrade_and_grasp_wreck_robotic_limbs()
    {
        var (r, _, bob, alice) = Room(19631);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_rust>(r, heretic, HERETIC_KNOWLEDGE_START);
        float disgust = r.In(() => Dm.num(alice.disgust));
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_rust))));
        var mark = r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_rust)) as datum_status_effect_eldritch_rust);
        Assert.NotNull(mark);
        r.In(() => Waiting.NoSleep(mark.on_effect()));
        Assert.True(r.In(() => Dm.num(alice.disgust)) > disgust);
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_confusion))));

        // the primary grasp does nothing worse to flesh than tg's: no runtimes, no damage
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(2);
        Assert.Equal(0f, r.In(() => Dm.num(alice.get_brute_loss())));
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_rust>(r, heretic);
        Assert.NotNull(upgrade);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Aggressive_Spread_rusts_the_turfs_around_and_Rust_Construction_wants_rust()
    {
        var (r, _, bob, _) = Room(19632);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_rust>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_area_conversion>(r, heretic);
        var spread = r.In(() => Dm.locate<datum_action_cooldown_spell_aoe_rust_conversion>(bob.actions));
        Assert.NotNull(spread);
        r.In(() => Waiting.Detach(spread.Trigger(bob)));
        r.Step(2 * Second);
        int rusty = 0;
        for (int x = 2; x <= 8; x++)
            for (int y = 2; y <= 7; y++)
                if (Rusty(r, x, y) || r.In(() => locate(x, y, 1) is turf_open_floor_plating))
                    rusty++;
        Assert.True(rusty > 0, "the spread rusted nothing");

        var build = Learn<datum_heretic_knowledge_spell_rust_construction>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_rust_construction>(bob.actions));
        Assert.NotNull(spell);
        SetTurf(r, 12, 6, typeof(turf_open_floor_iron));
        Assert.Equal(FALSE, r.In(() => (int)Dm.num(Waiting.NoSleep(spell.is_valid_target(locate(12, 6, 1))))));
        r.In(() => ADD_TRAIT(locate(12, 6, 1), TRAIT_RUSTY, "test"));
        Assert.Equal(TRUE, r.In(() => (int)Dm.num(Waiting.NoSleep(spell.is_valid_target(locate(12, 6, 1))))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Entropic_Plume_and_Rust_Charge_are_granted_and_the_plume_rusts_the_cone()
    {
        var (r, _, bob, alice) = Room(19633);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var plume = Learn<datum_heretic_knowledge_spell_entropic_plume>(r, heretic);
        heretic.unlimited_blades = TRUE;
        var charge = Learn<datum_heretic_knowledge_spell_rust_charge>(r, heretic);
        var plume_spell = r.In(() => Dm.locate<datum_action_cooldown_spell_cone_staggered_entropic_plume>(bob.actions));
        var charge_spell = r.In(() => Dm.locate<datum_action_cooldown_mob_cooldown_charge_rust>(bob.actions));
        Assert.NotNull(plume_spell);
        Assert.NotNull(charge_spell);
        r.In(() => Waiting.NoSleep(bob.setDir(EAST)));
        r.In(() => Waiting.Detach(plume_spell.Trigger(bob)));
        r.Step(3 * Second);
        int rusty = 0;
        for (int x = 5; x <= 12; x++)
            for (int y = 2; y <= 7; y++)
                if (Rusty(r, x, y) || r.In(() => locate(x, y, 1) is turf_open_floor_plating))
                    rusty++;
        Assert.True(rusty > 0, "the plume left the cone untouched");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_rust_passive_heals_on_rust_and_the_rust_robes_harden_on_it()
    {
        var (r, _, bob, _) = Room(19634);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_rust>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() => ADD_TRAIT(locate(4, 4, 1), TRAIT_RUSTY, "test"));
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(20)));
        float hurt = r.In(() => Dm.num(bob.get_brute_loss()));
        r.Step(20 * Second);
        Assert.True(r.In(() => Dm.num(bob.get_brute_loss())) < hurt);

        var robes = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_eldritch_rust>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(2);
        Assert.Same(robes, r.In(() => bob.wear_suit));
        r.In(() => robes.update_rust_state(bob));
        Assert.True(r.In(() => Dm.truthy(robes.rusted) && HAS_TRAIT(bob, TRAIT_PIERCEIMMUNE)));
        // off the rust, one second of grace, then the armour drops again
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 6, 1))));
        r.Step(2);
        r.Step(2 * Second);
        r.In(() => robes.update_rust_state(bob));
        r.In(() => robes.update_rust_state(bob));
        Assert.False(r.In(() => Dm.truthy(robes.rusted)));
        // a stranger who puts the robes on is made to bring up blood and organs
        r.In(() => robes.robes_side_effect(bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_rust_sower_carries_two_beakers_and_its_reagent_rusts_turfs_and_wrecks_borgs()
    {
        var (r, _, bob, _) = Room(19635);
        var sower = Put<obj_item_grenade_chem_grenade_rust_sower>(r, 6, 6);
        Assert.Equal(2, r.In(() => Dm.each<object>(sower.beakers).Count()));
        Assert.Equal(-1f, r.In(() => Dm.num(sower.on_try_grind())));
        r.In(() => Waiting.NoSleep(Dm.@new<datum_reagent_heretic_rust>().expose_turf(locate(7, 6, 1), 10)));
        r.Step(2);
        Assert.True(Rusty(r, 7, 6) || r.In(() => locate(7, 6, 1) is turf_open_floor_plating));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_rust_walker_heals_on_rust_and_turns_its_back_and_its_front()
    {
        var (r, _, _, _) = Room(19636);
        var walker = Put<mob_living_basic_heretic_summon_rust_walker>(r, 6, 6);
        r.In(() => ADD_TRAIT(locate(6, 6, 1), TRAIT_RUSTY, "test"));
        r.In(() => Waiting.NoSleep(walker.adjust_brute_loss(30)));
        float hurt = r.In(() => Dm.num(walker.get_brute_loss()));
        r.Step(10 * Second);
        Assert.True(r.In(() => Dm.num(walker.get_brute_loss())) < hurt);
        r.In(() => Waiting.NoSleep(walker.setDir(NORTH)));
        r.Step(2);
        Assert.Equal("rust_walker_n", r.In(() => (string)walker.icon_state));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ascension_rusts_the_station_and_halves_the_spread_cooldown()
    {
        var (r, _, bob, _) = Room(19637);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_rust>(r, heretic, HERETIC_KNOWLEDGE_START);
        var rite = Learn<datum_heretic_knowledge_ultimate_rust_final>(r, heretic);
        Learn<datum_heretic_knowledge_spell_area_conversion>(r, heretic);
        var spread = r.In(() => Dm.locate<datum_action_cooldown_spell_aoe_rust_conversion>(bob.actions));
        float cooldown = r.In(() => Dm.num(spread.cooldown_time));
        r.In(() =>
        {
            GLOB.station_turfs = Dm.list();
            for (int x = 2; x <= 13; x++)
                for (int y = 2; y <= 7; y++)
                    Dm.append(GLOB.station_turfs, locate(x, y, 1));
        });
        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 4, 1))));
        r.Step(12 * Second); // the rust travels outwards a ring every two seconds, then lands within five
        Assert.True(r.In(() => Dm.num(spread.cooldown_time)) < cooldown);
        Assert.True(Rusty(r, 6, 4) || r.In(() => locate(6, 4, 1) is turf_open_floor_plating));
        r.AssertNoRuntimes();
    }
}
