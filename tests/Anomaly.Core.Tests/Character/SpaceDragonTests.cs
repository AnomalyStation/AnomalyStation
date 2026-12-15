using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The space dragon (space_fauna/space_dragon/, antagonists/space_dragon/): the mob, its fire breath that invigorates carp, its wing
/// buffet, its swallowing of corpses; the antagonist with its rift timer and its three rifts; the carp rift's charge, colours,
/// announcements and ghost carp; the "Space Dragon" midround ruleset; the carp DNA sampler that makes a dragon of its user.
/// </summary>
public class SpaceDragonTests
{
    private const int Second = 20;
 // ticks: tg's tick_lag is half a decisecond

    private static (AudioRoom R, mob_living_basic_space_dragon Dragon, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        Feed feed = Listen(r);
        r.Join(1, 9, "Witness"); // the visible messages reach players only
        var dragon = Place<mob_living_basic_space_dragon>(r, 5, 5);
        return (r, dragon, feed);
    }

    /// The dragon with a mind and its antagonist datum, as the midround ruleset makes it.
    private static datum_antagonist_space_dragon Antag(AudioRoom r, mob_living_basic_space_dragon dragon)
    {
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Dragon"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(dragon)));
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_space_dragon))));
        r.Step(Second);
        return Assert.IsType<datum_antagonist_space_dragon>(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_space_dragon))));
    }

    /// A rift of the dragon's on a tile, as its Summon Rift action leaves it.
    private static obj_structure_carp_rift Rift(AudioRoom r, datum_antagonist_space_dragon antag, int x, int y)
    {
        var rift = Place<obj_structure_carp_rift>(r, x, y);
        r.In(() =>
        {
            rift.dragon = antag;
            Dm.append(ref antag.rift_list, rift);
            antag.riftTimer = -1;
        });
        return rift;
    }

    /// Answers the newest open tgui window of that interface as its player's click would.
    private static void Answer(AudioRoom r, mob who, string iface, string choice)
    {
        r.Step(2);
        string window = r.In(() => Dm.str(Dm.each_cast<datum_tgui>(who.tgui_open_uis).Last(u => Dm.str(u.@interface) == iface).window.id));
        Act(r, who, window, "choose", ("choice", choice));
    }

    [Fact]
    public void A_dragon_is_live_with_tg_numbers_its_breath_and_its_wing_buffet()
    {
        var (r, dragon, _) = Room(19810);
        Assert.False(r.In(() => InertSeam.IsInert(dragon)));
        Assert.Equal(400f, Dm.num(dragon.maxHealth));
        Assert.Equal(35f, Dm.num(dragon.melee_damage_upper));
        Assert.Equal("spacedragon", dragon.icon_state);
        Assert.True(r.In(() => HAS_TRAIT(dragon, TRAIT_SPACEWALK) && HAS_TRAIT(dragon, TRAIT_HEALS_FROM_CARP_RIFTS)));
        Assert.IsType<datum_action_cooldown_mob_cooldown_fire_breath_carp>(dragon.fire_breath);
        Assert.IsType<datum_action_cooldown_mob_cooldown_wing_buffet>(dragon.buffet);
        Assert.Contains(dragon.fire_breath, r.In(() => Dm.each<datum_action>(dragon.actions).ToList()));
        Assert.Contains(dragon.buffet, r.In(() => Dm.each<datum_action>(dragon.actions).ToList()));
        // its overlay (the eyes and the fins, not tinted by the chosen colour), made when its player picks the colour
        r.In(() => dragon.update_appearance(UPDATE_OVERLAYS));
        var overlays = r.In(() => Dm.each(dragon.overlays).Select(o => Dm.str((o as IDmAppearance)?.icon_state)).ToList());
        Assert.Contains("spacedragon_overlay_base", overlays);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Its_fire_breath_burns_a_crewman_and_invigorates_a_carp_in_its_line()
    {
        var (r, dragon, feed) = Room(19811);
        var crewman = r.Dummy(7, 5);
        float before = r.In(() => Dm.num(crewman.get_fire_loss()));
        // a carp on the first tile of the line, placed as the dragon breathes: it does not keep still in the room
        mob_living_basic_carp carp = null;
        r.In(() =>
        {
            carp = Dm.@new<mob_living_basic_carp>(locate(6, 5, 1));
            Waiting.Detach(dragon.fire_breath.Trigger(null, null, locate(13, 5, 1)));
        });
        r.Step(2);
        Assert.NotNull(r.In(() => carp.has_status_effect(typeof(datum_status_effect_carp_invigoration))));
        Assert.Equal(0f, r.In(() => Dm.num(carp.get_fire_loss()))); // the breath does not burn a carp
        r.Step(3 * Second);
        Assert.True(r.In(() => Dm.num(crewman.get_fire_loss())) >= before + 30, "the breath's 30 burn damage");
        Assert.True(r.In(() => Dm.truthy(carp.get_filter("anger_glow"))), "the invigorated carp glows red");
        r.Step(9 * Second); // the invigoration lasts 8 seconds
        Assert.Null(r.In(() => carp.has_status_effect(typeof(datum_status_effect_carp_invigoration))));
        Assert.False(r.In(() => Dm.truthy(carp.get_filter("anger_glow"))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Its_wing_buffet_rises_slams_and_throws_and_paralyzes_the_crew_around()
    {
        var (r, dragon, feed) = Room(19812);
        var crewman = r.Dummy(7, 5);
        r.In(() => Waiting.Detach(dragon.buffet.Trigger()));
        r.Step(2);
        Assert.True(r.In(() => HAS_TRAIT(dragon, TRAIT_WING_BUFFET) && HAS_TRAIT(dragon, TRAIT_IMMOBILIZED)));
        Assert.Equal("spacedragon_gust", dragon.icon_state);
        r.Step((int)(1.2f * Second)); // the windup
        Assert.Equal("spacedragon_gust_2", dragon.icon_state);
        Assert.True(r.In(() => Dm.truthy(crewman.IsParalyzed())), "the gust paralyzes");
        Assert.True(feed.Any("is knocked back by the gust!"));
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/effects/gravhit.ogg");
        r.Step(Second); // the endlag (0.4 s at the first use)
        Assert.False(r.In(() => HAS_TRAIT(dragon, TRAIT_WING_BUFFET) || HAS_TRAIT(dragon, TRAIT_WING_BUFFET_TIRED)));
        Assert.Equal("spacedragon", dragon.icon_state);
        Assert.True(crewman.x > 7, "thrown away from the dragon");
        Assert.InRange(dragon.buffet.additional_endlag, 2.8f, 3f); // 3 deciseconds a use, less its decay of 0.05 a second
        r.AssertNoRuntimes();
    }

    [Fact]
    public void It_swallows_a_corpse_to_heal_and_spits_it_out_when_it_dies()
    {
        var (r, dragon, feed) = Room(19813);
        var corpse = r.Dummy(6, 5);
        r.In(() => Waiting.NoSleep(corpse.death()));
        r.In(() => Waiting.NoSleep(dragon.adjust_brute_loss(100)));
        r.In(() => Waiting.Detach(dragon.try_eat(corpse)));
        r.Step(4 * Second);
        Assert.Same(dragon, corpse.loc);
        Assert.Equal(75f, Dm.num(dragon.get_brute_loss())); // a quarter of the human's 100 health
        Assert.True(feed.Any("swallows"));
        r.In(() => Waiting.NoSleep(dragon.death()));
        r.Step(2);
        Assert.IsAssignableFrom<turf>(corpse.loc); // the content barfer
        Assert.Equal("spacedragon_dead", dragon.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_devastating_blast_takes_forty_to_seventy_five_percent_of_its_health_instead_of_gibbing_it()
    {
        var (r, dragon, _) = Room(19814);
        r.In(() => Waiting.NoSleep(EX_ACT(dragon, EXPLODE_DEVASTATE)));
        float brute = Dm.num(dragon.get_brute_loss());
        Assert.InRange(brute, 160f, 300f);
        Assert.False(QDELETED(dragon));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Its_antagonist_gets_the_rift_actions_wavespeak_and_an_objective_naming_its_rift_areas()
    {
        var (r, dragon, feed) = Room(19815);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_space_dragon)));
        Assert.False(InertSeam.IsInertType(typeof(datum_objective_summon_carp)));
        var antag = Antag(r, dragon);
        var actions = r.In(() => Dm.each<datum_action>(dragon.actions).ToList());
        Assert.Contains(actions, a => a is datum_action_innate_summon_rift);
        Assert.Contains(actions, a => a is datum_action_innate_locate_rift);
        Assert.Contains(actions, a => a is datum_action_innate_linked_speech);
        Assert.NotNull(antag.wavespeak);
        Assert.IsType<datum_job_space_dragon>(dragon.mind.assigned_role);
        var objective = Assert.IsType<datum_objective_summon_carp>(antag.objectives[1]);
        Assert.StartsWith("Summon 3 rifts in order to flood the station with carp. Your possible rift locations are:", objective.explanation_text);
        Assert.True(feed.Any("You have five minutes to find a safe location to place down the first rift."));
        Assert.True(r.In(() => Dm.truthy(dragon.has_faction(FACTION_CARP))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Without_a_rift_in_five_minutes_it_is_pulled_back_but_its_meal_is_left_behind()
    {
        var (r, dragon, feed) = Room(19816);
        var antag = Antag(r, dragon);
        var meal = r.Dummy(6, 5);
        r.In(() => Waiting.NoSleep(dragon.eat(meal)));
        Assert.Same(dragon, meal.loc);
        r.In(() => antag.riftTimer = antag.maxRiftTimer - 61);
        r.Step(3 * Second); // the dragon's Life ticks the timer every two seconds
        Assert.True(feed.Any("You have a minute left to summon the rift!"));
        r.In(() => antag.riftTimer = antag.maxRiftTimer - 1);
        r.Step(3 * Second);
        Assert.True(feed.Any("You've failed to summon the rift in a timely manner!"));
        Assert.True(QDELETED(dragon));
        Assert.False(QDELETED(meal));
        Assert.IsAssignableFrom<turf>(meal.loc);
        r.AssertNoRuntimes();
    }

    // tg: code/modules/unit_tests/dragon_expiration.dm:16 (/datum/unit_test/space_dragon_expiration), in the booted room (its
    // antagonist's hud reads the Master's runlevel): when its rift timer runs out the dragon is deleted, but not the mob it ate
    [Fact]
    public void Tgs_expiration_test_its_rift_timer_running_out_deletes_it_but_not_the_mob_it_ate()
    {
        var (r, dragon_time, _) = Room(19825);
        var to_be_consumed = r.Dummy(6, 5);
        datum_antagonist_space_dragon dragon_antag_datum = null;
        r.In(() =>
        {
            Waiting.NoSleep(dragon_time.mind_initialize());
            dragon_antag_datum = Waiting.NoSleep(dragon_time.mind.add_antag_datum(typeof(datum_antagonist_space_dragon))) as datum_antagonist_space_dragon;
            Waiting.NoSleep(dragon_time.eat(to_be_consumed));
            dragon_antag_datum.riftTimer = dragon_antag_datum.maxRiftTimer + 1;
            Waiting.NoSleep(dragon_antag_datum.rift_checks());
        });
        Assert.True(QDELETED(dragon_time), "The space dragon wasn't deleted after having its rift timer exceeded!");
        Assert.False(QDELETED(to_be_consumed), "After having its rift timer exceeded, the dragon deleted the dummy instead! The dragon should be dead prior to being deleted!");
        Assert.True(isturf(to_be_consumed.loc), "After having its rift timer exceeded, the dragon did not eject the dummy!");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Summon_rift_opens_a_rift_in_a_chosen_area_after_ten_seconds_and_spends_the_action()
    {
        var (r, dragon, feed) = Room(19817);
        var antag = Antag(r, dragon);
        var summon = antag.rift_ability;
        // outside the chosen areas: refused
        r.In(() => Waiting.Detach(summon.Trigger(dragon)));
        r.Step(2);
        Assert.Null(r.In(() => Dm.locate<obj_structure_carp_rift>(dragon.loc))); // "can't summon a rift here!"
        Assert.Same(summon, antag.rift_ability);
        // the room's area chosen
        r.In(() => Dm.append(ref antag.chosen_rift_areas, get_area(dragon)));
        r.In(() => Waiting.Detach(summon.Trigger(dragon)));
        r.Step(11 * Second);
        var rift = r.In(() => Dm.locate<obj_structure_carp_rift>(dragon.loc));
        Assert.NotNull(rift);
        Assert.Same(antag, rift.dragon);
        Assert.Contains(rift, r.In(() => Dm.each<obj_structure_carp_rift>(antag.rift_list).ToList()));
        Assert.Equal(-1f, antag.riftTimer);
        Assert.Null(antag.rift_ability);
        Assert.True(QDELETED(summon));
        Assert.Equal("carp_rift_carpspawn", rift.icon_state);
        Assert.Equal("#952CF4", Dm.str(rift.light_color)); // LIGHT_COLOR_PURPLE
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_rift_adds_a_carp_spawn_every_45_seconds_warns_at_half_charge_and_charged_turns_yellow_and_indestructible()
    {
        var (r, dragon, feed) = Room(19818);
        var antag = Antag(r, dragon);
        r.In(() => Dm.append(ref antag.chosen_rift_areas, get_area(dragon)));
        var rift = Rift(r, antag, 8, 5);
        r.In(() => { rift.carp_stored = 0; rift.icon_state = "carp_rift"; });
        r.In(() => rift.last_carp_inc = 44);
        r.Step(2 * Second);
        Assert.Equal(1f, rift.carp_stored);
        Assert.Equal("carp_rift_carpspawn", rift.icon_state);

        r.In(() => rift.time_charged = 149);
        r.Step(2 * Second);
        Assert.Equal(obj_structure_carp_rift.CHARGE_FINALWARNING, rift.charge_state);

        r.In(() => Waiting.NoSleep(dragon.adjust_brute_loss(150)));
        r.In(() => rift.time_charged = 299);
        r.Step(2 * Second);
        Assert.Equal(obj_structure_carp_rift.CHARGE_COMPLETED, rift.charge_state);
        Assert.Equal("carp_rift_charged", rift.icon_state);
        Assert.Equal(Dm.str(LIGHT_COLOR_DIM_YELLOW), Dm.str(rift.light_color));
        Assert.True(Dm.truthy(Dm.bitand(rift.resistance_flags, INDESTRUCTIBLE)));
        Assert.Equal(1f, antag.rifts_charged);
        Assert.IsType<datum_action_innate_summon_rift>(antag.rift_ability); // a new rift to summon
        Assert.Equal(0f, Dm.num(dragon.get_brute_loss())); // the rift's empowerment heals
        Assert.True(r.In(() => Dm.truthy(dragon.get_filter("anger_glow"))));
        Assert.DoesNotContain(r.In(() => get_area(rift)), r.In(() => Dm.each(antag.chosen_rift_areas).ToList()));
        r.Step(31 * Second); // the empowerment lasts 30 seconds
        Assert.False(r.In(() => Dm.truthy(dragon.get_filter("anger_glow"))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_rift_destroyed_before_its_charge_weakens_the_dragon_and_takes_its_other_rifts()
    {
        var (r, dragon, feed) = Room(19819);
        var antag = Antag(r, dragon);
        var rift = Rift(r, antag, 8, 5);
        var other = Rift(r, antag, 10, 5);
        r.In(() => qdel(rift));
        r.Step(2);
        Assert.True(feed.Any("A rift has been destroyed! You have failed, and find yourself weakened."));
        Assert.True(QDELETED(other));
        Assert.True(r.In(() => HAS_TRAIT(dragon, TRAIT_RIFT_FAILURE)));
        Assert.Equal(-1f, antag.riftTimer);
        Assert.Equal(0, r.In(() => Dm.length(antag.rift_list)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Three_charged_rifts_win_the_dragon_its_objective_and_make_its_rifts_endless()
    {
        var (r, dragon, feed) = Room(19820);
        var antag = Antag(r, dragon);
        var rift = Rift(r, antag, 8, 5);
        r.In(() => antag.rifts_charged = 3);
        r.Step(3 * Second);
        Assert.True(Dm.truthy(antag.objective_complete));
        Assert.True(Dm.truthy(r.In(() => ((datum_objective)antag.objectives[1]).check_completion())));
        Assert.Equal(999999f, rift.carp_stored);
        Assert.Equal(rift.max_charge, rift.time_charged);
        Assert.True(r.In(() => Dm.truthy(dragon.get_filter("anger_glow"))));
        string report = Dm.str(r.In(() => antag.roundend_report()));
        Assert.Contains("Station space has been reclaimed by the space carp!", report);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ghost_who_clicks_a_rift_becomes_a_carp_that_protects_it_and_the_rift_turns_blue_when_spent()
    {
        var (r, dragon, feed) = Room(19821);
        var antag = Antag(r, dragon);
        var rift = Rift(r, antag, 8, 5);
        var body = r.Join(10, 5, "Carpy");
        r.In(() => body.ghostize(FALSE));
        r.Step(2);
        mob ghost = r.In(() => Dm.each<mob_dead_observer>(world).Single(g => g.client != null));
        r.Command(() =>
        {
            mob caller = usr; // a ghost's click sets usr, which its examine (an inquisitive ghost's) queues as player input
            usr = ghost;
            try { Waiting.Detach(rift.attack_ghost(ghost as mob_dead_observer)); }
            finally { usr = caller; }
        });
        Answer(r, ghost, "AlertModal", "Yes");
        r.Step(Second);
        var carp = r.In(() => Dm.each<mob_living_basic_carp_advanced>(world).Single());
        Assert.NotNull(carp.client);
        var carpAntag = Assert.IsType<datum_antagonist_space_carp>(r.In(() => carp.mind.has_antag_datum(typeof(datum_antagonist_space_carp))));
        Assert.True(Dm.truthy(r.In(() => ((datum_objective)carpAntag.objectives[1]).check_completion())));
        Assert.Contains(carp.mind, r.In(() => Dm.each<datum_mind>(antag.carp).ToList()));
        Assert.Equal(0f, rift.carp_stored);
        Assert.Equal("carp_rift", rift.icon_state);
        Assert.Equal(Dm.str(LIGHT_COLOR_BLUE), Dm.str(rift.light_color));
        Assert.True(r.In(() => Dm.truthy(carp.faction_check_atom(dragon))));
        r.In(() => qdel(rift));
        r.Step(2);
        Assert.False(Dm.truthy(r.In(() => ((datum_objective)carpAntag.objectives[1]).check_completion())), "the rift is gone");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_space_dragon_ruleset_is_live_with_tg_numbers_and_makes_the_antagonist()
    {
        var (r, dragon, _) = Room(19822);
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_space_dragon)));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_space_dragon>());
        Assert.Equal(30f, Convert.ToSingle(ruleset.min_pop));
        Assert.Equal(1f, Convert.ToSingle(ruleset.max_antag_cap));
        Assert.Equal(5f, Dm.num(((DmList)ruleset.weight)[DYNAMIC_TIER_HIGH]));
        Assert.Equal(0f, Dm.num(((DmList)ruleset.weight)[DYNAMIC_TIER_LOW]));
        // the room has no carp spawn: no space spawn, so it cannot be picked
        Assert.False(Dm.truthy(r.In(() => ruleset.can_be_selected())));
        // with one, the body is made at it (DV1478)
        var spawn = Place<obj_effect_landmark_carpspawn>(r, 12, 9);
        var body = Assert.IsType<mob_living_basic_space_dragon>(r.In(() => ruleset.create_ruleset_body()));
        Assert.Same(spawn.loc, body.loc);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_carp_dna_sampler_turns_its_user_into_a_raging_space_dragon()
    {
        var r = new AudioRoom(15, 11, seed: 19823);
        Feed feed = Listen(r);
        var user = r.Join(5, 5, "Sampler");
        var sampler = r.In(() => Dm.@new<obj_item_dna_probe_carp_scanner>(user.loc));
        r.In(() => { Waiting.NoSleep(user.put_in_hands(sampler)); sampler.carp_dna_loaded = TRUE; });
        r.Command(() => Waiting.Detach(sampler.attack_self(user)));
        r.Step(16 * Second);
        var dragon = r.In(() => Dm.each<mob_living_basic_space_dragon>(world).Single());
        Assert.True(QDELETED(sampler));
        Assert.True(r.In(() => Dm.truthy(dragon.get_filter("anger_glow"))));
        Assert.True(r.In(() => Dm.truthy(dragon.has_movespeed_modifier(typeof(datum_movespeed_modifier_dragon_rage)))));
        Assert.NotNull(dragon.client);
        r.AssertNoRuntimes();
    }
}
