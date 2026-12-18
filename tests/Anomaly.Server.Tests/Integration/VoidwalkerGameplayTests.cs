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
/// The voidwalker through the real server on MetaStation. A ghost volunteers and the live "Voidwalker" ruleset makes him the
/// voidwalker at a space spawn: his client owns it and gets AntagInfoVoidwalker. It passes through a station window. A crewman knocked
/// out in space is dragged off: he lands in the void (the lazy template loads) inside a wisp, voided, and his own client follows him
/// there.
/// </summary>
public class VoidwalkerGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public VoidwalkerGameplayTests(ITestOutputHelper output) => _output = output;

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
    public void On_MetaStation_a_ghost_becomes_the_voidwalker_passes_a_window_and_drags_a_crewman_into_the_void()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19940, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        mob_living volunteerBody = w.MobOf(volunteer);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));

        // the ruleset, as the Dynamic panel's execute runs it for a picked candidate
        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_voidwalker>());
        Assert.NotNull(In(w, () => find_space_spawn()));
        async DmTask Execute(datum_mind mind)
        {
            await ruleset.prepare_for_role(mind);
            await ruleset.assign_role(mind);
        }
        Do(w, () => Waiting.Detach(Execute(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(2 * Second);
        mob_living_basic_voidwalker walker = In(w, () => Dm.each<mob_living_basic_voidwalker>(Dm.world).Single());
        Assert.Equal(walker.dm_id, volunteer.Session.Replica.OwnEntity);
        Assert.NotNull(In(w, () => walker.mind.has_antag_datum(typeof(datum_antagonist_voidwalker))));
        Assert.True(In(w, () => isspaceturf(get_turf(walker))));
        Assert.NotNull(volunteer.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoVoidwalker"));

        // a station window between two open tiles: the voidwalker steps through it
        (turf before, obj_structure_window window, turf after, float dir) = In(w, () =>
        {
            foreach (obj_structure_window win in Dm.each<obj_structure_window_fulltile>(Dm.world).OrderBy(x => x.dm_id))
            {
                if (win.loc is not turf t || !Dm.truthy(is_station_level(t.z)))
                    continue;
                foreach (float d in new[] { (float)Dm.EAST, Dm.WEST, Dm.NORTH, Dm.SOUTH })
                    if (get_step(t, d) is turf_open a && !Dm.truthy(a.density) && Dm.locate_type(typeof(obj_structure), a) == null
                        && get_step(t, Dm.turn(d, 180)) is turf_open b && !Dm.truthy(b.density) && Dm.locate_type(typeof(obj_structure), b) == null)
                        return (b, win, a, d);
            }
            return ((turf)null, (obj_structure_window)null, (turf)null, 0f);
        });
        Assert.NotNull(window);
        Do(w, () => Waiting.NoSleep(walker.forceMove(before)));
        w.Run(Second);
        Do(w, () => Waiting.NoSleep(walker.Move(window.loc, dir)));
        w.Run(Second / 2);
        Do(w, () => Waiting.NoSleep(walker.Move(after, dir)));
        w.Run(Second / 2);
        Assert.Same(after, walker.loc);
        Assert.False(Dm.truthy(window.density));

        // a crewman knocked out on the voidwalker's space tile is dragged off into the void
        turf space = In(w, () => find_space_spawn() as turf);
        Do(w, () =>
        {
            Waiting.NoSleep(walker.forceMove(space));
            Waiting.NoSleep(crewman.forceMove(Dm.each<turf>(range(1, space)).First(t => t != space && isspaceturf(t))));
            Waiting.NoSleep(crewman.Unconscious(60 * Second));
        });
        w.Run(Second);
        Do(w, () => Waiting.Detach(walker.melee_attack(crewman, Dm.list(Dm.kv(LEFT_CLICK, "1")), ignore_cooldown: Dm.TRUE)));
        w.Run(8 * Second);
        Assert.True(Dm.truthy(In(w, () => crewman.has_trauma_type(typeof(datum_brain_trauma_voided)))));
        var wisp = Assert.IsType<obj_effect_wisp_mobile>(crewman.loc);
        Assert.IsType<area_centcom_voidwalker_void>(In(w, () => get_area(wisp)));
        Assert.Equal(3f, Dm.num(walker.conversions_remaining));
        _output.WriteLine($"the crewman is in the void at {In(w, () => Dm.str(Dm.text("[],[],[]", wisp.x, wisp.y, wisp.z)))}");

        Assert.Empty(runtimes);
    }
}
