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
/// The space dragon through the real server on MetaStation. A ghost volunteers and the live "Space Dragon" ruleset makes him the dragon at
/// a space spawn: his client owns it, gets its objective naming five station areas and the generic antagonist info window. Its fire
/// breath burns a crewman in its line. In one of its chosen areas it opens a rift that the crew's client sees; charged, the rift turns
/// yellow, the station is told, and the dragon may summon its next rift.
/// </summary>
public class SpaceDragonGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public SpaceDragonGameplayTests(ITestOutputHelper output) => _output = output;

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

    private static bool Sees(RealHeadlessWorld.Player p, long id) => p.Session.Replica.Entities.Any(e => e.Id == id);

    /// A clear floor tile: open floor with nothing dense on it.
    private static bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.truthy(Waiting.NoSleep(t.is_blocked_turf(exclude_mobs: Dm.TRUE)));

    [MetaServerFact]
    public void On_MetaStation_a_ghost_becomes_the_space_dragon_breathes_fire_and_opens_a_rift_that_charges()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19824, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        mob_living volunteerBody = w.MobOf(volunteer);
        var chat = new List<string>();
        volunteer.Client.ServerTextReceived += t => chat.Add(t.Html);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));

        // the ruleset, as the Dynamic panel's execute runs it for a picked candidate
        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_space_dragon>());
        Assert.NotNull(In(w, () => find_space_spawn()));
        // its execute for the picked mind: the body (_dynamic_ruleset.dm:238), then the role (:344)
        async DmTask Execute(datum_mind mind)
        {
            await ruleset.prepare_for_role(mind);
            await ruleset.assign_role(mind);
        }
        Do(w, () => Waiting.Detach(Execute(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(2 * Second);
        mob_living_basic_space_dragon dragon = In(w, () => Dm.each<mob_living_basic_space_dragon>(Dm.world).Single());
        Assert.Equal(dragon.dm_id, volunteer.Session.Replica.OwnEntity);
        var antag = In(w, () => dragon.mind.has_antag_datum(typeof(datum_antagonist_space_dragon))) as datum_antagonist_space_dragon;
        Assert.NotNull(antag);
        Assert.IsType<datum_job_space_dragon>(dragon.mind.assigned_role);
        Assert.Equal(5, In(w, () => Dm.each<area>(antag.chosen_rift_areas).Count()));
        Assert.Contains(chat, t => t.Contains("Your possible rift locations are:", StringComparison.Ordinal));
        Assert.NotNull(volunteer.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoGeneric"));

        // the fire breath: the dragon on a clear tile, the crewman on the next one in its line
        (turf start, float dir) = In(w, () =>
        {
            foreach (turf t in Dm.each<turf>(range(10, crewman)).OrderBy(t => t.dm_id))
                foreach (float d in new[] { (float)Dm.EAST, Dm.WEST, Dm.NORTH, Dm.SOUTH })
                    if (Clear(t) && get_step(t, d) is turf a && Clear(a) && get_step(a, d) is turf b && Clear(b) && get_step(b, d) is turf c && Clear(c))
                        return (t, d);
            return ((turf)null, 0f);
        });
        Assert.NotNull(start);
        float burnBefore = 0;
        Do(w, () =>
        {
            Waiting.NoSleep(dragon.forceMove(start));
            Waiting.NoSleep(crewman.forceMove(get_step(start, dir)));
            burnBefore = Dm.num(crewman.get_fire_loss());
            Waiting.Detach(dragon.RangedAttack(get_step(get_step(get_step(start, dir), dir), dir)));
        });
        w.Run(3 * Second);
        float burnAfter = In(w, () => Dm.num(crewman.get_fire_loss()));
        _output.WriteLine($"the crewman's burn damage went from {burnBefore} to {burnAfter}");
        Assert.True(burnAfter >= burnBefore + 30, "the breath burns the crewman");

        // a rift in the first of its chosen areas, seen by the crewman beside it
        area chosen = In(w, () => Dm.each<area>(antag.chosen_rift_areas).First());
        turf spot = In(w, () => Dm.each<turf>(get_area_turfs(chosen) as DmList).Where(Clear).OrderBy(t => t.dm_id).First());
        Do(w, () =>
        {
            Waiting.NoSleep(dragon.forceMove(spot));
            Waiting.NoSleep(crewman.forceMove(Dm.each<turf>(range(2, spot)).First(t => t != spot && Clear(t))));
            Waiting.Detach(antag.rift_ability.Trigger(dragon));
        });
        w.Run(11 * Second);
        obj_structure_carp_rift rift = In(w, () => Dm.locate<obj_structure_carp_rift>(spot));
        Assert.NotNull(rift);
        Assert.Same(antag, rift.dragon);
        Assert.Equal("carp_rift_carpspawn", rift.icon_state);
        Assert.True(Sees(crew, rift.dm_id), "the crewman sees the rift");

        Do(w, () => rift.time_charged = 299);
        w.Run(2 * Second);
        Assert.Equal("carp_rift_charged", rift.icon_state);
        Assert.Equal(1f, antag.rifts_charged);
        Assert.IsType<datum_action_innate_summon_rift>(antag.rift_ability);
        Assert.Equal(4, In(w, () => Dm.each<area>(antag.chosen_rift_areas).Count()));

        Assert.Empty(runtimes);
    }
}
