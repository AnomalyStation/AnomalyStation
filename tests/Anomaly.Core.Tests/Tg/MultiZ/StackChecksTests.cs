using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tests.Tg.Wave4.TurfArea;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// DV367: what tg does only on a level with others in its stack, on the multi-z fixture (two linked levels, a 3 x 3 room on each from (2, 2) to
/// (4, 4), open space at (3, 3, 2)): a changed turf tells the turfs above and below, and lava looks at them for its light.
/// </summary>
public class StackChecksTests
{
    // lava over a 3 x 3 square, each tile's light worked out once the whole pool is there, as at a map's load
    private static void Pool(int x0, int y0, int z)
    {
        for (int x = x0; x < x0 + 3; x++)
            for (int y = y0; y < y0 + 3; y++)
                Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_open_lava)));
        Refresh(x0, y0, z);
    }

    private static void Refresh(int x0, int y0, int z)
    {
        for (int x = x0; x < x0 + 3; x++)
            for (int y = y0; y < y0 + 3; y++)
                Assert.IsAssignableFrom<turf_open_lava>(locate(x, y, z)).refresh_light();
    }

    private static bool Lit(int x, int y, int z)
    {
        turf lava = Assert.IsAssignableFrom<turf_open_lava>(locate(x, y, z));
        Assert.Equal(Dm.truthy(lava.light_on), lava.light != null);
        return Dm.truthy(lava.light_on);
    }

    private static void NoRuntimes(TgTestWorld.Log log) => Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 3)] // under and over the open space, whose element listens
    public void AChangedTurfTellsItsNeighbourOnTheTopAndTheBottomLevel(int x, int y)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            var watch = Dm.@new<datum_test_turfarea_listener>();
            watch.label = "del";
            for (int z = 1; z <= 2; z++)
                watch.RegisterSignal(locate(x, y, z), COMSIG_TURF_MULTIZ_DEL, nameof(datum_test_turfarea_listener.on_any));
            var lines = TurfAreaTrace.Of(world).Lines;

            Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_plating)));
            Assert.Equal(new[] { $"del turf({x},{y},2)(turf({x},{y},1),{Dm.str(Dm.DOWN)},null,null)" }, lines);
            lines.Clear();
            Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_floor_plating)));
            Assert.Equal(new[] { $"del turf({x},{y},1)(turf({x},{y},2),{Dm.str(Dm.UP)},null,null)" }, lines);
            NoRuntimes(log);
        }
    }

    // tg lights a pool's middle when anything but lava is within a tile on the level above or below, a closed floor too
    [Theory]
    [InlineData(1, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void LavaWithOtherTurfsAboveOrBelowItIsLitToItsMiddle(int z, bool open)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            if (!open)
                Waiting.NoSleep(locate(3, 3, 2).ChangeTurf(typeof(turf_open_floor_iron)));
            Pool(2, 2, z);
            Assert.True(Lit(3, 3, z));
            Assert.True(Lit(2, 2, z));
            NoRuntimes(log);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LavaTakenAwayLightsTheMiddleOfThePoolAboveOrBelowIt(int changed)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            Pool(2, 2, 1);
            Pool(2, 2, 2);
            Refresh(2, 2, 1); // the pool above it came later
            Assert.False(Lit(3, 3, 1));
            Assert.False(Lit(3, 3, 2));
            Assert.True(Lit(2, 2, 1));

            Waiting.NoSleep(locate(2, 2, changed).ChangeTurf(typeof(turf_open_floor_iron)));
            Assert.True(Lit(3, 3, 1));
            Assert.True(Lit(3, 3, 2));
            NoRuntimes(log);
        }
    }

    [Fact]
    public void LavaOnALevelOfItsOwnIsLitAlongItsEdgeOnly()
    {
        World world = T2Maps.Boot("areas", out TgTestWorld.Log log);
        using (world.Enter())
        {
            Assert.Equal(0f, OTHER_LEVELS_IN_STACK(1));
            Pool(3, 2, 1);
            Assert.False(Lit(4, 3, 1));
            Assert.True(Lit(3, 2, 1));

            Waiting.NoSleep(locate(3, 2, 1).ChangeTurf(typeof(turf_open_floor_iron)));
            Assert.True(Lit(4, 3, 1));
            NoRuntimes(log);
        }
    }
}
