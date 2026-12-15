using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tests.Gaps.GapsHarness;

namespace Anomaly.Core.Tests.Syndicate;

/// <summary>
/// Dynamic's midround Obsession (any living crewman with a brain, an antagonist too, gets the obsession trauma), the roundstart
/// Nations (every department but the assistants a separatist nation, the United Nations' laws, no more midrounds or latejoins) and
/// the hidden Dynamic Tweak event (one or two more midrounds or latejoins, never past the shuttle's point of no return).
/// </summary>
public class DynamicObsessionNationsTests
{
    private static (AudioRoom R, mob_living_carbon_human[] Players) Room(ulong seed, params Type[] jobs)
    {
        var r = new AudioRoom(15, 9, seed: seed);
        var joined = new mob_living_carbon_human[jobs.Length];
        for (int i = 0; i < jobs.Length; i++)
            joined[i] = r.Join(2 + i, 4, "P" + (i + 1));
        r.In(() =>
        {
            for (int i = 0; i < jobs.Length; i++)
            {
                joined[i].mind.set_assigned_role(SSjob.get_job_type(jobs[i]) as datum_job);
                // the crew are the manifest's locked records (the obsession's target is picked from them)
                GLOB.manifest.inject(joined[i]);
            }
        });
        r.Step(Second);
        return (r, joined);
    }

    [Fact]
    public void The_three_are_live()
    {
        foreach (Type type in new[]
        {
            typeof(datum_dynamic_ruleset_midround_from_living_obsesed), typeof(datum_dynamic_ruleset_roundstart_nations),
            typeof(datum_job_department_assistant), typeof(datum_job_department_silicon),
            typeof(datum_round_event_control_dynamic_tweak), typeof(datum_round_event_dynamic_tweak),
        })
            Assert.False(Attribute.IsDefined(type, typeof(DmInertAttribute), inherit: false), type.Name + " is inert");
    }

    [Fact]
    public void Obsession_picks_a_living_crewman_with_a_brain_even_an_antagonist_and_gives_the_trauma()
    {
        var (r, p) = Room(19250, typeof(datum_job_assistant), typeof(datum_job_cook), typeof(datum_job_doctor), typeof(datum_job_station_engineer));
        r.In(() =>
        {
            foreach (mob who in p)
                Dm.append(ref who.client.prefs.be_special, ROLE_OBSESSED);
        });
        r.In(() => Waiting.NoSleep(p[1].mind.add_antag_datum(typeof(datum_antagonist_traitor))));
        var brain = r.In(() => (obj_item_organ_brain)p[3].get_organ_by_type(typeof(obj_item_organ_brain)));
        r.In(() =>
        {
            Waiting.NoSleep(brain.Remove(p[3]));
            Waiting.NoSleep(brain.forceMove(p[3].loc)); // the brain's own mob keeps the client: off nullspace
        });
        r.Step(4);

        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_living_obsesed>(SSdynamic.get_config()));
        DmList valid = r.In(() => (DmList)Waiting.NoSleep(ruleset.trim_candidates(Dm.list(p[0], p[1], p[2], p[3]))));
        // the traitor stays a candidate; the brainless one does not
        Assert.Equal(new mob[] { p[0], p[1], p[2] }, r.In(() => Dm.each_cast<mob>(valid).ToArray()));

