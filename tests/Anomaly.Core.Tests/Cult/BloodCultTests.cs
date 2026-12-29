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

namespace Anomaly.Core.Tests.Cult;

/// <summary>
/// The blood cult (antagonists/cult/): the cultist's starting dagger drawing the offer rune, the conversion at the rune with a
/// second cultist (and a mindshield refusing), the holy water that deconverts, the roundstart ruleset, and the items, structures and
/// constructs: the soulstone and its shade, the construct shells, the constructs' spells, the forge and archives, and the pylon.
/// </summary>
public class BloodCultTests
{
    private static (AudioRoom R, mob_living_carbon_human Bob, mob_living_carbon_human Carol, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        r.In(() =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            for (int x = 2; x <= 11; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
        });
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        mob_living_carbon_human carol = r.Join(5, 4, "Carol");
        mob_living_carbon_human alice = r.Join(4, 4, "Alice");
        r.In(() =>
        {
            foreach (var who in new[] { bob, carol, alice })
                Waiting.NoSleep(who.equipOutfit(typeof(datum_outfit_job_assistant)));
        });
        r.Step(Second);
        return (r, bob, carol, alice);
    }

    private static datum_antagonist_cult MakeCultist(AudioRoom r, mob_living_carbon_human who, datum_team_cult team, bool equip)
    {
        r.In(() =>
        {
            var cultist = Dm.@new<datum_antagonist_cult>();
            cultist.give_equipment = equip ? TRUE : FALSE;
            Waiting.NoSleep(who.mind.add_antag_datum(cultist, team));
        });
        r.Step(4);
        var datum = r.In(() => who.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult);
        Assert.NotNull(datum);
        return datum;
    }

    private static bool IsCultist(AudioRoom r, mob who) => r.In(() => Dm.truthy(IS_CULTIST(who)));

    private static void Answer(AudioRoom r, mob who, string iface, object entry)
    {
        r.Step(2);
        var open = r.In(() => Dm.each_cast<datum_tgui>(who.tgui_open_uis).Select(u => Dm.str(u.@interface)).ToList());
        Assert.True(open.Contains(iface), "no " + iface + " open; open: " + string.Join(", ", open));
        string window = r.In(() => Dm.str(Dm.each_cast<datum_tgui>(who.tgui_open_uis).Last(u => Dm.str(u.@interface) == iface).window.id));
        r.Command(() => ClientSeam.TguiMessage(who.client, window, "act/submit", Dm.list(Dm.kv("entry", entry))));
    }

