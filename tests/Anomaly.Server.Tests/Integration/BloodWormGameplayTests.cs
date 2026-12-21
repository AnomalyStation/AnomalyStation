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
/// The blood worms through the real server on MetaStation: a worm player enters a corpse, the revived corpse becomes the player's body
/// (his client follows it) and he walks it with no correction of his prediction; when the body dies he is the worm again.
/// </summary>
public class BloodWormGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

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

    private static bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    [MetaServerFact]
    public void On_MetaStation_a_worm_player_enters_a_corpse_walks_it_and_is_the_worm_again_when_it_dies()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19992, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player corpse_player = w.Join("Corpse");
        RealHeadlessWorld.Player worm_player = w.Join("Worm");
        var corpse = (mob_living_carbon_human)w.MobOf(corpse_player);
        mob_living old_body = w.MobOf(worm_player);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        // a straight run of six clear floor tiles near the spawn: the worm and the corpse at its start
        turf start = In(w, () => Dm.each<turf>(range(12, old_body)).FirstOrDefault(t =>
            Enumerable.Range(0, 6).All(k => locate(t.x + k, t.y, t.z) is turf u && Clear(u))));
        Assert.NotNull(start);
        (int x, int y, int z) = In(w, () => ((int)start.x, (int)start.y, (int)start.z));
        Do(w, () => Waiting.NoSleep(corpse.forceMove(start)));
        mob_living_basic_blood_worm_hatchling worm = In(w, () => Dm.@new<mob_living_basic_blood_worm_hatchling>(start));
        Do(w, () => Waiting.NoSleep(old_body.mind.transfer_to(worm, Dm.TRUE)));
        Do(w, () => Waiting.NoSleep(corpse.death()));
        w.Run(Second);
        Assert.Same(worm, w.MobOf(worm_player));

        // the worm enters the corpse; the corpse is revived and the worm's player is in it
        Do(w, () => worm.enter_host(corpse));
        Do(w, () => Waiting.NoSleep(corpse.revive(Defines.ADMIN_HEAL_ALL)));
        w.Run(2 * Second);
        Assert.Same(corpse, w.MobOf(worm_player));
        Assert.Equal(corpse.dm_id, worm_player.Session.Replica.OwnEntity);
        Assert.True(In(w, () => Dm.truthy(worm.is_possessing_host)));

        // he walks the body east with no correction
        worm_player.Yaw = 0;
        w.Run(Second);
        var before = worm_player.Counters;
        worm_player.Keys = MoveKeys.Right;
        w.Run(2 * Second);
        worm_player.Keys = MoveKeys.None;
        w.Run(Second);
        Assert.True(w.ServerState(worm_player).TileX >= x + 1, "walked the host body");
        Assert.Equal(before.Corrections, worm_player.Counters.Corrections);
        Assert.Equal(before.Mismatches, worm_player.Counters.Mismatches);
        output.WriteLine($"the worm walked its host from x {x} to {w.ServerState(worm_player).TileX}");

        // the body dies: the player is the worm again, inside it
        Do(w, () => Waiting.NoSleep(corpse.death()));
        w.Run(2 * Second);
        Assert.Same(worm, w.MobOf(worm_player));
        Assert.Same(corpse, worm.loc);
        Assert.Empty(runtimes);
    }
}