        r.In(() => Waiting.NoSleep(ruleset.assign_role(p[0].mind)));
        r.Step(4);
        var trauma = r.In(() => p[0].has_trauma_type(typeof(datum_brain_trauma_special_obsessed)) as datum_brain_trauma_special_obsessed);
        Assert.NotNull(trauma);
        Assert.NotNull(r.In(() => trauma.obsession));
        Assert.True(r.In(() => Dm.truthy(p[0].mind.has_antag_datum(typeof(datum_antagonist_obsessed)))));
        // an obsessed one is never picked again
        valid = r.In(() => (DmList)Waiting.NoSleep(ruleset.trim_candidates(Dm.list(p[0], p[1], p[2]))));
        Assert.DoesNotContain(p[0], r.In(() => Dm.each_cast<mob>(valid).ToArray()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Nations_makes_the_departments_nations_under_the_united_nations_laws_and_ends_the_other_rulesets()
    {
        var (r, p) = Room(19251, typeof(datum_job_assistant), typeof(datum_job_station_engineer), typeof(datum_job_doctor), typeof(datum_job_cook));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_roundstart_nations>(SSdynamic.get_config()));
        r.In(() =>
        {
            Assert.Equal(0f, Dm.num(ruleset.get_weight(30, DYNAMIC_TIER_HIGH))); // weight 0: forced by an admin or the config
            foreach (object category in Dm.each(SSdynamic.rulesets_to_spawn))
                SSdynamic.rulesets_to_spawn[category] = 2;
            Waiting.NoSleep(ruleset.execute());
        });
        r.Step(4);

        r.In(() =>
        {
            foreach (object category in Dm.each(SSdynamic.rulesets_to_spawn))
                Assert.Equal(0f, Dm.num(SSdynamic.rulesets_to_spawn[category]));
            Assert.Equal(typeof(datum_ai_laws_united_nations), GLOB.round_default_lawset);
        });
        datum_antagonist_separatist Separatist(mob who) => r.In(() => who.mind.has_antag_datum(typeof(datum_antagonist_separatist)) as datum_antagonist_separatist);
        Assert.Null(Separatist(p[0])); // the assistants stay out
        var engineer = Separatist(p[1]);
        var doctor = Separatist(p[2]);
        var cook = Separatist(p[3]);
        Assert.NotNull(engineer);
        Assert.NotNull(doctor);
        Assert.NotNull(cook);
        Assert.Equal(3, new[] { engineer.nation, doctor.nation, cook.nation }.Distinct().Count());
        Assert.Same(r.In(() => SSjob.get_department_type(typeof(datum_job_department_engineering))), r.In(() => engineer.nation.department));
        // no department declares war at roundstart: one freeform objective each
        Assert.All(new[] { engineer, doctor, cook }, s => Assert.IsType<datum_objective_separatist_fluff>(r.In(() => Assert.Single(Dm.each<datum_objective>(s.nation.objectives).ToList()))));
        // the window's data
        DmList data = r.In(() => (DmList)Waiting.NoSleep(engineer.ui_static_data(p[1])));
        Assert.Equal(r.In(() => Dm.str(engineer.nation.name)), r.In(() => Dm.str(data["nation"])));
        Assert.Equal("AntagInfoSeparatist", r.In(() => Dm.str(engineer.ui_name)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_assistants_and_the_silicons_name_their_nations_their_own_way()
    {
        var (r, _) = Room(19252, typeof(datum_job_assistant));
        r.In(() =>
        {
            var silicon = (datum_job_department)SSjob.get_department_type(typeof(datum_job_department_silicon));
            Assert.Equal("United Nations", silicon.generate_nation_name());
            var assistants = Dm.@new<datum_job_department_assistant>();
            string name = assistants.generate_nation_name();
            Assert.Matches("^The (roving clans|barbaric tribes|tides|bandit kingdom|tribal society|marauder clans|horde) of [A-Z][a-z]+$", name);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_dynamic_tweak_adds_a_midround_or_a_latejoin_and_never_past_the_point_of_no_return()
    {
        var (r, _) = Room(19253, typeof(datum_job_assistant));
        var control = r.In(() => Dm.each<datum_round_event_control>(SSevents.control).OfType<datum_round_event_control_dynamic_tweak>().Single());
        r.In(() =>
        {
            Assert.InRange(control.max_occurrences, 0f, 2f); // tg's 1, plus or minus one at New
            control.max_occurrences = 1;
            control.earliest_start = 0;
            SSdynamic.antag_events_enabled = TRUE;
            Assert.True(Dm.truthy(control.can_spawn_event(1)));
            SSdynamic.antag_events_enabled = FALSE;
            Assert.False(Dm.truthy(control.can_spawn_event(1)));
            SSdynamic.antag_events_enabled = TRUE;
            SSshuttle.emergency = Dm.@new<obj_docking_port_mobile_emergency>(locate(14, 8, 1));
            SSshuttle.emergency.mode = SHUTTLE_DOCKED;
            Assert.False(Dm.truthy(control.can_spawn_event(1)));
            SSshuttle.emergency.mode = SHUTTLE_IDLE;
            Assert.True(Dm.truthy(control.can_spawn_event(1)));
            foreach (object category in Dm.each(SSdynamic.rulesets_to_spawn))
                SSdynamic.rulesets_to_spawn[category] = 0;
        });

        r.In(() => Waiting.Detach(control.run_event()));
        r.Step(5 * Second);
        r.In(() =>
        {
            float lights = Dm.num(SSdynamic.rulesets_to_spawn[LIGHT_MIDROUND]);
            float heavies = Dm.num(SSdynamic.rulesets_to_spawn[HEAVY_MIDROUND]);
            float latejoins = Dm.num(SSdynamic.rulesets_to_spawn[LATEJOIN]);
            Assert.All(new[] { lights, heavies, latejoins }, n => Assert.InRange(n, 0f, 1f));
            Assert.True(heavies == 1 || lights == 1, "a heavy when no light");
            Assert.True(latejoins == 1 || heavies == 1, "a latejoin when no heavy");
            Assert.Equal(0f, Dm.num(SSdynamic.rulesets_to_spawn[ROUNDSTART]));
            Assert.Equal(1f, control.occurrences);
        });
        r.AssertNoRuntimes();
    }
}
