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
/// The heretic's Shattered Ritual (side_knowledge/tier_three.dm) with the ghoul status (status_effects/ghoul.dm), and the Mansus
/// the Keys to the Backdoor open (the backdoor area's welcome and the closet link's consent). The backdoor's map template and its
/// closet link run on MetaStation in the server's HereticGameplayTests.
/// </summary>
public class HereticRisenAndBackdoorTests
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
            // the second level stands in for the Mansus the backdoor's template loads
            var mansus = (area)Dm.@new(typeof(area_centcom_heretic_backdoor));
            for (int x = 3; x <= 7; x++)
                for (int y = 3; y <= 6; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            foreach (turf t in Dm.each<turf>(block(1, 1, 2, 13, 9, 2)))
                t.change_area((area)t.loc, mansus);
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

    /// A suit and a pair of latex gloves on the rune's tile, the Shattered Ritual's reagents besides the body.
    private static void Reagents(AudioRoom r, int x, int y)
    {
        Place<obj_item_clothing_suit_hazardvest>(r, x, y);
        Place<obj_item_clothing_gloves_latex>(r, x, y);
    }

    [Fact]
    public void A_dead_crewman_with_a_soul_rises_as_a_shattered_risen_with_bone_shard_hands_until_he_dies_again()
    {
        var (r, feed, bob, alice) = Room(19598);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_limited_amount_risen_corpse>(r, heretic);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.death()));
        r.Step(2);
        Reagents(r, 6, 4);

        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        // the body is back on its feet: a husk of 125 health that serves the heretic
        Assert.NotEqual(DEAD, r.In(() => Dm.num(alice.stat)));
        Assert.Equal(125f, r.In(() => Dm.num(alice.maxHealth)));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_HUSK) && HAS_TRAIT(alice, TRAIT_HERETIC_SUMMON) && HAS_TRAIT(alice, TRAIT_FAKEDEATH)));
        Assert.True(r.In(() => IS_HERETIC_OR_MONSTER(alice)));
        Assert.True(r.In(() => Dm.@in(FACTION_HERETIC, alice.faction)));
        var monster = r.In(() => alice.mind.has_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster);
        Assert.NotNull(monster);
        Assert.Same(r.In(() => bob.mind), r.In(() => monster.master));
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_desensitized)))));
        // the status's alert says whose servant it is, and that the form is stronger
        string desc = r.In(() => Dm.str(((atom)alice.alerts["ghoul"]).desc));
        Assert.Contains("reanimated to serve its master", desc);
        Assert.Contains("You are stronger in this form.", desc);
        // both hands are bone-shards
        Assert.Equal(2, r.In(() => Dm.each<obj_item>(alice.held_items).Count(i => i is obj_item_mutant_hand_shattered_risen)));
        Assert.Equal(16f, r.In(() => Dm.num(Dm.each<obj_item_mutant_hand_shattered_risen>(alice.held_items).First().force)));
        Assert.True(r.In(() => knowledge.created_items.len == 1));
        // the gloves and the suit are spent
        Assert.Null(r.In(() => Dm.locate<obj_item_clothing_gloves_latex>(locate(6, 4, 1))));

        // only one at a time
        r.In(() => Waiting.NoSleep(bob.death()));
        Reagents(r, 6, 4);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, alice, knowledge, 6, 4)));
        r.In(() => Waiting.NoSleep(bob.revive(ADMIN_HEAL_ALL)));
        r.Step(2);

        // a risen who dies loses the ghoul status: the husk, the hands and the 125 health go, and the slot frees
        r.In(() => Waiting.NoSleep(alice.death()));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_ghoul)))));
        Assert.Equal(100f, r.In(() => Dm.num(alice.maxHealth)));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_HERETIC_SUMMON) || HAS_TRAIT(alice, TRAIT_FAKEDEATH)));
        Assert.Null(r.In(() => alice.GetComponent(typeof(datum_component_mutant_hands))));
        Assert.Equal(0, r.In(() => Dm.each(alice.held_items).Count(i => i is obj_item_mutant_hand_shattered_risen)));
        Assert.Null(r.In(() => alice.mind.has_antag_datum(typeof(datum_antagonist_heretic_monster))));
        Assert.Equal(0, r.In(() => LAZYLEN(knowledge.created_items)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_mindless_or_husked_corpse_is_refused()
    {
        var (r, feed, bob, alice) = Room(19599);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_limited_amount_risen_corpse>(r, heretic);
        var body = Place<mob_living_carbon_human>(r, 6, 4);
        r.In(() => Waiting.NoSleep(body.death()));
        Reagents(r, 6, 4);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        Assert.True(feed.Any("is mindless and cannot be made into a ghoul."));

        // a husk is not in a valid state
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(6, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.death()));
        r.In(() => alice.become_husk(BURN));
        r.Step(2);
        Assert.NotEqual(TRUE, Dm.num(Ritual(r, bob, knowledge, 6, 4)));
        Assert.True(feed.Any("is not in a valid state to be made into a ghoul."));
        Assert.Equal(DEAD, r.In(() => Dm.num(alice.stat)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Mansus_slows_and_blinds_a_heathen_greets_everyone_and_lets_them_go()
    {
        var (r, feed, bob, alice) = Room(19600);
        MakeHeretic(r, bob);

        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 5, 2))));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 5, 2))));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(alice.has_movespeed_modifier(typeof(datum_movespeed_modifier_heretic_backdoor_slowdown)))));
        Assert.True(r.In(() => Dm.truthy(bob.has_movespeed_modifier(typeof(datum_movespeed_modifier_heretic_backdoor_slowdown)))));
        // the heathen is cursed blind; the heretic is not
        Assert.True(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_necropolis_curse)))));
        Assert.False(r.In(() => Dm.truthy(bob.has_status_effect(typeof(datum_status_effect_necropolis_curse)))));
        Assert.False(feed.Any("A hollow sun shines down from above."));
        r.Step(2 * Second + 2);
        Assert.Equal(2, feed.Chat.Count(c => c.Html != null && c.Html.Contains("A hollow sun shines down from above.", StringComparison.Ordinal)));

        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 4, 1))));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(alice.has_movespeed_modifier(typeof(datum_movespeed_modifier_heretic_backdoor_slowdown)))));
        Assert.False(r.In(() => Dm.truthy(alice.has_status_effect(typeof(datum_status_effect_necropolis_curse)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Only_the_willing_the_heretics_and_their_monsters_pass_the_backdoor()
    {
        var (r, _, bob, alice) = Room(19601);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var gate = Learn<datum_heretic_knowledge_mansus_gate>(r, heretic);
        Assert.Equal(TRUE, r.In(() => Dm.num(gate.can_be_invoked(heretic))));

        // a conscious crewman walks in of his own will; a stunned one is refused; the heretic passes even stunned
        Assert.True(r.In(() => gate.consents_to_entry(alice)));
        r.In(() => Waiting.NoSleep(alice.Paralyze(20 * SECONDS)));
        r.In(() => Waiting.NoSleep(bob.Paralyze(20 * SECONDS)));
        r.Step(2);
        Assert.False(r.In(() => gate.consents_to_entry(alice)));
        Assert.True(r.In(() => gate.consents_to_entry(bob)));
        r.AssertNoRuntimes();
    }
    [Fact]
    public void The_heretics_empty_hand_on_the_rune_offers_the_Shattered_Ritual_in_its_radial()
    {
        var (r, _, bob, _) = Room(19604);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_risen_corpse>(r, heretic);
        var rune = Place<obj_effect_heretic_rune_big>(r, 4, 5);
        r.In(() => { if (bob.get_active_held_item() is obj_item held) Waiting.NoSleep(bob.dropItemToGround(held)); });
        r.In(() => Waiting.Detach(bob.ClickOn(rune)));
        r.Step(2);
        string[] names = r.In(() => Dm.each_cast<datum_radial_menu>(bob.client.dm_radial_menus).SelectMany(m => m.dm_elements.Select(e => e.Name)).ToArray());
        Assert.Contains("Shattered Ritual", names);
        r.AssertNoRuntimes();
    }
}
