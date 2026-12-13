using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// On tg's multi-z debug map through the real server: a wheelchair rider who flies up a level while the gravity is off takes the chair along
/// (tg's living <c>zMove</c> hands the move to what the mob is buckled to), and both fall back down when the gravity returns. Before it, the
/// rider went up alone, still buckled to a chair one level below, and hung there.
/// </summary>
public class WheelchairZeroGLevelTests(ITestOutputHelper output)
{
    [Fact]
    public void A_wheelchair_rider_who_floats_up_a_level_comes_back_down_when_the_gravity_returns()
    {
        string maps = MultizDebugBreachTests.RepoMaps();
        if (maps == null)
            return;
        using RealHeadlessWorld w = MultizDebugBreachTests.Boot(maps);
        w.World.RuntimeErrorSink = e => output.WriteLine("RUNTIME: " + e.Message.Split('\n')[0]);
        RealHeadlessWorld.Player p = w.Join("Rider");
        var me = (mob_living_carbon_human)w.MobOf(p);
        obj_vehicle_ridden_wheelchair chair;
        using (w.World.Enter())
        {
            Waiting.NoSleep(me.forceMove(locate(13, 30, 7)));
            chair = Dm.@new<obj_vehicle_ridden_wheelchair>(me.loc);
            Waiting.NoSleep(chair.buckle_mob(me, Dm.TRUE));
        }
        w.Run(20);
        string State() { using (w.World.Enter()) return $"me z{me.z} ({me.x},{me.y}) buckled {me.buckled?.type} pos {me.body_position} flight {me.dm_flight} grav {me.gravity_state}; chair z{chair.z} ({chair.x},{chair.y}) flight {chair.dm_flight}"; }
        output.WriteLine("seated: " + State());
        Assert.Same(chair, In(w, () => me.buckled));

        void Gravity(float g)
        {
            using (w.World.Enter())
            {
                for (int z = 7; z <= 8; z++)
                    SSmapping.gravity_by_z_level[z] = g;
                foreach (turf t in new[] { (turf)locate(13, 30, 7), (turf)locate(13, 30, 8) })
                    t.force_no_gravity = g == 0 ? Dm.TRUE : Dm.FALSE;
                Waiting.NoSleep(me.refresh_gravity());
            }
        }
        Gravity(0);
        w.Run(20);
        output.WriteLine("weightless: " + State());

        p.Session.Keybinding(KeybindingCode.ZLevelUp);
        w.Run(40);
        p.Session.Keybinding(KeybindingCode.ZLevelUp, up: true);
        w.Run(20);
        output.WriteLine("after up: " + State());
        // tg's living zMove hands the level move to the chair: the chair and its rider go up together, the rider stays in it
        Assert.Equal(8, In(w, () => (int)me.z));
        Assert.Equal(8, In(w, () => (int)chair.z));
        Assert.Same(chair, In(w, () => me.buckled));

        Gravity(1);
        w.Run(100);
        output.WriteLine("gravity back: " + State());
        Assert.Equal(7, In(w, () => (int)chair.z));
        Assert.Equal(7, In(w, () => (int)me.z));
        Assert.Same(chair, In(w, () => me.buckled));
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }
}