    /// <summary>Bob uses the dagger from his own equipment and picks the Offer rune: the rune drawn on his tile.</summary>
    private static obj_effect_rune_convert DrawOfferRune(AudioRoom r, mob_living_carbon_human bob)
    {
        var dagger = r.In(() => Dm.each<obj_item_melee_cultblade_dagger>(bob.get_all_contents()).FirstOrDefault());
        Assert.NotNull(dagger);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(dagger)))));
        r.In(() => Waiting.Detach(dagger.attack_self(bob)));
        Answer(r, bob, "ListInputWindow", "Offer");
        r.Step(10 * Second);
        var rune = r.In(() => Dm.locate<obj_effect_rune_convert>(bob.loc));
        Assert.NotNull(rune);
        return rune;
    }

    [Fact]
    public void A_cultist_draws_an_offer_rune_with_the_starting_dagger_and_converts_a_person_on_it()
    {
        var (r, bob, carol, alice) = Room(19650);
        var team = r.In(() => Dm.@new<datum_team_cult>());
        MakeCultist(r, bob, team, equip: true);
        MakeCultist(r, carol, team, equip: false);
        Assert.False(IsCultist(r, alice));

        var rune = DrawOfferRune(r, bob);
        r.In(() => Waiting.Detach(rune.attack_hand(bob)));
        r.Step(10 * Second);

        Assert.True(IsCultist(r, alice));
        Assert.Equal(3, r.In(() => (float)team.members.len));
    }

    [Fact]
    public void A_mindshield_refuses_the_conversion()
    {
        var (r, bob, carol, alice) = Room(19651);
        var team = r.In(() => Dm.@new<datum_team_cult>());
        MakeCultist(r, bob, team, equip: true);
        MakeCultist(r, carol, team, equip: false);
        r.In(() => Waiting.NoSleep(Dm.@new<obj_item_implant_mindshield>(alice.loc).implant(alice, carol, TRUE)));

        var rune = DrawOfferRune(r, bob);
        r.In(() => Waiting.Detach(rune.attack_hand(bob)));
        r.Step(10 * Second);

        Assert.False(IsCultist(r, alice));
    }

    [Fact]
    public void The_roundstart_ruleset_makes_the_selected_minds_cultists_and_the_first_a_leader()
    {
        var (r, bob, carol, _) = Room(19652);
        r.In(() =>
        {
            var ruleset = Dm.@new<datum_dynamic_ruleset_roundstart_blood_cult>(SSdynamic.get_config());
            ruleset.selected_minds = Dm.list(bob.mind, carol.mind);
            Waiting.NoSleep(ruleset.execute());
        });
        r.Step(Second);

        Assert.True(IsCultist(r, bob));
        Assert.True(IsCultist(r, carol));
        var team = r.In(() => Dm.locate<datum_team_cult>(GLOB.antagonist_teams));
        Assert.NotNull(team);
        Assert.True(r.In(() => team.objectives.len) > 0);
        Assert.NotNull(r.In(() => team.cult_leader_datum));
    }

    [Fact]
    public void Holy_water_in_the_blood_deconverts_a_cultist()
    {
        var (r, bob, carol, alice) = Room(19653);
        var team = r.In(() => Dm.@new<datum_team_cult>());
        MakeCultist(r, alice, team, equip: false);
        Assert.True(IsCultist(r, alice));
        r.In(() => Waiting.NoSleep(((datum_reagents)alice.reagents).add_reagent(typeof(datum_reagent_water_holywater), 100)));
        r.Step(90 * Second);
        Assert.False(IsCultist(r, alice));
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

    private static (AudioRoom R, mob_living_carbon_human Bob, mob_living_carbon_human Carol, datum_team_cult Team) CultRoom(ulong seed)
    {
        var (r, bob, carol, _) = Room(seed);
        var team = r.In(() => Dm.@new<datum_team_cult>());
        MakeCultist(r, bob, team, equip: false);
        return (r, bob, carol, team);
    }

    private static T Spawn<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    /// <summary>Carol dies and the soulstone in Bob's hand takes her soul: the shade inside it.</summary>
    private static (obj_item_soulstone Stone, mob_living_basic_shade Shade) StoneWithShade(AudioRoom r, mob_living_carbon_human bob, mob_living_carbon_human carol)
    {
        var stone = r.In(() => Dm.@new<obj_item_soulstone>(bob.loc));
        r.In(() => Waiting.NoSleep(carol.death()));
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(stone)))));
        object result = r.In(() => Waiting.NoSleep(stone.capture_soul(carol, bob)));
        r.Step(Second);
        Assert.True(Dm.truthy(result));
        var shade = r.In(() => Dm.locate<mob_living_basic_shade>(stone));
        Assert.NotNull(shade);
        return (stone, shade);
    }

    [Fact]
    public void A_soulstone_captures_a_dead_body_into_a_shade()
    {
        var (r, bob, carol, _) = CultRoom(19680);
        var (stone, shade) = StoneWithShade(r, bob, carol);
        Assert.Equal("Shade of " + r.In(() => Dm.str(carol.real_name)), r.In(() => Dm.str(shade.real_name)));
        Assert.Same(stone, r.In(() => shade.loc));
        Assert.True(r.In(() => Dm.truthy(shade.client)));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(19681, "Juggernaut", typeof(mob_living_basic_construct_juggernaut))]
    [InlineData(19682, "Wraith", typeof(mob_living_basic_construct_wraith))]
    [InlineData(19683, "Artificer", typeof(mob_living_basic_construct_artificer))]
    public void A_shade_in_a_stone_becomes_the_picked_construct_at_the_shell(int seed, string pick, Type expected)
    {
        var (r, bob, carol, _) = CultRoom((ulong)seed);
        var (stone, shade) = StoneWithShade(r, bob, carol);
        var shell = Spawn<obj_structure_constructshell>(r, 5, 5);

        r.In(() => Waiting.Detach(stone.transfer_to_construct(shell, bob)));
        PickRadial(r, bob, pick);
        r.Step(Second);

        var construct = r.In(() => Dm.locate_type(expected, locate(5, 5, 1)));
        Assert.NotNull(construct);
        Assert.IsType(expected, construct);
        Assert.True(r.In(() => Dm.truthy(QDELETED(shell)) && Dm.truthy(QDELETED(stone))));
        Assert.Same(bob, r.In(() => ((mob_living_basic_construct)construct).construct_master));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(19684, typeof(mob_living_basic_construct_juggernaut), typeof(datum_action_cooldown_spell_forcewall_cult))]
    [InlineData(19685, typeof(mob_living_basic_construct_wraith), typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt_shift))]
    [InlineData(19686, typeof(mob_living_basic_construct_artificer), typeof(datum_action_cooldown_spell_conjure_cult_wall))]
    [InlineData(19687, typeof(mob_living_basic_construct_harvester), typeof(datum_action_cooldown_spell_aoe_area_conversion))]
    public void Each_construct_is_granted_its_spells(int seed, Type construct_type, Type spell)
    {
        var (r, _, _, _) = CultRoom((ulong)seed);
        var construct = r.In(() => (mob_living_basic_construct)Dm.@new(construct_type, locate(7, 5, 1)));
        r.Step(2);
        r.In(() => Assert.NotNull(Dm.locate_type(spell, construct.actions)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_harvesters_area_conversion_turns_the_floor_around_it_to_cult_floor()
    {
        var (r, _, _, _) = CultRoom(19688);
        var harvester = Spawn<mob_living_basic_construct_harvester>(r, 7, 5);
        r.Step(2);
        r.In(() =>
        {
            var spell = (datum_action_cooldown_spell_aoe_area_conversion)Dm.locate_type(typeof(datum_action_cooldown_spell_aoe_area_conversion), harvester.actions);
            Waiting.NoSleep(spell.cast(harvester));
        });
        r.Step(Second);
        Assert.IsType<turf_open_floor_engine_cult>(r.In(() => locate(7, 5, 1)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_wraiths_jaunt_shift_phases_it_out_and_back()
    {
        var (r, _, _, _) = CultRoom(19689);
        var wraith = Spawn<mob_living_basic_construct_wraith>(r, 7, 5);
        r.Step(2);
        r.In(() =>
        {
            var spell = (datum_action_cooldown_spell_jaunt_ethereal_jaunt_shift)Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt_shift), wraith.actions);
            Waiting.NoSleep(spell.cast(wraith));
        });
        r.Step(Second);
        Assert.IsAssignableFrom<obj_effect_dummy_phased_mob>(r.In(() => wraith.loc));
        r.Step(10 * Second);
        Assert.IsAssignableFrom<turf>(r.In(() => wraith.loc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_pylon_heals_cultists_and_converts_the_floor_around_it()
    {
        var (r, bob, _, _) = CultRoom(19692);
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(30)));
        Spawn<obj_structure_destructible_cult_pylon>(r, 6, 5);
        float before = r.In(() => Dm.num(bob.health));
        r.Step(20 * Second);
        Assert.True(r.In(() => Dm.num(bob.health)) > before);
        int cult_floors = r.In(() => Dm.each<turf>(Builtins.range(5, locate(6, 5, 1))).Count(t => t is turf_open_floor_engine_cult));
        Assert.True(cult_floors > 0);
        r.AssertNoRuntimes();
    }

    /// <summary>A made item is spilled off the dispenser's solid tile, so look for it around the structure.</summary>
    private static T FindNear<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.each<T>(Builtins.range(2, locate(x, y, 1))).FirstOrDefault());

    [Fact]
    public void The_forge_smiths_an_item_for_a_cultist()
    {
        var (r, bob, _, _) = CultRoom(19690);
        var forge = Spawn<obj_structure_destructible_cult_item_dispenser_forge>(r, 4, 5);
        r.In(() => Waiting.Detach(forge.attack_hand(bob, Dm.list())));
        PickRadial(r, bob, "Longsword");
        r.Step(Second);
        Assert.NotNull(FindNear<obj_item_melee_cultblade>(r, 4, 5));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_archives_print_an_item_for_a_cultist()
    {
        var (r, bob, _, _) = CultRoom(19691);
        var archives = Spawn<obj_structure_destructible_cult_item_dispenser_archives>(r, 4, 5);
        r.In(() => Waiting.Detach(archives.attack_hand(bob, Dm.list())));
        PickRadial(r, bob, "Blindfold");
        r.Step(Second);
        Assert.NotNull(FindNear<obj_item_clothing_glasses_hud_health_night_cultblind>(r, 4, 5));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_sacrificed_cyborg_becomes_a_construct()
    {
        var (r, bob, _, team) = CultRoom(19693);
        var borg = Spawn<mob_living_silicon_robot>(r, 4, 5);
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Robo"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(borg)));
        r.Command(() => ClientSeam.KeyMob(borg, "Robo"));
        r.In(() => Waiting.NoSleep(borg.death())); // a living cyborg needs three acolytes
        r.Step(2);
        var rune = Spawn<obj_effect_rune_convert>(r, 4, 4);
        r.In(() => Waiting.Detach(rune.do_sacrifice(borg, Dm.list(bob), team)));
        PickRadial(r, bob, "Artificer");
        r.Step(Second);
        Assert.NotNull(FindNear<mob_living_basic_construct_artificer>(r, 4, 5));
        r.AssertNoRuntimes();
    }

    /// <summary>The cult's summoning objective for the room, with the rune's own area as the only place it may be done.</summary>
    private static datum_objective_eldergod SummonObjective(AudioRoom r, datum_team_cult team, int x, int y)
    {
        return r.In(() =>
        {
            var summon = Dm.@new<datum_objective_eldergod>();
            summon.team = team;
            summon.summon_spots = Dm.list(get_area(locate(x, y, 1)));
            Dm.append(ref team.objectives, summon);
            return summon;
        });
    }

    /// <summary>Nar'Sie risen on the rune's tile, the way the invoked rune makes her.</summary>
    private static (obj_narsie Narsie, datum_objective_eldergod Summon) RiseNarsie(AudioRoom r, datum_team_cult team, int x, int y)
    {
        var summon = SummonObjective(r, team, x, y);
        var narsie = Spawn<obj_narsie>(r, x, y);
        r.In(() => Waiting.Detach(narsie.start_ending_the_round()));
        r.Step(2);
        return (narsie, summon);
    }

    [Fact]
    public void The_narsie_rune_invoked_summons_Nar_Sie_and_the_cult_wins_the_objective()
    {
        var (r, bob, carol, team) = CultRoom(19700);
        // far from Carol, so the Geometer does not eat her before the check
        var summon = SummonObjective(r, team, 10, 6);
        var rune = Spawn<obj_effect_rune_narsie>(r, 10, 6);
        r.In(() => Waiting.Detach(rune.invoke(Dm.list(bob))));
        r.Step(7 * Second); // the rune calls her down after four seconds, and her first bite takes a second
        var narsie = r.In(() => GLOB.cult_narsie);
        Assert.NotNull(narsie);
        Assert.True(r.In(() => Dm.truthy(summon.check_completion())), "the summoning objective is won");
        Assert.True(r.In(() => Dm.truthy(team.narsie_summoned)));
        // the cultist became a harvester of the Geometer, and the crew on the station are her souls to harvest
        Assert.NotNull(r.In(() => Dm.each<mob_living_basic_construct_harvester>(GLOB.mob_list).FirstOrDefault()));
        // the crew on the station were her souls to harvest, and the Geometer has already eaten Carol
        Assert.Equal(3, r.In(() => (int)Dm.num(carol.stat)));
        Assert.Equal(2f, r.In(() => narsie.soul_goal));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Nar_Sie_eating_the_crew_ends_the_round_with_the_arm_cinematic()
    {
        var (r, _, carol, team) = CultRoom(19701);
        var (narsie, _) = RiseNarsie(r, team, 6, 5);
        var alice = r.Join(8, 5, "Dave");
        r.Step(Second);
        // every soul she harvests brings the goal closer; the last one starts the countdown
        r.In(() => Waiting.NoSleep(narsie.consume(get_turf(carol))));
        r.In(() => Waiting.NoSleep(narsie.consume(get_turf(alice))));
        r.Step(Second);
        Assert.True(r.In(() => narsie.souls) >= 2f || r.In(() => Dm.truthy(narsie.resolved)), "the souls were harvested");
        r.Step(14 * Second);
        Assert.True(r.In(() => Dm.truthy(narsie.resolved)));
        r.Step(30 * Second);
        Assert.Equal((float)FORCE_END_ROUND, r.In(() => SSticker.force_ending));
        r.AssertNoRuntimes();
    }


    [Fact]
    public void A_summoning_that_fails_fades_the_starlight_back_and_a_killed_Nar_Sie_loses_the_round_for_the_cult()
    {
        var (r, _, _, team) = CultRoom(19702);
        // the rune's fade of the starlight on the drawing and its way back when the drawing is broken off
        r.In(() => Waiting.Detach(started_narsie_summon()));
        r.Step(Second);
        Assert.Equal(1f, r.In(() => GLOB.narsie_summon_count));
        r.In(() => Waiting.Detach(failed_narsie_summon()));
        r.Step(Second);
        Assert.Equal(0f, r.In(() => GLOB.narsie_summon_count));
        // a Nar'Sie killed before she finishes: the objective is lost and the failing cinematic ends the round
        var (narsie, summon) = RiseNarsie(r, team, 6, 5);
        r.In(() => qdel(narsie));
        r.Step(Second);
        Assert.Null(r.In(() => GLOB.cult_narsie));
        Assert.Equal(CULT_NARSIE_KILLED, r.In(() => summon.check_completion()));
        r.Step(60 * Second);
        Assert.Equal((float)FORCE_END_ROUND, r.In(() => SSticker.force_ending));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Nar_Sie_converts_floors_and_airlocks_and_eats_people_she_reaches()
    {
        var (r, _, carol, team) = CultRoom(19703);
        var (narsie, _) = RiseNarsie(r, team, 6, 5);
        var door = Spawn<obj_machinery_door_airlock>(r, 9, 4);
        r.Step(Second);
        r.In(() => Waiting.NoSleep(locate(8, 6, 1).narsie_act(TRUE)));
        r.In(() => Waiting.NoSleep(door.narsie_act()));
        r.In(() => Waiting.NoSleep(narsie.consume(get_turf(carol))));
        r.Step(Second);
        Assert.IsType<turf_open_floor_engine_cult>(r.In(() => locate(8, 6, 1)));
        Assert.NotNull(r.In(() => Dm.each<obj_machinery_door_airlock_cult>(locate(9, 4, 1)).FirstOrDefault()));
        Assert.Equal(DEAD, r.In(() => (float)carol.stat));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_chaplains_bible_exorcises_a_bound_haunted_blade_into_a_null_blade()
    {
        var (r, _, _, alice) = Room(19704);
        r.In(() => { alice.mind.set_holy_role(HOLY_ROLE_PRIEST); return 0; });
        var bible = r.In(() => Dm.@new<obj_item_book_bible>(alice.loc));
        var blade = r.In(() => Dm.@new<obj_item_melee_cultblade_haunted>(alice.loc, null, null, FALSE));
        r.In(() => Waiting.Detach(bible.interact_with_atom(blade, alice, Dm.list())));
        r.Step(14 * Second);
        Assert.True(r.In(() => QDELETED(blade)), "the blade is gone");
        Assert.NotNull(r.In(() => Dm.each<obj_item_nullrod_nullblade>(alice.loc).FirstOrDefault()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_heretic_sealed_in_a_haunted_blade_can_fling_it_once_it_is_unbound()
    {
        var (r, bob, carol, _) = Room(19705);
        // the sacrifice room is a map template this toy room does not have; the influences need their strings and a station area
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE }));
        r.In(() => GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type));
        r.In(() => datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE);
        r.In(() => Waiting.NoSleep(carol.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        r.Step(2);
        var blade = r.In(() => Dm.@new<obj_item_melee_cultblade_haunted>(locate(5, 6, 1), carol, bob));
        r.Step(2 * Second);
        var spirit = r.In(() => blade.trapped_entity);
        Assert.NotNull(spirit);
        // the mind moved into the blade's spirit
        Assert.NotNull(r.In(() => spirit.mind.has_antag_datum(typeof(datum_antagonist_soultrapped_heretic))));
        Assert.Null(r.In(() => spirit.mind.has_antag_datum(typeof(datum_antagonist_heretic))));
        Assert.StartsWith("stillborn", r.In(() => blade.name));
        var fling = r.In(() => (datum_action_cooldown_spell_pointed_sword_fling)Dm.locate_type(typeof(datum_action_cooldown_spell_pointed_sword_fling), spirit.actions));
        Assert.NotNull(fling);
        // bound: the spirit cannot throw the blade
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(fling.IsAvailable()))));
        r.In(() => blade.bound = FALSE);
        r.In(() => Waiting.NoSleep(fling.cast(locate(9, 6, 1))));
        r.Step(2 * Second);
        Assert.True(r.In(() => blade.x) > 5f, "the blade flew toward the target");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_pet_sacrificed_to_the_cult_becomes_its_beast_and_hauls_dead_cultists_to_a_rune()
    {
        var (r, bob, carol, team) = CultRoom(19706);
        var cat = Spawn<mob_living_basic_pet_cat>(r, 7, 5);
        r.Step(Second);
        r.In(() => cat.SEND_SIGNAL(COMSIG_LIVING_CULT_SACRIFICED, Dm.list(cat, Dm.list(bob), team)));
        r.Step(Second);
        Assert.True(r.In(() => Dm.truthy(cat.has_faction(FACTION_CULT))));
        Assert.IsType<datum_ai_controller_basic_controller_pet_cult>(r.In(() => cat.ai_controller));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(datum_action_cooldown_spell_conjure_revive_rune), cat.actions)));
        // a dead cultist near the pet, with enough souls spent: the pet picks the body to drag to a rune
        MakeCultist(r, carol, team, equip: false);
        r.In(() =>
        {
            GLOB.sacrificed ??= Dm.list();
            for (int i = 0; i < 3; i++)
                Dm.append(ref GLOB.sacrificed, Dm.@new<mob_living_basic_pet_cat>(bob.loc));
            Waiting.NoSleep(carol.death());
        });
        var find = r.In(() => Dm.@new<datum_bt_node_ai_behavior_find_dead_cultist>());
        object result = r.In(() => find.perform(1, (datum_ai_controller)cat.ai_controller));
        Assert.Equal(AI_BEHAVIOR_DELAY | AI_BEHAVIOR_SUCCEEDED, (int)Dm.num(result));
        Assert.Same(carol, r.In(() => ((datum_ai_controller)cat.ai_controller).blackboard[BB_DEAD_CULTIST]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_blood_sense_alert_points_a_cultist_at_the_blood_target()
    {
        var (r, bob, carol, team) = CultRoom(19707);
        r.In(() => Waiting.NoSleep(team.set_blood_target(carol, bob, 60 * Second)));
        r.Step(3 * Second);
        var alert = r.In(() => bob.alerts["bloodsense"] as atom_movable_screen_alert_bloodsense);
        Assert.NotNull(alert);
        Assert.Contains("tracking", r.In(() => alert.desc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cult_ghost_effect_sees_the_dead_and_washes_holy_water_out()
    {
        var (r, bob, _, _) = CultRoom(19708);
        r.In(() => Waiting.NoSleep(bob.apply_status_effect(typeof(datum_status_effect_cultghost))));
        r.In(() => Waiting.NoSleep(((datum_reagents)bob.reagents).add_reagent(typeof(datum_reagent_water_holywater), 5)));
        r.Step(5 * Second);
        Assert.False(r.In(() => Dm.truthy(((datum_reagents)bob.reagents).has_reagent(typeof(datum_reagent_water_holywater)))));
        Assert.Equal((float)SEE_INVISIBLE_OBSERVER, r.In(() => (float)bob.see_invisible));
        r.AssertNoRuntimes();
    }
}
