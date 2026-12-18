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
/// The heretic's tier two side knowledge (heretic/knowledge/side_knowledge/tier_two.dm) and what it makes: the Codex Morbus and the
/// curses it casts on a rune (heretic_curses.dm), the eldritch paintings with their effects (items/eldritch_painting.dm and
/// status_effects/debuffs.dm), Wave of Desperation and Unwrap Minds.
/// </summary>
public class HereticCurseTests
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
        r.In(() =>
        {
            Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant)));
            Waiting.NoSleep(alice.equipOutfit(typeof(datum_outfit_job_assistant)));
            // the crew manifest's locked records are tg's crew (get_crewmember_minds): the curses' victims come from it
            bob.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            alice.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            GLOB.manifest.inject(bob);
            GLOB.manifest.inject(alice);
        });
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

    private static void Answer(AudioRoom r, mob who, string iface, object entry)
    {
        r.Step(2);
        var open = r.In(() => Dm.each_cast<datum_tgui>(who.tgui_open_uis).Select(u => Dm.str(u.@interface)).ToList());
        Assert.True(open.Contains(iface), "no " + iface + " open; open: " + string.Join(", ", open));
        string window = r.In(() => Dm.str(Dm.each_cast<datum_tgui>(who.tgui_open_uis).Last(u => Dm.str(u.@interface) == iface).window.id));
        r.Command(() => ClientSeam.TguiMessage(who.client, window, "act/submit", Dm.list(Dm.kv("entry", entry))));
        r.Step(4);
    }

    /// <summary>The heretic holds the Codex Morbus with a catalyst Alice touched in the other hand and right clicks a big rune.</summary>
    private static obj_item_codex_cicatrix_morbus CastFromTheCodex(AudioRoom r, mob_living_carbon_human bob, mob_living_carbon_human alice, string curse,
        obj_item_codex_cicatrix_morbus codex = null)
    {
        var rune = Place<obj_effect_heretic_rune_big>(r, 5, 6);
        codex ??= Place<obj_item_codex_cicatrix_morbus>(r, 4, 4);
        var catalyst = Place<obj_item_pen>(r, 4, 4);
        r.In(() =>
        {
            catalyst.add_fingerprint(alice);
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_inactive_hand(catalyst))));
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(codex))));
            Waiting.NoSleep(bob.forceMove(locate(5, 5, 1)));
        });
        r.In(() => Waiting.Detach(codex.interact_with_atom_secondary(rune, bob)));
        Answer(r, bob, "ListInputWindow", curse);
        Answer(r, bob, "ListInputWindow", r.In(() => alice.real_name));
        return codex;
    }

    [Fact]
    public void TheTierTwoKnowledgesCursesAndPaintingsAreLive()
    {
        foreach (Type type in new[]
        {
            typeof(datum_heretic_knowledge_codex_morbus), typeof(datum_heretic_knowledge_painting), typeof(datum_heretic_knowledge_hypnosis_ritual),
            typeof(obj_item_codex_cicatrix_morbus), typeof(datum_heretic_knowledge_curse_paralysis), typeof(datum_heretic_knowledge_curse_corrosion),
            typeof(datum_heretic_knowledge_curse_transmutation), typeof(datum_heretic_knowledge_curse_indulgence), typeof(datum_status_effect_race_swap),
            typeof(datum_status_effect_corrosion_curse), typeof(datum_status_effect_eldritch_painting_weeping), typeof(datum_status_effect_eldritch_painting_desire_permanent),
            typeof(datum_status_effect_eldritch_painting_beauty), typeof(datum_status_effect_eldritch_painting_rusting), typeof(obj_structure_sign_painting_eldritch_weeping),
            typeof(obj_structure_sign_painting_eldritch_desire), typeof(obj_structure_sign_painting_eldritch_vines), typeof(obj_structure_sign_painting_eldritch_beauty),
            typeof(obj_structure_sign_painting_eldritch_rust), typeof(datum_action_cooldown_spell_aoe_wave_of_desperation), typeof(datum_status_effect_heretic_lastresort),
        })
            Assert.False(InertSeam.IsInertType(type), type.Name + " is inert");
    }

    [Fact]
    public void TheCodexMorbusCursesTheOwnerOfThePrintsWithParalysisForFiveMinutes()
    {
        var (r, feed, bob, alice) = Room(19583);
        MakeHeretic(r, bob);
        CastFromTheCodex(r, bob, alice, "Curse of Paralysis");
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_PARALYSIS_L_LEG) && HAS_TRAIT(alice, TRAIT_PARALYSIS_R_LEG)));
        Assert.True(r.In(() => alice.get_filter("Curse of Paralysis") != null));
        Assert.True(feed.Any("You suddenly lose feeling in your legs!"));
        Assert.True(feed.Any("You cast a Curse of Paralysis upon " + r.In(() => alice.real_name) + "."));
        // the cast scrubs the catalyst's prints
        Assert.Null(r.In(() => GET_ATOM_FINGERPRINTS(bob.get_inactive_held_item() as atom)));
        r.Step(301 * Second);
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_PARALYSIS_L_LEG)));
        Assert.True(r.In(() => alice.get_filter("Curse of Paralysis") == null));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACodexCastWithAnEmptyOffhandSaysNoCatalystAndTheRuneTakesTheHitQuietly()
    {
        var (r, feed, bob, _) = Room(19590);
        MakeHeretic(r, bob);
        var rune = Place<obj_effect_heretic_rune_big>(r, 5, 6);
        var codex = Place<obj_item_codex_cicatrix_morbus>(r, 4, 4);
        r.In(() =>
        {
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(codex))));
            Waiting.NoSleep(bob.forceMove(locate(5, 5, 1)));
        });
        // the right click goes down the whole item chain: the codex's own use gives up, then the rune is hit with it
        r.In(() => Waiting.Detach(codex.melee_attack_chain(bob, rune, Dm.list(Dm.kv(RIGHT_CLICK, "1")))));
        Answer(r, bob, "ListInputWindow", "Curse of Paralysis");
        Assert.True(feed.Any("balloon: no catalyst!"));
        Assert.False(feed.Any("balloon: not ported yet"));
        Assert.False(r.In(() => QDELETED(rune)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheMorbusRitualMaimsTheBodyAndItsCurseOfTransmutationLastsUntilTheCodexIsDestroyed()
    {
        var (r, _, bob, alice) = Room(19584);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_codex_morbus>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 7, 4);
        var cicatrix = Place<obj_item_codex_cicatrix>(r, 7, 4);
        var body = Place<mob_living_carbon_human>(r, 7, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 7, 4)));
        Assert.True(r.In(() => QDELETED(cicatrix)));
        var made = r.In(() => Dm.locate<obj_item_codex_cicatrix_morbus>(locate(7, 4, 1)));
        Assert.NotNull(made);
        Assert.Contains(r.In(() => Dm.each<datum_wound>(body.all_wounds).ToList()), w => w.severity == WOUND_SEVERITY_CRITICAL);

        var codex = CastFromTheCodex(r, bob, alice, "Curse of Transmutation", made);
        // the window lists the species by their names stripped of the text macros (list.dm:116)
        r.Step(2);
        Answer(r, bob, "ListInputWindow", r.In(() => Dm.each_cast<datum_tgui>(bob.tgui_open_uis).Select(u => u.src_object).OfType<datum_tgui_list_input>()
            .SelectMany(l => Dm.each<object>(l.items)).Select(Dm.str).First(n => n.EndsWith("Lizardperson", StringComparison.Ordinal))));
        Assert.IsType<datum_species_lizard>(r.In(() => alice.dna.species));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_race_swap)))));
        Assert.Equal(1, r.In(() => length(codex.transmuted_victims)));
        r.In(() => Waiting.NoSleep(codex.atom_destruction(BRUTE)));
        r.Step(2);
        Assert.IsType<datum_species_human>(r.In(() => alice.dna.species));
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_race_swap)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCorrosionAndIndulgenceCursesSickenAndStarveTheVictim()
    {
        var (r, feed, _, alice) = Room(19585);
        r.In(() => Waiting.NoSleep(Dm.@new<datum_heretic_knowledge_curse_corrosion>().curse(alice)));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_corrosion_curse)))));
        Assert.True(feed.Any("Your body starts to break apart!"));
        float organs = r.In(() => (float)Dm.num(alice.get_organ_loss(ORGAN_SLOT_LIVER)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_HEART))
            + Dm.num(alice.get_organ_loss(ORGAN_SLOT_STOMACH)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_LUNGS)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_BRAIN)));
        r.Step(30 * Second);
        float after = r.In(() => (float)Dm.num(alice.get_organ_loss(ORGAN_SLOT_LIVER)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_HEART))
            + Dm.num(alice.get_organ_loss(ORGAN_SLOT_STOMACH)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_LUNGS)) + Dm.num(alice.get_organ_loss(ORGAN_SLOT_BRAIN)));
        Assert.True(after > organs, "the corrosion did no organ damage in 30 s");
        r.Step(151 * Second);
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_corrosion_curse)))));
        Assert.True(feed.Any("You start to feel better."));

        r.In(() => Waiting.NoSleep(Dm.@new<datum_heretic_knowledge_curse_indulgence>().curse(alice)));
        Assert.Equal((float)NUTRITION_LEVEL_STARVING, r.In(() => alice.nutrition));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_FLESH_DESIRE) && HAS_TRAIT(alice, TRAIT_VORACIOUS)));
        r.Step(10 * Second);
        Assert.True(r.In(() => alice.nutrition) < NUTRITION_LEVEL_STARVING);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void UnsealedArtsPaintsCursedPaintingsThatCurseHeathensInViewAndRewardTheHereticsExamine()
    {
        var (r, feed, bob, alice) = Room(19586);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(10, 6, 1))));
        var painting = Place<obj_structure_sign_painting_eldritch_weeping>(r, 7, 7);
        r.Step(2);
        // walking into its range: the heathen is cursed and screams, the heretic is not
        r.In(() => Waiting.NoSleep(alice.Move(locate(9, 6, 1), WEST)));
        r.In(() => Waiting.NoSleep(bob.Move(locate(5, 5, 1), NORTH)));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_eldritch_painting_weeping)))));
        Assert.False(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_eldritch_painting_weeping)))));
        Assert.True(feed.Any("Such beauty! Such sorrow!"));
        Assert.True(feed.Any("Your mind is overcome!"));
        r.Step(11 * Second);
        Assert.True(r.In(() => Dm.truthy(alice.mob_mood.mood_events["eldritch_weeping"])));
        // the examine pauses it for three minutes and swaps the mood
        r.In(() => Waiting.NoSleep(painting.examine(alice)));
        r.Step(Second);
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_ELDRITCH_PAINTING_EXAMINE)));
        Assert.True(feed.Any("Respite, for now...."));
        Assert.True(r.In(() => Dm.truthy(alice.mob_mood.mood_events["weeping_withdrawal"]) && !Dm.truthy(alice.mob_mood.mood_events["eldritch_weeping"])));
        r.In(() => Waiting.NoSleep(painting.wirecutter_act(alice, null)));
        Assert.True(r.In(() => QDELETED(painting)));
        Assert.True(r.In(() => Dm.truthy(alice.mob_mood.mood_events["ripped_eldritch_painting"])));

        // Unsealed Arts with a limb paints the Feast of Desire
        var knowledge = Learn<datum_heretic_knowledge_painting>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        var canvas = Place<obj_item_canvas>(r, 6, 4);
        var arm = Place<obj_item_bodypart_arm_left>(r, 6, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        // tg's rune copies the knowledge's requirements before the choice of painting changes them, so the first painting
        // takes the canvas alone and the limb stays
        Assert.True(r.In(() => QDELETED(canvas)));
        Assert.False(r.In(() => QDELETED(arm)));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_wallframe_painting_eldritch_desire>(locate(6, 4, 1))));
        // the heretic's examine of the hung painting drops an organ or a limb
        var feast = Place<obj_structure_sign_painting_eldritch_desire>(r, 4, 5);
        int before = r.In(() => Dm.each<obj_item>(locate(4, 5, 1)).Count(i => i is obj_item_organ || i is obj_item_bodypart));
        r.In(() => Waiting.NoSleep(feast.examine(bob)));
        r.Step(Second);
        Assert.Equal(before + 1, r.In(() => Dm.each<obj_item>(locate(4, 5, 1)).Count(i => i is obj_item_organ || i is obj_item_bodypart)));
        Assert.True(feed.Any("A piece of flesh crawls out of the painting"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WaveOfDesperationBreaksTheCuffsAndKnocksDownTheNeighbours()
    {
        var (r, feed, bob, alice) = Room(19588);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_opening_blast>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_aoe_wave_of_desperation);
        Assert.NotNull(spell);
        // free hands: the spell has no valid target
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(bob)))));
        var cuffs = r.In(() => Dm.@new<obj_item_restraints_handcuffs>(bob));
        r.In(() => Waiting.NoSleep(bob.set_handcuffed(cuffs)));
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(cuffs) && bob.handcuffed == null));
        Assert.True(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_heretic_lastresort))) && HAS_TRAIT(bob, TRAIT_IGNORESLOWDOWN)));
        Assert.True(r.In(() => alice.body_position == LYING_DOWN));
        Assert.True(feed.Any("You won't give up that easily!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void UnwrapMindsHypnotizesTheHeathenWithThePapersWords()
    {
        var (r, _, bob, alice) = Room(19589);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_hypnosis_ritual>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        Place<obj_item_scalpel>(r, 6, 4);
        Place<obj_item_shard>(r, 6, 4);
        var paper = Place<obj_item_paper>(r, 6, 4);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 4, 1))));
        // a blank paper is refused
        Assert.Equal(FALSE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        r.In(() => paper.add_raw_text("Obey the Mansus"));
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        var trauma = r.In(() => alice.has_trauma_type(typeof(datum_brain_trauma_hypnosis)) as datum_brain_trauma_hypnosis);
        Assert.NotNull(trauma);
        Assert.Contains("Obey the Mansus", r.In(() => Dm.str(trauma.hypnotic_phrase)));
        r.AssertNoRuntimes();
    }
}
