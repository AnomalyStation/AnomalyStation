using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Core.Tests.M4bAudio;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// The path maps of SSpathfinder (sssp.dm): the single source shortest path map around a mob, its distances against the jump point search's
/// path, the swarmed pathfind that caches and reuses a map, and the pass info comparison the cache relies on.
/// </summary>
public class PathMapTests
{
    // a 13x9 room with a wall across x = 6 from y = 1 to 7, so every route to the east side goes over the wall's top
    private static (AudioRoom, mob_living_basic_construct_proteon_hostile) WalledRoom(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        var mob = r.In(() => Dm.@new<mob_living_basic_construct_proteon_hostile>(locate(2, 4, 1)));
        r.In(() =>
        {
            for (int y = 1; y <= 7; y++)
                Waiting.NoSleep(locate(6, y, 1).ChangeTurf(typeof(turf_closed_wall)));
        });
        r.Step();
        return (r, mob);
    }

    private static void RunFor(AudioRoom r, float deciseconds)
    {
        float end = r.In(() => world.time) + deciseconds;
        while (r.In(() => world.time) < end)
            r.Step();
    }

    [Fact]
    public void A_path_maps_distances_match_the_jump_point_search_path_and_every_turf_leads_back_to_the_start()
    {
        var (r, mob) = WalledRoom(19360);
        datum_path_map map = null;
        r.In(() => Waiting.Detach(Build()));
        async DmTask Build() => map = await get_sssp(mob, 40) as datum_path_map;
        RunFor(r, 10);
        Assert.NotNull(map);
        r.In(() =>
        {
            Assert.Same(locate(2, 4, 1), map.start);
            Assert.Equal(0f, Dm.num(map.distances[1]));
            map.sanity_check(); // every turf's path back is as long as its distance says
            Assert.Equal(length(map.next_closest), length(map.distances));
            // the wall's turfs are not on the map, the far side is
            Assert.False(Dm.truthy(map.next_closest[locate(6, 3, 1)]));
            Assert.True(Dm.truthy(map.next_closest[locate(9, 4, 1)]));
        });
        r.AssertNoRuntimes();

        // The search never cuts a wall's corner, the jump point search with its diagonals left in does, and its clunky-diagonal removal only
        // checks one of a diagonal's two sides: a target's distance is at least both jump point paths' and equals them where no wall is near.
        foreach (var (x, y) in new[] { (9, 4), (11, 8), (4, 3), (4, 6), (7, 8) })
        {
            DmList free = null, clunky = null;
            r.In(() => Waiting.Detach(Find()));
            async DmTask Find()
            {
                atom end = r.In(() => locate(x, y, 1) as atom);
                free = await get_path_to(mob, end, 40, 0, Dm.list(), TRUE, null, FALSE, DIAGONAL_DO_NOTHING) as DmList;
                clunky = await get_path_to(mob, end, 40, 0, Dm.list(), TRUE, null, FALSE, DIAGONAL_REMOVE_CLUNKY) as DmList;
            }
            RunFor(r, 20);
            Assert.True(length(free) > 0 && length(clunky) > 0, $"jps found no path to {x},{y}");
            float distance = r.In(() => Dm.num(map.distances[map.next_closest.Find(locate(x, y, 1))]));
            Assert.True(distance >= length(free) - 1 && distance >= length(clunky) - 1, $"{x},{y}: distance {distance}, jps {length(free) - 1} and {length(clunky) - 1}");
            if (x == 4)
                Assert.Equal(length(free) - 1, distance);
            Assert.Equal(distance + 1, r.In(() => length(map.get_path_to(locate(x, y, 1)))));
        }
    }

    [Fact]
    public void A_path_map_stops_at_its_max_distance_and_turfs_in_range_lists_the_ring()
    {
        var (r, mob) = WalledRoom(19361);
        datum_path_map map = null;
        r.In(() => Waiting.Detach(Build()));
        async DmTask Build() => map = await get_sssp(mob, 3) as datum_path_map;
        RunFor(r, 10);
        Assert.NotNull(map);
        r.In(() =>
        {
            Assert.Equal(3f, Dm.num(map.distances[length(map.distances)]));
            Assert.False(Dm.truthy(map.next_closest[locate(6, 8, 1)]));
            DmList ring = map.turfs_in_range(3, 3);
            Assert.True(length(ring) > 0);
            foreach (turf t in Dm.each_cast<turf>(ring))
                Assert.Equal(3f, Dm.num(ring[t]));
            Assert.Null(map.turfs_in_range(4, 5)); // beyond the map's last distance
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_swarmed_pathfind_caches_its_map_and_a_second_request_reuses_it()
    {
        var (r, mob) = WalledRoom(19362);
        DmList first = null, second = null;
        r.In(() => Waiting.Detach(Find1()));
        async DmTask Find1() => first = await get_swarm_path_to(mob, r.In(() => locate(9, 4, 1) as atom), 40, 0, 600, Dm.list(), TRUE, null, FALSE) as DmList;
        RunFor(r, 10);
        Assert.True(length(first) > 1, "the swarmed path exists");
        r.In(() =>
        {
            Assert.Equal(1, length(SSpathfinder.source_to_maps[locate(9, 4, 1)]));
            Assert.Equal(FALSE, ((datum_path_map)((DmList)SSpathfinder.source_to_maps[locate(9, 4, 1)])[1]).building);
            Assert.Same(mob.loc, first[1]); // skip_first off: the path starts on the requester's own turf
            Assert.Same(locate(9, 4, 1), first[length(first)]);
        });

        r.In(() => Waiting.Detach(Find2()));
        async DmTask Find2() => second = await get_swarm_path_to(mob, r.In(() => locate(9, 4, 1) as atom), 40, 0, 600, Dm.list(), TRUE, null, FALSE) as DmList;
        RunFor(r, 10);
        r.In(() =>
        {
            Assert.Equal(1, length(SSpathfinder.source_to_maps[locate(9, 4, 1)])); // no second map was built
            Assert.Equal(length(first), length(second));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Pass_infos_compare_by_what_they_let_through()
    {
        var (r, mob) = WalledRoom(19363);
        r.In(() =>
        {
            var a = Dm.@new<datum_can_pass_info>(mob, Dm.list());
            var b = Dm.@new<datum_can_pass_info>(mob, Dm.list());
            Assert.True(Dm.truthy(a.compare_against(b)));
            b.pass_flags = PASSTABLE;
            Assert.False(Dm.truthy(a.compare_against(b)));
            b.pass_flags = a.pass_flags;
            Assert.True(Dm.truthy(a.compare_against(b)));
            b.access = Dm.list("some access");
            Assert.False(Dm.truthy(a.compare_against(b)));
            b.access = a.access;
            b.pulling_info = Dm.@new<datum_can_pass_info>();
            Assert.False(Dm.truthy(a.compare_against(b)));
        });
        r.AssertNoRuntimes();
    }
}
