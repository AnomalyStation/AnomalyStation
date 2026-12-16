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
/// The heretic's tier four side knowledge (side_knowledge/tier_four.dm): Space Phase (magic/space_crawl.dm), the Crimson Cleaver
/// with its curse (items/crimson_cleaver.dm), and the Lionhunter's Rifle with its ammunition (items/hunter_rifle.dm).
/// </summary>
public class HereticTierFourTests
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

    private static void Clear(AudioRoom r, int x, int y)
    {
        r.In(() =>
        {
            foreach (obj_item thing in Dm.each<obj_item>(locate(x, y, 1).contents))
                qdel(thing);
        });
        r.Step(1);
    }

    [Fact]
    public void Space_phase_sinks_the_heretic_into_space_with_empty_hands_and_a_crushed_crystal_on_a_rune_recharges_it()
    {
        var (r, feed, bob, _) = Room(19605);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_space_phase>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_jaunt_space_crawl);
        Assert.NotNull(spell);
        Assert.Equal(2f, r.In(() => knowledge.charges));

        // on the station's floor the spell refuses
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(2);
        Assert.True(feed.Any("You must stand in space, or an outdoor area with low pressure!"));
        Assert.False(r.In(() => is_jaunting(bob)));

        // over space he sinks out of sight: no breath needed, no cold, and two space hands that hold nothing else
        var crowbar = r.In(() => Dm.@new<obj_item_crowbar>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(crowbar)));
        r.In(() => Waiting.NoSleep(locate(10, 6, 1).ChangeTurf(typeof(turf_open_space))));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(10, 6, 1))));
        r.Step(2);
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(4);
        Assert.True(r.In(() => is_jaunting(bob)));
        Assert.IsType<obj_effect_dummy_phased_mob_spell_jaunt_space>(r.In(() => bob.loc));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE) && HAS_TRAIT(bob, TRAIT_RESISTCOLD) && HAS_TRAIT(bob, TRAIT_NOBREATH)));
        Assert.Equal(2, r.In(() => Dm.each<obj_item>(bob.held_items).Count(i => i is obj_item_space_crawl)));
        Assert.True(r.In(() => HAS_TRAIT(Dm.each<obj_item_space_crawl>(bob.held_items).First(), TRAIT_NODROP)));
        Assert.Same(r.In(() => locate(10, 6, 1)), r.In(() => crowbar.loc));
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_temp_visual_space_explosion>(locate(10, 6, 1))));
        Assert.True(feed.Any("sinks into"));
        // a phased heretic is not charged for the way in
        Assert.Equal(2f, r.In(() => knowledge.charges));

        // the second cast brings him back up: the hands and the traits go, and the way out costs a charge
        r.Step(2 * Second);
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(4);
        Assert.False(r.In(() => is_jaunting(bob)));
        Assert.Same(r.In(() => locate(10, 6, 1)), r.In(() => bob.loc));
        Assert.Equal(0, r.In(() => Dm.each<obj_item>(bob.held_items).Count(i => i is obj_item_space_crawl)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_NOBREATH) || HAS_TRAIT(bob, TRAIT_MAGICALLY_PHASED)));
        Assert.True(feed.Any("rises out of"));
        Assert.Equal(1f, r.In(() => knowledge.charges));

        // a bluespace crystal crushed beside a rune gives a charge back; away from a rune it gives nothing
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 4, 1))));
        var crystal = r.In(() => Dm.@new<obj_item_stack_ore_bluespace_crystal>(bob.loc));
        r.In(() => Waiting.NoSleep(crystal.attack_self(bob)));
        r.Step(2);
        Assert.Equal(1f, r.In(() => knowledge.charges));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 4, 1))));
        Place<obj_effect_heretic_rune_big>(r, 5, 4);
        var second = r.In(() => Dm.@new<obj_item_stack_ore_bluespace_crystal>(bob.loc));
        r.In(() => Waiting.NoSleep(second.attack_self(bob)));
        r.Step(2);
        Assert.Equal(2f, r.In(() => knowledge.charges));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cleaver_and_the_rifle_rituals_want_blood_a_rifle_first_and_ballistic_casings()
    {
        var (r, feed, bob, _) = Room(19606);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var cleave = Learn<datum_heretic_knowledge_crimson_cleave>(r, heretic);

        // a clean butcher's knife is not enough
        Place<obj_item_knife_butcher>(r, 6, 4);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, cleave, 6, 4)));
        Assert.True(feed.Any("You are missing blood in order to complete the ritual"));
        Assert.Null(r.In(() => Dm.locate<obj_item_knife_butcher_heretic>(locate(6, 4, 1))));
        // with a pool of blood the knife and the blood are spent for the Crimson Cleaver
        var pool = Place<obj_effect_decal_cleanable_blood>(r, 6, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, cleave, 6, 4)));
        Assert.True(r.In(() => QDELETED(pool)));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_knife_butcher_heretic>(locate(6, 4, 1))));
        Assert.Null(r.In(() => Dm.each<obj_item_knife_butcher>(locate(6, 4, 1).contents).FirstOrDefault(k => k is not obj_item_knife_butcher_heretic)));
        Clear(r, 6, 4);
        // a bloodied knife is a two for one
        var knife = Place<obj_item_knife_butcher>(r, 6, 4);
        r.In(() => Waiting.NoSleep(knife.add_blood_DNA(Dm.list(Dm.kv("Test DNA", get_blood_type(typeof(datum_blood_type_human_o_minus)))))));
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, cleave, 6, 4)));
        Assert.True(r.In(() => QDELETED(knife)));
        // the rune's examine lists the blood among the cleaver's requirements
        Assert.Contains("some blood", r.In(() => Dm.str(cleave.get_extra_requirements())));
        Clear(r, 6, 4);

        // the ammunition needs the rifle first
        DmTask<object> ammo_check = default;
        r.In(() => { ammo_check = Dm.@new<datum_heretic_knowledge_rifle_ammo>().pre_research(bob, heretic); Waiting.Detach(ammo_check); });
        r.Step(2);
        Assert.Contains("AlertModal", r.In(() => Dm.each_cast<datum_tgui>(bob.tgui_open_uis).Select(u => Dm.str(u.@interface)).ToList()));
        Assert.Contains(Take(bob), o => o.Json != null && o.Json.Contains("You must research the Lionhunter", StringComparison.Ordinal));
        var rifle = Learn<datum_heretic_knowledge_rifle>(r, heretic);
        Place<obj_item_stack_sheet_mineral_wood>(r, 8, 4);
        Place<obj_item_stack_sheet_animalhide_bear>(r, 8, 4);
        Place<obj_item_camera>(r, 8, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, rifle, 8, 4)));
        var gun = r.In(() => Dm.locate<obj_item_gun_ballistic_rifle_lionhunter>(locate(8, 4, 1)));
        Assert.NotNull(gun);
        Assert.NotNull(r.In(() => gun.GetComponent(typeof(datum_component_scope))));
        Assert.Equal(TRUE, Dm.num(r.In(() => Waiting.NoSleep(Dm.@new<datum_heretic_knowledge_rifle_ammo>().pre_research(bob, heretic)))));
        var ammo = Learn<datum_heretic_knowledge_rifle_ammo>(r, heretic);
        // laser casings do not count: two ballistic casings and a laser one are not three
        Place<obj_item_ammo_casing_c9mm>(r, 10, 4);
        Place<obj_item_ammo_casing_c9mm>(r, 10, 4);
        Place<obj_item_ammo_casing_energy_laser>(r, 10, 4);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, ammo, 10, 4)));
        Place<obj_item_ammo_casing_shotgun_buckshot>(r, 10, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, ammo, 10, 4)));
        var clip = r.In(() => Dm.locate<obj_item_ammo_box_speedloader_strilka310_lionhunter>(locate(10, 4, 1)));
        Assert.NotNull(clip);
        Assert.Equal(3, r.In(() => (int)Dm.length(clip.stored_ammo)));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_ammo_casing_energy_laser>(locate(10, 4, 1))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cleaver_steals_life_cleaves_beside_its_victim_and_drives_a_heathen_who_holds_it_to_forced_combat()
    {
        var (r, feed, bob, alice) = Room(19607);
        MakeHeretic(r, bob);
        var carl = r.Join(5, 5, "Carl");
        r.Step(Second);
        var cleaver = r.In(() => Dm.@new<obj_item_knife_butcher_heretic>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(cleaver)));
        Assert.NotNull(r.In(() => cleaver.get_filter("lifesteal_filter")));
        // it comes back to a heretic's hand when thrown
        Assert.True(r.In(() => Dm.truthy((cleaver.GetComponent(typeof(datum_component_boomerang)) as datum_component_boomerang).thrower_easy_catch_enabled)));
        Assert.False(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_crimson_cleaver_curse)))));

        // a wounded heretic strikes: he heals, the victim's blood flows to him, and the swing cleaves the crewman beside her
        r.In(() => Waiting.NoSleep(bob.apply_damage(30, BRUTE, BODY_ZONE_CHEST)));
        float bob_brute = r.In(() => Dm.num(bob.get_brute_loss()));
        float alice_blood = r.In(() => Dm.num(alice.blood_volume));
        r.In(() => Waiting.NoSleep(cleaver.melee_attack_chain(bob, alice)));
        r.Step(2);
        Assert.True(r.In(() => Dm.num(bob.get_brute_loss())) < bob_brute);
        Assert.True(r.In(() => Dm.num(alice.blood_volume)) < alice_blood);
        Assert.True(r.In(() => Dm.num(alice.get_brute_loss())) > 0);
        Assert.True(r.In(() => Dm.num(carl.get_brute_loss())) > 0);
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_temp_visual_cleave>(locate(5, 4, 1))));
        Assert.True(feed.Any("You feel your life force drain away..."));
        Assert.True(r.In(() => cleaver.lifesteal_cd > world.time));

        // a heathen who takes it up is cursed, and the curse grows with the time the cleaver sits in her hand
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(cleaver)));
        r.In(() => Waiting.NoSleep(alice.put_in_active_hand(cleaver)));
        r.Step(2);
        var curse = r.In(() => alice.has_status_effect(typeof(datum_status_effect_crimson_cleaver_curse)) as datum_status_effect_crimson_cleaver_curse);
        Assert.NotNull(curse);
        Assert.False(r.In(() => Dm.truthy((cleaver.GetComponent(typeof(datum_component_boomerang)) as datum_component_boomerang).thrower_easy_catch_enabled)));
        r.Step(12 * Second);
        Assert.Equal(1f, r.In(() => curse.curse_level));
        Assert.True(feed.Any("It feels unnaturally well balanced"));
        Assert.NotNull(r.In(() => alice.mob_mood.mood_events[curse.id]));
        r.Step(52 * Second);
        Assert.Equal(3f, r.In(() => curse.curse_level));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_NOGUNS) && HAS_TRAIT(alice, TRAIT_VORACIOUS) && HAS_TRAIT(alice, TRAIT_UNNATURAL_RED_GLOWY_EYES)));
        Assert.Equal(BLOODCULT_EYE, r.In(() => Dm.str(alice.get_left_eye_color())));
        Assert.NotNull(r.In(() => curse.particle_effect));
        // dropping it now pains her
        r.In(() => Waiting.NoSleep(alice.dropItemToGround(cleaver)));
        r.Step(2);
        Assert.True(feed.Any("No! The cleaver! How will I satiate myself now?!"));
        Assert.IsType<datum_mood_event_crimson_curse_separated_medium>(r.In(() => alice.mob_mood.mood_events[curse.id + "_lost"]));
        r.In(() => Waiting.NoSleep(alice.put_in_active_hand(cleaver)));
        r.Step(2);
        Assert.True(feed.Any("The cleaver is back! Time to get to work!"));
        Assert.True(r.In(() => HAS_TRAIT(cleaver, TRAIT_NODROP)));
        r.Step(70 * Second);
        Assert.Equal(4f, r.In(() => curse.curse_level));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_forced_combat)))));
        Assert.True(feed.Any("Swing it. Swing it now."));

        // a full heal lifts the curse and all it gave
        r.In(() => Waiting.NoSleep(alice.fully_heal(HEAL_ALL)));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_crimson_cleaver_curse)))));
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_forced_combat)))));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_NOGUNS) || HAS_TRAIT(cleaver, TRAIT_NODROP)));
        Assert.Null(r.In(() => alice.mob_mood.mood_events[curse.id]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_lionhunter_aims_at_a_distant_crewman_and_carries_the_heretic_to_him_inside_the_shot()
    {
        var (r, feed, bob, alice) = Room(19608);
        MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(3, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(12, 4, 1))));
        var gun = r.In(() => Dm.@new<obj_item_gun_ballistic_rifle_lionhunter>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(gun)));
        r.Step(2);
        Assert.IsType<obj_item_ammo_casing_strilka310_lionhunter>(r.In(() => gun.chambered));
        var casing = r.In(() => (obj_item_ammo_casing_strilka310_lionhunter)gun.chambered);

        // nine tiles away: he takes aim for 1.8 seconds before the shot leaves
        r.In(() => Waiting.Detach(gun.try_fire_gun(alice, bob, "")));
        r.Step(2);
        Assert.True(feed.Any("balloon: taking aim..."));
        Assert.True(r.In(() => Dm.truthy(casing.currently_aiming)));
        Assert.Equal(0f, r.In(() => Dm.num(alice.get_brute_loss())));
        // the sniper_zoom reticle on her is in his client's images (animate gives it its full alpha at once; the client shows the fade)
        image Reticle() => r.In(() => Dm.each<image>(bob.client.images).FirstOrDefault(i => i.icon_state == "sniper_zoom"));
        Assert.NotNull(Reticle());
        Assert.Same(alice, r.In(() => Reticle().loc));
        Assert.Equal(255f, r.In(() => Reticle().alpha));
        r.Step(3 * Second);
        Assert.Null(Reticle());
        Assert.False(r.In(() => Dm.truthy(casing.currently_aiming)));
        Assert.True(r.In(() => Dm.num(alice.get_brute_loss())) > 0);
        // the heretic rode the bullet to his victim
        Assert.True(r.In(() => Dm.num(get_dist(bob, alice))) <= 1);
        Assert.True(r.In(() => isturf(bob.loc)));
        r.AssertNoRuntimes();
    }
}
