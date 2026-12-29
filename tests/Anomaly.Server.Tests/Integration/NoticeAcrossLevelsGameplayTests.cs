using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV2028, DV2029 through the real server: creatures and turrets notice somebody on another level through a hole in its floor and hit them there, and know nothing of somebody
/// behind a floor.
/// </summary>
public class NoticeAcrossLevelsGameplayTests(ITestOutputHelper output)
{
    private static readonly Lazy<string> Maps = new(() => LevelFlightGameplayTests.HallMap("notice-hall", gravity: true));

    // Three levels of a hall, Alice on the second one; its floor is open from (11, 11) to (13, 13).
    private static RealHeadlessWorld Hall(bool open, out mob_living_carbon_human alice)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000 },
            new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "hall", MapsFolder = Maps.Value }, strict: false);
        alice = (mob_living_carbon_human)w.MobOf(w.Join("Alice"));
        using (w.World.Enter())
        {
            foreach (mob_living animal in Dm.each<mob_living>().ToList())
                if (animal != alice)
                    qdel(animal);
            for (int x = 11; open && x <= 13; x++)
                for (int y = 11; y <= 13; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
            Waiting.NoSleep(alice.forceMove(locate(12, 22, 2)));
        }
        w.Run(4);
        return w;
    }

    private static float Hurt(RealHeadlessWorld w, mob_living who)
    {
        using (w.World.Enter())
            return Dm.num(who.get_brute_loss());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATrooperShootsUpThroughAHoleAndNoticesNobodyBehindAFloor(bool open)
    {
        using RealHeadlessWorld w = Hall(open, out mob_living_carbon_human alice);
        mob_living_basic_trooper_syndicate_ranged trooper;
        using (w.World.Enter())
        {
            trooper = Dm.@new<mob_living_basic_trooper_syndicate_ranged>(locate(12, 9, 1));
            Waiting.NoSleep(alice.forceMove(locate(12, 14, 2)));
        }
        bool noticed = false;
        int ticks = 0;
        while (ticks++ < 400 && Hurt(w, alice) == 0)
        {
            w.Run(1);
            using (w.World.Enter())
                noticed |= ((datum_ai_controller)trooper.ai_controller).blackboard[BB_CURRENT_TARGET] == alice;
        }
        using (w.World.Enter())
        {
            output.WriteLine($"noticed {noticed}, hurt {Hurt(w, alice)} after {ticks} ticks; it is on ({trooper.x}, {trooper.y}, {trooper.z}), she on ({alice.x}, {alice.y}, {alice.z})");
            Assert.Equal(open, noticed);
            Assert.Equal(open, Hurt(w, alice) > 0);
        }
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Theory]
    [InlineData(9, 14)] // its shot goes to her middle
    [InlineData(11, 14)] // to her head, over the edge of the floor
    public void ATurretWakesForSomebodyOnTheLevelOverItAndHitsThem(int at, int her)
    {
        using RealHeadlessWorld w = Hall(open: true, out mob_living_carbon_human alice);
        obj_machinery_porta_turret_syndicate turret;
        using (w.World.Enter())
            turret = Dm.@new<obj_machinery_porta_turret_syndicate>(locate(12, at, 1));
        w.Run(60);
        using (w.World.Enter())
        {
            Assert.False(Dm.truthy(Dm.bitand(turret.datum_flags, DF_ISPROCESSING)), "it is awake with nobody near");
            Waiting.NoSleep(alice.forceMove(locate(12, her, 2)));
        }
        int ticks = 0;
        while (ticks++ < 200 && Hurt(w, alice) == 0)
            w.Run(1);
        output.WriteLine($"hurt {Hurt(w, alice)} after {ticks} ticks");
        Assert.True(Hurt(w, alice) > 0, "the turret did not hit her");
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
