using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Cult;

/// <summary>
/// The blood cult (antagonists/cult/): the cultist's starting dagger drawing the offer rune, the conversion at the rune with a
/// second cultist (and a mindshield refusing), the holy water that deconverts, and the roundstart ruleset.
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
}
