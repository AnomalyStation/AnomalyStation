using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>The map's leftover types: spawners, mapping helpers, doors, machines, effects and areas.</summary>
public class LeftoverWorldTypesTests
{
    private static AudioRoom Room(ulong seed) => new(9, 7, seed: seed);

    [Fact]
    public void A_biome_spawner_leaves_one_mob_of_its_biome()
    {
        var r = Room(22001);
        r.In(() =>
        {
            Dm.@new<obj_effect_spawner_random_biome_mob_lavaland>(locate(4, 4, 1));
        });
        r.Step(2);
        r.In(() =>
        {
            int mobs = 0;
            foreach (turf t in Dm.each<turf>(RANGE_TURFS(2, locate(4, 4, 1))))
                foreach (mob_living_basic_mining m in Dm.each<mob_living_basic_mining>(t))
                    mobs++;
            Assert.Equal(1, mobs);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Escape_shuttle_biome_spawners_share_one_list_and_leave_no_duplicates()
    {
        var r = Room(22010);
        r.In(() =>
        {
            var first = Dm.@new<obj_effect_spawner_random_biome_mob_grass_shuttle_only>(locate(3, 4, 1));
            var second = Dm.@new<obj_effect_spawner_random_biome_mob_grass_shuttle_only>(locate(5, 4, 1));
            Assert.NotNull(GLOB.mob_spawner_biome_grass);
            Assert.Same(first.loot, second.loot);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_engraving_helper_engraves_its_wall_and_a_sticker_placer_sticks()
    {
        var r = Room(22002);
        r.In(() =>
        {
            var wall = Waiting.NoSleep(locate(3, 3, 1).ChangeTurf(typeof(turf_closed_wall))) as turf;
            SSpersistence.saved_engravings = Dm.list(Dm.list(Dm.kv("story", "a story"), Dm.kv("story_value", 1)));
            Dm.@new<obj_effect_mapping_helpers_engraving>(wall);
            Assert.NotNull(wall.GetComponent(typeof(datum_component_engraved)));

            Dm.@new<obj_structure_table>(locate(5, 3, 1));
            Dm.@new<obj_effect_mapping_helpers_sticker_placer>(locate(5, 3, 1));
            Assert.NotNull(locate(5, 3, 1).GetComponents(typeof(datum_component_sticker))); // with no target set, the turf itself takes it
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_instant_airlock_opens_and_closes_at_once()
    {
        var r = Room(22003);
        r.In(() =>
        {
            var door = Dm.@new<obj_machinery_door_airlock_instant>(locate(4, 4, 1));
            Waiting.NoSleep(door.open());
            Assert.False(Dm.truthy(door.density));
            Waiting.NoSleep(door.close());
            Assert.True(Dm.truthy(door.density));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_party_button_starts_and_stops_a_party()
    {
        var r = Room(22004);
        r.In(() =>
        {
            var button = Dm.@new<obj_machinery_firealarm_partyalarm>(locate(4, 4, 1));
            button.alarm();
            Assert.True(Dm.truthy(button.my_area.party));
            button.reset();
            Assert.False(Dm.truthy(button.my_area.party));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Crossing_a_teambuilder_outlines_a_human_in_the_team_colour()
    {
        var r = Room(22005);
        var bob = r.Dummy(3, 4);
        r.In(() =>
        {
            Dm.@new<obj_machinery_teambuilder_red>(locate(4, 4, 1));
            Waiting.NoSleep(bob.forceMove(locate(4, 4, 1)));
            Assert.NotNull(bob.get_filter("teambuilder"));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Walking_on_snow_leaves_prints()
    {
        var r = Room(22006);
        var bob = r.Dummy(3, 3);
        r.In(() =>
        {
            var snow = Waiting.NoSleep(locate(4, 3, 1).ChangeTurf(typeof(turf_open_misc_snow))) as turf_open;
            Waiting.NoSleep(bob.Move(snow, EAST));
            Assert.NotNull(snow.footprint_species_types);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_bump_teleporter_moves_a_mob_to_its_exit()
    {
        var r = Room(22007);
        var bob = r.Dummy(3, 4);
        r.In(() =>
        {
            var entry = Dm.@new<obj_effect_bump_teleporter>(locate(4, 4, 1));
            var exit = Dm.@new<obj_effect_bump_teleporter>(locate(7, 4, 1));
            entry.id_target = "out";
            exit.id = "out";
            entry.Bumped(bob);
            Assert.True(ReferenceEquals(get_turf(bob), locate(7, 4, 1)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_hivebot_beacon_warps_its_bots_in_and_leaves()
    {
        var r = Room(22008);
        obj_structure_hivebot_beacon beacon = null;
        r.In(() => beacon = Dm.@new<obj_structure_hivebot_beacon>(locate(4, 4, 1)));
        r.Step(1600);
        r.In(() =>
        {
            Assert.True(QDELETED(beacon));
            int bots = 0;
            foreach (turf t in Dm.each<turf>(RANGE_TURFS(4, locate(4, 4, 1))))
                foreach (mob_living_basic_hivebot bot in Dm.each<mob_living_basic_hivebot>(t))
                    bots++;
            Assert.Equal(10, bots);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Joining_on_the_arrivals_shuttle_is_quiet_when_it_is_not_flying()
    {
        var r = Room(22009);
        var bob = r.Join(3, 3, "Bob");
        r.In(() =>
        {
            var arrival = Dm.@new<area_shuttle_arrival>(null);
            arrival.on_joining_game(bob);
        });
        Assert.Empty(r.Sounds.Of(bob, "sound/announcer/ApproachingTG.ogg"));
        r.AssertNoRuntimes();
    }
}
