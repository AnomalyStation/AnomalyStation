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
/// The revenant (space_fauna/revenant/): the invisible spirit with its essence for health, its revealed, inhibited and paralyzed
/// statuses, its death into the glimmering residue that reforms it a minute later (the revenant prison), the harvest of a soul,
/// the jaunt's salt and blessed tiles, the camera obscura's flash and a cursed mirror's prison.
/// </summary>
public class RevenantTests
{
    private const int Second = 20; // ticks: tg's tick_lag is half a decisecond

    // tg's strings/revenant_names.json, which a revenant's name is picked from, as the server mounts it
    private static AudioRoom NamedRoom(ulong seed)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/revenant_names.json" });
        return r;
    }

    private static (AudioRoom R, mob_living_basic_revenant Rev, Feed Feed) Room(ulong seed)
    {
        var r = NamedRoom(seed);
        Feed feed = Listen(r);
        r.Join(2, 8, "Witness"); // the visible messages reach players only
        var rev = Place<mob_living_basic_revenant>(r, 5, 5);
        return (r, rev, feed);
    }

    private static void Reveal(AudioRoom r, mob_living_basic_revenant rev, float seconds = 10)
        => r.In(() => Waiting.NoSleep(rev.apply_status_effect(typeof(datum_status_effect_revenant_revealed), seconds * SECONDS)));

    [Fact]
    public void A_revenant_is_live_invisible_to_the_living_and_named_as_a_spirit()
    {
        var (r, rev, _) = Room(19490);
        Assert.False(r.In(() => InertSeam.IsInert(rev)));
        Assert.Equal((float)INVISIBILITY_REVENANT, rev.invisibility);
        Assert.Equal((float)INCORPOREAL_MOVE_JAUNT, rev.incorporeal_move);
        Assert.Contains(" of ", rev.name, StringComparison.Ordinal);
        Assert.True(r.In(() => isrevenant(rev)));
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_SIXTHSENSE) && HAS_TRAIT(rev, TRAIT_SEE_BLESSED_TILES)));
        Assert.True(r.In(() => Dm.@in(rev, GLOB.revenant_relay_mobs)));
        Assert.Equal("revenant_idle", rev.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Unrevealed_it_takes_no_damage_and_revealed_it_loses_essence_and_shows_its_revealed_state()
    {
        var (r, rev, _) = Room(19491);
        r.In(() => Waiting.NoSleep(rev.apply_damage(30)));
        Assert.Equal(75f, rev.essence);

        Reveal(r, rev);
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        Assert.Equal((float)INVISIBILITY_NONE, rev.invisibility);
        Assert.Equal(0f, rev.incorporeal_move);
        Assert.Equal("revenant_revealed", rev.icon_state);

        r.In(() => Waiting.NoSleep(rev.apply_damage(30)));
        Assert.Equal(45f, rev.essence);
        Assert.Equal(0f, rev.bruteloss);

        r.In(() => rev.remove_status_effect(typeof(datum_status_effect_revenant_revealed)));
        Assert.Equal((float)INVISIBILITY_REVENANT, rev.invisibility);
        Assert.Equal((float)INCORPOREAL_MOVE_JAUNT, rev.incorporeal_move);
        Assert.Equal("revenant_idle", rev.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Essence_regenerates_up_to_its_cap_but_not_while_inhibited()
    {
        var (r, rev, _) = Room(19492);
        rev.essence = 40;
        r.Step(4 * Second);
        Assert.True(rev.essence > 40 && rev.essence <= rev.max_essence, rev.essence.ToString());

        r.In(() => Waiting.NoSleep(rev.apply_status_effect(typeof(datum_status_effect_revenant_inhibited), 30 * SECONDS)));
        float held = rev.essence;
        r.Step(4 * Second);
        Assert.Equal(held, rev.essence);
        Assert.Equal(FALSE, r.In(() => rev.cast_check(5)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Killed_while_revealed_it_dissolves_into_residue_that_reforms_it_a_minute_later()
    {
        var (r, rev, feed) = Room(19493);
        Reveal(r, rev, 120);
        r.In(() => Waiting.NoSleep(rev.apply_damage(200)));
        Assert.Equal(TRUE, rev.dormant);
        Assert.True(feed.Any("lets out a waning screech"));

        r.Step(4 * Second);
        var residue = r.In(() => Dm.locate_type(typeof(obj_item_ectoplasm_revenant), locate(5, 5, 1))) as obj_item_ectoplasm_revenant;
        Assert.NotNull(residue);
        Assert.Same(residue, rev.loc);
        Assert.Equal(FALSE, residue.inert);

        // a minute later the residue reforms it; with no player in it and no ghost to take it, tg leaves inert dust instead
        r.Step(62 * Second);
        Assert.True(QDELETED(residue));
        Assert.True(feed.Any("suddenly rises into the air before fading away"));
        Assert.True(QDELETED(rev));
        r.AssertNoRuntimes();
        var dust = r.In(() => Dm.locate_type(typeof(obj_item_ectoplasm_revenant), locate(5, 5, 1))) as obj_item_ectoplasm_revenant;
        Assert.NotNull(dust);
        Assert.Equal(TRUE, dust.inert);
    }

    [Fact]
    public void Reforming_clears_its_statuses_and_hides_it_again()
    {
        var (r, rev, _) = Room(19500);
        Reveal(r, rev, 120);
        r.In(() => Waiting.NoSleep(rev.apply_status_effect(typeof(datum_status_effect_revenant_inhibited), 120 * SECONDS)));
        rev.dormant = TRUE;
        rev.alpha = 0;
        r.In(() => Waiting.NoSleep(rev.death_reset()));
        Assert.Equal(FALSE, rev.dormant);
        Assert.Equal(255f, rev.alpha);
        Assert.False(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED) || HAS_TRAIT(rev, TRAIT_REVENANT_INHIBITED)));
        Assert.Equal((float)INVISIBILITY_REVENANT, rev.invisibility);
        Assert.Equal((float)INCORPOREAL_MOVE_JAUNT, rev.incorporeal_move);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Scattering_the_residue_destroys_the_revenant_for_good()
    {
        var (r, rev, _) = Room(19494);
        Reveal(r, rev, 120);
        r.In(() => Waiting.NoSleep(rev.apply_damage(200)));
        r.Step(4 * Second);
        var residue = r.In(() => Dm.locate_type(typeof(obj_item_ectoplasm_revenant), locate(5, 5, 1))) as obj_item_ectoplasm_revenant;
        Assert.NotNull(residue);

        mob_living_carbon_human chaplain = r.Dummy(6, 5);
        r.In(() => Waiting.NoSleep(chaplain.put_in_hands(residue)));
        r.In(() => Waiting.NoSleep(residue.attack_self(chaplain)));
        Assert.True(QDELETED(residue));
        Assert.True(QDELETED(rev));
    }

    [Fact]
    public void Harvesting_a_corpse_beside_it_pays_essence_and_marks_the_soul_drained()
    {
        var (r, rev, feed) = Room(19495);
        mob_living_carbon_human body = r.Dummy(6, 5);
        r.In(() => Waiting.NoSleep(body.death()));
        float before = rev.essence;

        r.In(() => Waiting.Detach(rev.attempt_harvest(body)));
        r.Step(15 * Second);

        Assert.True(rev.essence > before, rev.essence.ToString());
        Assert.True(rev.essence_accumulated >= 15, rev.essence_accumulated.ToString());
        Assert.Equal(FALSE, rev.draining);
        Assert.True(feed.Any("slumps onto the ground"));

        object again = r.In(() => Waiting.NoSleep(rev.attempt_harvest(body)));
        Assert.Equal(FALSE, again);
        Assert.True(feed.Any("soul is dead and empty"));
    }

    [Fact]
    public void A_living_conscious_target_is_too_strong_to_harvest()
    {
        var (r, rev, feed) = Room(19496);
        mob_living_carbon_human awake = r.Dummy(6, 5);
        r.In(() => Waiting.Detach(rev.attempt_harvest(awake)));
        r.Step(Second);
        Assert.Equal(75f, rev.essence);
        Assert.True(feed.Any("soul is too strong to harvest"));
    }

    [Fact]
    public void The_jaunt_is_barred_by_salt_which_reveals_and_roots_it_and_by_blessed_floors()
    {
        var (r, rev, feed) = Room(19497);
        turf east = r.In(() => locate(6, 5, 1));
        Place<obj_effect_decal_cleanable_food_salt>(r, 6, 5);
        Assert.False(r.In(() => Waiting.NoSleep(client.jaunt_step(rev, east))));
        Assert.Same(r.In(() => locate(5, 5, 1)), rev.loc);
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_NO_TRANSFORM)));
        Assert.True(feed.Any("bars your passage"));

        turf north = r.In(() => locate(5, 6, 1));
        r.In(() => ADD_TRAIT(north, TRAIT_TURF_BLESSED, "test"));
        Assert.False(r.In(() => Waiting.NoSleep(client.jaunt_step(rev, north))));
        Assert.True(feed.Any("Holy energies block your path!"));

        turf west = r.In(() => locate(4, 5, 1));
        Assert.True(r.In(() => Waiting.NoSleep(client.jaunt_step(rev, west))));
        Assert.Same(west, rev.loc);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_null_rod_strike_inhibits_it_and_the_camera_obscura_reveals_it()
    {
        var (r, rev, feed) = Room(19498);
        r.In(() => SEND_SIGNAL_on(rev, COMSIG_LIVING_BANED, null, null));
        r.AssertNoRuntimes();
        Assert.True(r.In(() => Dm.truthy(rev._listen_lookup?[COMSIG_LIVING_BANED])), "not registered");
        Assert.True(r.In(() => rev.has_status_effect(typeof(datum_status_effect_revenant_inhibited)) != null), "no status");
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_INHIBITED)));

        var camera = Place<obj_item_camera_spooky>(r, 4, 5);
        r.In(() => Waiting.NoSleep(camera.steal_souls(Dm.list(rev))));
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_REVENANT_REVEALED)));
        Assert.True(r.In(() => HAS_TRAIT(rev, TRAIT_NO_TRANSFORM)));
        Assert.Equal("revenant_revealed", rev.icon_state);
    }

    [Fact]
    public void A_cursed_mirror_cackles_when_it_breaks_but_its_prison_is_empty_as_in_tg()
    {
        // tg's revenant_prison/Initialize returns before storing create_on_release, so a round-start cursed mirror makes no
        // revenant when it breaks; the port keeps that
        var r = NamedRoom(19499);
        Feed feed = Listen(r);
        r.Join(2, 8, "Witness");
        var mirror = Place<obj_structure_mirror>(r, 5, 6);
        r.In(() => Waiting.NoSleep(mirror.AddComponent(typeof(datum_component_revenant_prison), Dm.named("create_on_release", TRUE))));
        r.In(() => Waiting.NoSleep(mirror.atom_break()));
        r.Step(2);
        Assert.True(feed.Any("The revenant cackles as it escapes from"));
        Assert.Null(r.In(() => mirror.GetComponent(typeof(datum_component_revenant_prison))));
        Assert.Null(r.In(() => Dm.locate_type(typeof(mob_living_basic_revenant), get_turf(mirror))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Residue_scattered_beside_a_cozy_mirror_traps_the_revenant_in_it_with_mirror_talk()
    {
        var (r, rev, feed) = Room(19501);
        var mirror = Place<obj_structure_mirror>(r, 6, 6);
        r.In(() => ADD_TRAIT(mirror, TRAIT_COZY_REVENANT_HOME, INNATE_TRAIT));
        Reveal(r, rev, 120);
        r.In(() => Waiting.NoSleep(rev.apply_damage(200)));
        r.Step(4 * Second);
        var residue = r.In(() => Dm.locate_type(typeof(obj_item_ectoplasm_revenant), locate(5, 5, 1))) as obj_item_ectoplasm_revenant;
        Assert.NotNull(residue);

        mob_living_carbon_human chaplain = r.Dummy(5, 4);
        r.In(() => Waiting.NoSleep(chaplain.put_in_hands(residue)));
        r.In(() => Waiting.NoSleep(residue.attack_self(chaplain)));
        Assert.True(QDELETED(residue));
        Assert.Null(rev.gc_destroyed);
        Assert.Same(mirror, rev.loc);
        Assert.NotNull(r.In(() => mirror.GetComponent(typeof(datum_component_revenant_prison))));
        Assert.True(feed.Any("A dismal moan echoes"));
        Assert.Contains(Dm.each<object>(rev.actions), a => a is datum_action_mirror_talk);
        Assert.False(r.In(() => HAS_TRAIT(mirror, TRAIT_COZY_REVENANT_HOME)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Its_antagonist_has_an_essence_goal_that_follows_the_stolen_essence_and_a_fluff_goal()
    {
        var (r, rev, _) = Room(19508);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_revenant)));
        Assert.False(InertSeam.IsInertType(typeof(datum_objective_revenant)));
        Assert.False(InertSeam.IsInertType(typeof(datum_objective_revenant_fluff)));
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Spirit"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(rev)));
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_revenant))));
        r.Step(Second);
        var antag = r.In(() => mind.has_antag_datum(typeof(datum_antagonist_revenant))) as datum_antagonist_revenant;
        Assert.NotNull(antag);
        Assert.Equal(2, antag.objectives.len);
        var essence = Assert.IsType<datum_objective_revenant>(antag.objectives[1]);
        var fluff = Assert.IsType<datum_objective_revenant_fluff>(antag.objectives[2]);
        Assert.InRange(essence.target_amount, 350, 600);
        Assert.Equal($"Absorb {essence.target_amount} points of essence from humans.", essence.explanation_text);
        Assert.False(string.IsNullOrEmpty(fluff.explanation_text));
        Assert.True(Dm.truthy(r.In(() => fluff.check_completion())));

        Assert.False(Dm.truthy(r.In(() => essence.check_completion())));
        rev.essence_accumulated = essence.target_amount;
        Assert.True(Dm.truthy(r.In(() => essence.check_completion())));
        r.In(() => qdel(rev));
        Assert.False(Dm.truthy(r.In(() => essence.check_completion())), "a destroyed revenant has failed its goal");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_revenant_ruleset_is_live_with_tg_numbers_and_leaves_the_antagonist_to_the_spirit_itself()
    {
        var (r, rev, _) = Room(19509);
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_revenant)));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_revenant>());
        Assert.Equal(5f, Convert.ToSingle(ruleset.weight));
        Assert.Equal(10f, Convert.ToSingle(ruleset.min_pop));
        Assert.Equal(10f, ruleset.required_station_corpses);
        // the room has no station level: no corpse counts, and the spawns fall back on the carp spawns
        Assert.False(Dm.truthy(r.In(() => ruleset.can_be_selected())));
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Spirit"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(rev)));
        r.In(() => Waiting.Detach(ruleset.assign_role(mind)));
        r.Step(Second);
        Assert.Null(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_revenant)))); // the revenant's Login gives it
        r.AssertNoRuntimes();
    }

    private static void SEND_SIGNAL_on(datum d, string sig, object a, object b) => d.SEND_SIGNAL(sig, Dm.list(d, a, b));
}
