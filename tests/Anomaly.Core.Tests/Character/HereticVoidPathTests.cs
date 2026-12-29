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
/// The heretic's Path of Void (knowledge/void_lore.dm and magic/void_phase.dm, void_pull.dm, void_cold_cone.dm, structures/void_conduit.dm,
/// status_effects/void_chill.dm, items/voidballd.dm) with the void passive, the Hollow Weave, the void cloak and the ascension's storm.
/// </summary>
public class HereticVoidPathTests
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

    [Fact]
    public void The_void_column_is_offered_and_the_starting_ritual_needs_a_sub_zero_floor_and_its_grasp_silences_and_chills()
    {
        var (r, feed, bob, alice) = Room(19620);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_VOID])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_void>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_void))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTCOLD) && HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_NOBREATH)));

        // warm air: the ritual fails; cold air: it forges the void blade
        Place<obj_item_knife_kitchen>(r, 6, 6);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, start, 6, 6)));
        Assert.True(feed.Any("not cold enough"));
        Freeze(r, 6, 6);
        Place<obj_item_knife_kitchen>(r, 6, 6);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, start, 6, 6)));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_melee_sickly_blade_void>(locate(6, 6, 1))));

        // the grasp mutes and chills the victim for two stacks
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(2);
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_silenced))));
        var chill = r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill)) as datum_status_effect_void_chill);
        Assert.NotNull(chill);
        Assert.Equal(2f, r.In(() => Dm.num(chill.stacks)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Void_chill_stacks_to_five_slows_and_freezes_and_never_touches_heretics()
    {
        var (r, _, bob, alice) = Room(19623);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_void_chill), 3)));
        r.In(() => Waiting.NoSleep(bob.apply_status_effect(typeof(datum_status_effect_void_chill), 3)));
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_void_chill))));
        var chill = r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill)) as datum_status_effect_void_chill);
        Assert.Equal(3f, r.In(() => Dm.num(chill.stacks)));
        float speed = r.In(() => Dm.num(alice.cached_multiplicative_slowdown));
        Assert.True(speed > 0);
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_void_chill), 4)));
        Assert.Equal(5f, r.In(() => Dm.num(chill.stacks)));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_HYPOTHERMIC)));
        Assert.True(r.In(() => Dm.num(alice.cached_multiplicative_slowdown)) > speed);
        float cold = r.In(() => Dm.num(alice.bodytemperature));
        r.Step(10 * Second);
        Assert.True(r.In(() => Dm.num(alice.bodytemperature)) < cold);
        r.In(() => qdel(chill));
        r.Step(2);
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_HYPOTHERMIC)));

        // the void mark: three stacks and a muted mouth
        var mark = r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_void))) as datum_status_effect_eldritch_void);
        Assert.NotNull(mark);
        r.In(() => Waiting.NoSleep(mark.on_effect()));
        r.Step(2);
        Assert.Equal(3f, r.In(() => Dm.num((alice.has_status_effect(typeof(datum_status_effect_void_chill)) as datum_status_effect_void_chill).stacks)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Void_Phase_blinks_the_caster_and_hurts_and_chills_the_unwary_at_both_ends_but_not_too_close()
    {
        var (r, feed, bob, alice) = Room(19624);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_void_phase>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_pointed_void_phase);
        Assert.NotNull(spell);
        // two tiles is too close
        turf near = r.In(() => locate(6, 4, 1));
        r.In(() => Waiting.Detach(spell.Activate(near)));
        r.Step(Second);
        Assert.Equal(4f, r.In(() => bob.x));
        // eight tiles away, with Alice next to the landing tile
        turf far = r.In(() => locate(12, 4, 1));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(12, 5, 1))));
        float hurt = r.In(() => Dm.num(alice.get_brute_loss()));
        r.In(() => Waiting.Detach(spell.Activate(far)));
        r.Step(Second);
        Assert.True(r.In(() => get_dist(bob, far)) <= 1);
        Assert.True(r.In(() => Dm.num(alice.get_brute_loss())) >= hurt + 40);
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill))));
        Assert.Equal(0f, r.In(() => Dm.num(bob.get_brute_loss())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Void_Pull_drags_the_unwary_in_knocks_them_down_and_chills_them()
    {
        var (r, _, bob, alice) = Room(19625);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_void_pull>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_aoe_void_pull);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 4, 1))));
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(Second);
        Assert.True(r.In(() => get_dist(alice, bob)) <= 1);
        Assert.True(r.In(() => Dm.num(alice.get_brute_loss())) >= 30);
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_FLOORED)));
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill))));
        Assert.Equal(0f, r.In(() => Dm.num(bob.get_brute_loss())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_void_prison_ritual_leaves_out_crates_and_the_orb_jails_the_unwary_for_ten_seconds()
    {
        var (r, _, bob, alice) = Room(19626);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_void_prison>(r, heretic);
        var closet = Place<obj_structure_closet>(r, 6, 6);
        var crate = Place<obj_structure_closet_crate>(r, 6, 6);
        var atoms = r.In(() => Dm.list(closet, crate));
        r.In(() => Waiting.NoSleep(knowledge.recipe_snowflake_check(bob, atoms, Dm.list(), locate(6, 6, 1))));
        Assert.Equal(new object[] { closet }, r.In(() => Dm.each<object>(atoms).ToArray()));

        var orb = r.In(() => Dm.@new<obj_item_void_prison>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.put_in_hands(orb)));
        r.In(() => Waiting.NoSleep(orb.attack_self(bob)));
        r.Step(2 * Second);
        Assert.True(r.In(() => QDELETED(orb)));
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_void_prison))));
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_prison))));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_GODMODE)));
        r.Step(10 * Second);
        Assert.Null(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_prison))));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_GODMODE)));
        Assert.True(r.In(() => alice.loc is turf));
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_seeking_blade_chills_on_a_hit_and_jumps_behind_a_marked_target()
    {
        var (r, _, bob, alice) = Room(19627);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_void>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_void>(r, heretic);
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_void>(bob.loc));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        Assert.Equal(2f, r.In(() => Dm.num((alice.has_status_effect(typeof(datum_status_effect_void_chill)) as datum_status_effect_void_chill).stacks)));

        // an unmarked target is out of reach; a marked one is jumped to
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(10, 4, 1))));
        r.In(() => Waiting.NoSleep(upgrade.do_ranged_effects(bob, alice, blade)));
        r.Step(2);
        Assert.True(r.In(() => get_dist(bob, alice)) > 2);
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_void))));
        r.In(() => Waiting.NoSleep(upgrade.do_ranged_effects(bob, alice, blade)));
        r.Step(2);
        Assert.True(r.In(() => get_dist(bob, alice)) <= 1);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_conduit_opens_in_a_vacuum_and_chills_the_crew_and_the_cloak_hides_the_trinkets()
    {
        var (r, feed, bob, alice) = Room(19628);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => heretic.unlimited_blades = TRUE);
        var knowledge = Learn<datum_heretic_knowledge_void_conduit>(r, heretic);
        // a space tile at the edge of the room
        r.In(() => Waiting.NoSleep(locate(13, 4, 1).ChangeTurf(typeof(turf_open_space))));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(12, 4, 1))));
        r.In(() => bob.pressure_resistance = 1000f); // (the wind out into space must not carry him off meanwhile)
        var sword = r.In(() => Dm.@new<obj_item_melee_sickly_blade_void>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.put_in_hands(sword)));
        // an ordinary floor is not valid
        turf floor = r.In(() => locate(11, 4, 1));
        Assert.False(r.In(() => knowledge.is_valid_turf((turf_open)floor)));
        Assert.True(r.In(() => knowledge.is_valid_turf((turf_open)locate(13, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(10, 5, 1))));
        r.In(() => knowledge.on_blade_preattack(bob, locate(13, 4, 1), sword));
        r.Step(6 * Second);
        var conduit = r.In(() => Dm.locate<obj_structure_void_conduit>(locate(13, 4, 1)));
        Assert.NotNull(conduit);
        Assert.True(r.In(() => QDELETED(sword)));
        Assert.True(feed.Any("A conduit to the void opens"));
        r.Step(3 * Second);
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill))));
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_void_conduit))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));
        r.Step(70 * Second);
        Assert.True(r.In(() => QDELETED(conduit)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_void_cloak_has_pockets_for_a_blade_only_and_the_hollow_weave_hides_its_wearer_when_hit()
    {
        var (r, _, bob, alice) = Room(19629);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var cloak = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_void>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(cloak, ITEM_SLOT_OCLOTHING)));
        r.Step(2);
        Assert.Same(cloak, r.In(() => bob.wear_suit));
        // hood down: the cloak shows and its wearer is safe from the cold and the vacuum
        r.In(() => cloak.on_hood_down(null));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTCOLD) && HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));
        var storage = r.In(() => cloak.atom_storage);
        Assert.NotNull(storage);
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_void>(bob.loc));
        var knife = r.In(() => Dm.@new<obj_item_knife_kitchen>(bob.loc));
        Assert.True(r.In(() => Dm.truthy(storage.can_insert(blade, bob, messages: FALSE))));
        Assert.False(r.In(() => Dm.truthy(storage.can_insert(knife, bob, messages: FALSE))));
        // the hood: heretics only, and with it up the cloak itself vanishes from view
        var hood = r.In(() => cloak.hood);
        r.In(() => cloak.make_invisible());
        Assert.True(r.In(() => HAS_TRAIT(cloak, TRAIT_EXAMINE_SKIP)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTCOLD)));
        r.In(() => cloak.make_visible());
        Assert.False(r.In(() => HAS_TRAIT(cloak, TRAIT_EXAMINE_SKIP)));

        // the Hollow Weave: a hit makes the wearer vanish for a while, and only once in twenty seconds
        var weave = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_eldritch_void>(bob.loc));
        r.In(() => Waiting.NoSleep(weave.hit_reaction(bob, alice, "the attack", 0, 5, 0, BRUTE)));
        Assert.Equal(0f, r.In(() => Dm.num(bob.alpha)));
        r.Step(7 * Second);
        Assert.Equal(255f, r.In(() => Dm.num(bob.alpha)));
        // a stranger who puts it on is frozen in stasis instead
        r.In(() => weave.robes_side_effect(alice));
        r.Step(2);
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_frozenstasis_irresistable))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ascension_calls_the_storm_chills_whoever_is_near_deflects_bullets_and_ends_with_the_heretic()
    {
        var (r, _, bob, alice) = Room(19620);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_void>(r, heretic, HERETIC_KNOWLEDGE_START);
        var rite = Learn<datum_heretic_knowledge_ultimate_void_final>(r, heretic);
        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 4, 1))));
        r.Step(2 * Second);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE) && HAS_TRAIT(bob, TRAIT_NEGATES_GRAVITY) && HAS_TRAIT(bob, TRAIT_MOVE_FLYING)));
        Assert.NotNull(r.In(() => rite.sound_loop));
        Assert.NotNull(r.In(() => rite.heavy_storm));
        // the storm over the station and the cold on whoever stands near
        Assert.NotNull(r.In(() => rite.storm));
        Assert.NotNull(r.In(() => alice.has_status_effect(typeof(datum_status_effect_void_chill))));
        // a bullet is turned back
        var bullet = r.In(() => Dm.@new<obj_projectile_bullet>(alice.loc));
        Assert.True(r.In(() => rite.can_deflect(bob)));
        Assert.Equal(COMPONENT_BULLET_PIERCED, r.In(() => (int)Dm.num(rite.hit_by_projectile(bob, bullet, BODY_ZONE_CHEST))));
        Assert.Same(bob, r.In(() => bullet.firer));

        // the heretic's death brings the storm down
        r.In(() => Waiting.NoSleep(bob.death()));
        r.Step(2);
        Assert.Null(r.In(() => rite.storm));
        Assert.Null(r.In(() => rite.heavy_storm));
        r.AssertNoRuntimes();
    }
}
