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
/// The heretic's rune carver (heretic/structures/carving_knife.dm) with its three carvings and Rune Break, the eldritch armour and
/// the Armorer's Ritual (items/heretic_armor.dm, knowledge/heretic_armor_knowledge.dm), the Mask of Madness (tier_three.dm and
/// items/madness_mask.dm), the forced combat (status_effects/debuffs.dm) and the poet's dream's Mansus dreams.
/// </summary>
public class HereticRuneCarverTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE }));
        r.In(() =>
        {
            for (int x = 2; x <= 11; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type);
            datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE;
        });
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        mob_living_carbon_human alice = r.Join(5, 4, "Alice");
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

    private static T Learn<T>(AudioRoom r, datum_antagonist_heretic heretic) where T : datum_heretic_knowledge
    {
        r.In(() => Waiting.NoSleep(heretic.gain_knowledge(typeof(T))));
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

    private static void PickRadial(AudioRoom r, mob_living_carbon_human who, string name)
    {
        r.Step(2);
        (long id, int index) = r.In(() =>
        {
            datum_radial_menu menu = Dm.each_cast<datum_radial_menu>(who.client.dm_radial_menus).SingleOrDefault();
            Assert.True(menu != null, "no radial menu");
            int i = menu.dm_elements.FindIndex(e => e.Name != null && e.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            Assert.True(i >= 0, "no slice " + name + " in " + string.Join(", ", menu.dm_elements.Select(e => e.Name)));
            return (menu.dm_id, i + 1);
        });
        r.Command(() => ClientSeam.RadialPick(who.client, id, index));
        r.Step(2);
    }

    /// <summary>The heretic steps beside the floor tile (west of it: the radial needs him near), uses the carver on it, picks the
    /// carving in the radial and waits out the five second carve.</summary>
    private static obj_structure_trap_eldritch Carve(AudioRoom r, mob_living_carbon_human who, obj_item_melee_rune_carver carver, int x, int y, string carving)
    {
        r.In(() => Waiting.NoSleep(who.forceMove(locate(x - 1, y, 1))));
        r.In(() => Waiting.Detach(carver.interact_with_atom(locate(x, y, 1), who)));
        PickRadial(r, who, carving);
        r.Step(6 * Second);
        return r.In(() => Dm.locate<obj_structure_trap_eldritch>(locate(x, y, 1)));
    }

    [Fact]
    public void A_heretic_carves_a_grasping_rune_that_fells_a_crewman_and_spares_the_carver()
    {
        var (r, feed, bob, alice) = Room(19590);
        MakeHeretic(r, bob);
        var carver = Place<obj_item_melee_rune_carver>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(carver)))));

        // the radial offers the three carvings with their pictures
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(5, 5, 1))));
        r.In(() => Waiting.Detach(carver.interact_with_atom(locate(6, 5, 1), bob)));
        r.Step(2);
        string[] slices = r.In(() => Dm.each_cast<datum_radial_menu>(bob.client.dm_radial_menus).Single().dm_elements
            .Select(e => e.Name + "=" + (e.Icon == null ? "none" : Dm.str(e.Icon.icon_state))).OrderBy(p => p, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { "alert carving=alert_rune", "grasping carving=tentacle_rune", "mad carving=madness_rune" }, slices);
        PickRadial(r, bob, "grasping carving");
        Assert.Null(r.In(() => Dm.locate<obj_structure_trap_eldritch>(locate(6, 5, 1))));
        r.Step(6 * Second);
        var rune = r.In(() => Dm.locate<obj_structure_trap_eldritch_tentacle>(locate(6, 5, 1)));
        Assert.NotNull(rune);
        Assert.True(r.In(() => carver.current_runes.len == 1));

        // the carver walks over his own rune unharmed
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 5, 1))));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(bob.IsParalyzed())));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 4, 1))));

        // a crewman is paralyzed and his legs torn; the rune's one charge is spent (once the world's clock is past the rune's 45 s
        // cooldown: a trap counts its cooldown from world.time 0)
        r.Step(45 * Second);
        float before = r.In(() => Dm.num(alice.get_brute_loss()));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 5, 1))));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(alice.IsParalyzed())));
        Assert.Equal(before + 40, r.In(() => Dm.num(alice.get_brute_loss())), 1);
        r.Step(2 * Second);
        Assert.True(r.In(() => QDELETED(rune)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_alert_rune_tells_the_carver_who_stepped_on_it_and_the_mad_rune_maddens()
    {
        var (r, feed, bob, alice) = Room(19591);
        MakeHeretic(r, bob);
        var carver = Place<obj_item_melee_rune_carver>(r, 4, 4);
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(carver)));
        var alert = Carve(r, bob, carver, 6, 6, "alert carving");
        Assert.IsType<obj_structure_trap_eldritch_alert>(alert);
        Assert.Equal(10f, r.In(() => Dm.num(alert.alpha)));
        // carvings must keep a tile between them
        r.In(() => Waiting.Detach(carver.interact_with_atom(locate(5, 7, 1), bob)));
        r.Step(2);
        Assert.Empty(r.In(() => Dm.each_cast<datum_radial_menu>(bob.client.dm_radial_menus).ToList()));
        var mad = Carve(r, bob, carver, 9, 6, "mad carving");
        Assert.IsType<obj_structure_trap_eldritch_mad>(mad);

        // past the carvings' cooldowns (a trap counts its cooldown from world.time 0)
        r.Step(20 * Second);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 6, 1))));
        r.Step(2);
        string name = r.In(() => Dm.str(alice.real_name));
        Assert.True(feed.Any(name + " has stepped foot on the alert rune in"), "no alert for " + name + ": " + string.Join(" | ", feed.Chat.Select(c => c.Html).TakeLast(5)));

        r.In(() => Waiting.NoSleep(alice.forceMove(locate(9, 6, 1))));
        r.Step(2);
        Assert.True(r.In(() => Dm.num(alice.get_stamina_loss()) >= 80));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_silenced)))));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_temporary_blindness)))));
        Assert.NotNull(r.In(() => alice.mob_mood.mood_events["gates_of_mansus"]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Rune_Break_shatters_every_carving_and_a_carver_dispels_one()
    {
        var (r, _, bob, alice) = Room(19592);
        MakeHeretic(r, bob);
        var carver = Place<obj_item_melee_rune_carver>(r, 4, 4);
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(carver)));
        var shatters = r.In(() => Dm.each<datum_action_item_action_rune_shatter>(bob.actions).Distinct().ToList());
        Assert.True(shatters.Count == 1, "Rune Break actions: " + shatters.Count + "; listed " + r.In(() => Dm.each<datum_action_item_action_rune_shatter>(bob.actions).Count()));
        var shatter = shatters[0];
        // no carvings yet, no Rune Break
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(shatter.IsAvailable()))));
        var first = Carve(r, bob, carver, 6, 6, "alert carving");
        var second = Carve(r, bob, carver, 9, 6, "mad carving");
        var third = Carve(r, bob, carver, 6, 3, "grasping carving");
        Assert.NotNull(third);
        // three carvings at most
        r.In(() => Waiting.Detach(carver.interact_with_atom(locate(9, 3, 1), bob)));
        r.Step(2);
        Assert.Empty(r.In(() => Dm.each_cast<datum_radial_menu>(bob.client.dm_radial_menus).ToList()));

        // a carver in any hand dispels a carving
        var other = Place<obj_item_melee_rune_carver>(r, 5, 4);
        r.In(() => Waiting.NoSleep(alice.put_in_active_hand(other)));
        r.In(() => Waiting.NoSleep(third.item_interaction(alice, other)));
        Assert.True(r.In(() => QDELETED(third)));

        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(shatter.IsAvailable()))));
        r.In(() => Waiting.NoSleep(shatter.do_effect()));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(first) && QDELETED(second)));
        Assert.Equal(0, r.In(() => carver.current_runes.len));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Armorers_Ritual_grants_the_knowledge_ritual_and_the_robes_hood_tracks_its_state()
    {
        var (r, _, bob, alice) = Room(19593);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        // the root knowledge is abstract: each path's armour knowledge runs its ritual
        var armor = r.In(() => Dm.@new<datum_heretic_knowledge_armor>());
        Place<obj_structure_table>(r, 6, 4);
        Place<obj_item_clothing_mask_gas>(r, 6, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, armor, 6, 4)));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_clothing_suit_hooded_cultrobes_eldritch>(locate(6, 4, 1))));
        Assert.NotNull(r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_knowledge_ritual))));

        var robes = r.In(() => Dm.locate<obj_item_clothing_suit_hooded_cultrobes_eldritch>(locate(6, 4, 1)));
        r.In(() => { Waiting.NoSleep(bob.dropItemToGround(bob.wear_suit)); });
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)))));
        Assert.True(r.In(() => robes.is_equipped(bob)));
        Assert.Equal(50f, r.In(() => Dm.num(robes.get_armor_rating(MELEE))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_HERETIC_AURA_HIDDEN)));
        r.In(() => robes.on_hood_up(null));
        Assert.Equal(TRUE, r.In(() => robes.hood_up));
        r.In(() => robes.on_hood_down(null));
        Assert.Equal(FALSE, r.In(() => robes.hood_up));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Mask_of_Madness_takes_only_lit_candles_and_drains_the_heathens_in_view()
    {
        var (r, _, bob, alice) = Room(19594);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_mad_mask>(r, heretic);
        Place<obj_item_organ_liver>(r, 6, 4);
        Place<obj_item_melee_baton_security>(r, 6, 4);
        Place<obj_item_clothing_mask_gas>(r, 6, 4);
        var candles = Enumerable.Range(0, 4).Select(_ => Place<obj_item_flashlight_flare_candle>(r, 6, 4)).ToList();
        // unlit candles do not count
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        Assert.Null(r.In(() => Dm.locate<obj_item_clothing_mask_madness_mask>(locate(6, 4, 1))));
        r.In(() => { foreach (var c in candles) Waiting.NoSleep(c.set_light_on(TRUE)); });
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        var mask = r.In(() => Dm.locate<obj_item_clothing_mask_madness_mask>(locate(6, 4, 1)));
        Assert.NotNull(mask);

        // the heretic wears it: the crewman in view loses sanity and stamina
        r.In(() => { if (bob.wear_mask != null) Waiting.NoSleep(bob.dropItemToGround(bob.wear_mask)); });
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_if_possible(mask, ITEM_SLOT_MASK)))));
        Assert.False(r.In(() => HAS_TRAIT(mask, TRAIT_NODROP)));
        float sanity = r.In(() => Dm.num(alice.mob_mood.sanity));
        r.Step(10 * Second);
        Assert.True(r.In(() => Dm.num(alice.mob_mood.sanity)) < sanity);
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_hallucination)))));
        // her mood face takes the colour of her sanity (tg colours the face by sanity_level; the drain adds no mood event, so its
        // shape stays): no longer the neutral green
        Assert.True(r.In(() => Dm.num(alice.mob_mood.sanity_level)) >= SANITY_LEVEL_UNSTABLE);
        Assert.NotEqual("#86d656", r.In(() => (alice.hud_used.screen_objects[HUD_MOB_MOOD] as atom_movable_screen_mood).color as string));

        // forced onto a heathen it stays on
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(mask)));
        r.In(() => { if (alice.wear_mask != null) Waiting.NoSleep(alice.dropItemToGround(alice.wear_mask)); });
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(alice.equip_to_slot_if_possible(mask, ITEM_SLOT_MASK)))));
        Assert.True(r.In(() => HAS_TRAIT(mask, TRAIT_NODROP)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_emped_surgical_processor_forces_its_owner_to_attack_and_amok_spares_the_heretics()
    {
        var (r, _, bob, alice) = Room(19595);
        var processor = r.In(() => Dm.@new<obj_item_organ_cyberimp_brain_surgical_processor>(alice.loc));
        r.In(() => Waiting.NoSleep(processor.Insert(alice)));
        r.In(() => Waiting.NoSleep(processor.emp_act(EMP_LIGHT)));
        var combat = r.In(() => alice.has_status_effect(typeof(datum_status_effect_forced_combat)) as datum_status_effect_forced_combat);
        Assert.NotNull(combat);
        Assert.Equal(15 * SECONDS, r.In(() => Dm.num(combat.duration)), 1);
        Assert.InRange(r.In(() => combat.num_attacks), 4f, 8f);
        // she swings at the man next to her, then goes back to her own mode
        float attacks = r.In(() => combat.num_attacks);
        r.Step(Second);
        Assert.True(r.In(() => combat.num_attacks) < attacks);
        Assert.False(r.In(() => Dm.truthy(alice.combat_mode)));

        // amok never picks a heretic
        r.In(() => qdel(combat));
        MakeHeretic(r, bob);
        var amok = r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_forced_combat_amok), 5 * SECONDS, 1)) as datum_status_effect_forced_combat_amok);
        Assert.NotNull(amok);
        r.Step(2 * Second);
        Assert.Equal(1f, r.In(() => amok.num_attacks));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_poets_dream_brings_the_Mansus_dreams_while_it_lasts()
    {
        var (r, _, _, alice) = Room(19596);
        r.In(() => Waiting.NoSleep(((datum_reagents)alice.reagents).add_reagent(typeof(datum_reagent_consumable_ethanol_poets_dream), 10)));
        r.Step(3 * Second);
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_grouped_heretic_dreams)))));
        r.AssertNoRuntimes();
    }
}
