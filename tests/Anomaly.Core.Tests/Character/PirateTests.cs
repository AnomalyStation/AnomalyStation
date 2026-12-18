using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Anomaly.Core.Tests.Tools;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The space pirates (antagonists/pirate/): the nine gangs in their light and heavy pools, their ransom threat at the communications
/// console and the station's answers (paid, rejected, underpaid, too late), the Siren Shimai's false flag; the pirates woken from
/// their ships' sleepers with their gangs' outfits, names and gifts; the crew's loot objective; the two "Pirates" midround rulesets.
/// </summary>
public class PirateTests
{
    /// A toy room with tg's pirate names mounted (strings/pirates.json: the ships' and the pirates' names), as the game's host mounts them.
    private static AudioRoom NewRoom(int width, int height, ulong seed)
    {
        var r = new AudioRoom(width, height, seed: seed);
        Assert.NotNull(TgClone.Root);
        TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, System.Collections.Immutable.ImmutableArray.Create("strings/" + PIRATE_NAMES_FILE));
        return r;
    }

    /// A room with a station level, a powered area and a communications console, Dynamic's economy fired once.
    private static (AudioRoom R, Feed Feed, obj_machinery_computer_communications Console) Room(ulong seed)
    {
        var r = NewRoom(15, 11, seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        r.In(() =>
        {
            GLOB.station_levels_cache.len = 1;
            GLOB.station_levels_cache[1] = TRUE;
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            var room = (area)get_area(bob);
            room.requires_power = FALSE; // the toy room has no APC
            GLOB.the_station_areas = Dm.list(room.type);
        });
        var console = Place<obj_machinery_computer_communications>(r, 6, 8);
        r.Step(Second);
        for (int i = 0; i < 30 && r.In(() => SSeconomy.times_fired) < 1; i++)
            r.Step(Second);
        return (r, feed, console);
    }

    private static float Budget(AudioRoom r) => r.In(() => SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance);

    /// tg's payoff (dynamic_ruleset_midround.dm:131): 80% of the cargo budget in whole thousands, at least PAYOFF_MIN.
    private static float Payoff(float budget) => Math.Max(PAYOFF_MIN, MathF.Floor(budget * 0.8f / 1000) * 1000);

    [Fact]
    public void The_pirates_types_are_live_and_the_two_rulesets_have_tg_numbers()
    {
        var r = NewRoom(9, 9, 19850);
        foreach (Type t in new[]
        {
            typeof(datum_antagonist_pirate), typeof(datum_team_pirate), typeof(datum_objective_loot), typeof(datum_pirate_gang_siren),
            typeof(datum_pirate_gang_medieval), typeof(datum_dynamic_ruleset_midround_pirates), typeof(datum_dynamic_ruleset_midround_pirates_heavy),
            typeof(datum_outfit_pirate_space_captain), typeof(datum_outfit_pirate_siren), typeof(datum_outfit_pirate_medieval_warlord),
            typeof(obj_effect_mob_spawn_ghost_role_human_pirate_captain), typeof(obj_effect_mob_spawn_ghost_role_human_pirate_skeleton_gunner),
            typeof(obj_effect_mob_spawn_ghost_role_human_pirate_siren_vocalist), typeof(obj_effect_mob_spawn_ghost_role_human_pirate_lustrous_captain),
        })
            Assert.False(InertSeam.IsInertType(t), t.Name + " is inert");

        var light = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_pirates>());
        var heavy = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_pirates_heavy>());
        Assert.Equal(3f, Convert.ToSingle(light.weight));
        Assert.Equal(15f, Convert.ToSingle(light.min_pop));
        Assert.Equal(3f, Convert.ToSingle(heavy.weight));
        Assert.Equal(25f, Convert.ToSingle(heavy.min_pop));
        Assert.Equal(0f, Convert.ToSingle(light.min_antag_cap));
        // each ruleset draws from its own pool: the five light gangs, the four heavy ones
        Assert.Equal(new[] { "Rogues", "Silverscales", "The Grey Tide", "Geode Scavengers", "Siren Shimai" }.Order(),
            r.In(() => Dm.each<datum_pirate_gang>(light.pirate_pool).Select(g => g.name).Order().ToList()));
        Assert.Equal(new[] { "Skeleton Pirates", "Restless Ex-Pharmacists", "Space IRS Agents", "Medieval Warmongers" }.Order(),
            r.In(() => Dm.each<datum_pirate_gang>(heavy.pirate_pool).Select(g => g.name).Order().ToList()));
        // a gang names its ship from its pool of strings/pirates.json
        var skeletons = r.In(() => Dm.@new<datum_pirate_gang_skeletons>());
        Assert.False(string.IsNullOrEmpty(Dm.str(skeletons.ship_name)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_threat_reaches_the_console_and_paying_it_sends_the_gang_away()
    {
        var (r, feed, console) = Room(19851);
        r.In(() => SSeconomy.get_dep_account(ACCOUNT_CAR).adjust_money(40000));
        float payoff = Payoff(Budget(r));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_pirates>());
        var gang = r.In(() => Dm.@new<datum_pirate_gang_rogues>());
        r.Command(() => Waiting.Detach(ruleset.send_pirate_threat(Dm.list(gang))));
        r.Step(5 * Second);
        Assert.True(feed.Any("Incoming subspace communication. Secure channel opened at all communication consoles."));
        var message = r.In(() => Dm.each<datum_comm_message>(console.messages).Single());
        Assert.Equal("Sector protection offer", r.In(() => Dm.str(message.title)));
        Assert.Contains("this is the " + Dm.str(gang.ship_name), r.In(() => Dm.str(message.content)));
        Assert.Contains(Dm.str(payoff), r.In(() => Dm.str(message.content)));
        Assert.Equal(new[] { "Purchase Insurance.", "Reject Offer." }, r.In(() => Dm.each(message.possible_answers).Select(Dm.str).ToList()));

        // the console's answer: Purchase Insurance.
        float before = Budget(r);
        r.In(() =>
        {
            message.answered = 1;
            message.answer_callback.InvokeAsync();
        });
        r.Step(Second);
        Assert.True(feed.Any("Sweet, free cash."));
        Assert.Equal(1f, gang.paid_off);
        Assert.Equal(before - payoff, Budget(r));

        // two minutes on, a paid gang never comes
        r.Step(RESPONSE_MAX_TIME / 10 * Second + 35 * Second);
        Assert.Empty(r.In(() => Dm.each<obj_effect_mob_spawn_ghost_role_human_pirate>(Dm.world).ToList()));
        Assert.False(feed.Any("Open up;"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_rejected_an_underpaid_and_a_late_answer_each_get_the_gangs_line()
    {
        var (r, feed, _) = Room(19852);
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_pirates_heavy>());

        var skeletons = r.In(() => Dm.@new<datum_pirate_gang_skeletons>());
        var rejected = r.In(() => Dm.@new<datum_comm_message>("t", "c", Dm.list("We'll pay.", "We will not be extorted.")));
        r.In(() => rejected.answered = 2);
        r.Command(() => Waiting.Detach(ruleset.pirates_answered(rejected, skeletons, 20000, Dm.world.time)));
        r.Step(Second);
        Assert.True(feed.Any("Blimey! All hands on deck"));
        Assert.Equal(0f, skeletons.paid_off);

        // more than the budget holds: the payment fails
        var irs = r.In(() => Dm.@new<datum_pirate_gang_irs>());
        var underpaid = r.In(() => Dm.@new<datum_comm_message>("t", "c", Dm.list("a", "b")));
        r.In(() => underpaid.answered = 1);
        float before = Budget(r);
        r.Command(() => Waiting.Detach(ruleset.pirates_answered(underpaid, irs, before + 100000, Dm.world.time)));
        r.Step(Second);
        Assert.True(feed.Any("You filed your taxes incorrectly"));
        Assert.Equal(0f, irs.paid_off);
        Assert.Equal(before, Budget(r));

        // an answer after the two minutes
        var medieval = r.In(() => Dm.@new<datum_pirate_gang_medieval>());
        var late = r.In(() => Dm.@new<datum_comm_message>("t", "c", Dm.list("a", "b")));
        r.In(() => late.answered = 1);
        r.Command(() => Waiting.Detach(ruleset.pirates_answered(late, medieval, 20000, Dm.world.time - RESPONSE_MAX_TIME - 10)));
        r.Step(Second);
        Assert.True(feed.Any("YOU ARE ALREADY UNDER SIEGE YOU BUFFON"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_siren_shimai_send_another_gangs_threat_and_reveal_themselves_in_their_answers()
    {
        var r = NewRoom(9, 9, 19853);
        var siren = r.In(() => Dm.@new<datum_pirate_gang_siren>());
        var message = r.In(() => Waiting.NoSleep(siren.generate_message(30000)) as datum_comm_message);
        var otherTitles = r.In(() => Dm.each<datum_pirate_gang>(GLOB.light_pirate_gangs).Concat(Dm.each<datum_pirate_gang>(GLOB.heavy_pirate_gangs))
            .Where(g => g is not datum_pirate_gang_siren).Select(g => g.threat_title).ToList());
        Assert.Contains(Dm.str(message.title), otherTitles);
        Assert.Contains("30000", Dm.str(message.content));
        Assert.Contains("You fell for it.", siren.response_received);
        Assert.Contains("Ankōru suru hima wa nai!", siren.arrival_announcement);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ghost_woken_in_a_pirate_sleeper_becomes_a_space_pirate_of_the_crew()
    {
        var r = NewRoom(11, 9, 19854);
        Feed feed = Listen(r);
        var captainPlayer = r.Join(3, 3, "Captain");
        var sleeper = Place<obj_effect_mob_spawn_ghost_role_human_pirate_captain>(r, 5, 5);
        r.Command(() => sleeper.create(captainPlayer));
        r.Step(2 * Second);
        var captain = r.In(() => Dm.each<mob_living_carbon_human>(locate(5, 5, 1)).Single());
        Assert.StartsWith("Renegade Leader ", Dm.str(captain.real_name));
        var antag = Assert.IsType<datum_antagonist_pirate>(r.In(() => captain.mind?.has_antag_datum(typeof(datum_antagonist_pirate))));
        Assert.True(r.In(() => Dm.truthy(captain.has_language(typeof(datum_language_piratespeak)))));
        Assert.IsType<obj_item_clothing_suit_space_pirate>(captain.wear_suit);
        Assert.IsType<obj_item_clothing_head_helmet_space_pirate>(captain.head);
        var card = Assert.IsAssignableFrom<obj_item_card_id>(captain.wear_id);
        Assert.Equal(captain.real_name, Dm.str(card.registered_name));
        var headset = Assert.IsAssignableFrom<obj_item_radio>(captain.ears);
        Assert.Equal((float)FREQ_SYNDICATE, Dm.num(headset.frequency));
        Assert.Contains(FACTION_PIRATE, r.In(() => Dm.each(captain.faction).Select(Dm.str).ToList()));
        Assert.Equal(NO_SENSORS, Dm.num(((obj_item_clothing_under)captain.w_uniform).has_sensor));
        Assert.Single(r.In(() => Dm.each<obj_structure_showcase_machinery_oldpod_used>(locate(5, 5, 1)).ToList()));
        Assert.True(feed.Any("The station refused to pay for your protection."));
        Assert.Contains(r.In(() => Dm.each<datum_objective>(antag.objectives).ToList()), o => o is datum_objective_loot);

        // a gunner joins the same crew
        var gunnerPlayer = r.Join(3, 6, "Gunner");
        var gunnerSleeper = Place<obj_effect_mob_spawn_ghost_role_human_pirate_gunner>(r, 7, 5);
        r.Command(() => gunnerSleeper.create(gunnerPlayer));
        r.Step(2 * Second);
        var gunner = r.In(() => Dm.each<mob_living_carbon_human>(locate(7, 5, 1)).Single());
        Assert.StartsWith("Rogue ", Dm.str(gunner.real_name));
        var gunnerAntag = Assert.IsType<datum_antagonist_pirate>(r.In(() => gunner.mind?.has_antag_datum(typeof(datum_antagonist_pirate))));
        Assert.Same(antag.crew, gunnerAntag.crew);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_medieval_skeleton_and_silverscale_sleepers_give_their_gifts_and_names()
    {
        var r = NewRoom(13, 9, 19855);
        mob_living_carbon_human Wake<T>(string key, int x) where T : obj_effect_mob_spawn_ghost_role_human_pirate
        {
            var player = r.Join(x, 2, key);
            var sleeper = Place<T>(r, x, 6);
            r.Command(() => sleeper.create(player));
            r.Step(2 * Second);
            return r.In(() => Dm.each<mob_living_carbon_human>(locate(x, 6, 1)).Single());
        }

        var footsoldier = Wake<obj_effect_mob_spawn_ghost_role_human_pirate_medieval>("Foot", 2);
        Assert.StartsWith("Footsoldier ", Dm.str(footsoldier.real_name));
        Assert.True(r.In(() => HAS_TRAIT(footsoldier, TRAIT_NOGUNS)));
        Assert.Contains(r.In(() => Dm.each<datum_action>(footsoldier.actions).ToList()), a => a is datum_action_cooldown_mob_cooldown_dash);
        Assert.IsType<obj_item_spear_military>(footsoldier.s_store);

        var warlord = Wake<obj_effect_mob_spawn_ghost_role_human_pirate_medieval_warlord>("Warlord", 4);
        Assert.NotNull(r.In(() => warlord.dna.check_mutation(typeof(datum_mutation_hulk_superhuman))));
        Assert.NotNull(r.In(() => warlord.dna.check_mutation(typeof(datum_mutation_gigantism))));
        Assert.False(r.In(() => HAS_TRAIT(warlord, TRAIT_NOGUNS)));

        var skeleton = Wake<obj_effect_mob_spawn_ghost_role_human_pirate_skeleton_captain>("Bones", 6);
        Assert.StartsWith("Captain ", Dm.str(skeleton.real_name));
        Assert.IsType<datum_species_skeleton>(skeleton.dna.species);

        var silverscale = Wake<obj_effect_mob_spawn_ghost_role_human_pirate_silverscale_captain>("Scale", 8);
        Assert.StartsWith("Old-guard ", Dm.str(silverscale.real_name));
        Assert.EndsWith("-Silverscale", Dm.str(silverscale.real_name));
        Assert.IsType<datum_species_lizard_silverscale>(silverscale.dna.species);
        Assert.IsType<obj_item_clothing_head_costume_crown>(silverscale.head);

        var tax = Wake<obj_effect_mob_spawn_ghost_role_human_pirate_irs_auditor>("Audit", 10);
        Assert.StartsWith("Head Auditor ", Dm.str(tax.real_name));
        Assert.IsType<obj_item_clothing_under_suit_charcoal>(tax.w_uniform);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_siren_wakes_hungover_from_her_pod_with_fish_organs()
    {
        var r = NewRoom(9, 9, 19856);
        var player = r.Join(2, 2, "Idol");
        var pod = Place<obj_effect_mob_spawn_ghost_role_human_pirate_siren>(r, 5, 5);
        r.Command(() => pod.create(player));
        r.Step(2 * Second);
        var siren = r.In(() => Dm.each<mob_living_carbon_human>(locate(5, 5, 1)).Single());
        Assert.StartsWith("Gitarisuto ", Dm.str(siren.real_name));
        Assert.IsType<datum_species_human_cerulean>(siren.dna.species);
        Assert.IsType<obj_item_organ_heart_carp>(r.In(() => siren.get_organ_slot(ORGAN_SLOT_HEART)));
        Assert.IsType<obj_item_organ_lungs_fish_amphibious>(r.In(() => siren.get_organ_slot(ORGAN_SLOT_LUNGS)));
        // the abyss pearl necklace keeps her fish tail while she is dry (the outfit dries her) and gives her legs instead
        var pearl = Assert.IsType<obj_item_clothing_neck_necklace_pearl_abyss>(siren.wear_neck);
        Assert.IsType<obj_item_organ_tail_fish_cerulean_abyss>(pearl.real_tail);
        Assert.Null(r.In(() => siren.get_organ_slot(ORGAN_SLOT_EXTERNAL_TAIL)));
        Assert.True(r.In(() => siren.mob_mood?.mood_events?["hungover"] is datum_mood_event_normal_hangover));
        Assert.Contains(Dm.str(siren.gender), new[] { FEMALE, PLURAL });
        Assert.IsType<obj_item_instrument_eguitar>(siren.back);
        r.In(() => { pod.uses = 0; pod.check_uses(); }); // as create_from_ghost spends its one use
        Assert.False(r.In(() => QDELETED(pod))); // the cloning pod stays (deletes_on_zero_uses_left is off)
        Assert.Equal("pod_0", pod.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_loot_objective_counts_the_cargo_hold_terminals_points()
    {
        var r = NewRoom(9, 9, 19857);
        var terminal = Place<obj_machinery_computer_piratepad_control>(r, 4, 4);
        var loot = r.In(() => Dm.@new<datum_objective_loot>());
        r.In(() => { loot.cargo_hold = terminal; loot.update_explanation_text(); });
        Assert.Contains("Acquire loot and store 50000 of credits worth in", Dm.str(loot.explanation_text));
        Assert.Equal(I18n.T("Nothing"), r.In(() => Dm.str(loot.loot_listing())));
        Assert.False(r.In(() => Dm.truthy(loot.check_completion())));
        r.In(() => terminal.points = 50000);
        Assert.True(r.In(() => Dm.truthy(loot.check_completion())));
        r.AssertNoRuntimes();
    }
}
