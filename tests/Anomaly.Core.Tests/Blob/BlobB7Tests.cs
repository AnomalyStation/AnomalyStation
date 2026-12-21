using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Blob;

/// <summary>
/// The blob's infection (blob_antag.dm:83-174, dynamic_ruleset_midround.dm:1225): the "Blob Infection" ruleset drafting a living crewman,
/// his Pop action (the core where he stands, the body gibbed, a timer that pops him anyway), the independent spore a cytology cell line
/// grows (blob_spore.dm:125) and the brain mob's blob_act. The toy room counts as a station level that allows blobs.
/// </summary>
public class BlobB7Tests
{
    private const int W = 25, H = 15;

    private static (AudioRoom R, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(W, H, seed: seed);
        Feed feed = Listen(r);
        r.In(() =>
        {
            GLOB.station_levels_cache.len = 1;
            GLOB.station_levels_cache[1] = TRUE;
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            var room = (area)get_area(locate(2, 2, 1));
            room.area_flags = Dm.bitor(room.area_flags, BLOBS_ALLOWED);
            GLOB.the_station_areas = Dm.list(room.type);
            SSshuttle.emergency = Dm.@new<obj_docking_port_mobile_emergency>(locate(1, H - 1, 1));
        });
        r.Step(Second);
        return (r, feed);
    }

