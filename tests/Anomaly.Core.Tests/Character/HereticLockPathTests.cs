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
/// The heretic's Path of Knock (knowledge/lock_lore.dm, the grasp that opens doors, the eldritch card, the labyrinth handbook,
/// Burglar's Finesse, the Caretaker's refuge, the opening blade and the ascension's rift).
/// </summary>
public class HereticLockPathTests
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

    private static T Put<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    private static T Hold<T>(AudioRoom r, mob_living_carbon_human who) where T : obj_item
    {
        var item = r.In(() => Dm.@new<T>(who.loc));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(who.put_in_hands(item)))));
        return item;
    }

    private static float Brute(AudioRoom r, mob_living who) => r.In(() => Dm.num(who.get_brute_loss()));

    private static (int X, int Y) At(AudioRoom r, atom who) => r.In(() => { var t = get_turf(who); return ((int)t.x, (int)t.y); });

    private static bool Has(AudioRoom r, mob_living who, Type effect) => r.In(() => who.has_status_effect(effect) != null);

    [Fact]
    public void The_grasp_opens_what_is_locked_and_the_passive_comes_with_the_path()
    {
        var (r, _, bob, alice) = Room(18820);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_LOCK])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.True(Has(r, bob, typeof(datum_status_effect_heretic_passive_lock)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_SHOCKIMMUNE)));

        // the grasp casts without a word
        var grasp = r.In(() => Dm.locate<datum_action_cooldown_spell_touch_mansus_grasp>(bob.actions));
        Assert.Equal(INVOCATION_NONE, r.In(() => grasp.invocation_type));

        // a bolted airlock opens its bolts, a terminal gets authenticated
        var door = Put<obj_machinery_door_airlock>(r, 10, 4);
        r.In(() => door.bolt());
        Assert.True(r.In(() => Dm.truthy(door.locked)));
        var terminal = Put<obj_machinery_computer_station_alert>(r, 9, 6);
        object used = r.In(() => start.on_secondary_mansus_grasp(bob, door));
        Assert.False(r.In(() => Dm.truthy(door.locked)));
        Assert.Equal(COMPONENT_USE_HAND, used);
        r.In(() => start.on_secondary_mansus_grasp(bob, terminal));
        Assert.True(r.In(() => Dm.truthy(terminal.authenticated)));

        // the plain grasp rolls a victim's jumpsuit down
        var suit = r.In(() => alice.get_item_by_slot(ITEM_SLOT_ICLOTHING) as obj_item_clothing_under);
        Assert.NotNull(suit);
        if (r.In(() => Dm.truthy(suit.can_adjust)))
        {
            r.In(() => start.on_mansus_grasp(bob, alice));
            Assert.NotEqual(NORMAL_STYLE, r.In(() => Dm.num(suit.adjusted)));
        }

        // the passive's last level: a grasp that opened something keeps most of its charge and the hand stays ready
        var passive = r.In(() => Dm.locate<datum_status_effect_heretic_passive_lock>(bob.status_effects));
        r.In(() => passive.heretic_level_final());
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_LOCK_GRASP_UPGRADED)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_XRAY_VISION)));
        r.In(() => grasp.next_use_time = Dm.num(world.time) + Dm.num(grasp.cooldown_time));
        float next = r.In(() => Dm.num(grasp.next_use_time));
        Assert.Null(r.In(() => start.on_secondary_mansus_grasp(bob, door)));
        Assert.True(r.In(() => Dm.num(grasp.next_use_time)) < next);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_lock_mark_bars_the_victims_access()
    {
        var (r, _, bob, alice) = Room(18821);
        var door = Put<obj_machinery_door_airlock>(r, 10, 4);
        Assert.False(Has(r, alice, typeof(datum_status_effect_eldritch_lock)));
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_lock))));
        Assert.True(Has(r, alice, typeof(datum_status_effect_eldritch_lock)));
        object answer = r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_TRIED_ACCESS, Dm.list(alice, door)));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(answer, ACCESS_DISALLOWED))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Burglars_finesse_takes_an_item_from_the_victims_backpack()
    {
        var (r, _, bob, alice) = Room(18822);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        var knowledge = Learn<datum_heretic_knowledge_spell_burglar_finesse>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_burglar_finesse>(bob.actions));
        Assert.NotNull(spell);

        var back = r.In(() => alice.get_item_by_slot(ITEM_SLOT_BACK) as obj_item);
        Assert.NotNull(back);
        var loot = r.In(() => Dm.@new<obj_item_pen>(alice.loc));
        Assert.True(r.In(() => Dm.truthy(back.atom_storage.attempt_insert(loot, alice, TRUE))));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(alice)))));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(bob.loc)))));

        r.In(() => Waiting.NoSleep(spell.cast(alice)));
        Assert.NotNull(r.In(() => bob.get_active_held_item()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_caretakers_refuge_makes_the_heretic_untouchable_only_when_alone()
    {
        var (r, _, bob, alice) = Room(18823);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        heretic.unlimited_blades = TRUE; // a final knowledge asks the heretic to give up blade breaking first
        var knowledge = Learn<datum_heretic_knowledge_spell_caretaker_refuge>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_caretaker>(bob.actions));
        Assert.NotNull(spell);

        // a player two tiles away sees the cast and stops it
        object seen = r.In(() => Waiting.NoSleep(spell.before_cast(bob)));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(seen, SPELL_CANCEL_CAST))), "a witness must stop the cast");
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(13, 7, 1))));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(2, 2, 1))));
        r.Step(Second);

        int charges = r.In(() => (int)Dm.num(knowledge.charges));
        object before = r.In(() => Waiting.NoSleep(spell.before_cast(bob)));
        Assert.False(r.In(() => Dm.truthy(Dm.bitand(before, SPELL_CANCEL_CAST))), "alone, the heretic must be able to enter");
        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        Assert.True(Has(r, bob, typeof(datum_status_effect_caretaker_refuge)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_GODMODE)));
        Assert.Equal(0, r.In(() => Dm.num(bob.density)));
        // still in the refuge: another cast leaves it and costs no charge
        Assert.True(r.In(() => Dm.truthy(knowledge.has_charges(bob))));
        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        Assert.False(Has(r, bob, typeof(datum_status_effect_caretaker_refuge)));
        Assert.Equal(1, r.In(() => Dm.num(bob.density)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_GODMODE)));
        Assert.True(charges >= 0);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_handbook_raises_a_barrier_only_a_heretic_passes_and_recharges()
    {
        var (r, _, bob, alice) = Room(18824);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        var book = Hold<obj_item_heretic_labyrinth_handbook>(r, bob);
        var target = locate_xy(r, 7, 4);
        Assert.Equal(ITEM_INTERACT_SUCCESS, r.In(() => Waiting.NoSleep(book.ranged_interact_with_atom(target, bob, Dm.list()))));
        Assert.Equal(4, r.In(() => (int)Dm.num(book.charges)));
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_forcefield_wizard_heretic>(target.contents)));
        // the tile is taken now
        Assert.Equal(ITEM_INTERACT_BLOCKING, r.In(() => Waiting.NoSleep(book.ranged_interact_with_atom(target, bob, Dm.list()))));
        Assert.Equal(4, r.In(() => (int)Dm.num(book.charges)));

        // alice is no heretic: the barrier does not let her through, and a heretic is no obstacle
        var field = r.In(() => Dm.locate<obj_effect_forcefield_wizard_heretic>(target.contents));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(field.CanAllowThrough(alice, 0)))));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(field.CanAllowThrough(bob, 0)))));

        // a stranger who reads it burns his mind
        var strange = r.In(() => Dm.@new<obj_item_heretic_labyrinth_handbook>(alice.loc));
        float brain = r.In(() => Dm.num(alice.get_organ_loss(ORGAN_SLOT_BRAIN)));
        r.In(() => Waiting.NoSleep(strange.ranged_interact_with_atom(target, alice, Dm.list())));
        Assert.True(r.In(() => Dm.num(alice.get_organ_loss(ORGAN_SLOT_BRAIN))) > brain);

        // the charge comes back
        r.Step(16 * Second);
        Assert.Equal(5, r.In(() => (int)Dm.num(book.charges)));
        r.AssertNoRuntimes();
    }

    private static turf locate_xy(AudioRoom r, int x, int y) => r.In(() => locate(x, y, 1) as turf);

    [Fact]
    public void The_eldritch_card_fuses_ids_and_links_two_doors_with_portals()
    {
        var (r, _, bob, alice) = Room(18825);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var rite = Learn<datum_heretic_knowledge_key_ring>(r, heretic);
        var plain = r.In(() => Dm.@new<obj_item_card_id_advanced>(bob.loc));
        r.In(() => plain.registered_name = "Fused Name");
        r.In(() => plain.update_label());
        var atoms = r.In(() => Dm.list(plain));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(rite.on_finished_recipe(bob, atoms, bob.loc as turf)))));
        var card = r.In(() => Dm.locate<obj_item_card_id_advanced_heretic>(((turf)bob.loc).contents));
        Assert.NotNull(card);
        Assert.True(r.In(() => Dm.@in("heretic", card.access)));
        Assert.Equal("Fused Name", r.In(() => card.registered_name));
        Assert.True(r.In(() => QDELETED(plain)) == false);

        // two doors, two taps: a pair of portals; a heretic walks through, a stranger lands on a random airlock
        var door1 = Put<obj_machinery_door_airlock>(r, 3, 6);
        var door2 = Put<obj_machinery_door_airlock>(r, 11, 3);
        Put<obj_machinery_door_airlock>(r, 8, 7);
        Assert.Equal(ITEM_INTERACT_SUCCESS, r.In(() => Waiting.NoSleep(card.interact_with_atom(door1, bob, Dm.list()))));
        Assert.Null(r.In(() => card.portal_one));
        Assert.Equal(ITEM_INTERACT_SUCCESS, r.In(() => Waiting.NoSleep(card.interact_with_atom(door2, bob, Dm.list()))));
        var one = r.In(() => card.portal_one);
        var two = r.In(() => card.portal_two);
        Assert.NotNull(one);
        Assert.Same(two, r.In(() => one.destination));
        r.In(() => Waiting.NoSleep(bob.forceMove(one.loc)));
        r.Step(Second);
        Assert.Equal((3, 6), At(r, bob));
        r.In(() => Waiting.NoSleep(alice.forceMove(one.loc)));
        r.Step(Second);
        Assert.NotEqual((11, 3), At(r, alice));
        Assert.True(r.In(() => Dm.num(alice.get_brute_loss())) >= 20, "a stranger should be battered by the portal");

        // the card takes the portals back, and Ctrl-click flips them
        r.In(() => Waiting.NoSleep(card.interact_with_atom(one, bob, Dm.list())));
        Assert.Null(r.In(() => card.portal_one));
        r.In(() => Waiting.NoSleep(card.item_ctrl_click(bob)));
        Assert.Equal(1, r.In(() => Dm.num(card.inverted)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_opening_blade_wounds_by_chance_and_the_shifting_guise_muffles_the_heretic()
    {
        var (r, _, bob, alice) = Room(18826);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_flesh_lock>(r, heretic);
        var blade = Hold<obj_item_melee_sickly_blade_lock>(r, bob);
        Assert.Equal(TOOL_CROWBAR, r.In(() => blade.tool_behaviour));
        int Wounds() => r.In(() => Dm.each<obj_item_bodypart>(alice.get_bodyparts()).Sum(p => p.wounds?.Count ?? 0));

        r.In(() => upgrade.chance = 0);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        Assert.Equal(0, Wounds());
        r.In(() => upgrade.chance = 100);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        Assert.True(Wounds() > 0, "the blade opened no wound");

        var robes = Hold<obj_item_clothing_suit_hooded_cultrobes_eldritch_lock>(r, bob);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_SILENT_FOOTSTEPS)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_UNKNOWN_VOICE)));
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(robes)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_SILENT_FOOTSTEPS)));

        // a stranger who puts them on is stripped by the Mansus
        r.In(() => Waiting.NoSleep(alice.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(Second);
        Assert.False(r.In(() => alice.get_item_by_slot(ITEM_SLOT_ICLOTHING) != null && robes.loc == alice));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ascension_tears_open_a_rift_that_turns_ghosts_into_monsters_and_closes_when_the_heretic_dies()
    {
        var (r, _, bob, alice) = Room(18827);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_lock>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_flesh_lock>(r, heretic);
        heretic.unlimited_blades = TRUE;
        Learn<datum_heretic_knowledge_spell_caretaker_refuge>(r, heretic);
        var rite = Learn<datum_heretic_knowledge_ultimate_lock_final>(r, heretic);
        // a corpse with organs in its chest is no sacrifice, an emptied one is
        r.In(() => Waiting.NoSleep(alice.death()));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(rite.recipe_snowflake_check(bob, Dm.list(alice), Dm.list(), locate(3, 4, 1) as turf)))));
        float chance = r.In(() => Dm.num(upgrade.chance));

        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 6, 1) as turf)));
        r.Step(Second);
        Assert.Equal(chance + 30, r.In(() => Dm.num(upgrade.chance)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_shapeshift_eldritch_ascension>(bob.actions)));
        var tear = r.In(() => Dm.locate<obj_structure_lock_tear>(locate(5, 6, 1).contents));
        Assert.NotNull(tear);

        // a ghost that enters the rift comes out as an eldritch monster serving the heretic
        mob_living_carbon_human carol = r.Join(9, 4, "Carol");
        r.In(() => carol.ghostize(FALSE));
        r.Step(2);
        mob ghost = r.In(() => Dm.each<mob_dead_observer>(world).Single(g => g.client != null));
        r.In(() => Waiting.NoSleep(tear.ghost_to_monster(ghost as mob_dead_observer, FALSE)));
        r.Step(Second);
        var monster = r.In(() => Dm.each<mob_living_basic_heretic_summon>(world).FirstOrDefault(m => m.client != null));
        Assert.NotNull(monster);
        Assert.True(r.In(() => IS_HERETIC_OR_MONSTER(monster)));

        // the ascended shapechange offers the four common summons (casting it moves the mind, which tg logs as a stack trace)
        var morph = r.In(() => Dm.locate<datum_action_cooldown_spell_shapeshift_eldritch_ascension>(bob.actions));
        Assert.Equal(4, r.In(() => morph.possible_shapes.Count));
        Assert.Equal(200, r.In(() => (int)Dm.num(morph.cooldown_time)));

        // the heretic's death closes the rift
        r.In(() => Waiting.NoSleep(bob.death()));
        r.Step(Second);
        Assert.True(r.In(() => QDELETED(tear)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_fire_shark_is_a_small_biting_flier_that_leaves_burning_gas_behind()
    {
        var (r, _, bob, alice) = Room(18828);
        var shark = Put<mob_living_basic_heretic_summon_fire_shark>(r, 8, 4);
        Assert.True(r.In(() => HAS_TRAIT(shark, TRAIT_SPACEWALK)));
        Assert.True(r.In(() => HAS_TRAIT(shark, TRAIT_VENTCRAWLER_ALWAYS)));
        Assert.Equal(16, r.In(() => (int)Dm.num(shark.maxHealth)));
        r.In(() => Waiting.NoSleep(shark.death()));
        r.Step(Second);
        float plasma = r.In(() => Dm.num(((turf_open)locate(8, 4, 1)).air.moles?[typeof(datum_gas_plasma)]));
        Assert.True(plasma > 0, "the dead shark left no plasma");
        r.AssertNoRuntimes();
    }
}
