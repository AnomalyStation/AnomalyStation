using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Anomaly.Server.Replication;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Replication;

/// <summary>
/// Open space on the way to the clients (docs/ai/specs/replication.md section 8, protocol.md section 149): they have every tile that is anything but plain space, from the
/// tick it became that, and hear nothing of the others.
/// </summary>
public class OpenSpaceReplicationTests
{
    private const int Levels = 5, Second = 20;

    // A room on level 1 and levels 2 to 6 of open space over it, not linked with it.
    private static void Open(ReplicationWorld world, int levels = Levels)
    {
        using (world.World.Enter())
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1f, "station", Dm.list(Dm.kv(ZTRAIT_STATION, 1f))));
            SSmapping.z_level_to_stack = Dm.list(Dm.list(1f));
            Dm.@new<area_space_nearstation>();
            OpenSpace.Add("Open Space", levels, -2000, -2000, 2000, 2000);
        }
    }

    private static (V2Run Run, SessionView Client) Room(bool openFirst = false)
    {
        ReplicationWorld world = ReplicationWorld.Boot(size: 12, movers: 0, containers: 0, notTranslatedThrows: false);
        world.ScenarioOn = false;
        if (openFirst) Open(world);
        var run = new V2Run(world);
        SessionView client = run.Connect("alice", run.In(() => Dm.@new<mob_living_carbon_human>(locate(4, 4, 1))));
        if (!openFirst) Open(world);
        run.Step();
        return (run, client);
    }

    private static void Build(V2Run run, int x, int y, int z, Type type) => run.In(() => Waiting.Detach(locate(x, y, z).ChangeTurf(type)));

    // The replica against the world in a part of all open levels.
    private static void AssertSame(V2Run run, SessionView client, int west, int south, int east, int north)
    {
        for (int z = 2; z <= 1 + Levels; z++)
        {
            List<string> differences = run.In(() => V2Views.CellDifferences(client.Replica, run.World.World, west, south, east, north, z));
            Assert.True(differences.Count == 0, V2Views.Describe(run.World.World.Tick, differences));
        }
    }

    private static void AssertNoRuntimes(V2Run run) => Assert.True(run.World.Runtimes.Count == 0, run.World.Runtimes.FirstOrDefault()?.ToString());

    [Fact]
    public void Levels_of_open_space_reach_a_joined_client_in_a_few_bytes_and_a_late_one_the_same()
    {
        (V2Run run, SessionView client) = Room();
        Assert.Equal(1 + Levels, client.Replica.Cells.Levels);
        Assert.Empty(client.Replica.Cells.Blocks);
        Assert.InRange(run.LastFrame.MapGrowth.Length, 1, 2048);
        AssertSame(run, client, -20, -20, 40, 40);
        Assert.False(client.Replica.IsOutsideMap(-2000, 2000, 4));
        Assert.True(client.Replica.IsOutsideMap(-2001, 2000, 4));
        Assert.True(client.Replica.IsOutsideMap(-5, 4, 1)); // the room's own level keeps its edges

        SessionView late = run.Connect("bob", run.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1))));
        Assert.Equal(client.Replica.Cells.Grids, late.Replica.Cells.Grids);
        Assert.Empty(late.Replica.Cells.Blocks);
        AssertSame(run, late, -20, -20, 40, 40);
        AssertNoRuntimes(run);
    }

    [Fact]
    public void Space_that_was_open_before_the_first_client_is_in_its_join()
    {
        ReplicationWorld world = ReplicationWorld.Boot(size: 12, movers: 0, containers: 0, notTranslatedThrows: false);
        world.ScenarioOn = false;
        Open(world);
        using (world.World.Enter()) Waiting.Detach(locate(-31, 100, 3).ChangeTurf(typeof(turf_open_floor_plating)));
        world.Step();
        var run = new V2Run(world);
        SessionView client = run.Connect("alice", run.In(() => Dm.@new<mob_living_carbon_human>(locate(4, 4, 1))));
        Assert.NotEmpty(client.Replica.Cells.Blocks);
        Assert.Equal("/turf/open/floor/plating", client.Replica.TurfTypeAt(-31, 100, 3));
        AssertSame(run, client, -50, 80, -10, 120);
        AssertNoRuntimes(run);
    }

    [Fact]
    public void Who_flies_through_space_adds_nothing_to_what_the_clients_have()
    {
        (V2Run run, SessionView client) = Room();
        obj_item_wrench wrench = run.In(() => Dm.@new<obj_item_wrench>(locate(100, 100, 4)));
        run.Step();
        int least = int.MaxValue, most = 0;
        for (int i = 0; i < 60; i++)
        {
            run.In(() => Waiting.Detach(wrench.forceMove(locate(100 + i * 3, 100 - i * 4, 4))));
            run.Step();
            (least, most) = (Math.Min(least, run.LastFrame.Body.Length), Math.Max(most, run.LastFrame.Body.Length));
            Assert.True(client.Replica.TryGet(wrench.dm_id, out ReplicaEntity there));
            Assert.Equal((100 + i * 3, 100 - i * 4, 4), (there.State.X, there.State.Y, there.State.Z));
        }
        Assert.Empty(client.Replica.Cells.Blocks);
        Assert.InRange(most, least, least + 16); // the thing's place, whose coordinates grow
        AssertSame(run, client, 90, 60, 130, 110);
        AssertNoRuntimes(run);
    }

    [Fact]
    public void What_is_built_out_there_reaches_the_client_in_its_tick_with_the_light_round_it()
    {
        (V2Run run, SessionView client) = Room();
        Build(run, -404, 17, 4, typeof(turf_open_floor_plating));
        run.Step();
        Assert.Equal("/turf/open/floor/plating", client.Replica.TurfTypeAt(-404, 17, 4));
        Assert.False(client.Replica.ShapeAt(-404, 17, 4).Through);
        Assert.True(client.Replica.IsStarlit(-405, 17, 4));
        Assert.True(client.Replica.IsStarlit(-403, 18, 4));
        Assert.False(client.Replica.IsStarlit(-406, 17, 4));
        for (int i = 0; i < 6; i++) run.Step();
        AssertSame(run, client, -430, -10, -380, 45);
        // only the blocks with something in them: no whole rim, and nothing on the levels below
        Assert.All(client.Replica.Cells.Blocks, b => Assert.InRange(b.Z, 4, 5));

        SessionView late = run.Connect("bob", run.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1))));
        Assert.Equal(client.Replica.Cells.Blocks.Order(Places), late.Replica.Cells.Blocks.Order(Places));
        AssertSame(run, late, -430, -10, -380, 45);
        AssertNoRuntimes(run);
    }

    private static readonly Comparer<BlockAt> Places = Comparer<BlockAt>.Create((a, b) => (a.Z, a.Y, a.X).CompareTo((b.Z, b.Y, b.X)));

    [Fact]
    public void Over_a_roof_space_is_no_way_down_for_the_client_either()
    {
        (V2Run run, SessionView client) = Room();
        Build(run, 50, 50, 3, typeof(turf_closed_wall));
        run.Step();
        Assert.True(client.Replica.IsSolid(50, 50, 3));
        Assert.False(client.Replica.ShapeAt(50, 50, 4).Through); // one stands on the wall
        Assert.True(client.Replica.ShapeAt(51, 50, 4).Through);
        AssertSame(run, client, 40, 40, 60, 60);
        AssertNoRuntimes(run);
    }

    [Fact]
    public void A_block_whose_buildings_are_gone_is_left_out_of_the_next_join()
    {
        (V2Run run, SessionView client) = Room();
        obj_structure_lattice lattice = run.In(() => Dm.@new<obj_structure_lattice>(locate(200, 200, 4)));
        for (int i = 0; i < 6; i++) run.Step();
        Assert.False(client.Replica.ShapeAt(200, 200, 4).Through);
        Assert.NotEmpty(run.Replicator.ReadMapGrid().Blocks);
        run.In(() => qdel(lattice));
        for (int i = 0; i < 6; i++) run.Step();
        Assert.True(client.Replica.ShapeAt(200, 200, 4).Through);
        AssertSame(run, client, 180, 180, 220, 220);
        Assert.Empty(run.Replicator.ReadMapGrid().Blocks);
        Assert.NotEmpty(client.Replica.Cells.Blocks); // who was there keeps them, plain
        SessionView late = run.Connect("bob", run.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1))));
        Assert.Empty(late.Replica.Cells.Blocks);
        // and it comes back with the next thing that is built
        Build(run, 201, 201, 4, typeof(turf_closed_wall));
        run.Step();
        foreach (SessionView s in new[] { client, late })
            AssertSame(run, s, 180, 180, 220, 220);
        AssertNoRuntimes(run);
    }

    [Fact]
    public void What_is_there_already_in_new_levels_comes_with_them()
    {
        (V2Run run, SessionView client) = Room();
        run.In(() =>
        {
            OpenSpace.Add("More Space", 3, -100, -100, 100, 100);
            Waiting.Detach(locate(-60, 60, 1 + Levels + 2).ChangeTurf(typeof(turf_closed_wall)));
        });
        run.Step();
        Assert.Equal(2, client.Replica.Cells.Grids.Count);
        Assert.True(client.Replica.IsSolid(-60, 60, 1 + Levels + 2));
        Assert.False(client.Replica.IsLinkedBelow(1 + Levels + 1));
        for (int z = 1 + Levels + 1; z <= 1 + Levels + 3; z++)
            Assert.Empty(run.In(() => V2Views.CellDifferences(client.Replica, run.World.World, -80, 40, -40, 80, z)));
        AssertNoRuntimes(run);
    }

    [Fact]
    public void A_client_out_there_has_what_is_round_it_and_nothing_else()
    {
        ReplicationWorld world = ReplicationWorld.Boot(size: 12, movers: 0, containers: 0, notTranslatedThrows: false);
        world.ScenarioOn = false;
        Open(world, levels: 200);
        var run = new V2Run(world, interest: new InterestOptions { FarTiles = 16, FarLeaveTiles = 0, NearLeaveChunks = 0, HoldTicks = 2, RoomHoldTicks = 0 });
        SessionView client = run.Connect("alice", run.In(() => Dm.@new<mob_living_carbon_human>(locate(4, 4, 1))));
        obj At(int x, int y, int z) => run.In(() => Dm.@new<obj_item_wrench>(locate(x, y, z)));
        obj beside = At(-490, 700, 100), over = At(-500, 700, 103), far = At(-420, 700, 100), high = At(-500, 700, 160), home = At(8, 8, 1);
        void Fly(int x, int y, int z)
        {
            run.In(() => Waiting.Detach(client.Avatar.forceMove(locate(x, y, z))));
            for (int i = 0; i < 6; i++) run.Step();
        }
        void AssertHas(params obj[] there)
        {
            foreach (obj thing in new[] { beside, over, far, high, home })
                Assert.True(client.Replica.TryGet(thing.dm_id, out _) == there.Contains(thing), $"the wrench at {thing.x}, {thing.y}, {thing.z}");
        }
        for (int i = 0; i < 6; i++) run.Step();
        AssertHas(home);
        Fly(-500, 700, 100);
        AssertHas(beside, over);
        Fly(-425, 700, 100);
        AssertHas(far);
        Fly(-500, 700, 158);
        AssertHas(high);
        Fly(4, 4, 1);
        AssertHas(home);
        AssertNoRuntimes(run);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Whatever_is_built_and_torn_down_the_client_has_what_the_world_has(int seed)
    {
        (V2Run run, SessionView client) = Room();
        SessionView late = null;
        var rng = new Random(seed);
        Type[] types = [typeof(turf_open_floor_plating), typeof(turf_closed_wall), typeof(turf_open_floor_iron), typeof(turf_open_floor_engine)];
        for (int i = 0; i < 120; i++)
        {
            run.In(() =>
            {
                (int x, int y, int z) = (rng.Next(-24, 13), rng.Next(-24, 13), rng.Next(2, 2 + Levels));
                turf there = locate(x, y, z);
                switch (rng.Next(6))
                {
                    case 0:
                        Waiting.Detach(there.ScrapeAway(flags: CHANGETURF_INHERIT_AIR));
                        break;
                    case 1:
                        Dm.@new<obj_structure_lattice>(there);
                        break;
                    case 2:
                        Dm.@new<obj_item_wrench>(there);
                        break;
                    case 3:
                        CeilingSystem.Of(run.World.World).Set(x, y, z, rng.Next(2) == 0 ? default : CeilingState.Of(CeilingState.Plating));
                        break;
                    default:
                        Waiting.Detach(there.ChangeTurf(types[rng.Next(types.Length)]));
                        break;
                }
            });
            run.Step();
            if (i == 60) late = run.Connect("bob", run.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 6, 1))));
            if (i % 30 != 29) continue;
            for (int k = 0; k < 6; k++) run.Step();
            AssertSame(run, client, -40, -40, 28, 28);
            if (late != null) AssertSame(run, late, -40, -40, 28, 28);
        }
        for (int k = 0; k < 65 * Second; k++) run.Step(); // the tiles nobody needs are dropped, which changes nothing
        AssertSame(run, client, -40, -40, 28, 28);
        AssertNoRuntimes(run);
    }
}
