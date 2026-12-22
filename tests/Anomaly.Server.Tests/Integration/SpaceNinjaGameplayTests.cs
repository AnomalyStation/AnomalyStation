using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The space ninja through the real server on MetaStation: a ghost volunteers and the live "Space Ninja" ruleset makes him a named
/// ninja at a space spawn in his ninja suit; his client owns the body and gets AntagInfoNinja.
/// </summary>
public class SpaceNinjaGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public SpaceNinjaGameplayTests(ITestOutputHelper output) => _output = output;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    [MetaServerFact]
    public void On_MetaStation_a_ghost_becomes_a_named_space_ninja_with_his_suit_and_window()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19898, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        mob_living volunteerBody = w.MobOf(volunteer);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));

        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_space_ninja>());
        Assert.NotNull(In(w, () => find_space_spawn()));
        async DmTask Execute(datum_mind mind)
        {
            await ruleset.prepare_for_role(mind);
            await ruleset.assign_role(mind);
        }
        Do(w, () => Waiting.Detach(Execute(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(5 * Second);
        var ninja = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.mind?.has_antag_datum(typeof(datum_antagonist_ninja)) != null));
        Assert.Equal(ninja.dm_id, volunteer.Session.Replica.OwnEntity);
        Assert.True(In(w, () => ninja.back is obj_item_mod_control_pre_equipped_ninja));
        Assert.NotNull(volunteer.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoNinja"));
        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void On_MetaStation_a_ninja_drains_an_apc_with_the_gloves_and_the_suit_charges()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19918, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        mob_living volunteerBody = w.MobOf(volunteer);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));
        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_space_ninja>());
        async DmTask Execute(datum_mind mind)
        {
            await ruleset.prepare_for_role(mind);
            await ruleset.assign_role(mind);
        }
        Do(w, () => Waiting.Detach(Execute(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(5 * Second);
        var ninja = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.mind?.has_antag_datum(typeof(datum_antagonist_ninja)) != null));
        var mod = In(w, () => (obj_item_mod_control)ninja.back);
        var hacker = In(w, () => Dm.locate<obj_item_mod_module_hacker>(mod.modules));
        Assert.NotNull(hacker);

        // stand next to a station APC that holds charge and half-empty the suit
        var apc = In(w, () => Dm.each<obj_machinery_power_apc>(Dm.world).First(a => a.cell != null && a.cell.charge > 0 && a.z == 1));
        Do(w, () =>
        {
            Waiting.NoSleep(mod.subtract_charge(Dm.num(mod.get_charge()) * 0.5f));
            turf stand = null;
            foreach (turf t in new[] { get_step(apc, 1), get_step(apc, 2), get_step(apc, 4), get_step(apc, 8) }.OfType<turf>())
                if (!Dm.truthy(t.density)) { stand = t; break; }
            Assert.NotNull(stand);
            Waiting.Detach(ninja.forceMove(stand));
        });
        w.Run(Second);
        float before = In(w, () => Dm.num(mod.get_charge()));
        Do(w, () => hacker.hack(ninja, apc, Dm.TRUE, Dm.list(Dm.kv(RIGHT_CLICK, "1"))));
        w.Run(40 * Second);
        Assert.True(In(w, () => Dm.num(mod.get_charge())) > before, "the APC's cell charged the suit");
        Assert.True(In(w, () => Dm.truthy(Dm.bitand(apc.obj_flags, EMAGGED))), "the drained APC is emagged");
        Assert.Empty(runtimes);
    }
}