    private static datum_action_innate_blobpop PopOf(AudioRoom r, mob_living_carbon_human host)
    {
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_living_blob>(SSdynamic.get_config()));
        r.In(() => Waiting.NoSleep(ruleset.assign_role(host.mind)));
        r.Step(4);
        var tag = r.In(() => host.mind.has_antag_datum(typeof(datum_antagonist_blob_infection)) as datum_antagonist_blob_infection);
        Assert.NotNull(tag);
        return r.In(() => tag.pop_action);
    }

    [Fact]
    public void TheInfectionRulesetIsLiveAndDraftsALivingCrewmanWhoGetsThePopAction()
    {
        foreach (Type type in new[]
        {
            typeof(datum_dynamic_ruleset_midround_from_living_blob), typeof(datum_antagonist_blob_infection),
            typeof(datum_action_innate_blobpop), typeof(mob_living_basic_blob_minion_spore_independent),
        })
            Assert.False(type.IsDefined(typeof(DmInertAttribute), inherit: false), type.Name + " is inert");

        var (r, feed) = Room(19810);
        mob_living_carbon_human host = r.Join(5, 5, "Host");
        mob_living_carbon_human other = r.Join(7, 5, "Other");
        r.In(() => host.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job));
        r.In(() => other.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job));
        r.In(() => Dm.append(ref host.client.prefs.be_special, ROLE_BLOB_INFECTION));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_living_blob>(SSdynamic.get_config()));
        Assert.Equal(30f, r.In(() => Dm.num(ruleset.min_pop)));
        Assert.Equal(3f, r.In(() => Dm.num(ruleset.get_weight(30, DYNAMIC_TIER_HIGH))));

        // the candidate is picked from the living who signed up for the role
        DmList valid = r.In(() => (DmList)Waiting.NoSleep(ruleset.trim_candidates(Dm.list(host, other))));
        Assert.Equal(new mob[] { host }, r.In(() => Dm.each_cast<mob>(valid).ToArray()));

        r.In(() => Waiting.NoSleep(ruleset.assign_role(host.mind)));
        r.Step(4);
        var tag = r.In(() => host.mind.has_antag_datum(typeof(datum_antagonist_blob_infection)) as datum_antagonist_blob_infection);
        Assert.NotNull(tag);
        // tg gives the infection the blob's objective, and a Pop action with the six-minute timer
        Assert.True(r.In(() => Dm.each(tag.objectives).Any(o => o is datum_objective_blob_takeover)));
        var pop = r.In(() => tag.pop_action);
        Assert.NotNull(pop);
        Assert.Same(host, r.In(() => pop.owner));
        Assert.True(r.In(() => Dm.truthy(Dm.@in(pop, host.actions))));
        Assert.Equal(3600f, r.In(() => Dm.num(pop.autoplace_time)));
        Assert.True(feed.Any("You will automatically pop and place your blob core in 6 minutes"));
        Assert.True(feed.Any("Use the pop ability to place your blob core!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void PoppingGibsTheHostMakesTheCoreWhereHeStoodAndHisMindBecomesTheOvermind()
    {
        var (r, _) = Room(19811);
        mob_living_carbon_human host = r.Join(8, 7, "Popper");
        datum_mind mind = r.In(() => host.mind);
        turf spot = r.In(() => get_turf(host));
        var pop = PopOf(r, host);

        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(pop.Activate()))));
        r.Step(4);

        mob_eye_blob om = r.In(() => mind.current as mob_eye_blob);
        Assert.NotNull(om);
        Assert.Equal(60f, r.In(() => Dm.num(om.blob_points)));
        Assert.True(r.In(() => Dm.truthy(om.placed)));
        Assert.Same(spot, r.In(() => get_turf(om.blob_core)));
        Assert.Contains(om, r.In(() => Dm.each_cast<mob_eye_blob>(GLOB.overminds).ToList()));
        // the antagonist's info button moves to the eye with the mind, as in tg
        Assert.Contains(r.In(() => Dm.each<datum_action>(om.actions).ToList()), a => a is datum_action_antag_info);
        // the body is gibbed
        Assert.True(r.In(() => host.gc_destroyed != null || host.stat == DEAD || host.loc == null));
        var tag = r.In(() => mind.has_antag_datum(typeof(datum_antagonist_blob_infection)) as datum_antagonist_blob_infection);
        Assert.True(r.In(() => Dm.truthy(tag.has_already_popped)));
        // an overmind (or a mind that has popped) never gets the action again
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(tag.apply_innate_effects()))));
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/music/antag/blobalert.ogg");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void PoppingOnAnInvalidSpotRefusesButTheTimerPutsTheCoreAtABlobstart()
    {
        var (r, feed) = Room(19812);
        turf start = r.In(() => locate(15, 9, 1));
        r.In(() => Dm.@new<obj_effect_landmark_blobstart>(start));
        mob_living_carbon_human host = r.Join(8, 7, "Doomed");
        datum_mind mind = r.In(() => host.mind);
        var pop = PopOf(r, host);

        // groundless: tg refuses a manual pop here and leaves the host as he is
        r.In(() => Waiting.NoSleep(locate(20, 4, 1).ChangeTurf(typeof(turf_open_space))));
        r.In(() => Waiting.NoSleep(host.forceMove(locate(20, 4, 1))));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(pop.Activate()))));
        Assert.True(feed.Any("You cannot place your core here!"));
        Assert.Same(host, r.In(() => mind.current));
        Assert.Empty(r.In(() => Dm.each_cast<mob_eye_blob>(GLOB.overminds).ToList()));

        // the timer pops him anyway, at a random blobstart
        r.Step(2 * 3600 + Second);
        r.AssertNoRuntimes();
        mob_eye_blob om = r.In(() => mind.current as mob_eye_blob);
        Assert.NotNull(om);
        Assert.True(feed.Any("you've been moved to a random location"));
        Assert.Same(start, r.In(() => get_turf(om.blob_core)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCytologyCellLineGrowsAnIndependentSporeThatAGhostCanTake()
    {
        var (r, feed) = Room(19813);
        var line = r.In(() => Dm.@new<datum_micro_organism_cell_line_blob_spore>());
        Assert.Equal(typeof(mob_living_basic_blob_minion_spore_independent), r.In(() => line.resulting_atom));

        var spore = r.In(() => Dm.@new<mob_living_basic_blob_minion_spore_independent>(locate(10, 7, 1)));
        r.Step(2);
        Assert.Equal("blobpod_independent", r.In(() => spore.icon_state));
        var control = r.In(() => spore.GetComponent(typeof(datum_component_ghost_direct_control)) as datum_component_ghost_direct_control);
        Assert.NotNull(control);
        Assert.Equal(ROLE_FREE_BLOB, r.In(() => Dm.str(control.ban_type)));
        Assert.NotNull(r.In(() => control.after_assumed_control));

        // taking it tells the new spore its place (tg's on_assumed_control)
        r.In(() => spore.on_assumed_control());
        Assert.True(feed.Any("You are a spore born free from the shackles of an overmind."));

        // dying leaves tg's loot
        r.In(() => Waiting.NoSleep(spore.death()));
        r.Step(2);
        Assert.True(r.In(() => Dm.each<obj_item_food_spore_sack_independent>(locate(10, 7, 1).contents).Any()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ABlobDoesNothingToABrainMob()
    {
        var (r, _) = Room(19814);
        var brain = r.In(() => Dm.@new<mob_living_brain>(locate(10, 7, 1)));
        var blob = r.In(() => Dm.@new<obj_structure_blob_normal>(locate(11, 7, 1)));
        float health = r.In(() => brain.health);
        r.In(() => Assert.Null(Waiting.NoSleep(brain.blob_act(blob))));
        Assert.Equal(health, r.In(() => brain.health));
        r.AssertNoRuntimes();
    }
}
