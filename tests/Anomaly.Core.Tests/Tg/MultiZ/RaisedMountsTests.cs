using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.Lighting;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// Lamps and cameras in the upper half of a tall room, on the multi-z fixture (two linked levels, a 3 x 3 room on each from (2, 2) to
/// (4, 4), open space at (3, 3, 2) over the middle of the lower room): they light and watch the floor below through the open space, and a
/// closed floor under them lets nothing through.
/// </summary>
public class RaisedMountsTests
{
    private const int Second = 20;

    private static World Boot(out TgTestWorld.Log log, bool open)
    {
        World world = T2Maps.Boot("multiz", out log);
        using (world.Enter())
            if (!open)
                Waiting.NoSleep(locate(3, 3, 2).ChangeTurf(typeof(turf_open_floor_iron)));
        return world;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALampLightsTheFloorBelowThroughOpenSpaceOnly(bool open)
    {
        World world = Boot(out TgTestWorld.Log log, open);
        using (world.Enter())
        {
            float Lum(int x, int y, int z) => Dm.num(locate(x, y, z).get_static_lumcount());
            float before = Lum(3, 3, 1);
            var lamp = Dm.@new<test_lum_lamp>(locate(4, 3, 2));
            lamp.anchored = TRUE; // as a wall lamp is: a loose thing falls through the open space
            Waiting.NoSleep(lamp.forceMove(locate(3, 3, 2)));
            world.Step(Second);

            Assert.Same(locate(3, 3, 2), lamp.loc);
            // lighting_source.dm:270 falloff_at_coord: every corner of the lamp's column is half a tile off on both axes, and one level down
            float Falloff(float levels) => 1 - MathF.Sqrt(0.5f + levels * levels + LIGHTING_HEIGHT) / 3;
            Assert.Equal(Falloff(0), Lum(3, 3, 2), 1e-3f);
            Assert.Equal(before + (open ? Falloff(1) : 0), Lum(3, 3, 1), 1e-3f);

            qdel(lamp);
            world.Step(Second);
            Assert.Equal(before, Lum(3, 3, 1), 1e-3f);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AConsoleShowsTheFloorBelowARaisedCameraThroughOpenSpaceOnly(bool open)
    {
        World world = Boot(out TgTestWorld.Log log, open);
        using (world.Enter())
        {
            var console = Dm.@new<obj_machinery_computer_security>(locate(2, 2, 1));
            console.active_camera = Dm.@new<obj_machinery_camera>(locate(3, 3, 2));
            console.update_active_camera_screen();
            var cells = FeedCells.Decode(console.cam_screen.FeedCells(), (int)Dm.world.maxx, (int)Dm.world.maxy, (int)Dm.world.maxz);
            Assert.Contains((3, 3, 2), cells);
            Assert.Equal(open, cells.Contains((3, 3, 1)));
            Assert.Equal(open, cells.Any(c => c.Z == 1));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    // SScameras.get_camera_chunk: a chunk is kept under the lowest level of its stack, so a camera of an upper level must find it there
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheAiLosesTheFloorBelowWhenARaisedCameraIsCut(bool open)
    {
        World world = Boot(out TgTestWorld.Log log, open);
        using (world.Enter())
        {
            bool Seen(int z) => SScameras.is_visible_by_cameras(locate(3, 3, z));
            var camera = Dm.@new<obj_machinery_camera>(locate(3, 3, 2));
            world.Step(Second);
            Assert.True(Seen(2));
            Assert.Equal(open, Seen(1));

            camera.toggle_cam(null, 0);
            world.Step(Second);
            Assert.False(Seen(2));
            Assert.False(Seen(1));

            camera.toggle_cam(null, 0);
            world.Step(Second);
            Assert.True(Seen(2));
            Assert.Equal(open, Seen(1));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    // DV1758: nothing lies below the glass floor of the lowest level
    [Fact]
    public void ACameraOverAGlassFloorOfTheLowestLevelJoinsTheAisView()
    {
        World world = Boot(out TgTestWorld.Log log, open: true);
        using (world.Enter())
        {
            bool Seen(int z) => SScameras.is_visible_by_cameras(locate(3, 3, z));
            Waiting.NoSleep(locate(3, 3, 1).ChangeTurf(typeof(turf_open_floor_glass)));
            Assert.False(Seen(1)); // the view is made before the camera comes

            var camera = Dm.@new<obj_machinery_camera>(locate(3, 3, 2));
            world.Step(Second);
            Assert.True(Seen(2));
            Assert.True(Seen(1));

            camera.toggle_cam(null, 0);
            world.Step(Second);
            Assert.False(Seen(2));
            Assert.False(Seen(1));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    // What hangs on a tall room's upper wall is out of a hand's 3 metres from the floor two tiles off; from a stepladder's top (DV1700) the bulb is changed and
    // the camera is cut by plain clicks
    [Fact]
    public void ABulbIsChangedAndACameraCutFromAStepladderNotFromTheFloor()
    {
        World world = Boot(out TgTestWorld.Log log, open: true);
        using (world.Enter())
        {
            Waiting.NoSleep(locate(2, 3, 2).ChangeTurf(typeof(turf_open_openspace)));
            var lamp = Dm.@new<obj_machinery_light>(locate(2, 3, 2));
            var camera = Dm.@new<obj_machinery_camera>(locate(2, 3, 2));
            camera.set_panel_open(TRUE);
            Waiting.NoSleep(lamp.break_light_tube(TRUE));
            var bob = Dm.@new<mob_living_carbon_human>(locate(4, 3, 1));
            var tube = Dm.@new<obj_item_light_tube>(locate(3, 3, 1));
            var cutters = Dm.@new<obj_item_wirecutters>(locate(3, 3, 1));
            world.Step(2);

            void Use(obj_item item, atom on)
            {
                Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(item))));
                Waiting.Detach(bob.ClickOn(on, "icon-x=16;icon-y=16;left=1"));
                world.Step(Second);
                Waiting.NoSleep(bob.drop_all_held_items()); // the broken tube comes into the hand when a new one goes in
            }

            Use(tube, lamp);
            Use(cutters, camera);
            Assert.Equal(LIGHT_BROKEN, Dm.num(lamp.status));
            Assert.True(Dm.truthy(camera.camera_enabled));

            Waiting.NoSleep(bob.forceMove(locate(3, 2, 1)));
            var ladder = Dm.@new<obj_structure_stepladder>(locate(3, 3, 1));
            world.Step(25);
            Waiting.Detach(ladder.climb_up(bob));
            world.Step(45);
            Assert.Same(locate(3, 3, 2), bob.loc);
            Use(tube, lamp);
            Use(cutters, camera);
            Assert.Equal(LIGHT_OK, Dm.num(lamp.status));
            Assert.False(Dm.truthy(camera.camera_enabled));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
