using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A crewman on MetaStation is made a blob host by the "Blob Infection" ruleset and pops: the player's mob becomes the overmind's eye,
/// the core stands where he stood, and his body is gone.
/// </summary>
public class BlobInfectionGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [MetaServerFact]
    public void On_MetaStation_an_infected_crewman_pops_and_becomes_the_overmind()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19815, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Host");
        var me = (mob_living_carbon_human)w.MobOf(p);
        w.Run(4 * Second);

        // a clear floor tile in a station area allowing blobs, near a blob start landmark
        turf spot = In(w, () => Dm.each<turf>(GLOB.blobstart).SelectMany(s => Dm.each<turf>(range(6, s))).FirstOrDefault(t =>
            t is turf_open_floor && !Dm.truthy(t.density) && get_area(t) is area a && Dm.truthy(Dm.bitand(a.area_flags, Defines.BLOBS_ALLOWED))));
        Assert.NotNull(spot);
        (int x, int y, int z) = In(w, () => ((int)spot.x, (int)spot.y, (int)spot.z));
        In(w, () => { Waiting.NoSleep(me.forceMove(locate(x, y, z))); return 0; });
        w.Run(Second);

        datum_mind mind = In(w, () => me.mind);
        var pop = In(w, () =>
        {
            var ruleset = Dm.@new<datum_dynamic_ruleset_midround_from_living_blob>(SSdynamic.get_config());
            Waiting.NoSleep(ruleset.assign_role(mind));
            return ((datum_antagonist_blob_infection)mind.has_antag_datum(typeof(datum_antagonist_blob_infection))).pop_action;
        });
        w.Run(Second);
        Assert.NotNull(pop);
        In(w, () => { Waiting.NoSleep(pop.Trigger(me)); return 0; });
        w.Run(4 * Second);

        mob_eye_blob eye = In(w, () => Dm.each<mob_eye_blob>(GLOB.overminds).Single());
        Assert.Equal(eye.dm_id, p.Session.Replica.OwnEntity);
        Assert.True(p.Session.Overmind, "the client knows its mob is the overmind");
        (float cx, float cy) = In(w, () => (eye.blob_core.x, eye.blob_core.y));
        Assert.Equal((x, y), ((int)cx, (int)cy));
        Assert.True(In(w, () => me.gc_destroyed != null || me.stat == Defines.DEAD || me.loc == null));
        output.WriteLine($"the host at {x},{y} popped: the player's mob is now {eye.GetType().Name}");
    }
}
