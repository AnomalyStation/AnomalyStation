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
/// An overmind readapts to a new strain on MetaStation (the reroll menu's last step, set_strain) and a crewman standing in view sees
/// the blob tiles change to the new strain's colour, then to a second strain's.
/// </summary>
public class BlobStrainGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    [MetaServerFact]
    public void On_MetaStation_a_readapted_blob_changes_colour_for_a_crewman_in_view()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19800, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Crew");
        var me = (mob_living_carbon_human)w.MobOf(p);
        ReplicaWorld replica = p.Session.Replica;
        w.Run(4 * Second);

        // a straight run of five clear floor tiles in a station area (a blob off the station is drawn lighter) near a blob start
        // landmark: the crewman on the first, blob tiles on the third and fourth, the core on the fifth
        turf start = In(w, () => Dm.each<turf>(GLOB.blobstart).SelectMany(s => Dm.each<turf>(range(6, s))).FirstOrDefault(t =>
            Enumerable.Range(0, 5).All(k => locate(t.x + k, t.y, t.z) is turf u && Clear(u))));
        Assert.NotNull(start);
        (int x, int y, int z) = In(w, () => ((int)start.x, (int)start.y, (int)start.z));
        In(w, () => { Waiting.NoSleep(me.forceMove(locate(x, y, z))); return 0; });
        mob_eye_blob om = In(w, () =>
        {
            var eye = Dm.@new<mob_eye_blob>(locate(x + 4, y, z));
            Waiting.NoSleep(eye.set_strain(typeof(datum_blobstrain_reagent_replicating_foam)));
            Waiting.NoSleep(eye.place_blob_core(Defines.BLOB_FORCE_PLACEMENT, Dm.TRUE));
            eye.blob_core.strong_reinforce_range = 0; // (else it makes the tile beside it a strong blob, sooner or later)
            return eye;
        });
        var tiles = In(w, () => new[] { x + 2, x + 3 }.Select(tx => Dm.@new<obj_structure_blob_normal>(locate(tx, y, z), om)).ToArray());
        w.Run(2 * Second);

        uint ColourOf(obj_structure_blob b)
        {
            ReplicaEntity e = replica.Entities.Single(e => e.Id == b.dm_id);
            Assert.True(replica.TryGetAppearance(e.State.Appearance, out AppearanceEntry look));
            return look.Rgba;
        }

        Assert.All(tiles, b => Assert.Equal(0x7B5A57FFu, ColourOf(b)));
        // readapted to blazing oil (#B68D00): every tile the crewman sees changes
        In(w, () => { Waiting.NoSleep(om.set_strain(typeof(datum_blobstrain_reagent_blazing_oil))); return 0; });
        w.Run(2 * Second);
        Assert.All(tiles, b => Assert.Equal(0xB68D00FFu, ColourOf(b)));
        // and to the debris devourer (#8B1000)
        In(w, () => { Waiting.NoSleep(om.set_strain(typeof(datum_blobstrain_debris_devourer))); return 0; });
        w.Run(2 * Second);
        Assert.All(tiles, b => Assert.Equal(0x8B1000FFu, ColourOf(b)));
        output.WriteLine("the tiles went from #7B5A57 to #B68D00 to #8B1000 for the client");
    }
}
