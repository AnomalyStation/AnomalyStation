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
/// The heretic's sacrifice (heretic/knowledge/sacrifice_knowledge): the Heartbeat of the Mansus starting knowledge, a sacrifice on the
/// transmutation rune that sends a target in critical condition to the shadow realm (the landmark on a second, non-station level), its
/// cursed organs, the unholy determination, the helgrasp and the return to the station alive or dead, the curse on a sacrificed
/// crewman who fights the heretic back, the reroll ritual, and the corrupt organs.
/// </summary>
public class HereticSacrificeTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed, levels: 2);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE }));
        r.In(() =>
        {
            for (int x = 2; x <= 11; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            // the second level is the realm's own area, so a return to a random station turf never lands there
            var realm = (area)Dm.@new(typeof(area_centcom_heretic_sacrifice));
            for (int x = 3; x <= 7; x++)
                for (int y = 3; y <= 6; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            foreach (turf t in Dm.each<turf>(block(1, 1, 2, 13, 9, 2)))
                t.change_area((area)t.loc, realm);
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type);
            // the shadow realm is a lazy template the harness does not load: the landmark stands in for it on the second level
            datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE;
            Dm.@new<obj_effect_landmark_heretic>(locate(5, 5, 2));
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

    private static datum_heretic_knowledge_hunt_and_sacrifice Sacrifice(AudioRoom r, datum_antagonist_heretic heretic)
        => r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_hunt_and_sacrifice)) as datum_heretic_knowledge_hunt_and_sacrifice);

    /// Bob sacrifices Alice, beaten into critical condition, on a rune under her; returns the knowledge.
    private static datum_heretic_knowledge_hunt_and_sacrifice Sacrifices(AudioRoom r, datum_antagonist_heretic heretic, mob_living_carbon_human bob, mob_living_carbon_human alice)
    {
        r.In(() => heretic.add_sacrifice_target(alice));
        r.In(() => Waiting.NoSleep(alice.apply_damage(120, BRUTE)));
        r.Step(2);
        Assert.True(r.In(() => Dm.num(alice.stat) >= SOFT_CRIT && !Dm.eq(alice.stat, DEAD)));
        var rune = Place<obj_effect_heretic_rune_big>(r, 5, 4);
        var knowledge = Sacrifice(r, heretic);
        Assert.Equal(TRUE, r.In(() => Dm.num(Waiting.NoSleep(rune.do_ritual(bob, knowledge)))));
        r.Step(2);
        return knowledge;
    }

    [Fact]
    public void TheSacrificeTypesAreLive()
    {
        foreach (Type type in new[]
        {
            typeof(datum_heretic_knowledge_hunt_and_sacrifice), typeof(datum_heretic_knowledge_reroll_targets), typeof(datum_status_effect_unholy_determination),
            typeof(datum_status_effect_heretic_curse), typeof(obj_effect_landmark_heretic), typeof(area_centcom_heretic_sacrifice),
            typeof(obj_item_organ_appendix_corrupt), typeof(obj_item_organ_eyes_corrupt), typeof(obj_item_organ_heart_corrupt),
            typeof(obj_item_organ_liver_corrupt), typeof(obj_item_organ_lungs_corrupt), typeof(obj_item_organ_stomach_corrupt),
            typeof(obj_item_organ_tongue_corrupt), typeof(datum_element_corrupted_organ), typeof(obj_effect_temp_visual_curse_blast),
            typeof(obj_effect_decal_cleanable_vomit_nebula), typeof(obj_effect_decal_cleanable_vomit_nebula_worms),
        })
            Assert.False(type.IsDefined(typeof(DmInertAttribute), inherit: false), $"{type.Name} is live");
    }

    [Fact]
    public void TheHeartbeatOfTheMansusIsAStartingKnowledgeAndItsRitualPicksTargets()
    {
        var (r, feed, bob, _) = Room(19550);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Sacrifice(r, heretic);
        Assert.NotNull(knowledge);
        Assert.Same(bob.mind, r.In(() => knowledge.heretic_mind));
        Assert.Contains(knowledge, r.In(() => Dm.each<datum_heretic_knowledge>(heretic.get_rituals()).ToList()));

        // no targets yet: invoking the rune with nobody on it looks for some (Alice is no crewman of the manifest, so none is found)
        var rune = Place<obj_effect_heretic_rune_big>(r, 6, 5);
        Assert.Equal(0, r.In(() => LAZYLEN(heretic.sac_targets)));
        r.In(() => Waiting.NoSleep(rune.do_ritual(bob, knowledge)));
        r.Step(2);
        Assert.True(feed.Any("No sacrifice targets could be found!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ASacrificeSendsTheTargetToTheShadowRealmCursedAndDetermined()
    {
        var (r, feed, bob, alice) = Room(19551);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        float points = r.In(() => heretic.knowledge_points);
        Sacrifices(r, heretic, bob, alice);

        // two points for an ordinary crewman, the sacrifice counted, the target taken off every list
        Assert.Equal(points + 2, r.In(() => heretic.knowledge_points));
        Assert.Equal(1f, r.In(() => heretic.total_sacrifices));
        Assert.Equal(0, r.In(() => LAZYLEN(heretic.sac_targets)));
        Assert.True(r.In(() => Dm.@in(alice.mind, datum_heretic_knowledge_hunt_and_sacrifice.target_blacklist)));
        Assert.True(feed.Any("Your patrons accept your offer."));
        // dark tendrils: cult cuffs, unconscious, revived, cursed (the room is dark, so the heretic two tiles off does not see her shudder)
        Assert.IsType<obj_item_restraints_handcuffs_cult>(r.In(() => alice.handcuffed));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_heretic_curse)))));

        // halfway through the slumber the target is in the realm, with two to four corrupt organs
        r.Step(6 * Second);
        Assert.Equal(new[] { 5f, 5f, 2f }, r.In(() => { var t = (turf)get_turf(alice); return new[] { Dm.num(t.x), Dm.num(t.y), (float)t.z }; }));
        int corrupt = r.In(() => Dm.each<obj_item_organ>(alice.organs).Count(o => o.GetType().Name.EndsWith("_corrupt")));
        Assert.InRange(corrupt, 2, 4);
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_unholy_determination)))));
        Assert.True(feed.Any("Unnatural forces begin to claw at your every being"));

        // she wakes to the grasping hands: the helgrasp and the necropolis curse, and a frightened mood
        r.Step(7 * Second);
        Assert.True(r.In(() => Dm.truthy(alice.has_reagent(typeof(datum_reagent_inverse_helgrasp_heretic)))));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_necropolis_curse)))));
        Assert.True(feed.Any("The grasp of the Mansus reveal themselves to you!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ASurvivorIsReturnedToTheStationAndTheHereticToldWhere()
    {
        var (r, feed, bob, alice) = Room(19552);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Sacrifices(r, heretic, bob, alice);
        r.Step(13 * Second);
        Assert.Equal(2f, r.In(() => (float)((turf)get_turf(alice)).z));
        // she holds out: the hands stop after a minute, and two and a half minutes after waking she is sent back
        r.In(() => { Waiting.NoSleep(alice.fully_heal(HEAL_ALL)); alice.remove_status_effect(typeof(datum_status_effect_necropolis_curse)); });
        r.Step(150 * Second);
        Assert.Equal(1f, r.In(() => (float)((turf)get_turf(alice)).z));
        Assert.Null(r.In(() => alice.handcuffed));
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_unholy_determination)))));
        Assert.True(feed.Any("The worst is behind you..."));
        Assert.True(feed.Any("You have been returned to the station in one piece."));
        Assert.True(feed.Any("alive, but with a shattered mind."));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ATargetWhoDiesInTheRealmComesBackDeadUnderARedRift()
    {
        var (r, feed, bob, alice) = Room(19553);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Sacrifices(r, heretic, bob, alice);
        r.Step(13 * Second);
        r.In(() => Waiting.NoSleep(alice.death()));
        r.Step(2);
        Assert.Equal(1f, r.In(() => (float)((turf)get_turf(alice)).z));
        var rift = r.In(() => Dm.locate_type(typeof(obj_effect_visible_heretic_influence), get_turf(alice)) as obj_effect_visible_heretic_influence);
        Assert.NotNull(rift);
        Assert.Equal(COLOR_DARK_RED, r.In(() => Dm.str(rift.color)));
        Assert.True(feed.Any("You failed to resist the horrors of the Mansus!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACursedVictimWhoStrikesTheHereticLosesAnOrgan()
    {
        var (r, _, bob, alice) = Room(19554);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_heretic_curse), bob)));
        int before = r.In(() => Dm.each<obj_item_organ>(alice.organs).Count());
        r.In(() => bob.SEND_SIGNAL(COMSIG_ATOM_WAS_ATTACKED, Dm.list(bob, alice, 0)));
        r.Step(2);
        Assert.Equal(before - 1, r.In(() => Dm.each<obj_item_organ>(alice.organs).Count()));
        // the next blow within ten seconds costs nothing more
        r.In(() => bob.SEND_SIGNAL(COMSIG_ATOM_WAS_ATTACKED, Dm.list(bob, alice, 0)));
        r.Step(2);
        Assert.Equal(before - 1, r.In(() => Dm.each<obj_item_organ>(alice.organs).Count()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheRerollRitualNeedsALivingHeartAndClearsTheTargets()
    {
        var (r, feed, bob, alice) = Room(19555);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => heretic.add_sacrifice_target(alice));
        var reroll = r.In(() => Dm.@new<datum_heretic_knowledge_reroll_targets>());
        Assert.Equal(TRUE, r.In(() => Dm.num(Waiting.NoSleep(reroll.recipe_snowflake_check(bob, Dm.list(), Dm.list(), (turf)get_turf(bob))))));
        r.In(() => Waiting.NoSleep(reroll.on_finished_recipe(bob, Dm.list(), (turf)get_turf(bob))));
        Assert.Equal(0, r.In(() => LAZYLEN(heretic.sac_targets)));

        // without the living heart the ritual fails at once
        var heart = r.In(() => bob.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ);
        r.In(() => qdel(heart.GetComponent(typeof(datum_component_living_heart))));
        Assert.Equal(FALSE, r.In(() => Dm.num(Waiting.NoSleep(reroll.recipe_snowflake_check(bob, Dm.list(), Dm.list(), (turf)get_turf(bob))))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCorruptHeartThrowsCurseHandsAndTheTongueSpeaksShadowtongue()
    {
        var (r, _, _, alice) = Room(19556);
        r.In(() =>
        {
            Waiting.NoSleep(Dm.@new<obj_item_organ_heart_corrupt>().Insert(alice));
            Waiting.NoSleep(Dm.@new<obj_item_organ_tongue_corrupt>().Insert(alice));
        });
        r.Step(2);
        var heart = r.In(() => alice.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ_heart_corrupt);
        Assert.NotNull(heart);
        // the purple rays of a corrupted organ
        Assert.NotNull(r.In(() => heart.get_filter("ray")));
        // a hand comes at once, then after six to forty-five seconds
        r.Step(Second);
        Assert.True(r.In(() => heart.hand_cooldown > world.time));

        // the tongue: a forced language for most of what is said
        r.World.Rng.Reseed(19556, 1);
        int shadow = 0;
        for (int i = 0; i < 20; i++)
        {
            var speech = r.In(() => Dm.list("hello", null, Dm.list(), TRUE, typeof(datum_language_common)));
            r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_SAY, Dm.list(alice, speech)));
            if (r.In(() => speech[SPEECH_LANGUAGE] as Type) == typeof(datum_language_shadowtongue))
                shadow++;
        }
        Assert.InRange(shadow, 1, 19);
        r.AssertNoRuntimes();
    }
}
