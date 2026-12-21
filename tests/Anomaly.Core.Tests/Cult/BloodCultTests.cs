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
}
