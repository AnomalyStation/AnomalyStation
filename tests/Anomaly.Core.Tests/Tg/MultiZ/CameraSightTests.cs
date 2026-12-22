using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>DV1736: a camera's screen shows the level joined through open space (the multi-z fixture's hole at (3, 3, 2)), and the AI's camera net keeps tg's range.</summary>
public class CameraSightTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ACameraSeesThroughTheHoleFromEitherLevel(int z)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            var at = (turf)locate(2, 2, z);
            var camera = Dm.@new<obj_machinery_camera>(at);
            DmList seen = CameraSight.Turfs(camera, at, false);
            Assert.True(Dm.@in(locate(4, 4, z), seen));
            Assert.True(Dm.@in(locate(4, 4, 3 - z), seen));
            Assert.Equal(CameraSight.NormalRange, camera.view_range);
            camera.view_range = 1; // out of focus: the screen is no wider
            Assert.False(Dm.@in(locate(4, 4, z), CameraSight.Turfs(camera, at, false)));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
