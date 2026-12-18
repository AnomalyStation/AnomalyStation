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
/// The heretic's tier one side knowledge (heretic/knowledge/side_knowledge/tier_one.dm) and the items it makes: the amber focus and
/// the eldritch medallion, the phylactery, the ether of the newborn, the mawed crucible and its brews, the blessed poppy, the Cloak of
/// Shadow, the lodestone, Warren King's Welcome and the Codex Cicatrix ritual.
/// </summary>
public class HereticSideKnowledgeTests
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
        r.Step(6);
    }

    [Fact]
    public void TheTierOneSideKnowledgeTypesAreLive()
    {
        foreach (Type type in new[]
        {
            typeof(datum_heretic_knowledge_codex_cicatrix), typeof(datum_heretic_knowledge_bookworm), typeof(datum_heretic_knowledge_miraculous_mirror),
            typeof(datum_heretic_knowledge_spell_cloak_of_shadows), typeof(datum_heretic_knowledge_lodestone), typeof(datum_heretic_knowledge_crucible),
            typeof(obj_item_clothing_neck_heretic_focus), typeof(obj_item_clothing_neck_eldritch_amulet), typeof(obj_item_clothing_neck_eldritch_amulet_piercing),
            typeof(obj_item_reagent_containers_cup_beaker_eldritch), typeof(obj_item_reagent_containers_cup_phylactery), typeof(obj_item_ether),
            typeof(datum_status_effect_eldritch_sleep), typeof(obj_structure_destructible_eldritch_crucible), typeof(obj_item_eldritch_potion),
            typeof(obj_item_eldritch_potion_crucible_soul), typeof(obj_item_eldritch_potion_duskndawn), typeof(obj_item_eldritch_potion_wounded),
            typeof(datum_status_effect_crucible_soul), typeof(datum_status_effect_duskndawn), typeof(datum_status_effect_marshal),
            typeof(datum_action_cancel_crucible_soul), typeof(obj_item_food_grown_flower_poppy_blessed), typeof(datum_action_cooldown_spell_shadow_cloak),
            typeof(datum_status_effect_shadow_cloak), typeof(obj_effect_temp_visual_dir_setting_cloak_walk),
        })
            Assert.False(InertSeam.IsInertType(type), type.Name + " is inert");
    }

    [Fact]
    public void TheEldritchMedallionGivesOnlyAHereticThermalVision()
    {
        var (r, _, bob, alice) = Room(19570);
        MakeHeretic(r, bob);
        var amulet = Place<obj_item_clothing_neck_eldritch_amulet>(r, 4, 4);
        var other = Place<obj_item_clothing_neck_eldritch_amulet>(r, 5, 4);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(amulet, ITEM_SLOT_NECK)));
        r.In(() => Waiting.NoSleep(alice.equip_to_slot_if_possible(other, ITEM_SLOT_NECK)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_THERMAL_VISION)));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_THERMAL_VISION)));
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(amulet)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_THERMAL_VISION)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheAmberFocusRestoresSpellChargesEveryThreeMinutes()
    {
        var (r, _, bob, _) = Room(19571);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var grasp = r.In(() => heretic.get_knowledge(typeof(datum_heretic_knowledge_spell_basic)) as datum_heretic_knowledge_spell_basic);
        r.In(() => Waiting.NoSleep(grasp.remove_charges(8)));
        float before = r.In(() => grasp.charges);
        var focus = Place<obj_item_clothing_neck_heretic_focus>(r, 4, 4);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(focus, ITEM_SLOT_NECK)));
        r.Step(170 * Second);
        Assert.Equal(before, r.In(() => grasp.charges));
        r.Step(15 * Second);
        float expected = before + MathF.Ceiling(r.In(() => grasp.max_charges * grasp.focus_recharge_amount));
        Assert.Equal(expected, r.In(() => grasp.charges));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ThePhylacteryDrawsBloodFromAfarAndFillsItsIcon()
    {
        var (r, feed, bob, alice) = Room(19572);
        MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(10, 6, 1))));
        var phylactery = Place<obj_item_reagent_containers_cup_phylactery>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(phylactery)))));
        r.In(() => Waiting.NoSleep(phylactery.ranged_interact_with_atom_secondary(alice, bob)));
        r.Step(2);
        Assert.Equal(5f, r.In(() => ((datum_reagents)phylactery.reagents).total_volume));
        Assert.Equal("phylactery_1", r.In(() => Dm.str(phylactery.icon_state)));
        Assert.True(feed.Any("You feel a tiny prick!"));
        // the second draw within five seconds is refused
        r.In(() => Waiting.NoSleep(phylactery.ranged_interact_with_atom_secondary(alice, bob)));
        Assert.Equal(5f, r.In(() => ((datum_reagents)phylactery.reagents).total_volume));
        r.Step(6 * Second);
        r.In(() => Waiting.NoSleep(phylactery.ranged_interact_with_atom_secondary(alice, bob)));
        r.Step(2);
        Assert.Equal("phylactery_2", r.In(() => Dm.str(phylactery.icon_state)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheEtherHealsTheDrinkerWholeAndPutsThemToSleepForAMinute()
    {
        var (r, _, bob, _) = Room(19573);
        MakeHeretic(r, bob);
        r.In(() => Waiting.NoSleep(bob.apply_damage(60, BRUTE)));
        r.Step(2);
        var ether = Place<obj_item_ether>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(ether)))));
        r.In(() => Waiting.NoSleep(ether.attack_self(bob)));
        r.Step(2);
        Assert.Equal(0f, r.In(() => Dm.num(bob.get_brute_loss())));
        Assert.True(r.In(() => QDELETED(ether)));
        Assert.True(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_eldritch_sleep)))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_NOBREATH) && Dm.truthy(bob.IsSleeping())));
        r.Step(61 * Second);
        Assert.False(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_eldritch_sleep)))));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_NOBREATH) || Dm.truthy(bob.IsSleeping())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCrucibleRitualMakesACrucibleThatBrewsAPotionAndRefillsFromOrgans()
    {
        var (r, feed, bob, _) = Room(19574);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_crucible>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        Place<obj_structure_reagent_dispensers_watertank>(r, 6, 4);
        Place<obj_structure_table>(r, 7, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        var crucible = r.In(() => Dm.locate<obj_structure_destructible_eldritch_crucible>(locate(6, 4, 1)));
        Assert.NotNull(crucible);
        Assert.Equal("crucible", r.In(() => Dm.str(crucible.icon_state)));

        // the radial asks for the crucible within reach
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 5, 1))));
        r.Step(2);
        // the player's empty-handed click (the client's path to attack_hand)
        r.Command(() => ClientSeam.Click(bob.client, crucible, "icon-x=16;icon-y=16;left=1;button=left"));
        r.Step(2);
        // each slice shows its brew's bottle (mawed_crucible.dm:176)
        string[] pictures = r.In(() => Dm.each_cast<datum_radial_menu>(bob.client.dm_radial_menus).Single().dm_elements
            .Select(e => e.Icon == null ? "none" : Dm.str(e.Icon.icon) + ":" + Dm.str(e.Icon.icon_state)).OrderBy(p => p, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { "icons/obj/antags/eldritch.dmi:clarity", "icons/obj/antags/eldritch.dmi:crucible_soul", "icons/obj/antags/eldritch.dmi:marshal" }, pictures);
        PickRadial(r, bob, "dusk and dawn");
        // the brew lands at the crucible's foot
        var potion = r.In(() => Dm.each<obj_item_eldritch_potion_duskndawn>(range(1, crucible)).FirstOrDefault());
        Assert.NotNull(potion);
        Assert.Equal("crucible_empty", r.In(() => Dm.str(crucible.icon_state)));
        Assert.True(feed.Any("creating a brew of dusk and dawn"));

        // a heretic feeds it an organ
        var appendix = Place<obj_item_organ_appendix>(r, 6, 5);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(appendix)))));
        float mass = r.In(() => crucible.current_mass);
        r.In(() => Waiting.NoSleep(crucible.item_interaction(bob, appendix)));
        Assert.True(r.In(() => QDELETED(appendix)));
        Assert.Equal(mass + 1, r.In(() => crucible.current_mass));

        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(potion)))));
        r.In(() => Waiting.NoSleep(potion.attack_self(bob)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_XRAY_VISION)));
        r.Step(91 * Second);
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_XRAY_VISION)));

        // it refills itself with time, a mass every thirty seconds
        Assert.Equal(3f, r.In(() => crucible.current_mass));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCrucibleBitesOffTheHandOfAHeathen()
    {
        var (r, feed, _, alice) = Room(19575);
        var crucible = Place<obj_structure_destructible_eldritch_crucible>(r, 6, 4);
        float arms = r.In(() => (float)Dm.length(alice.get_bodyparts()));
        r.In(() => Waiting.NoSleep(crucible.attack_hand(alice)));
        r.Step(2);
        Assert.Equal(arms - 1, r.In(() => (float)Dm.length(alice.get_bodyparts())));
        Assert.True(feed.Any("grabs your"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCrucibleSoulBrewWalksThroughWallsAndReturnsTheDrinker()
    {
        var (r, _, bob, _) = Room(19576);
        MakeHeretic(r, bob);
        var potion = Place<obj_item_eldritch_potion_crucible_soul>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(potion)))));
        r.In(() => Waiting.NoSleep(potion.attack_self(bob)));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(bob.pass_flags, PASSCLOSEDTURF))));
        Assert.Equal(180f, r.In(() => bob.alpha));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(9, 6, 1))));
        r.Step(41 * Second);
        Assert.Equal(r.In(() => locate(4, 4, 1)), r.In(() => get_turf(bob)));
        Assert.False(r.In(() => Dm.truthy(Dm.bitand(bob.pass_flags, PASSCLOSEDTURF))));
        Assert.True(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_crucible_soul_cooldown)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheBlessedPoppyLaidOnAWoundSlowsItsBleeding()
    {
        var (r, _, bob, alice) = Room(19577);
        var arm = r.In(() => alice.get_bodypart(BODY_ZONE_L_ARM) as obj_item_bodypart);
        r.In(() => Waiting.NoSleep(arm.force_wound_upwards(typeof(datum_wound_slash_flesh_moderate))));
        var wound = r.In(() => Dm.each<datum_wound>(arm.wounds).First());
        float flow = r.In(() => Dm.num(wound.blood_flow));
        var poppy = Place<obj_item_food_grown_flower_poppy_blessed>(r, 4, 4);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(poppy)))));
        r.In(() => bob.zone_selected = BODY_ZONE_L_ARM);
        r.In(() => Waiting.Detach(poppy.interact_with_atom(alice, bob)));
        r.Step(3 * Second);
        Assert.Equal(r.In(() => (object)arm), r.In(() => poppy.loc));
        r.Step(3 * Second);
        Assert.True(r.In(() => QDELETED(wound) || Dm.num(wound.blood_flow) < flow));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCloakOfShadowHidesTheHereticWithALivingHeartAndBreaksUnderDamage()
    {
        var (r, feed, bob, _) = Room(19578);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_cloak_of_shadows>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_shadow_cloak);
        Assert.NotNull(spell);
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(2);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_UNKNOWN_APPEARANCE)));
        Assert.True(feed.Any("disappears into the shadows"));
        // enough damage rolls the cloak off and knocks the heretic down
        r.In(() => r.World.Rng.Reseed(19578, 1));
        for (int i = 0; i < 6 && r.In(() => spell.active_cloak != null); i++)
        {
            r.In(() => Waiting.NoSleep(bob.apply_damage(20, BRUTE)));
            r.Step(1);
        }
        Assert.Null(r.In(() => spell.active_cloak));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_UNKNOWN_APPEARANCE)));
        Assert.True(feed.Any("pulled from the shadows"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheLodestoneRitualImbuesItemsTheLivingHeartCanTrack()
    {
        var (r, _, bob, _) = Room(19579);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_lodestone>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        var gps = Place<obj_item_gps>(r, 6, 4);
        var toolbox = Place<obj_item_storage_toolbox_mechanical>(r, 6, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        Assert.True(r.In(() => QDELETED(gps)));
        Assert.False(r.In(() => QDELETED(toolbox)));
        Assert.Contains(toolbox, r.In(() => Dm.each<datum_weakref>(heretic.tracked_items).Select(w => w.resolve()).ToList()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WarrenKingsWelcomeBrandsTheIdCardAndNearbyAirlocks()
    {
        var (r, _, bob, _) = Room(19580);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_bookworm>(r, heretic);
        var door = Place<obj_machinery_door_airlock>(r, 9, 4);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        r.In(() => { var coil = Dm.@new<obj_item_stack_cable_coil>(locate(6, 4, 1)); coil.amount = 10; });
        Place<obj_item_paper>(r, 6, 4);
        Place<obj_item_multitool>(r, 6, 4);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        var card = r.In(() => bob.get_idcard() as obj_item_card_id);
        Assert.Contains(ACCESS_HERETIC, r.In(() => Dm.each<object>(card.access).ToList()));
        Assert.Contains(ACCESS_MAINT_TUNNELS, r.In(() => Dm.each<object>(card.access).ToList()));
        Assert.Equal(new object[] { ACCESS_HERETIC }, r.In(() => Dm.each<object>(door.req_access).ToArray()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCodexRitualBindsABookAndPenInLeather()
    {
        var (r, _, bob, _) = Room(19581);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_codex_cicatrix>(r, heretic);
        Place<obj_effect_heretic_rune_big>(r, 6, 4);
        var book = Place<obj_item_book>(r, 6, 4);
        Place<obj_item_pen>(r, 6, 4);
        var leather = Place<obj_item_stack_sheet_leather>(r, 6, 4);
        r.In(() => leather.amount = 3);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        // one sheet of the leather binds the book; the rest stays
        Assert.True(r.In(() => QDELETED(book)));
        Assert.Equal(2f, r.In(() => leather.amount));
        Assert.NotNull(r.In(() => Dm.locate<obj_item_codex_cicatrix>(locate(6, 4, 1))));
        r.AssertNoRuntimes();
    }
}
