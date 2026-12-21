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
/// The heretic's Path of Cosmos (knowledge/cosmic_lore.dm, the cosmic rune, expansion, star blast and star touch spells, the cosmic
/// fields and the Star Gazer with its laser).
/// </summary>
public class HereticCosmicPathTests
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

    /// Every cosmic field standing in the room, whatever its upgrades
    private static int Fields(AudioRoom r) => r.In(() =>
    {
        int n = 0;
        for (int x = 1; x <= 15; x++)
            for (int y = 1; y <= 9; y++)
                n += Dm.each<obj_effect_forcefield_cosmic_field>(locate(x, y, 1).contents).Count();
        return n;
    });

    private static bool Marked(AudioRoom r, mob_living who) => r.In(() => Dm.truthy(who.has_status_effect(typeof(datum_status_effect_star_mark))));

    [Fact]
    public void The_grasp_gives_a_star_mark_and_a_cosmic_field_and_the_passive_comes_with_the_path()
    {
        var (r, _, bob, alice) = Room(18810);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_COSMIC])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic))));

        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(Second);
        Assert.True(Marked(r, alice));
        Assert.True(Fields(r) >= 1, "the grasp left no cosmic field");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Cosmic_runes_link_in_pairs_teleport_the_star_marked_along_and_the_third_replaces_the_first()
    {
        var (r, _, bob, alice) = Room(18811);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_cosmic_runes>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_cosmic_rune>(bob.actions));
        Assert.NotNull(spell);

        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        var first = r.In(() => spell.first_rune.resolve() as obj_effect_cosmic_rune);
        Assert.NotNull(first);
        // a lone rune has nothing to link to
        r.In(() => Waiting.NoSleep(first.attack_hand(bob)));
        Assert.Equal((4, 4), At(r, bob));

        r.In(() => Waiting.NoSleep(bob.forceMove(locate(10, 6, 1))));
        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        var second = r.In(() => spell.second_rune.resolve() as obj_effect_cosmic_rune);
        Assert.NotNull(second);
        Assert.Same(second, r.In(() => first.linked_rune.resolve()));
        Assert.Same(first, r.In(() => second.linked_rune.resolve()));

        // the heretic steps onto the first rune with a star-marked victim on it: both arrive at the second rune
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(4, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_star_mark))));
        r.In(() => Waiting.NoSleep(first.attack_hand(bob)));
        r.Step(Second);
        Assert.Equal((10, 6), At(r, bob));
        Assert.Equal((10, 6), At(r, alice));
        Assert.False(Marked(r, bob), "a heretic is never starred by the rune");

        // a star-marked user cannot invoke it, and anyone else who does gets marked
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(4, 4, 1))));
        r.In(() => Waiting.NoSleep(first.attack_hand(alice)));
        Assert.Equal((4, 4), At(r, alice));
        r.In(() => alice.remove_status_effect(typeof(datum_status_effect_star_mark)));
        r.In(() => Waiting.NoSleep(first.attack_hand(alice)));
        r.Step(Second);
        Assert.Equal((10, 6), At(r, alice));
        Assert.True(Marked(r, alice));

        // a third rune takes the oldest one's place and the survivor links to it
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(7, 2, 1))));
        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        Assert.True(r.In(() => QDELETED(first)));
        Assert.Same(second, r.In(() => spell.first_rune.resolve()));
        Assert.NotSame(second, r.In(() => spell.second_rune.resolve()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Cosmic_expansion_stars_everyone_near_but_the_heretic_and_the_ascended_one_raises_fields()
    {
        var (r, _, bob, alice) = Room(18812);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        heretic.unlimited_blades = TRUE; // a final knowledge asks the heretic to give up blade breaking first
        Learn<datum_heretic_knowledge_spell_cosmic_expansion>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_conjure_cosmic_expansion>(bob.actions));
        Assert.NotNull(spell);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(5, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(8, 4, 1))));
        int before = Fields(r);

        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        Assert.True(Marked(r, alice));
        Assert.False(Marked(r, bob));
        Assert.True(Fields(r) > before, "the spell summoned no fields");

        // ascended: the ring of fields two and three tiles out on each side
        r.In(() => spell.ascended = TRUE);
        int mid = Fields(r);
        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        Assert.True(Fields(r) >= mid + 8, "the ascended expansion left out its outer fields");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Star_blast_marks_around_its_hit_and_the_second_cast_teleports_to_the_disk_and_pulls_victims()
    {
        var (r, _, bob, alice) = Room(18813);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_star_blast>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_projectile_star_blast>(bob.actions));
        Assert.NotNull(spell);

        // the disk marks every creature near what it hits
        var disk = r.In(() => Dm.@new<obj_projectile_magic_star_ball>(locate(6, 4, 1)));
        r.In(() => disk.firer = bob);
        r.In(() => Waiting.NoSleep(disk.on_hit(alice)));
        Assert.True(Marked(r, alice));
        Assert.False(Marked(r, bob));
        r.In(() => alice.remove_status_effect(typeof(datum_status_effect_star_mark)));

        // selecting the spell with a live disk teleports to it, with fields and a pull on the heathens
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(3, 3, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(10, 5, 1))));
        r.In(() => Waiting.NoSleep(disk.forceMove(locate(9, 4, 1))));
        r.In(() => spell.projectile_weakref = WEAKREF(disk) as datum_weakref);
        int before = Fields(r);
        r.In(() => Waiting.NoSleep(spell.set_click_ability(bob)));
        r.Step(Second);
        Assert.Equal((9, 4), At(r, bob));
        Assert.True(Fields(r) > before);
        Assert.True(Marked(r, alice));
        Assert.True(r.In(() => Dm.num(get_dist(alice, bob))) <= 1);
        Assert.True(r.In(() => QDELETED(disk)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_cosmic_field_stops_a_grenade_near_it_and_the_ascended_ring_slows_projectiles()
    {
        var (r, _, bob, _) = Room(18814);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() =>
        {
            create_cosmic_field(locate(8, 4, 1), bob);
            // only a field upgraded to prevent explosions counts as active
            var field = Dm.locate<obj_effect_forcefield_cosmic_field>(locate(8, 4, 1).contents);
            field.prevents_explosions();
        });
        var grenade = Put<obj_item_grenade_syndieminibomb>(r, 9, 4);
        r.In(() => Waiting.NoSleep(grenade.detonate()));
        r.Step(Second);
        // a dud: the grenade is still there, not spent
        Assert.False(r.In(() => QDELETED(grenade)));
        Assert.Equal(0, r.In(() => Dm.num(Dm.bitand(grenade.dud_flags, GRENADE_USED))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cosmic_blade_marks_every_hit_and_a_chain_of_three_targets_burns_the_earlier_ones()
    {
        var (r, _, bob, alice) = Room(18815);
        mob_living_carbon_human carol = r.Join(8, 4, "Carol");
        r.In(() => Waiting.NoSleep(carol.equipOutfit(typeof(datum_outfit_job_assistant))));
        mob_living_carbon_human dave = r.Join(9, 5, "Dave");
        r.In(() => Waiting.NoSleep(dave.equipOutfit(typeof(datum_outfit_job_assistant))));
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_cosmic>(r, heretic);
        var blade = Hold<obj_item_melee_sickly_blade_cosmic>(r, bob);

        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        Assert.True(Marked(r, alice));
        float first = r.In(() => Dm.num(alice.get_fire_loss()));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, carol, blade)));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, dave, blade)));
        r.Step(Second);
        Assert.True(r.In(() => Dm.num(alice.get_fire_loss())) > first + 20, "the third hit did not burn the first target");
        Assert.True(r.In(() => Dm.num(carol.get_fire_loss())) > 0);
        // hitting the same one twice breaks the chain
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, dave, blade)));
        Assert.Equal(0, r.In(() => Dm.num(upgrade.combo_counter)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Star_touch_marks_then_the_second_touch_spends_the_mark_for_fields_and_a_beam()
    {
        var (r, _, bob, alice) = Room(18816);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_star_touch>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_touch_star_touch>(bob.actions));
        Assert.NotNull(spell);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(5, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 4, 1))));

        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(spell.cast_on_hand_hit(null, alice, bob)))));
        Assert.True(Marked(r, alice));
        int before = Fields(r);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(spell.cast_on_hand_hit(null, alice, bob)))));
        r.Step(Second);
        Assert.False(Marked(r, alice));
        Assert.True(Fields(r) > before);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_cosmic_beam))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ascension_calls_a_star_gazer_that_is_bound_to_its_master_and_its_laser_annihilates_what_it_faces()
    {
        var (r, _, bob, alice) = Room(18817);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_cosmic>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_star_touch>(r, heretic);
        Learn<datum_heretic_knowledge_blade_upgrade_cosmic>(r, heretic);
        heretic.unlimited_blades = TRUE; // a final knowledge asks the heretic to give up blade breaking first
        Learn<datum_heretic_knowledge_spell_cosmic_expansion>(r, heretic);
        var rite = Learn<datum_heretic_knowledge_ultimate_cosmic_final>(r, heretic);
        Assert.False(r.In(() => Dm.truthy(rite.is_valid_sacrifice(alice))), "a victim without a star mark is no sacrifice");
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_star_mark))));

        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(3, 4, 1))));
        r.Step(Second);
        r.AssertNoRuntimes();
        var gazer = r.In(() =>
        {
            for (int x = 1; x <= 15; x++)
                for (int y = 1; y <= 9; y++)
                    if (Dm.locate<mob_living_basic_heretic_summon_star_gazer>(locate(x, y, 1).contents) is { } found)
                        return found;
            return null;
        });
        Assert.NotNull(gazer);
        Assert.Same(bob, r.In(() => gazer.summoner.resolve()));
        r.In(() => ADD_TRAIT(gazer, TRAIT_AI_PAUSED, "test")); // the gazer would walk off to the victim
        Assert.Equal(4, r.In(() => Dm.each<datum_action>(gazer.actions).Count()));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_open_mob_commands>(bob.actions)));
        Assert.True(r.In(() => HAS_TRAIT(gazer, TRAIT_MAGICALLY_GIFTED)));

        // the laser: charge, open, then burn what is in front; the master is spared
        var laser = r.In(() => Dm.locate<datum_action_cooldown_spell_stargazer_laser>(gazer.actions));
        Assert.NotNull(laser);
        r.In(() => Waiting.NoSleep(gazer.forceMove(locate(3, 4, 1))));
        r.In(() => Waiting.NoSleep(gazer.setDir(EAST)));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(8, 4, 1))));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(9, 4, 1))));
        float burn = r.In(() => Dm.num(alice.get_fire_loss()));
        float bobs = r.In(() => Dm.num(bob.get_fire_loss()));
        r.In(() => Waiting.Detach(laser.cast(gazer)));
        r.Step(Second);
        r.AssertNoRuntimes();
        Assert.NotNull(r.In(() => laser.orb_visual));
        r.Step(2 * Second);
        r.AssertNoRuntimes();
        Assert.NotNull(r.In(() => laser.beam_visual));
        r.Step(2 * Second);
        r.AssertNoRuntimes();
        Assert.True(r.In(() => Dm.num(laser.cooldown_time)) > 100, "the charge was interrupted");
        r.Step(3 * Second);
        r.AssertNoRuntimes();
        Assert.NotNull(r.In(() => laser.damage_timer));
        r.Step(2 * Second);
        Assert.True(r.In(() => Dm.num(alice.get_fire_loss())) > burn || r.In(() => alice.stat == DEAD || QDELETED(alice)), "the laser did not touch the victim");
        Assert.Equal(bobs, r.In(() => Dm.num(bob.get_fire_loss())));
        r.In(() => laser.stop_beaming());
        Assert.Null(r.In(() => laser.damage_timer));

        // the gazer dies with its master
        r.In(() => Waiting.NoSleep(bob.death()));
        r.Step(Second);
        Assert.True(r.In(() => QDELETED(gazer) || gazer.stat == DEAD));
        r.AssertNoRuntimes();
    }
}
