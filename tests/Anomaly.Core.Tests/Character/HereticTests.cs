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
/// The heretic's core (modules/antagonists/heretic): the antagonist with its starting knowledge (Break of Dawn's Mansus Grasp, the
/// Living Heart, the Feast of Owls), its influences and objectives, the info window's knowledge tree, the transmutation rune drawn with
/// a pen and the grasp and its rituals, the grasp's hit and charges, holy water's drain, the influences' refill, the living heart's
/// tracking, the codex cicatrix and the hallucination's fake ascension.
/// </summary>
public class HereticTests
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
            // the influences are placed on station turfs
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type);
            // the sacrifice's shadow realm is a lazy template the harness does not load (tg skips it under UNIT_TESTS too)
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

    private static datum_heretic_knowledge_spell_basic Grasp(AudioRoom r, datum_antagonist_heretic heretic)
        => r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_spell_basic)) as datum_heretic_knowledge_spell_basic);

    /// Casts the Mansus Grasp: the touch spell puts the grasp in the caster's active hand.
    private static obj_item_melee_touch_attack_mansus_fist CastGrasp(AudioRoom r, datum_antagonist_heretic heretic, mob_living_carbon_human who)
    {
        var spell = r.In(() => Grasp(r, heretic).created_action_ref);
        r.In(() => Waiting.Detach(spell.Trigger(who)));
        r.Step(2);
        var fist = r.In(() => who.get_active_held_item() as obj_item_melee_touch_attack_mansus_fist);
        Assert.NotNull(fist);
        return fist;
    }

    [Fact]
    public void TheHereticCoreTypesAreLive()
    {
        foreach (Type type in new[]
        {
            typeof(datum_antagonist_heretic), typeof(datum_heretic_knowledge_spell), typeof(datum_heretic_knowledge_spell_basic),
            typeof(datum_heretic_knowledge_limited_amount), typeof(datum_heretic_knowledge_limited_amount_starting),
            typeof(datum_heretic_knowledge_blade_upgrade), typeof(datum_heretic_knowledge_summon), typeof(datum_heretic_knowledge_knowledge_ritual),
            typeof(datum_heretic_knowledge_ultimate), typeof(datum_heretic_knowledge_living_heart), typeof(datum_heretic_knowledge_feast_of_owls),
            typeof(datum_reality_smash_tracker), typeof(datum_heretic_knowledge_tree_column), typeof(datum_component_living_heart),
            typeof(datum_action_cooldown_track_target), typeof(atom_movable_screen_navigate_arrow), typeof(obj_effect_heretic_rune),
            typeof(obj_effect_heretic_rune_big), typeof(obj_effect_temp_visual_drawing_heretic_rune), typeof(obj_effect_temp_visual_drawing_heretic_rune_fast),
            typeof(obj_effect_temp_visual_drawing_heretic_rune_fail), typeof(datum_action_cooldown_spell_touch_mansus_grasp),
            typeof(obj_item_melee_touch_attack_mansus_fist), typeof(obj_item_codex_cicatrix), typeof(datum_objective_minor_sacrifice),
            typeof(datum_objective_major_sacrifice), typeof(datum_objective_heretic_research), typeof(datum_objective_heretic_summon),
        })
            Assert.False(InertSeam.IsInertType(type), type.Name + " is inert");
    }

    [Fact]
    public void AHereticStartsWithItsStartingKnowledgeGraspLivingHeartAndInfluences()
    {
        var (r, _, bob, _) = Room(19530);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);

        // the four starting knowledges, researched in the start category
        var known = r.In(() => Dm.each<object>(heretic.researched_knowledge).Cast<Type>().ToHashSet());
        Assert.Equal(new HashSet<Type> { typeof(datum_heretic_knowledge_spell_basic), typeof(datum_heretic_knowledge_living_heart), typeof(datum_heretic_knowledge_feast_of_owls),
            typeof(datum_heretic_knowledge_hunt_and_sacrifice) }, known);
        Assert.Equal(new[] { HERETIC_KNOWLEDGE_START }, r.In(() => Dm.each<object>(heretic.researched_knowledge)
            .Select(k => Dm.str((heretic.researched_knowledge[k] as DmList)[HKT_CATEGORY])).Distinct().ToArray()));
        Assert.Equal(1f, r.In(() => heretic.knowledge_points));

        // Break of Dawn: the Mansus Grasp with its eight charges
        datum_heretic_knowledge_spell_basic grasp = Grasp(r, heretic);
        Assert.IsType<datum_action_cooldown_spell_touch_mansus_grasp>(r.In(() => grasp.created_action_ref));
        Assert.Same(bob, r.In(() => grasp.created_action_ref.owner));
        Assert.Equal(8f, r.In(() => grasp.charges));

        // the Living Heart: the heart awakened, the heartbeat action granted
        var heart = r.In(() => bob.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ);
        Assert.True(r.In(() => HAS_TRAIT(heart, TRAIT_LIVING_HEART)));
        Assert.Equal(HERETIC_HAS_LIVING_HEART, r.In(() => heretic.has_living_heart()));
        Assert.Same(bob, r.In(() => (heart.GetComponent(typeof(datum_component_living_heart)) as datum_component_living_heart).action.owner));

        // the innate effects, the influences' tracker, the path objective and the info window
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_MANSUS_TOUCHED)));
        Assert.True(r.In(() => HAS_TRAIT(bob.mind, TRAIT_SEE_BLESSED_TILES)));
        Assert.Contains(FACTION_HERETIC, r.In(() => Dm.each<object>(bob.faction).Select(Dm.str).ToList()));
        Assert.True(r.In(() => Dm.@in(bob.mind, GLOB.reality_smash_track.tracked_heretics)));
        Assert.Contains(r.In(() => Dm.each<datum_objective>(heretic.objectives).ToList()), o => o is datum_objective_pick_path);
        Assert.Contains(r.In(() => Take(bob)), o => o.Json != null && o.Json.Contains("AntagInfoHeretic"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheInfoWindowShowsTheStartingKnowledgeDoneAndOnlyTheAshVoidAndRustPathsOpen()
    {
        var (r, _, bob, _) = Room(19531);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var data = r.In(() => Waiting.NoSleep(heretic.ui_data(bob)) as DmList);

        Assert.Equal(1f, r.In(() => Dm.num(data["charges"])));
        Assert.Equal(3, r.In(() => (data["paths"] as DmList).len)); // DV1455: only the ported paths are offered
        var tiers = r.In(() => data["knowledge_tiers"] as DmList);
        var nodes = r.In(() => Dm.each<DmList>((tiers[1] as DmList)["nodes"] as DmList).ToList());
        Assert.Equal(4, nodes.Count);
        Assert.Contains(nodes, node => r.In(() => Dm.str(node["name"])) == "Heartbeat of the Mansus");
        Assert.All(nodes, node => Assert.Equal(TRUE, r.In(() => Dm.num(node["done"]))));
        Assert.Contains(nodes, node => r.In(() => Dm.str(node["name"])) == "Break of Dawn");
        var heartNode = nodes.Single(node => r.In(() => Dm.str(node["name"])) == "The Living Heart");
        Assert.Equal("living_heart", r.In(() => Dm.str((heartNode["icon_params"] as DmList)["state"])));
        Assert.Contains("tied to your heart", r.In(() => Dm.str(heartNode["desc"])));
        Assert.Equal(3, r.In(() => (heretic.get_researchable_knowledge() as DmList).len));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APenWithTheGraspInTheOtherHandDrawsTheTransmutationRune()
    {
        var (r, _, bob, _) = Room(19532);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        CastGrasp(r, heretic, bob);
        r.In(() => bob.swap_hand());
        var pen = Place<obj_item_pen>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(pen)))));

        turf spot = r.In(() => locate(4, 5, 1)); // beside the heretic: a pen works on an adjacent turf
        Click(r, bob, spot);
        Assert.True(r.In(() => Dm.truthy(heretic.drawing_rune)));
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_temp_visual_drawing_heretic_rune>(spot)));

        r.Step(21 * Second);
        var rune = r.In(() => Dm.locate<obj_effect_heretic_rune_big>(spot));
        Assert.NotNull(rune);
        Assert.False(r.In(() => Dm.truthy(heretic.drawing_rune)));
        Assert.Null(r.In(() => Dm.locate<obj_effect_temp_visual_drawing_heretic_rune>(spot)));
        Assert.Contains(r.In(() => Dm.str(GLOB.heretic_path_to_color[PATH_START])), r.In(() => Dm.str(rune.greyscale_colors)));
        Assert.True(r.In(() => HAS_TRAIT(rune, TRAIT_MOPABLE)));

        // a second rune too close to the first is refused
        Click(r, bob, r.In(() => locate(7, 5, 1)));
        Assert.False(r.In(() => Dm.truthy(heretic.drawing_rune)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheLivingHeartRitualReawakensAHeartAndConsumesItsComponents()
    {
        var (r, feed, bob, _) = Room(19533);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var heart = r.In(() => bob.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ);
        r.In(() => qdel(heart.GetComponent(typeof(datum_component_living_heart))));
        Assert.Equal(HERETIC_NO_LIVING_HEART, r.In(() => heretic.has_living_heart()));

        var rune = Place<obj_effect_heretic_rune_big>(r, 5, 5);
        var poppy = Place<obj_item_food_grown_flower_poppy>(r, 5, 5);
        var blood = Place<obj_effect_decal_cleanable_blood>(r, 6, 5);
        var knowledge = r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_living_heart)) as datum_heretic_knowledge_living_heart);
        Assert.Contains(knowledge, r.In(() => Dm.each<datum_heretic_knowledge>(heretic.get_rituals()).ToList()));

        Assert.Equal(TRUE, r.In(() => Dm.num(Waiting.NoSleep(rune.do_ritual(bob, knowledge)))));
        r.Step(2);
        Assert.Equal(HERETIC_HAS_LIVING_HEART, r.In(() => heretic.has_living_heart()));
        Assert.True(r.In(() => QDELETED(poppy) && QDELETED(blood)));
        Assert.False(r.In(() => QDELETED(heart)));
        Assert.True(feed.Any("begin pulse faster and faster"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARitualMissingItsComponentsSaysWhatIsMissing()
    {
        var (r, feed, bob, _) = Room(19534);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var heart = r.In(() => bob.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ);
        r.In(() => qdel(heart.GetComponent(typeof(datum_component_living_heart))));
        var rune = Place<obj_effect_heretic_rune_big>(r, 5, 5);
        var knowledge = r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_living_heart)) as datum_heretic_knowledge_living_heart);

        Assert.Equal(FALSE, r.In(() => Dm.num(Waiting.NoSleep(rune.do_ritual(bob, knowledge)))));
        Assert.True(feed.Any("You are missing"));
        Assert.Equal(HERETIC_NO_LIVING_HEART, r.In(() => heretic.has_living_heart()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheMansusGraspKnocksDownAndTiresItsVictimAndSpendsACharge()
    {
        var (r, _, bob, alice) = Room(19535);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        CastGrasp(r, heretic, bob);
        Click(r, bob, alice);

        Assert.True(r.In(() => alice.has_status_effect(typeof(datum_status_effect_incapacitating_knockdown)) != null));
        Assert.True(r.In(() => alice.has_status_effect(typeof(datum_status_effect_speech_slurring_heretic)) != null));
        Assert.InRange(r.In(() => alice.staminaloss), 70f, 80f);
        Assert.Equal(10f, r.In(() => Dm.num(alice.get_brute_loss())));
        Assert.Equal(7f, r.In(() => Grasp(r, heretic).charges));
        Assert.Null(r.In(() => bob.get_active_held_item()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void HolyWaterDrainsTheHereticsSpellCharges()
    {
        var (r, feed, bob, _) = Room(19536);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep((bob.reagents as datum_reagents).add_reagent(typeof(datum_reagent_water_holywater), 10)));
        r.Step(4 * Second);

        Assert.InRange(r.In(() => Grasp(r, heretic).charges), 0f, 7f);
        Assert.True(feed.Any("Your intricate rituals are distrupted by the holy water scouring your body!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void DrainingAnInfluenceGivesAPointAndRefillsTheGrasp()
    {
        var (r, _, bob, _) = Room(19537);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(Grasp(r, heretic).remove_charges(5)));
        Assert.Equal(3f, r.In(() => Grasp(r, heretic).charges));

        var influence = Place<obj_effect_heretic_influence>(r, 5, 5);
        r.In(() => Waiting.Detach(influence.drain_influence(bob, 1)));
        r.Step(HERETIC_RIFT_DEFAULT_DRAIN_SPEED_TICKS());

        Assert.Equal(2f, r.In(() => heretic.knowledge_points));
        Assert.Equal(8f, r.In(() => Grasp(r, heretic).charges));
        Assert.NotNull(r.In(() => Dm.locate<obj_effect_visible_heretic_influence>(locate(5, 5, 1))));
        r.AssertNoRuntimes();
    }

    private static int HERETIC_RIFT_DEFAULT_DRAIN_SPEED_TICKS() => (int)(HERETIC_RIFT_DEFAULT_DRAIN_SPEED / 10 * Second) + 2 * Second;

    [Fact]
    public void TheLivingHeartPointsAtASacrificeTargetWithItsArrow()
    {
        var (r, _, bob, alice) = Room(19538);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var heart = r.In(() => bob.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ);
        var action = r.In(() => (heart.GetComponent(typeof(datum_component_living_heart)) as datum_component_living_heart).action);

        r.In(() => heretic.add_sacrifice_target(alice));
        Assert.True(r.In(() => Dm.@in(alice, heretic.sac_targets)));
        string message = r.In(() => Dm.str(Waiting.NoSleep(action.get_balloon_message(alice))));
        Assert.Equal("very near, east!", message);
        var arrow = r.In(() => Dm.each<atom_movable_screen_navigate_arrow>(bob.hud_used.screen_objects).FirstOrDefault()
            ?? Dm.each<atom_movable_screen_navigate_arrow>(bob.client.screen).FirstOrDefault());
        Assert.NotNull(arrow);
        Assert.Equal(COLOR_GREEN, r.In(() => Dm.str(arrow.color)));

        // the arrow fades and goes in two seconds
        r.Step(3 * Second);
        Assert.True(r.In(() => QDELETED(arrow)));

        // a deleted target leaves the list
        r.In(() => Assert.Equal(TRUE, Dm.num(heretic.remove_sacrifice_target(alice))));
        Assert.Equal(0, r.In(() => LAZYLEN(heretic.sac_targets)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCodexOpensRechargesTheGraspAndClosesAgain()
    {
        var (r, _, bob, _) = Room(19539);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(Grasp(r, heretic).remove_charges(8)));
        var codex = Place<obj_item_codex_cicatrix>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(codex)))));

        r.In(() => Waiting.NoSleep(codex.attack_self(bob)));
        Assert.Equal("book_open", r.In(() => Dm.str(codex.icon_state)));
        Assert.Equal((float)WEIGHT_CLASS_NORMAL, r.In(() => codex.w_class));
        Assert.Equal(4f, r.In(() => Grasp(r, heretic).charges));

        r.Step(31 * Second);
        Assert.Equal("book", r.In(() => Dm.str(codex.icon_state)));
        Assert.Equal((float)WEIGHT_CLASS_SMALL, r.In(() => codex.w_class));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheFakeAscensionHallucinationAnnouncesToTheHallucinatorAlone()
    {
        var (r, feed, bob, alice) = Room(19540);
        bool To(object target, mob who) => target == who || target == r.In(() => who.client);
        // tg's fake heretic is a manifest crewman out of security, at least 8 tiles from the hallucinator
        r.In(() =>
        {
            bob.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            GLOB.manifest.inject(bob);
            Waiting.NoSleep(bob.forceMove(locate(11, 4, 1)));
            Waiting.NoSleep(alice.forceMove(locate(2, 4, 1)));
        });
        r.Step(2);
        // the fake ascension names him, garbled symbols around it, to the hallucinator alone
        string[] names = { r.In(() => Dm.str(bob.real_name)) };
        int bobBefore = feed.Chat.Count(c => To(c.Target, bob));
        r.In(() => Waiting.NoSleep(alice.cause_hallucination(typeof(datum_hallucination_station_message_heretic), "test")));
        r.Step(2);
        Assert.Contains(feed.Chat, c => To(c.Target, alice) && names.Any(n => c.Html.Contains(n)) && c.Html.Contains("pink"));
        Assert.Equal(bobBefore, feed.Chat.Count(c => To(c.Target, bob)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void GeneratedHereticTextIsGarbledSymbols()
    {
        var r = new AudioRoom(5, 5, seed: 19541);
        string text = r.In(() => Dm.str(generate_heretic_text()));
        Assert.Equal(25, text.Length);
        Assert.All(text, ch => Assert.Contains(ch, "!$^@&#*()?"));
        Assert.Equal(7, r.In(() => Dm.str(generate_heretic_text(7))).Length);
    }
}
