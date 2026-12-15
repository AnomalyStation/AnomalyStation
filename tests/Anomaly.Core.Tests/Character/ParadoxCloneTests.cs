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
/// The paradox clone (antagonists/paradox_clone/paradox_clone.dm): a copy of a crewmember set up as the clone gets the objectives to
/// kill the original and take their place, the paradox clone job, its suit sensors off and its messenger hidden; the "Paradox Clone"
/// midround ruleset (dynamic_ruleset_midround.dm:738) picks only conscious crewmembers with a client.
/// </summary>
public class ParadoxCloneTests
{
    private static (AudioRoom R, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed);
        mob_living_carbon_human alice = r.Join(4, 4, "Alice");
        r.In(() => (get_area(locate(4, 4, 1)) as area).requires_power = FALSE);
        r.In(() =>
        {
            alice.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_assistant)) as datum_job);
            Waiting.NoSleep(alice.equipOutfit(typeof(datum_outfit_job_assistant)));
        });
        r.Step(Second);
        return (r, alice);
    }

    [Fact]
    public void A_clone_set_up_from_its_original_must_kill_and_replace_them_unseen()
    {
        var (r, alice) = Room(19475);
        var clone = r.Join(6, 4, "Gina");
        datum_antagonist_paradox_clone antag = null;
        async DmTask Go()
        {
            antag = await clone.mind.add_antag_datum(typeof(datum_antagonist_paradox_clone)) as datum_antagonist_paradox_clone;
            await clone.equipOutfit(typeof(datum_outfit_job_assistant));
            await antag.setup_clone(alice.mind);
        }
        r.In(() => Waiting.Detach(Go()));
        r.Step(2);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_paradox_clone)));
        r.In(() =>
        {
            Assert.NotNull(antag);
            var objectives = Dm.each(antag.objectives).ToList();
            Assert.Equal(2, objectives.Count);
            var kill = Assert.IsType<datum_objective_accept_no_substitutes>(objectives[0]);
            Assert.Equal(alice.mind.name, Dm.str(kill.target_name));
            var replace = Assert.IsType<datum_objective_paradox_clone_replace>(objectives[1]);
            Assert.Contains("Take " + alice.mind.name + ", the Assistant's place.", replace.explanation_text);
            Assert.True(Dm.truthy(replace.check_completion())); // alive
            Assert.IsType<datum_job_paradox_clone>(clone.mind.assigned_role);
            var under = Assert.IsAssignableFrom<obj_item_clothing_under>(clone.w_uniform);
            Assert.Equal(SENSOR_OFF, Dm.num(under.sensor_mode));
            var pda = Dm.locate<obj_item_modular_computer_pda>(clone);
            if (pda != null)
                Assert.True(Dm.truthy(Dm.locate<datum_computer_file_program_messenger>(pda.stored_files)?.invisible ?? TRUE));
            Assert.Contains("A paradox clone appeared on the station!", Dm.str(antag.roundend_report_header()));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ruleset_clones_only_conscious_crewmembers_with_a_client()
    {
        var (r, alice) = Room(19476);
        var dummy = r.Dummy(6, 4); // no client
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_paradox_clone>());
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_paradox_clone)));
        r.In(() =>
        {
            Assert.Equal(5f, Dm.num(ruleset.weight));
            Assert.Equal(10f, Dm.num(ruleset.min_pop));
            Assert.InRange(Dm.num(ruleset.max_antag_cap), 1f, 2f); // a 20% bonus clone
            var candidates = Dm.each(ruleset.find_clone_candidates()).ToList();
            Assert.Contains(alice, candidates);
            Assert.DoesNotContain(dummy, candidates);
            Assert.Same(alice, ruleset.find_clone());
            Assert.Null(ruleset.create_ruleset_body());
        });
        r.In(() => Waiting.NoSleep(alice.Unconscious(20 * SECONDS)));
        r.Step(1);
        r.In(() => Assert.Empty(Dm.each(ruleset.find_clone_candidates())));
        r.AssertNoRuntimes();
    }
}
