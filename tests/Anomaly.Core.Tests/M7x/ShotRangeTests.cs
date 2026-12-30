using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tg;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.M7x;

/// <summary>Every shot ends after its range, whichever way it flies: nothing goes on through open space for ever, and up or down it flies as far and as fast as ahead.</summary>
public class ShotRangeTests
{
    private const int Side = 14, Levels = 7, Mid = 7;

    private static AudioRoom Space()
    {
        var r = new AudioRoom(Side, Side, seed: 4711, levels: Levels);
        r.In(() =>
        {
            TgToyRoom.LinkLevels(Levels);
            foreach (turf t in Dm.each<turf>(block(locate(1, 1, 1), locate(Side, Side, Levels))))
                Waiting.NoSleep(t.ChangeTurf(typeof(turf_open_space)));
        });
        return r;
    }

    private static obj_projectile_bullet Shoot(AudioRoom r, double yaw, double pitch, float range, float speed) => r.In(() =>
    {
        turf from = locate(Mid, Mid, pitch < 0 ? Levels - 1 : 2);
        obj_projectile_bullet p = Dm.@new<obj_projectile_bullet>(from);
        (p.range, p.maximum_range, p.speed) = (range, range, speed);
        Waiting.NoSleep(p.aim_projectile(locate(Mid, Side, from.z), from,
            params2list("icon-x=16;icon-y=16;left=1;button=left;" + ClientSeam.AimParam(Mid * 32, Mid * 32, 16, yaw, pitch))));
        Waiting.NoSleep(p.fire());
        return p;
    });

    // Where a shot is, in tiles east, north and up of where it started.
    private static (double East, double North, double Up) Place(AudioRoom r, obj_projectile p, double pitch) => r.In(() =>
    {
        (double x, double y) = ShotGeometry.PointOf(p);
        double up = ShotGeometry.HeightAt(p, x, y) + (Dm.num(p.z) - (pitch < 0 ? Levels - 1 : 2)) * ShotGeometry.CeilingPixels - 16;
        return (x / 32 - Mid, y / 32 - Mid, up / 32);
    });

    private static double Way((double East, double North, double Up) to) => Math.Sqrt(to.East * to.East + to.North * to.North + to.Up * to.Up);

    [Fact]
    public void EveryProjectileHasARangeAndASpeed()
    {
        var r = new AudioRoom(8, 8, seed: 4712);
        r.In(() =>
        {
            Type[] all = Dm.each_cast<Type>(typesof(typeof(obj_projectile))).ToArray();
            Assert.True(all.Length > 300, $"{all.Length} kinds");
            Assert.Empty(all.Where(t => !(Dm.num(Dm.initial(t, (obj_projectile p) => p.range)) is > 0 and <= 500) || !(Dm.initial(t, (obj_projectile p) => p.speed) > 0)).Select(t => t.Name));
        });
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(45, 0)]
    [InlineData(0, 30)]
    [InlineData(30, 60)]
    [InlineData(200, -75)]
    [InlineData(45, 89)]
    public void AShotEndsAfterItsRangeWhicheverWayItFlies(double yaw, double pitch)
    {
        AudioRoom r = Space();
        obj_projectile p = Shoot(r, yaw, pitch, range: 4, speed: 0.4f);
        (double East, double North, double Up) at = default;
        for (int i = 0; i < 40 && !r.In(() => QDELETED(p)); i++)
        {
            at = Place(r, p, pitch);
            r.Step(1);
        }
        Assert.True(r.In(() => QDELETED(p)));
        Assert.True(Way(at) is > 3.4 and < 4.9, $"{Way(at):0.00} tiles: {at}");
    }

    [Theory]
    [InlineData(30)]
    [InlineData(-60)]
    [InlineData(85)]
    public void AShotFliesAsFastUpAndDownAsAhead(double pitch)
    {
        AudioRoom r = Space();
        obj_projectile level = Shoot(r, 0, 0, range: 50, speed: 0.4f), steep = Shoot(r, 90, pitch, range: 50, speed: 0.4f);
        r.Step(5);
        double ahead = Way(Place(r, level, 0)), up = Way(Place(r, steep, pitch));
        Assert.True(ahead > 2 && Math.Abs(up - ahead) < 0.3, $"{ahead:0.00} tiles ahead, {up:0.00} at {pitch}");
    }
}
