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
/// The revenant through the real server on MetaStation. A ghost volunteers and the live "Revenant" ruleset makes him a revenant at
/// one of its spawns (the station's corpses, then the morgue's trays, then the carp spawns): his client owns the spirit, gets its
/// objectives and the generic antagonist info window. A crewman beside it does not see it (it is on the observer layer), another
/// ghost does; revealed, the crewman sees it too. Walking into a wall, the spirit glides through it.
/// </summary>
public class RevenantGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public RevenantGameplayTests(ITestOutputHelper output) => _output = output;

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

    [MetaServerFact]
    public void On_MetaStation_a_ghost_becomes_the_revenant_unseen_by_the_crew_until_revealed_and_it_glides_through_a_wall()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19509, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player spirit = w.Join("Spirit");
        RealHeadlessWorld.Player watcher = w.Join("Watcher");
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        mob_living spiritBody = w.MobOf(spirit);
        mob_living watcherBody = w.MobOf(watcher);
        var chat = new List<string>();
        spirit.Client.ServerTextReceived += t => chat.Add(t.Html);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => { spiritBody.ghostize(Dm.FALSE); watcherBody.ghostize(Dm.FALSE); });
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "spirit"));
        mob watcherGhost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "watcher"));

        // the ruleset: tg's spawn pool (few corpses at round start, so the morgue's trays join it) and the body it makes there
        datum_dynamic_ruleset_midround_from_ghosts_revenant ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_revenant>());
        List<turf> spawns = In(w, () => Dm.each<turf>(ruleset.get_revenant_spawns()).ToList());
        Assert.NotEmpty(spawns);
        Assert.True(In(w, () => Dm.each<obj_structure_bodycontainer>(GLOB.bodycontainers).Any(c => spawns.Contains(get_turf(c) as turf))),
            "the morgue's trays are in the spawn pool");
        Do(w, () => Waiting.Detach(ruleset.prepare_for_role(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(2 * Second);
        mob_living_basic_revenant rev = In(w, () => Dm.each<mob_living_basic_revenant>(Dm.world).Single());
        Assert.Contains(In(w, () => get_turf(rev) as turf), spawns);
        Assert.Equal(rev.dm_id, spirit.Session.Replica.OwnEntity);
        Assert.NotNull(In(w, () => rev.mind.has_antag_datum(typeof(datum_antagonist_revenant))));
        Assert.IsType<datum_job_revenant>(rev.mind.assigned_role);
        Assert.Contains(chat, t => t.Contains("points of essence from humans.", StringComparison.Ordinal));
        Assert.NotNull(spirit.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoGeneric"));

        // unseen by the living crewman beside it, seen by a ghost
        turf beside = In(w, () => Dm.each<turf>(range(1, crewman)).Where(t => t is turf_open_floor && !Dm.truthy(t.density) && t != get_turf(crewman))
            .OrderBy(t => t.dm_id).First());
        Do(w, () =>
        {
            Waiting.NoSleep(rev.forceMove(beside));
            Waiting.NoSleep(watcherGhost.forceMove(get_turf(crewman)));
        });
        w.Run(Second);
        Assert.False(Sees(crew, rev.dm_id), "the living crewman does not see the revenant");
        Assert.True(Sees(watcher, rev.dm_id), "a ghost sees the revenant");

        Do(w, () => Waiting.NoSleep(rev.apply_status_effect(typeof(datum_status_effect_revenant_revealed), 5 * SECONDS)));
        w.Run(Second);
        Assert.True(Sees(crew, rev.dm_id), "revealed, the revenant is seen by the crewman");
        w.Run(6 * Second); // the reveal ends

        // a floor tile with a wall ahead and open floor behind it: walking forward, the spirit glides through the wall
        (float Dir, double Yaw)[] ways = { (Dm.NORTH, 0), (Dm.WEST, Math.PI / 2), (Dm.SOUTH, Math.PI), (Dm.EAST, -Math.PI / 2) }; // Godot's yaw
        (turf start, float dir, double yaw) = In(w, () =>
        {
            foreach (turf t in Dm.each<turf>(range(7, crewman)).OrderBy(t => t.dm_id))
            {
                if (t is not turf_open_floor)
                    continue;
                foreach ((float d, double y) in ways)
                    if (get_step(t, d) is turf_closed_wall wall && get_step(wall, d) is turf_open_floor)
                        return (t, d, y);
            }
            return ((turf)null, 0f, 0.0);
        });
        Assert.NotNull(start);
        Do(w, () => Waiting.NoSleep(rev.forceMove(start)));
        w.Run(2);
        (float sx, float sy) = In(w, () => (rev.x, rev.y));
        spirit.Yaw = yaw;
        spirit.Keys = MoveKeys.Forward;
        w.Run(2 * Second);
        spirit.Keys = MoveKeys.None;
        w.Run(3);
        (float fx, float fy) = In(w, () => (rev.x, rev.y));
        _output.WriteLine($"the revenant glided from ({sx},{sy}) to ({fx},{fy}), heading {dir}");
        float along = dir == Dm.NORTH ? fy - sy : dir == Dm.SOUTH ? sy - fy : dir == Dm.EAST ? fx - sx : sx - fx;
        Assert.True(along >= 2, "the revenant crossed the wall");

        Assert.Empty(runtimes);
    }
}
