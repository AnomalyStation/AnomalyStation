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
/// tg's blob tiles through the real server on MetaStation: a crewman walking at a blob tile stops at its edge, as on the server, with no
/// correction of his prediction (the cell's blob bit reaches the client), and once he has tg's PASSBLOB (as the blob's creatures do) he
/// walks through it, predicted too.
/// </summary>
public class BlobPassGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    [MetaServerFact]
    public void On_MetaStation_a_crewman_stops_at_a_blob_tile_and_with_PASSBLOB_walks_through_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19760, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Crew");
        var me = (mob_living_carbon_human)w.MobOf(p);
        ReplicaWorld replica = p.Session.Replica;
        w.Run(4 * Second);

        // A straight run of five clear floor tiles west to east near the crewman's spawn; he stands on the first, the blob is the third.
        turf start = In(w, () => Dm.each<turf>(range(12, me)).FirstOrDefault(t =>
            Enumerable.Range(0, 5).All(k => locate(t.x + k, t.y, t.z) is turf u && Clear(u))));
        Assert.NotNull(start);
        (int x, int y, int z) = In(w, () => ((int)start.x, (int)start.y, (int)start.z));
        output.WriteLine($"the run starts at ({x},{y},{z})");
        In(w, () => Waiting.NoSleep(me.forceMove(start)));
        p.Yaw = 0; // Right walks east
        In(w, () => Dm.@new<obj_structure_blob_normal>(locate(x + 2, y, z)));
        w.Run(Second);
        Assert.True((replica.ShapeAt(x + 2, y, z).Boxes[0].Passes & (int)Defines.PASSBLOB) != 0, "the client knows the blob cell");

        var before = p.Counters;
        p.Keys = MoveKeys.Right;
        w.Run(2 * Second);
        p.Keys = MoveKeys.None;
        w.Run(Second);
        Assert.Equal(x + 1, w.ServerState(p).TileX);
        Assert.Same(In(w, () => locate(x + 1, y, z)), In(w, () => me.loc));
        Assert.Equal(before.Corrections, p.Counters.Corrections);
        Assert.Equal(before.Mismatches, p.Counters.Mismatches);

        In(w, () => me.pass_flags = Dm.num(Dm.bitor(me.pass_flags, Defines.PASSBLOB)));
        w.Run(Second);
        var passing = p.Counters;
        p.Keys = MoveKeys.Right;
        for (int i = 0; i < 3 * Second && w.ServerState(p).TileX < x + 3; i++)
            w.Run(1);
        p.Keys = MoveKeys.None;
        w.Run(Second);
        Assert.True(w.ServerState(p).TileX >= x + 3, "walked through the blob tile");
        Assert.Equal(passing.Corrections, p.Counters.Corrections);
        Assert.Equal(passing.Mismatches, p.Counters.Mismatches);
    }
}
