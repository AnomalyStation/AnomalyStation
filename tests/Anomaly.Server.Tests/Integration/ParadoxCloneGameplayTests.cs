using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The paradox clone through the real server on MetaStation: the "Paradox Clone" midround ruleset, forced as tg's admin panel does,
/// picks Alice, a crewmember, and polls the ghosts for her clone; the ghost who signs up wakes in maintenance as Alice's double (her
/// name and look) with a toolbox in hand, a paradox clone whose objectives are to kill Alice and take her place.
/// </summary>
public class ParadoxCloneGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    private static void RunUntil(RealHeadlessWorld w, Func<bool> done, int seconds)
    {
        for (int i = 0; i < seconds * 4 && !In(w, done); i++)
            w.Run(Second / 4);
    }

    [MetaServerFact]
    public void The_forced_ruleset_makes_the_ghost_who_signs_up_a_double_of_a_crewmember()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19478, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        w.Run(Second);
        w.Run(Second); // the boot's last template loads
        int bootErr = w.Err.ToString().Length;

        var aliceMob = Assert.IsType<mob_living_carbon_human>(w.MobOf(alice));
        Assert.True(In(w, () => Dm.truthy(Dm.bitand(aliceMob.mind.assigned_role.job_flags, JOB_CREW_MEMBER))), "Alice is crew");
        client ginaClient = In(w, () => w.MobOf(gina).client);
        Do(w, () =>
        {
            Dm.append(ref ginaClient.prefs.be_special, ROLE_PARADOX_CLONE);
            ((mob)ginaClient.mob).ghostize(Dm.TRUE);
        });
        w.Run(2);
        Do(w, () => Waiting.Detach(SSdynamic.force_run_midround(typeof(datum_dynamic_ruleset_midround_from_ghosts_paradox_clone))));
        var ghost = Assert.IsType<mob_dead_observer>(In(w, () => ginaClient.mob));
        atom_movable_screen_alert_poll_alert alert = null;
        for (int i = 0; i < 20 && alert == null; i++)
        {
            w.Run(Second / 2);
            alert = In(w, () => Dm.each(ghost.alerts).Select(k => ghost.alerts[k]).OfType<atom_movable_screen_alert_poll_alert>().SingleOrDefault());
        }
        Assert.NotNull(alert);
        w.Run(2);
        Assert.True(gina.Session.Click(new ClickTarget(TargetKind.Screen, In(w, () => alert.dm_id), 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(4);

        RunUntil(w, () => ginaClient.mob is mob_living_carbon_human, 60);
        output.WriteLine("server errors:\n" + string.Join("\n", w.Err.ToString().Split('\n').TakeLast(30)));
        var clone = Assert.IsType<mob_living_carbon_human>(In(w, () => ginaClient.mob));
        w.Run(Second);
        Assert.NotSame(aliceMob, clone);
        Assert.Equal(In(w, () => Dm.str(aliceMob.real_name)), In(w, () => Dm.str(clone.real_name)));
        Assert.Contains(In(w, () => (object)get_turf(clone)), In(w, () => Dm.each<atom>(GLOB.generic_maintenance_landmarks).Select(l => (object)get_turf(l)).ToList())); // a maintenance spawn landmark
        Assert.Contains(In(w, () => Dm.each(clone.held_items).ToList()), i => i is obj_item_storage_toolbox_mechanical);
        var antag = Assert.IsType<datum_antagonist_paradox_clone>(In(w, () => clone.mind.has_antag_datum(typeof(datum_antagonist_paradox_clone))));
        Assert.IsType<datum_job_paradox_clone>(In(w, () => clone.mind.assigned_role));
        var objectives = In(w, () => Dm.each(antag.objectives).ToList());
        Assert.Contains(objectives, o => o is datum_objective_accept_no_substitutes);
        Assert.Contains(objectives, o => o is datum_objective_paradox_clone_replace r && r.explanation_text.Contains(In(w, () => Dm.str(aliceMob.real_name))));
        Assert.Contains(In(w, () => Dm.each<datum_dynamic_ruleset>(SSdynamic.executed_rulesets).ToList()), r => r is datum_dynamic_ruleset_midround_from_ghosts_paradox_clone);
        Assert.DoesNotContain("runtime", w.Err.ToString()[bootErr..]);
    }
}
