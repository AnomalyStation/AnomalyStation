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
/// A player who has ghosted takes a blobbernaut from a factory through the real server on MetaStation (the poll's conclusion), and
/// walks it east through a blob tile: the blobbernaut has tg's PASSBLOB, so the walk is predicted by the client too, with no correction.
/// </summary>
public class BlobbernautGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    [MetaServerFact]
    public void On_MetaStation_a_ghost_takes_a_blobbernaut_and_walks_it_through_a_blob_tile()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19780, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Crew");
        var me = (mob_living_carbon_human)w.MobOf(p);
        ReplicaWorld replica = p.Session.Replica;
        w.Run(4 * Second);

        // A straight run of five clear floor tiles west to east near the crewman's spawn: the factory on the first, a blob tile on the
        // third and the core on the fifth.
        turf start = In(w, () => Dm.each<turf>(range(12, me)).FirstOrDefault(t =>
            Enumerable.Range(0, 5).All(k => locate(t.x + k, t.y, t.z) is turf u && Clear(u))));
        Assert.NotNull(start);
        (int x, int y, int z) = In(w, () => ((int)start.x, (int)start.y, (int)start.z));
        output.WriteLine($"the run starts at ({x},{y},{z})");
        mob_eye_blob om = In(w, () =>
        {
            var eye = Dm.@new<mob_eye_blob>(locate(x + 4, y, z));
            Waiting.NoSleep(eye.set_strain(typeof(datum_blobstrain_reagent_reactive_spines)));
            Waiting.NoSleep(eye.place_blob_core(Defines.BLOB_FORCE_PLACEMENT, Dm.TRUE));
            return eye;
        });
        var factory = In(w, () => Dm.@new<obj_structure_blob_special_factory>(locate(x, y, z), om));
        In(w, () => Dm.@new<obj_structure_blob_normal>(locate(x + 2, y, z), om));

        client player = In(w, () => me.client);
        In(w, () => me.ghostize(Dm.TRUE));
        w.Run(Second);
        var ghost = Assert.IsType<mob_dead_observer>(In(w, () => player.mob));
        In(w, () => { Waiting.NoSleep(om.on_poll_concluded(factory, ghost)); return 0; });
        w.Run(2 * Second);
        var naut = Assert.IsType<mob_living_basic_blob_minion_blobbernaut_minion>(In(w, () => player.mob));
        Assert.Same(naut, In(w, () => factory.blobbernaut));
        Assert.True((replica.ShapeAt(x + 2, y, z).Boxes[0].Passes & (int)Defines.PASSBLOB) != 0, "the client knows the blob cell");

        // it starts on its factory's tile and walks through the blob tile at x + 2 to x + 3
        p.Yaw = 0; // Right walks east
        var before = p.Counters;
        p.Keys = MoveKeys.Right;
        for (int i = 0; i < 4 * Second && w.ServerState(p).TileX < x + 3; i++)
            w.Run(1);
        p.Keys = MoveKeys.None;
        w.Run(Second);
        Assert.True(w.ServerState(p).TileX >= x + 3, "walked through the blob tile");
        Assert.Equal(before.Corrections, p.Counters.Corrections);
        Assert.Equal(before.Mismatches, p.Counters.Mismatches);
    }
}
