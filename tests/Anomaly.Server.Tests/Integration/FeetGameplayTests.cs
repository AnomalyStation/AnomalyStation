using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Server.Tests.Integration.BoxCollisionGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV2014 through the real server and a headless client: a run past a banana peel that lies in the same tile, then one over a peel.</summary>
public class FeetGameplayTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void PastAPeelNothingHappensAndOverItHeSlips(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 9, 7);
        using (w)
        {
            using (w.World.Enter())
            {
                GlobalProcs.REMOVE_TRAIT(me, Defines.TRAIT_GODMODE, "test");
                foreach ((int y, int right) in new[] { (9, 12), (11, -12), (15, 0) }) // 0.75 m to the east, to the west, and right in the way
                {
                    var peel = Dm.@new<obj_item_grown_bananapeel>(locate(9, y, 1));
                    (peel.pixel_x, peel.pixel_y) = (right, 0);
                }
            }
            w.Run(10);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Yaw = 0;
            p.Keys = MoveKeys.Forward;
            for (int i = 0; i < 200 && w.ServerState(p).Y < 13 * 256; i++)
                w.Run(1);
            Assert.False(Down(), "nobody slips on what he passes");
            Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
            for (int i = 0; i < 100 && !Down(); i++)
                w.Run(1);
            p.Keys = MoveKeys.None;
            Assert.True(Down(), "he slips on what he treads on");
            int fell = w.ServerState(p).Y - 15 * 256;
            w.Run(20 + 2 * latency);
            output.WriteLine($"slipped {fell / 128.0:F2} m from the peel's middle; corrections {p.Counters.Corrections - before.Corrections}, snaps {p.Counters.Snaps - before.Snaps}");
            Assert.InRange(fell, -70, 70);
            SameOnBothSides(w, p, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
        }

        bool Down()
        {
            using (w.World.Enter())
                return truthy(me.IsKnockdown());
        }
    }
}
