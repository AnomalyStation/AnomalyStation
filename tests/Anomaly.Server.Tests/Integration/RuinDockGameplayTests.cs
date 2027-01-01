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
/// A ruin with a dock hangs in the station's own space, far over it or under it: a ship that waits on an empty level of that space docks there, and takes along who is in it.
/// </summary>
public class RuinDockGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private const string Dock = "whiteship_waystation";

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [MetaServerFact]
    public void A_ship_docks_at_a_ruin_in_open_space()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 1, TimeoutSteps = 20000 },
            MapJoinTests.MapConfig("metastation_tall", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Pilot");
        var me = (mob_living_carbon_human)w.MobOf(p);
        w.Run(2 * Second);

        // the ruin, should the round not have drawn it, and a ship on an empty level
        async DmTask Load()
        {
            if (SSshuttle.getDock(Dock) == null)
                await (await Dm.new_async<datum_map_template_ruin_space_waystation>()).load(locate(-150, -400, 1700) as turf, Dm.TRUE);
            float level = OpenSpace.EmptyLevel() ?? throw new InvalidOperationException("no open space");
            await (await Dm.new_async<datum_map_template_shuttle_hunter_space_cop>()).load(locate(100, 100, level) as turf);
        }
        In(w, () => { Waiting.Detach(Load()); return 0; });
        w.Run(3 * Second);
        var dock = In(w, () => SSshuttle.getDock(Dock)) as obj_docking_port_stationary;
        var ship = In(w, () => Dm.each<obj_docking_port_mobile>(SSshuttle.mobile_docking_ports).Single(s => Dm.str(s.shuttle_id).StartsWith("huntership", StringComparison.Ordinal)));
        Assert.NotNull(dock);
        In(w, () => Waiting.NoSleep(me.forceMove(ship.loc)));
        w.Run(Second);
        output.WriteLine(In(w, () => $"the ship at {ship.x},{ship.y},{ship.z}, the dock at {dock.x},{dock.y},{dock.z}, he at {me.x},{me.y},{me.z}"));
        Assert.NotEqual(In(w, () => (float)ship.z), In(w, () => (float)dock.z));
        int runtimes = w.World.RuntimeErrorCount;

        object result = null;
        async DmTask Go() => result = await SSshuttle.moveShuttle(ship.shuttle_id, Dock, Dm.FALSE);
        In(w, () => { Waiting.Detach(Go()); return 0; });
        w.Run(4 * Second);
        output.WriteLine(In(w, () => $"after: {Dm.str(result)}, the ship at {ship.x},{ship.y},{ship.z}, he at {me.x},{me.y},{me.z}"));
        Assert.Equal(DOCKING_SUCCESS, Dm.num(result));
        Assert.Same(dock, In(w, () => ship.get_docked()));
        Assert.Equal(In(w, () => (dock.x, dock.y, dock.z)), In(w, () => (ship.x, ship.y, ship.z)));
        Assert.Equal(In(w, () => (float)dock.z), In(w, () => (float)me.z));
        Assert.IsAssignableFrom<area_shuttle>(In(w, () => ((turf)me.loc).loc));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);

        // and his client is there too, on the floor of the ship
        Assert.Equal((int)me.z, p.Session.Prediction.Predicted.Z);
        Assert.StartsWith("/turf/open/floor", p.Session.Replica.TurfTypeAt((int)me.x, (int)me.y, (int)me.z));
    }
}
