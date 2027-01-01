using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Space;

/// <summary>
/// Open space (docs/ai/specs/endless-space.md, section 3): levels without a floor, a ceiling or edges on which a tile exists only where something
/// is built, a few tiles round that, and where something needs it at the moment.
/// </summary>
public class OpenSpaceTests
{
    private const int Second = 20;

    // A booted room of two levels with three levels of open space over them, 2000 tiles each way.
    private static (AudioRoom R, TileGrid Space) Room(ulong seed = 71)
    {
        var r = new AudioRoom(11, 9, seed: seed, levels: 2);
        r.Step(2);
        return (r, Open(r));
    }

    // (the toy room's SSmapping knows no levels of its own)
    private static TileGrid Open(AudioRoom r) => Open(r, () => OpenSpace.Add("Open Space", 3, -2000, -2000, 2000, 2000));

    private static TileGrid Open(AudioRoom r, Func<TileGrid> add) => r.In(() =>
    {
        SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))), Dm.@new<datum_space_level>(2, "upper", Dm.list()));
        SSmapping.z_level_to_stack = Dm.list(Dm.list(1f), Dm.list(2f));
        Dm.@new<area_space_nearstation>(); // (what is built in space belongs to it)
        return add();
    });

    // The room with five levels of open space over it, the third of which (5) is there whole within the map's 11 by 9 tiles, as a station's levels are.
    private static AudioRoom RoomWithAField(ulong seed = 74)
    {
        var r = new AudioRoom(11, 9, seed: seed, levels: 2);
        r.Step(2);
        Open(r, () =>
        {
            Dm.world.turf = typeof(turf_open_space_basic); // (the toy room fills its levels with floors)
            TileGrid grid = OpenSpace.Add("Station", new TileGrid(3, 7, 5, 5, -200, -200, 200, 200));
            foreach (turf t in Dm.each<turf>(block(1, 1, 5, 11, 9, 5)))
                OpenSpace.Initialise(t); // (as who loads a map into it does)
            return grid;
        });
        return r;
    }

    // The room with a station's two levels (2003 and 2004) and the space under and over them, as a map that asks for open space gets it.
    private static AudioRoom Station(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed, levels: 2);
        r.Step(2);
        Open(r, () =>
        {
            Dm.world.turf = typeof(turf_open_space_basic);
            OpenSpace.AddRound("Station", Dm.list(Dm.list(Dm.kv(ZTRAIT_STATION, TRUE)), Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))), 11, 9);
            foreach (turf t in Dm.each<turf>(block(1, 1, 2003, 11, 9, 2004)))
                OpenSpace.Initialise(t);
            return default;
        });
        return r;
    }

    private static void Build(AudioRoom r, int x, int y, int z, Type type) => r.Command(() => Waiting.Detach(locate(x, y, z).ChangeTurf(type)));

    private static float[] Levels(object list)
    {
        var levels = new List<float>();
        foreach (object z in Dm.each(list))
            levels.Add(Dm.num(z));
        return levels.ToArray();
    }

    private static bool IsLit(AudioRoom r, int x, int y, int z) => r.In(() => CellState.IsStarlit(r.World, x, y, z));

    private static int Turfs(AudioRoom r) => r.In(() => MapGrid.Current.Turfs().Count());

    private static turf There(AudioRoom r, int x, int y, int z) => r.In(() => MapGrid.Current.TurfAt(x, y, z));

    [Fact]
    public void Opening_space_makes_levels_and_no_tiles()
    {
        var r = new AudioRoom(11, 9, seed: 70, levels: 2);
        r.Step(2);
        int before = Turfs(r);
        TileGrid space = Open(r);
        Assert.Equal((3, 5), (space.Low, space.High));
        Assert.Equal(5f, r.In(() => world.maxz));
        Assert.Equal(before, Turfs(r));
        r.In(() =>
        {
            Assert.True(MapGrid.Current.IsUnmade(-1500, 1999, 4));
            Assert.Null(MapView.TurfAt(r.World, -1500, 1999, 4));
            Assert.IsType<turf_open_space_basic>(MapView.Ask(r.World, -1500, 1999, 4));
            Assert.Same(MapView.Ask(r.World, 5, 5, 3), MapView.Ask(r.World, -1500, 1999, 4));
            Assert.Null(MapView.Ask(r.World, 2001, 0, 4)); // past the end
            Assert.False(CellState.IsOpaque(r.World, 700, 700, 4));
            Assert.True(CellState.IsOpaque(r.World, 2001, 0, 4));
            Assert.False(LocomotionSeam.IsSolid(r.World, 700, 700, 4));
        });
        r.Step(5 * Second);
        Assert.Equal(before, Turfs(r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_tile_is_made_by_its_name_and_nothing_round_it()
    {
        (AudioRoom r, _) = Room();
        int before = Turfs(r);
        turf there = r.In(() => locate(-700, 900, 4));
        Assert.IsType<turf_open_space_basic>(there);
        Assert.Equal((-700f, 900f, 4f), r.In(() => (there.x, there.y, there.z)));
        Assert.Equal(before + 1, Turfs(r));
        r.In(() =>
        {
            Assert.Same(there, locate(-700, 900, 4));
            Assert.Same(there, get_step(there, 0));
            var space = Assert.IsType<area_space>(there.loc);
            Assert.False(Dm.@in(there, space.contents)); // not listed: it is there for a while
            // looking makes nothing
            Assert.Null(GET_TURF_ABOVE(there));
            Assert.Null(GET_TURF_BELOW(there));
            Assert.Equal(there, Assert.Single(Dm.each<turf>(range(7, there))));
            Assert.Equal(there, Assert.Single(Dm.each<turf>(view(7, there))));
            Assert.Equal(there, Assert.Single(Dm.each<turf>(RANGE_TURFS(5, there))));
            Assert.Equal(there, Assert.Single(Dm.each<turf>(block(-2000, -2000, 3, 2000, 2000, 5))));
        });
        Assert.Equal(before + 1, Turfs(r));
        // who goes there makes it
        turf above = r.In(() => get_step_multiz(there, UP) as turf);
        Assert.Equal((-700f, 900f, 5f), r.In(() => (above.x, above.y, above.z)));
        Assert.Same(above, r.In(() => GET_TURF_ABOVE(there)));
        Assert.Null(r.In(() => get_step_multiz(above, UP))); // the highest level
        Assert.Equal(before + 2, Turfs(r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_tile_that_nothing_needs_is_dropped_and_comes_back_as_itself()
    {
        (AudioRoom r, _) = Room();
        int before = Turfs(r);
        turf empty = r.In(() => locate(300, 300, 4)), used = r.In(() => locate(310, 300, 4));
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(used));
        r.Step(65 * Second);
        Assert.Null(There(r, 300, 300, 4));
        Assert.Same(used, There(r, 310, 300, 4));
        Assert.Equal(before + 1, Turfs(r));
        // a reference to it still names the place
        r.In(() => Assert.Equal((300f, 300f, 4f), (empty.x, empty.y, empty.z)));
        r.In(() => wrench.loc = empty);
        Assert.Same(empty, There(r, 300, 300, 4));
        Assert.Same(empty, r.In(() => locate(300, 300, 4)));
        Assert.Same(empty, r.In(() => wrench.loc));
        r.Step(65 * Second);
        Assert.Null(There(r, 310, 300, 4));
        // or the one that was made there since
        turf again = r.In(() => locate(310, 300, 4));
        Assert.NotSame(used, again);
        r.In(() => wrench.loc = used);
        Assert.Same(again, r.In(() => wrench.loc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_is_built_gets_a_rim_of_tiles_that_stay()
    {
        (AudioRoom r, _) = Room();
        int before = Turfs(r);
        r.Command(() => Waiting.Detach(locate(-404, 17, 4).ChangeTurf(typeof(turf_open_floor_plating))));
        r.Step(2);
        Assert.IsType<turf_open_floor_plating>(There(r, -404, 17, 4));
        Assert.Equal(before + 17 * 17, Turfs(r));
        for (int x = -404 - 8; x <= -404 + 8; x++)
            for (int y = 17 - 8; y <= 17 + 8; y++)
                Assert.NotNull(There(r, x, y, 4));
        Assert.Null(There(r, -404 + 9, 17, 4));
        r.In(() =>
        {
            turf rim = locate(-404 + 8, 17, 4);
            Assert.True(Dm.@in(rim, rim.loc.contents)); // as every tile of a level
            Assert.True(Dm.@in(rim, ((area)rim.loc).turfs_by_zlevel[4f]));
        });
        // a lattice beyond it carries the rim on; a thing that only lies there does not
        r.Command(() => Dm.@new<obj_structure_lattice>(locate(-396, 17, 4)));
        r.Command(() => Dm.@new<obj_item_wrench>(locate(-404, 25, 4)));
        r.Step(2);
        Assert.Equal(before + (17 + 8) * 17, Turfs(r));
        r.Step(65 * Second);
        Assert.Equal(before + (17 + 8) * 17, Turfs(r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Space_beside_what_is_built_is_starlit()
    {
        (AudioRoom r, _) = Room();
        turf made = r.In(() => locate(-41, 60, 4)); // one that was there before, the others are made for the floor
        Build(r, -40, 60, 4, typeof(turf_open_floor_plating));
        r.Step();
        for (int x = -42; x <= -38; x++)
            for (int y = 58; y <= 62; y++)
                Assert.Equal(Math.Abs(x + 40) <= 1 && Math.Abs(y - 60) <= 1 && (x, y) != (-40, 60), IsLit(r, x, y, 4));
        Assert.Same(made, There(r, -41, 60, 4));
        r.Command(() => Waiting.Detach(locate(-40, 60, 4).ScrapeAway(flags: CHANGETURF_INHERIT_AIR)));
        r.Step();
        Assert.IsType<turf_open_space>(There(r, -40, 60, 4));
        for (int x = -42; x <= -38; x++)
            for (int y = 58; y <= 62; y++)
                Assert.False(IsLit(r, x, y, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_field_covers_tiles_that_were_not_there()
    {
        (AudioRoom r, _) = Room();
        int before = Turfs(r);
        var gen = r.In(() => Dm.@new<obj_machinery_gravity_generator_main>(locate(-500, 500, 4)));
        r.In(() =>
        {
            Assert.Equal(9, gen.gravity_field.field_turfs.Count);
            Assert.Equal(12, gen.gravity_field.edge_turfs.Count);
        });
        r.Step();
        r.In(() =>
        {
            Assert.False(HAS_TRAIT(locate(-503, 500, 4), TRAIT_FORCED_GRAVITY));
            Assert.True(HAS_TRAIT(locate(-502, 500, 4), TRAIT_FORCED_GRAVITY));
            Assert.True(HAS_TRAIT(locate(-500, 502, 4), TRAIT_FORCED_GRAVITY));
        });
        r.AssertNoRuntimes();
        Assert.InRange(Turfs(r) - before, 19 * 19, 23 * 23); // its rim, and nothing of the levels over and under it
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_room_in_space_keeps_its_air_as_long_as_it_has_a_roof(bool roof)
    {
        (AudioRoom r, _) = Room();
        r.In(() => CeilingSystem.Of(r.World).Initialize());
        r.Command(() =>
        {
            for (int x = 19; x <= 21; x++)
                for (int y = 19; y <= 21; y++)
                    Waiting.Detach(locate(x, y, 4).ChangeTurf((x, y) == (20, 20) ? typeof(turf_open_floor_plating) : typeof(turf_closed_wall)));
            if (roof) Assert.True(CeilingSystem.Of(r.World).Set(20, 20, 4, CeilingState.Of(CeilingState.Plating)));
        });
        r.Step();
        float Pressure() => r.In(() => Dm.num(((turf_open)locate(20, 20, 4)).air.return_pressure()));
        r.In(() => DevCommands.Gas(OPENTURF_DEFAULT_ATMOS, 20, 20, 4));
        float full = Pressure();
        Assert.InRange(full, 95f, 110f);
        for (int i = 0; i < 40; i++)
        {
            r.In(() => CeilingSystem.Of(r.World).ExchangeExterior());
            r.Step(10);
        }
        if (roof) Assert.Equal(full, Pressure(), 1f);
        else Assert.InRange(Pressure(), 0f, 5f);
        // and through a side that is open to space
        r.Command(() => Waiting.Detach(locate(19, 20, 4).ScrapeAway(2, flags: CHANGETURF_INHERIT_AIR)));
        r.Step(60 * Second);
        Assert.IsAssignableFrom<turf_open_space>(There(r, 19, 20, 4));
        Assert.InRange(Pressure(), 0f, 5f);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_level_that_is_there_whole_goes_on_past_its_edges()
    {
        AudioRoom r = RoomWithAField();
        r.In(() => CeilingSystem.Of(r.World).Initialize());
        int before = Turfs(r);
        Assert.Equal(3 * 99, before);
        r.In(() =>
        {
            Assert.Equal((-200, -200, 200, 200), MapView.BoundsOf(r.World, 5));
            Assert.Equal((1, 1, 11, 9), MapView.BoundsOf(r.World, 2));
            turf edge = locate(1, 5, 5);
            Assert.False(edge.dm_alone);
            turf beyond = get_step(edge, WEST) as turf;
            Assert.Equal((0f, 5f, 5f), (beyond.x, beyond.y, beyond.z));
            Assert.Same(edge, get_step(beyond, EAST));
            Assert.Same(edge, GET_TURF_BELOW(get_step_multiz(edge, UP) as turf));
            Assert.Null(get_step(locate(1, 5, 2), WEST)); // a level with edges
        });
        r.Step(65 * Second);
        Assert.Equal(before, Turfs(r));

        // what is built beside the edge has its rim and its light on both sides of it
        Build(r, 1, 5, 5, typeof(turf_open_floor_plating));
        r.Step();
        for (int x = 1 - 8; x <= 1 + 8; x++)
            for (int y = 5 - 8; y <= 5 + 8; y++)
                Assert.NotNull(There(r, x, y, 5));
        Assert.Null(There(r, -8, 5, 5));
        Assert.Equal(before + 17 * 17 - 9 * 9, Turfs(r));
        Assert.True(IsLit(r, 0, 5, 5));
        Assert.True(IsLit(r, 2, 5, 5));
        Assert.False(IsLit(r, -1, 5, 5));

        // and the levels over and under it know of it
        r.In(() =>
        {
            Assert.True(ShapeIndex.Of(r.World).WalkAt(1, 5, 6).Boxes.Through); // a floor without a roof
            Assert.False(ShapeIndex.Of(r.World).WalkAt(1, 5, 5).Boxes.Through);
            Assert.True(ShapeIndex.Of(r.World).WalkAt(3, 5, 6).Boxes.Through);
            Assert.True(ShapeIndex.Of(r.World).WalkAt(-3, 5, 6).Boxes.Through);
        });
        r.Step(65 * Second);
        Assert.Equal(before + 17 * 17 - 9 * 9, Turfs(r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_is_larger_than_a_tile_has_all_its_tiles()
    {
        (AudioRoom r, _) = Room();
        obj_structure_closet_crate crate = r.In(() => Dm.@new<obj_structure_closet_crate>(locate(5, 5, 1)));
        r.Command(() =>
        {
            (crate.bound_width, crate.bound_height) = (64, 64);
            Waiting.Detach(crate.forceMove(locate(-60, -60, 4)));
        });
        r.Step();
        for (int x = -60; x <= -59; x++)
            for (int y = -60; y <= -59; y++)
                Assert.NotNull(There(r, x, y, 4));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Things_go_through_space_from_tile_to_tile_and_leave_none_behind()
    {
        (AudioRoom r, _) = Room();
        int before = Turfs(r);
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(40, -40, 4)));
        for (int i = 0; i < 100; i++)
        {
            r.Command(() => Waiting.Detach(step(wrench, WEST)));
            r.Step();
        }
        float gone = r.In(() => 40 - wrench.x); // (it drifts on by itself as well)
        Assert.InRange(gone, 100f, 200f);
        Assert.InRange(Turfs(r), before + 1, before + 2); // the tile it is on
        r.Command(() => Waiting.Detach(wrench.forceMove(locate(4, 4, 1))));
        r.Step(65 * Second);
        Assert.Equal(before, Turfs(r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Who_flew_through_space_leaves_nothing_behind_in_the_spatial_grid()
    {
        (AudioRoom r, _) = Room();
        mob_living_carbon_human flier = r.Join(4, 4, "One");
        for (int i = 0; i < 40; i++)
        {
            r.Command(() => Waiting.Detach(flier.forceMove(locate(-1000 + 50 * i, 700, 3 + i % 3))));
            r.Step();
            r.In(() => Assert.True(Dm.@in(flier, ((datum_spatial_grid_cell)SSspatial_grid.get_cell_of(flier)).client_contents)));
        }
        Assert.InRange(r.In(() => SSspatial_grid.open_cell_count), 40, 1000);
        r.Step(31 * Second);
        Assert.InRange(r.In(() => SSspatial_grid.open_cell_count), 1, 8); // (the one the flier is in, and those that something there listens to)
        r.In(() => Assert.True(Dm.@in(flier, ((datum_spatial_grid_cell)SSspatial_grid.get_cell_of(flier)).client_contents)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Two_in_space_hear_each_other()
    {
        (AudioRoom r, _) = Room();
        mob_living_carbon_human one = r.Join(4, 4, "One"), two = r.Join(6, 4, "Two"), far = r.Join(8, 4, "Far");
        r.Command(() =>
        {
            Waiting.Detach(one.forceMove(locate(-1200, 640, 4)));
            Waiting.Detach(two.forceMove(locate(-1197, 640, 4)));
            Waiting.Detach(far.forceMove(locate(-1100, 640, 4)));
        });
        r.Step(4);
        r.In(() =>
        {
            DmList hear = (DmList)get_hearers_in_view(7, one);
            Assert.True(Dm.@in(two, hear));
            Assert.False(Dm.@in(far, hear));
            Assert.True(Dm.@in(two, view(7, one)));
            Assert.True(Dm.@in(two, viewers(7, one)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_space_under_and_over_a_station_counts_as_its_nearest_level()
    {
        AudioRoom r = Station(seed: 81);
        r.In(() =>
        {
            Assert.Equal(4004f, world.maxz);
            Assert.Equal((2003f, 2003f, 2003f), (OpenSpace.Deck(3), OpenSpace.Deck(2002), OpenSpace.Deck(2003)));
            Assert.Equal((2004f, 2004f), (OpenSpace.Deck(2004), OpenSpace.Deck(4004)));
            Assert.Equal((1f, 2f), (OpenSpace.Deck(1), OpenSpace.Deck(2))); // (levels with edges stand for themselves)
            Assert.Equal(2003, OpenSpace.GroundLevel(r.World));
            // as people read them the station's lowest level is 1, the space under it 0 and less
            Assert.Equal((1f, 2f, 3f, 0f, -1999f, 1f), (OpenSpace.Shown(2003), OpenSpace.Shown(2004), OpenSpace.Shown(2005), OpenSpace.Shown(2002), OpenSpace.Shown(3), OpenSpace.Shown(1)));
            // and tg, where it counts levels, finds as many as the map has without the space
            Assert.Equal((1f, 3f, 3f, 4f, 4f), (OpenSpace.Number(1), OpenSpace.Number(3), OpenSpace.Number(2003), OpenSpace.Number(2004), OpenSpace.Number(4004)));

            // the levels a station is linked with are its own, whoever asks from the space round it finds itself among them
            Assert.Equal([2004f, 2003f], Levels(SSmapping.get_connected_levels(2003f)));
            Assert.Equal([2004f, 2003f, 2010f], Levels(SSmapping.get_connected_levels(2010f)));
            Assert.Equal([1f, 2003f, 2004f], Levels(SSmapping.levels_by_trait(ZTRAIT_STATION)));
            Assert.True(Dm.truthy(is_station_level(2010f)) && Dm.truthy(is_station_level(1990f)));
            Assert.Null(SSmapping.level_trait(2f, ZTRAIT_STATION));

            // what may not leave the station can be carried a way over and under it
            Assert.True(OpenSpace.IsRoundStation(locate(5, 5, 2044)) && OpenSpace.IsRoundStation(locate(5, 5, 1963)));
            Assert.False(OpenSpace.IsRoundStation(locate(5, 5, 2045)) || OpenSpace.IsRoundStation(locate(5, 5, 1962)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_is_built_over_a_station_has_its_gravity_and_its_radio()
    {
        AudioRoom r = Station(seed: 82);
        r.In(() => SSmapping.gravity_by_z_level[2004f] = 1f); // (the generator of the upper level)
        Build(r, 5, 5, 2010, typeof(turf_open_floor_plating));
        r.Step(2);
        r.In(() =>
        {
            obj_item_wrench on = Dm.@new<obj_item_wrench>(locate(5, 5, 2010)), beside = Dm.@new<obj_item_wrench>(locate(8, 5, 2010));
            Assert.False(Dm.truthy(on.has_gravity())); // as all that is built in space, until somebody makes a room of it (tg's blueprints)
            set_turf_to_area(locate(5, 5, 2010), Dm.@new<area_station_engineering>());
            Assert.Equal(1f, Dm.num(on.has_gravity()));
            Assert.False(Dm.truthy(beside.has_gravity()));

            obj_item_radio near = Dm.@new<obj_item_radio>(locate(5, 5, 2010)), elsewhere = Dm.@new<obj_item_radio>(locate(5, 5, 1));
            DmList station = SSmapping.get_connected_levels(2003f);
            Assert.True(Dm.truthy(near.can_receive(near.get_frequency(), station)));
            Assert.False(Dm.truthy(elsewhere.can_receive(elsewhere.get_frequency(), station)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Space_goes_on_past_the_sides_of_a_station()
    {
        AudioRoom r = Station(seed: 84);
        r.In(() =>
        {
            Assert.Equal((-1999f, -1999f, 2011f, 2009f), (OpenSpace.West(2003), OpenSpace.South(2003), OpenSpace.East(2003), OpenSpace.North(2003)));
            Assert.Equal((1f, 1f, 11f, 9f), (OpenSpace.West(1), OpenSpace.South(1), OpenSpace.East(1), OpenSpace.North(1)));
            Assert.True(OpenSpace.HasStation);
            foreach (turf_open side in new[] { locate(1, 5, 2003), locate(11, 5, 2004), locate(5, 1, 2003), locate(5, 9, 2004) })
                Assert.Null(side.destination_z); // (tg leads to another level of space there)

            // to the edge of the map is as far as that is wide
            var far = (turf)get_edge_target_turf(locate(5, 5, 2003), EAST);
            Assert.Equal((16f, 5f, 2003f), (far.x, far.y, far.z));
            Assert.Equal((11f, 5f, 1f), ((turf)get_edge_target_turf(locate(5, 5, 1), EAST)) is var near ? (near.x, near.y, near.z) : default);

            // 80 m over and under it space is still the station's, farther on it is where ruins are
            Assert.True(Dm.truthy(is_station_level(2044f)) && Dm.truthy(is_station_level(1963f)));
            foreach (float z in new[] { 1962f, 2045f, 3f, 4004f })
                Assert.False(Dm.truthy(is_station_level(z)) || !Dm.truthy(SSmapping.level_trait(z, ZTRAIT_SPACE_RUINS)));
            // but what reaches as far as the station does so everywhere
            Assert.True(Dm.truthy(is_valid_z_level(locate(5, 5, 2003), locate(-700, 5, 3))));
            Assert.False(Dm.truthy(is_valid_z_level(locate(5, 5, 2003), locate(5, 5, 2))));
        });
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(2, 5, 2003)));
        for (int i = 0; i < 4; i++)
        {
            r.Command(() => Waiting.Detach(step(wrench, WEST)));
            r.Step();
        }
        Assert.InRange(r.In(() => wrench.x), -20f, -2f); // (it drifts on by itself as well)
        Assert.Equal((5f, 2003f), r.In(() => (wrench.y, wrench.z)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Ruins_ships_and_lost_things_have_their_places_round_the_station()
    {
        AudioRoom r = Station(seed: 85);
        r.In(() =>
        {
            // how far a place is from the station's own levels, in tiles
            float Away(turf t) => MathF.Sqrt(MathF.Pow(MathF.Max(0, MathF.Max(1 - t.x, t.x - 11)), 2) + MathF.Pow(MathF.Max(0, MathF.Max(1 - t.y, t.y - 9)), 2)
                + MathF.Pow(MathF.Max(0, MathF.Max(2003 - t.z, t.z - 2004)), 2));
            SSmapping.active_ruins = Dm.alist();
            var ruins = new List<turf>();
            for (int i = 0; i < 60; i++)
            {
                turf middle = OpenSpace.RuinPlace(30, 20);
                Assert.InRange(Away(middle), 150 + 15, 1000);
                Assert.False(middle.z is >= 2003 - 40 and <= 2004 + 40, $"{middle.z} is a level of the station's");
                Assert.DoesNotContain(ruins, other => other.z == middle.z || Dm.num(get_dist(other, middle)) < 50);
                ruins.Add(middle);
                var ruin = Dm.@new<datum_map_template_ruin_space>();
                (ruin.width, ruin.height) = (30, 20);
                SSmapping.active_ruins[locate(middle.x - 15, middle.y - 10, middle.z)] = ruin;
            }
            // in all directions, near and far
            Assert.Equal(8, ruins.Select(t => (t.x > 5, t.y > 5, t.z > 2003)).Distinct().Count());
            Assert.True(ruins.Count(t => Away(t) < 500) is > 15 and < 45);

            for (int i = 0; i < 50; i++)
                Assert.InRange(Away(OpenSpace.RandomTurf()), 50, 250);

            Dm.@new<obj_structure_lattice>(locate(900, 900, 3000));
            for (int i = 0; i < 50; i++)
            {
                float z = OpenSpace.EmptyLevel().Value;
                Assert.InRange(Math.Min(Math.Abs(z - 2003), Math.Abs(z - 2004)), 500, 1000);
                Assert.DoesNotContain(MapGrid.Current.Map.Blocks, block => block.Z == (int)z);
            }
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ruin_has_no_gravity_but_that_of_its_own_level()
    {
        AudioRoom r = Station(seed: 86);
        r.In(() => SSmapping.gravity_by_z_level[2004f] = 1f); // (the station's generator)
        Build(r, 300, 5, 2300, typeof(turf_open_floor_plating));
        Build(r, 300, 5, 2301, typeof(turf_open_floor_plating));
        r.Step(2);
        r.In(() =>
        {
            var ruin = Dm.@new<area_ruin_space>();
            set_turf_to_area(locate(300, 5, 2300), ruin);
            set_turf_to_area(locate(300, 5, 2301), ruin);
            obj_item_wrench low = Dm.@new<obj_item_wrench>(locate(300, 5, 2300)), high = Dm.@new<obj_item_wrench>(locate(300, 5, 2301));
            Assert.False(Dm.truthy(low.has_gravity()) || Dm.truthy(high.has_gravity()));
            SSmapping.gravity_by_z_level[2300f] = 1f; // (its own)
            Assert.True(Dm.truthy(low.has_gravity()));
            Assert.False(Dm.truthy(high.has_gravity()));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_tile_made_while_a_ship_is_loaded_is_ready_at_once()
    {
        (AudioRoom r, _) = Room(seed: 88);
        r.In(() =>
        {
            object began = SSatoms.init_start_time;
            SSatoms.map_loader_begin("a ship");
            SSatoms.init_start_time = 0f; // (the world was set up long ago)
            var later = (turf_open)locate(500, 500, 4);
            SSatoms.init_start_time = null; // (as while the station's own map is loaded: SSatoms readies its tiles afterwards)
            var sooner = (turf_open)locate(600, 600, 4);
            SSatoms.map_loader_stop("a ship");
            SSatoms.init_start_time = began;
            Assert.NotNull(later.air);
            Assert.Null(sooner.air);
        });
    }

    // A turret's range is a ball of seven tiles, here through all the levels there are.
    [Fact]
    public void A_turret_sees_who_comes_near_in_open_space_without_having_it_made()
    {
        (AudioRoom r, _) = Room(seed: 89);
        Build(r, 100, 100, 4, typeof(turf_open_floor_plating));
        r.Step(2 * Second);
        int before = Turfs(r);
        var turret = r.In(() => Dm.@new<obj_machinery_porta_turret>(locate(100, 100, 4)));
        r.Step(2 * Second);
        Assert.Equal(before, Turfs(r));

        bool Sees(atom_movable who) => r.In(() => Dm.@in(who, turret.tracker.tracking));
        void Go(atom_movable who, int x, int y, int z) => r.In(() => Waiting.Detach(who.forceMove(locate(x, y, z))));
        mob_living_carbon_human alice = r.In(() => Dm.@new<mob_living_carbon_human>(locate(105, 100, 5)));
        Assert.True(There(r, 105, 100, 5).dm_alone);
        Assert.True(Sees(alice), "somebody who appears near it");
        Go(alice, 130, 100, 5);
        Assert.False(Sees(alice), "somebody who left");
        Go(alice, 100, 107, 3);
        Assert.True(Sees(alice), "somebody who came under it");
        Go(alice, 100, 109, 3);
        Assert.False(Sees(alice), "somebody just out of range");

        Build(r, 100, 115, 5, typeof(turf_open_floor_plating)); // the rim of this one lies within its range
        r.Step(2);
        Assert.False(There(r, 100, 107, 5).dm_alone);
        Go(alice, 100, 107, 5);
        Assert.True(Sees(alice), "somebody on a tile that stays since");
        r.In(() => Waiting.Detach(turret.forceMove(locate(300, 300, 4))));
        Assert.False(Sees(alice), "somebody it was taken away from");
        r.In(() => Waiting.Detach(turret.forceMove(locate(100, 109, 4))));
        Assert.True(Sees(alice), "somebody it was brought to");
        Go(alice, 130, 100, 5);
        Go(alice, 104, 109, 3);
        Assert.True(Sees(alice));
        r.In(() => qdel(turret));
        r.Step(70 * Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Tiles_made_for_the_moment_are_in_no_list_when_they_get_a_room()
    {
        AudioRoom r = Station(seed: 87);
        r.In(() =>
        {
            turf lone = locate(300, 300, 4000), listed = locate(1, 1, 2003); // (the first on a level that no list of tiles goes up to yet)
            var space = (area)lone.loc;
            var ruin = Dm.@new<area_ruin_space>();
            set_turf_to_area(lone, ruin);
            set_turf_to_area(listed, ruin);
            Assert.True(length(space.turfs_to_uncontain_by_zlevel) < 4000f);
            Assert.True(Dm.@in(listed, space.turfs_to_uncontain_by_zlevel[2003f]));
            Assert.True(Dm.@in(lone, ruin.turfs_by_zlevel[4000f]));
        });
        r.Step(30 * Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_last_tiles_of_space_lead_to_the_opposite_side()
    {
        AudioRoom r = RoomWithAField(seed: 83); // from -200 to 200 both ways, levels 3 to 7
        (float X, float Y, float Z)? To(int x, int y, int z) => r.In(() => locate(x, y, z) is turf_open { destination_z: not null } end
            ? (Dm.num(end.destination_x), Dm.num(end.destination_y), Dm.num(end.destination_z)) : ((float, float, float)?)null);
        Assert.Equal((-199f, 5f, 6f), To(200, 5, 6));
        Assert.Equal((199f, 5f, 6f), To(-200, 5, 6));
        Assert.Equal((5f, -199f, 6f), To(5, 200, 6));
        Assert.Equal((5f, 5f, 4f), To(5, 5, 7));
        Assert.Equal((5f, 5f, 6f), To(5, 5, 3));
        Assert.Equal((-199f, 199f, 4f), To(200, -200, 7));
        Assert.Null(To(199, 5, 6));
        Assert.Null(To(100, -100, 6));

        // who comes there goes on from the other side
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(198, 5, 6)));
        for (int i = 0; i < 2; i++)
        {
            r.Command(() => Waiting.Detach(step(wrench, EAST)));
            r.Step();
        }
        Assert.InRange(r.In(() => wrench.x), -199f, -190f); // (it drifts on by itself as well)
        Assert.Equal((5f, 6f), r.In(() => (wrench.y, wrench.z)));

        // nothing can be built near a far end
        r.In(() =>
        {
            Assert.False(Dm.truthy(((turf_open_space)locate(160, 5, 6)).CanBuildHere()));
            Assert.False(Dm.truthy(((turf_open_space)locate(5, -160, 6)).CanBuildHere()));
            Assert.True(Dm.truthy(((turf_open_space)locate(140, 5, 6)).CanBuildHere()));
        });
        r.AssertNoRuntimes();
    }

    // What lies or is painted on a floor goes with it, on the lowest level as on the one over it, over which the hole is open to the room below.
    [Theory]
    [InlineData(2003, typeof(turf_open_space_basic))]
    [InlineData(2004, typeof(turf_open_openspace))]
    [InlineData(2004, typeof(turf_open_space_basic))]
    public void A_floor_takes_the_marks_on_it_along(int z, Type hole)
    {
        AudioRoom r = Station(seed: 91);
        Build(r, 5, 5, z, typeof(turf_open_floor_iron));
        r.Step(5);
        Type[] kinds = [typeof(obj_effect_decal_cleanable_dirt), typeof(obj_effect_decal_cleanable_blood), typeof(obj_effect_decal_cleanable_crayon), typeof(obj_effect_decal_cleanable_ash),
            typeof(obj_effect_decal_cleanable_glass), typeof(obj_effect_decal_cleanable_vomit), typeof(obj_effect_decal_remains_human), typeof(obj_effect_decal_remains_plasma)];
        List<obj_effect_decal> marks = r.In(() =>
        {
            Dm.@new<obj_effect_turf_decal>(locate(5, 5, z));
            return kinds.Select(kind => (obj_effect_decal)Dm.@new(kind, locate(5, 5, z))).ToList();
        });
        int Paint() => r.In(() => Dm.each<IDmAppearance>(((turf)locate(5, 5, z)).overlays).Count(o => Equals(o.icon_state, "warningline")));
        r.Step(5);
        Assert.Equal(1, Paint());

        Build(r, 5, 5, z, typeof(turf_open_floor_plating));
        r.Step(5);
        r.In(() => Assert.All(marks, mark => Assert.False(QDELETED(mark), $"{mark.type} stays on the plating under the tile")));

        Build(r, 5, 5, z, hole);
        r.Step(5);
        r.In(() =>
        {
            Assert.All(marks, mark => Assert.True(QDELETED(mark), $"{mark.type} hangs where the floor was"));
        });
        Assert.Equal(0, Paint());
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_lies_on_a_lattice_goes_with_it()
    {
        AudioRoom r = Station(seed: 94);
        Build(r, 5, 5, 2004, typeof(turf_open_openspace));
        r.Step(5);
        var (catwalk, rune, trap) = r.In(() => (Dm.@new<obj_structure_lattice_catwalk>(locate(5, 5, 2004)), Dm.@new<obj_effect_rune_convert>(locate(5, 5, 2004)), Dm.@new<obj_structure_trap_stun>(locate(5, 5, 2004))));
        r.Step(5);
        r.In(() => Assert.False(QDELETED(rune) || QDELETED(trap), "the catwalk holds them"));
        r.In(() => qdel(catwalk));
        r.Step(5);
        r.In(() => Assert.True(QDELETED(rune) && QDELETED(trap), "nothing holds them now"));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(2003, typeof(turf_open_space_basic))]
    [InlineData(2004, typeof(turf_open_openspace))]
    [InlineData(2004, typeof(turf_open_space_basic))]
    public void A_floor_takes_what_lies_flat_on_it_along(int z, Type hole)
    {
        AudioRoom r = Station(seed: 93);
        Build(r, 5, 5, z, typeof(turf_open_floor_plating));
        r.Step(5);
        Type[] kinds = [typeof(obj_effect_rune_convert), typeof(obj_effect_heretic_rune_big), typeof(obj_effect_grand_rune), typeof(obj_effect_cosmic_rune), typeof(obj_structure_alien_weeds_node),
            typeof(obj_structure_spider_stickyweb), typeof(obj_structure_spider_spikes), typeof(obj_structure_spacevine), typeof(obj_structure_glowshroom), typeof(obj_structure_trap_stun), typeof(obj_effect_mine_shrapnel),
            typeof(obj_structure_minecart_rail), typeof(obj_structure_broken_flooring_pile), typeof(obj_structure_pipe_cleaner)];
        var (flat, wall, stairs, safe) = r.In(() =>
        {
            List<obj> made = kinds.Select(kind => (obj)Dm.@new(kind, locate(5, 5, z))).ToList();
            var shroom = Dm.@new<obj_structure_glowshroom>(locate(5, 5, z));
            made.OfType<obj_structure_glowshroom>().Single().floor = 1;
            shroom.floor = 0; // (it grows on the wall beside)
            return (made, shroom, Dm.@new<obj_structure_stairs>(locate(5, 5, z)), Dm.@new<obj_structure_safe_floor>(locate(5, 5, z)));
        });
        r.Step(5);
        r.In(() => Assert.All(flat, thing => Assert.False(QDELETED(thing), $"{thing.type} lies on the floor")));

        Build(r, 5, 5, z, hole);
        r.Step(5);
        r.In(() =>
        {
            Assert.All(flat, thing => Assert.True(QDELETED(thing), $"{thing.type} hangs where the floor was"));
            Assert.False(QDELETED(wall) || QDELETED(stairs), "a wall's mushroom and stairs do not lie on the floor");
            Assert.False(QDELETED(safe), "a safe keeps what is in it");
            Assert.False(Dm.truthy(safe.anchored), "and comes loose");
        });
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(typeof(obj_structure_safe_floor))]
    [InlineData(typeof(obj_structure_frame_machine))]
    public void What_comes_loose_over_a_hole_falls(Type kind)
    {
        AudioRoom r = Station(seed: 95);
        Build(r, 5, 5, 2003, typeof(turf_open_floor_iron));
        Build(r, 5, 5, 2004, typeof(turf_open_floor_iron));
        r.Step(5);
        var thing = r.In(() => (obj)Dm.@new(kind, locate(5, 5, 2004)));
        r.In(() =>
        {
            Waiting.NoSleep(thing.set_anchored(TRUE));
            var room = Dm.@new<area_station_engineering>();
            foreach (float z in new[] { 2003f, 2004f }) // (a hole over a floor without weight has none either)
            {
                SSmapping.gravity_by_z_level[z] = 1f;
                set_turf_to_area(locate(5, 5, z), room);
            }
        });
        r.Step(5);
        Build(r, 5, 5, 2004, typeof(turf_open_openspace));
        r.Step(30);
        r.In(() => Assert.Equal(2003f, Dm.num(thing.z)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_is_thrown_through_space_is_not_built_there()
    {
        AudioRoom r = Station(seed: 97);
        Build(r, 5, 5, 2003, typeof(turf_open_floor_iron));
        r.Step(5);
        var thing = r.In(() => (obj)Dm.@new(typeof(obj_structure_grille), locate(5, 5, 2003)));
        r.Step(5);
        int blocks = MapView.OpenSpaceStored(r.World).Blocks;
        r.Command(() => Waiting.Detach(thing.throw_at(locate(12, 5, 2003), 7, 2)));
        r.Step(30 * Second);
        r.In(() => Assert.True(thing.x > 60, $"it came to {thing.x}, {thing.y}, {thing.z}"));
        Assert.Equal(blocks, MapView.OpenSpaceStored(r.World).Blocks);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(typeof(obj_structure_railing))]
    [InlineData(typeof(obj_structure_closet_crate))]
    public void What_drifts_through_space_is_not_built_there(Type kind)
    {
        AudioRoom r = Station(seed: 96);
        Build(r, 5, 5, 2003, typeof(turf_open_floor_iron));
        r.Step(5);
        var thing = r.In(() => (obj)Dm.@new(kind, locate(5, 5, 2003)));
        r.In(() => Waiting.NoSleep(thing.set_anchored(TRUE)));
        r.Step(5);
        int blocks = MapView.OpenSpaceStored(r.World).Blocks;
        r.In(() => FlightSeam.Float(thing, 1.5, 0));
        r.Step(30 * Second);
        r.In(() =>
        {
            Assert.True(thing.x > 200, $"it came to {thing.x}, {thing.y}, {thing.z}");
            Assert.False(Dm.truthy(thing.anchored));
        });
        Assert.Equal(blocks, MapView.OpenSpaceStored(r.World).Blocks);
        Assert.InRange(MapView.OpenSpaceStored(r.World).Passing, 0, 30);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Air_that_goes_through_a_hole_in_the_lowest_floor_takes_what_is_over_it_down(int wide)
    {
        AudioRoom r = Station(seed: 97);
        LocomotionSeam.Install(r.World);
        r.In(() => CeilingSystem.Of(r.World).Initialize());
        for (int x = 1; x <= 9; x++)
            for (int y = 1; y <= 9; y++)
            {
                Build(r, x, y, 2003, x is 1 or 9 || y is 1 or 9 ? typeof(turf_closed_wall) : typeof(turf_open_floor_plating));
                Build(r, x, y, 2004, typeof(turf_open_floor_plating)); // (the roof comes last: the room is closed from then on)
            }
        r.Step(5);
        obj_structure_closet_crate crate = r.In(() => Dm.@new<obj_structure_closet_crate>(locate(5, 5, 2003)));
        for (int x = 2; x <= 8; x++)
            for (int y = 2; y <= 8; y++)
                r.In(() => DevCommands.Gas(OPENTURF_DEFAULT_ATMOS, x, y, 2003));
        r.Step(20);
        for (int x = 5 - wide; x <= 5 + wide; x++)
            for (int y = 5 - wide; y <= 5 + wide; y++)
                Build(r, x, y, 2003, typeof(turf_open_space_basic));
        r.Step(5 * Second);
        r.In(() => Assert.True(crate.z < 2003, $"the crate is at {crate.x}, {crate.y}, {crate.z}"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_mark_never_hangs_in_the_air()
    {
        AudioRoom r = Station(seed: 92);
        Build(r, 5, 5, 2004, typeof(turf_open_openspace));
        r.Step(5);
        obj_effect_decal Spill() => r.In(() => Dm.@new<obj_effect_decal_cleanable_blood>(locate(5, 5, 2004)));
        Assert.True(r.In(() => QDELETED(Spill())), "nothing is under the hole");

        obj_structure_lattice_catwalk catwalk = r.In(() => Dm.@new<obj_structure_lattice_catwalk>(locate(5, 5, 2004)));
        obj_effect_decal held = Spill();
        Assert.Equal((false, 2004f), r.In(() => (QDELETED(held), held.z)));
        r.In(() => qdel(catwalk));
        r.Step(5);
        Assert.True(r.In(() => QDELETED(held)), "the catwalk it lay on is gone");

        Build(r, 5, 5, 2003, typeof(turf_open_floor_plating));
        r.Step(5);
        obj_effect_decal fallen = Spill();
        Assert.Equal((false, 2003f), r.In(() => (QDELETED(fallen), fallen.z)));

        // a puff of a spray bottle flies
        Assert.False(r.In(() => QDELETED(Dm.@new<obj_effect_decal_chempuff>(locate(20, 5, 2003)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_gateway_is_as_high_as_the_room_over_it()
    {
        AudioRoom r = Station(seed: 96);
        CeilingSystem ceilings = CeilingSystem.Of(r.World);
        obj_machinery_gateway_centerstation gate = r.In(() => Dm.@new<obj_machinery_gateway_centerstation>(locate(5, 5, 2003)));
        float Top()
        {
            r.Step();
            return r.In(() => ShapeIndex.Of(r.World).Find(gate).Hit.Max(part => part.Bounds().Max.Y));
        }
        Assert.Equal(5.95f, Top(), 0.1f); // three levels, with nothing over it

        r.In(() => ceilings.Initialize());
        r.In(() => Assert.True(ceilings.Set(5, 5, 2004, CeilingState.Of(CeilingState.Plating))));
        Assert.Equal(3.95f, Top(), 0.1f);
        Build(r, 6, 5, 2004, typeof(turf_open_floor_plating)); // (it is three tiles wide)
        Assert.Equal(1.95f, Top(), 0.1f);

        Build(r, 6, 5, 2004, typeof(turf_open_space_basic));
        Assert.Equal(3.95f, Top(), 0.1f);
        r.In(() => Assert.True(ceilings.Set(5, 5, 2004, default)));
        Assert.Equal(5.95f, Top(), 0.1f);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_same_twice_gives_the_same_world()
    {
        ulong Run()
        {
            (AudioRoom r, _) = Room(seed: 72);
            obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(100, 100, 3)));
            r.Command(() => Waiting.Detach(locate(90, 100, 3).ChangeTurf(typeof(turf_open_floor_plating))));
            for (int i = 0; i < 30; i++)
            {
                r.Command(() => Waiting.Detach(step(wrench, NORTHWEST)));
                r.Step(2);
            }
            r.Step(65 * Second);
            r.AssertNoRuntimes();
            return r.World.ComputeStateHash();
        }
        Assert.Equal(Run(), Run());
    }
}
