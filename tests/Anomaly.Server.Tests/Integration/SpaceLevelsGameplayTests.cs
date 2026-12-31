using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The space levels through the real server on MetaStation with a headless client: the round makes tg's seven space ruin levels and
/// the empty one, links them with the station level and seeds the ruins; Mina, thrown off the station's west edge, drifts across the
/// edge and comes out on the neighbouring level, and her client follows her there.
/// </summary>
public class SpaceLevelsGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [MetaServerFact]
    public void Thrown_off_the_edge_a_player_comes_out_on_the_neighbouring_space_level()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 13671, TimeoutSteps = 20000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player mina = w.Join("Mina");
        var me = (mob_living_carbon_human)w.MobOf(mina);
        w.Run(2 * Second);
        int bootRuntimes = w.World.RuntimeErrorCount;

        // tg's levels: seven ruin levels and one empty one, crosslinked with the station. Where the levels lie in the grid is random and a
        // side with no level wraps to the station itself, so she leaves by the first side that has one
        (int ruinLevels, int spaceRuins) = In(w, () =>
        {
            DmList ruins = SSmapping.levels_by_trait(ZTRAIT_SPACE_RUINS) as DmList;
            return ((int)ruins.len, Dm.each<obj_effect_landmark_ruin>(GLOB.ruin_landmarks).Count(l => l.ruin_template is datum_map_template_ruin_space));
        });
        (string side, int dx, int dy, int next) = In(w, () => new[] { (TEXT_WEST, -1, 0), (TEXT_EAST, 1, 0), (TEXT_NORTH, 0, 1), (TEXT_SOUTH, 0, -1) }
            .Select(d => (d.Item1, d.Item2, d.Item3, (int)((datum_space_level)((datum_space_level)SSmapping.z_list[1]).neigbours[d.Item1]).z_value))
            .First(d => d.Item4 != 1));
        output.WriteLine($"ruin levels {ruinLevels}, space ruins {spaceRuins}, on side {side} of the station: level {next}");
        Assert.Equal(7, ruinLevels);
        Assert.True(spaceRuins > 0, "the round seeds space ruins");

        // into space just inside the station level's transition strip on that side, then thrown across it
        const int middle = 128;
        int size = In(w, () => (int)Dm.world.maxx);
        int way = dx + dy;
        int inside = way < 0 ? TRANSITIONEDGE + 4 : size - TRANSITIONEDGE - 3;
        turf Tile(int along, int z) => dx != 0 ? locate(along, middle, z) : locate(middle, along, z);
        int Along() => (int)(dx != 0 ? me.x : me.y);
        In(w, () =>
        {
            Assert.IsAssignableFrom<turf_open_space>(Tile(inside, 1));
            Waiting.NoSleep(me.forceMove(Tile(inside, 1)));
            return 0;
        });
        w.Run(2 * Second);
        In(w, () =>
        {
            Waiting.Detach(me.throw_at(Tile(way < 0 ? 1 : size, 1), 10, 1));
            return 0;
        });
        // she comes out at tg's arrival line on the far side of the neighbouring level, and the throw goes on there (tg's thrownthing keeps
        // its way across the level change)
        int arrivedAt = 0;
        for (int t = 0; t < 4 * Second && arrivedAt == 0; t++)
        {
            w.Run(1);
            arrivedAt = In(w, () => (int)me.z == next ? Along() : 0);
        }
        int arrival = way < 0 ? size - TRANSITIONEDGE - 1 : TRANSITIONEDGE + 2; // tg's x_pos_transition and y_pos_transition
        output.WriteLine($"came out at {arrivedAt}, the arrival line at {arrival}");
        Assert.InRange((arrivedAt - arrival) * way, 0, 2);
        w.Run(Second);
        (int along, int z) = In(w, () => (Along(), (int)me.z));
        output.WriteLine($"Mina at {along},{z}");
        Assert.Equal(next, z);
        Assert.True((along - arrivedAt) * way > 0, "the throw goes on the same way on the new level");

        // the client follows to the new level and has its turfs
        w.Run(Second);
        Assert.Equal(next, mina.Session.Prediction.Predicted.Z);
        Assert.NotNull(dx != 0 ? mina.Session.Replica.TurfTypeAt(along, middle, next) : mina.Session.Replica.TurfTypeAt(middle, along, next));
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    // A player drifting west off the tall MetaStation's lower deck crosses the edge to the neighbouring level and keeps drifting there
    // (tg's smooth_move counts the level change as a move), and the client follows.
    [MetaServerFact]
    public void Drifting_off_the_west_edge_a_player_keeps_drifting_on_the_neighbouring_space_level()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 13671, TimeoutSteps = 20000 },
            MapJoinTests.MapConfig("metastation_tall", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player mina = w.Join("Mina");
        var me = (mob_living_carbon_human)w.MobOf(mina);
        w.Run(2 * Second);
        int bootRuntimes = w.World.RuntimeErrorCount;
        int west = In(w, () => (int)((datum_space_level)((datum_space_level)SSmapping.z_list[OpenSpace.GroundLevel(w.World)]).neigbours[TEXT_WEST]).z_value);

        const int y = 128;
        In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(TRANSITIONEDGE + 6, y, OpenSpace.GroundLevel(w.World))));
            return 0;
        });
        w.Run(Second);
        In(w, () =>
        {
            Waiting.Detach(me.newtonian_move(270));
            return 0;
        });
        int arrivedX = 0;
        for (int t = 0; t < 4 * Second && arrivedX == 0; t++)
        {
            w.Run(1);
            arrivedX = In(w, () => (int)me.z == west ? (int)me.x : 0);
        }
        output.WriteLine("came out at x " + arrivedX);
        Assert.NotEqual(0, arrivedX);
        w.Run(2 * Second);
        (int x, int z, bool drifting) = In(w, () => ((int)me.x, (int)me.z, me.drift_handler != null));
        output.WriteLine($"Mina at {x},{z}, drifting {drifting}");
        Assert.Equal(west, z);
        Assert.True(drifting && x < arrivedX, "the drift goes on west on the new level");
        Assert.Equal(west, mina.Session.Prediction.Predicted.Z);
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
