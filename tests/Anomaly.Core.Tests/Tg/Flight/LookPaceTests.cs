using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

// DV2070: when too many things ask how the wind blows they ask less often, far ones first, and none is forgotten.
public class LookPaceTests
{
    // Things that look whenever they are told to: the longest that one of each kind had to wait once it has settled, and the looks a tick from then on.
    private static (int Near, int Far, double Looks, int Most) Run(T2Room r, LookPace pace, int near, int far, int ticks = 100)
    {
        var next = new long[near + far];
        var last = new long[near + far];
        (int longNear, int longFar, int looks, int most) = (0, 0, 0, 0);
        long from = r.World.Tick + 80;
        while (r.World.Tick < from + ticks)
        {
            r.Step();
            long now = r.World.Tick;
            int done = 0;
            r.In(() =>
            {
                for (int i = 0; i < next.Length; i++)
                {
                    if (next[i] > now)
                        continue;
                    if (now >= from + 20 && i < near)
                        longNear = Math.Max(longNear, (int)(now - last[i]));
                    else if (now >= from + 20)
                        longFar = Math.Max(longFar, (int)(now - last[i]));
                    last[i] = now;
                    next[i] = now + pace.Next(r.World, i, 4, i < near ? (5, 5, 1) : (500, 500, 1));
                    done++;
                }
            });
            if (now <= from)
                pace.TakeStatus(); // (only what it says once it has settled counts)
            if (now < from)
                continue;
            looks += done;
            most = Math.Max(most, done);
        }
        return (longNear, longFar, looks / (double)ticks, most);
    }

    private static (T2Room R, LookPace Pace) Room()
    {
        var r = new T2Room(4600);
        r.In(() => Dm.append(ref GLOB.clients, new client { ckey = "watcher", eye = Dm.@new<obj_structure_closet>(locate(8, 8, 1)) }));
        return (r, new LookPace("test", 120));
    }

    [Fact]
    public void WithinTheBudgetNobodyWaits()
    {
        (T2Room r, LookPace pace) = Room();
        Assert.Equal((4, 4), Run(r, pace, 100, 300) is var (near, far, _, _) ? (near, far) : default);
        Assert.False(pace.IsOver);
        Assert.Null(pace.TakeStatus());
    }

    [Theory]
    [InlineData(50, 700, 4, 8)] // 12 and 175 looks a tick
    [InlineData(50, 1500, 4, 16)]
    [InlineData(600, 600, 8, 16)]
    public void OverItTheFarOnesWaitFirstAndNoneLongerThanFourTimes(int near, int far, int longNear, int longFar)
    {
        (T2Room r, LookPace pace) = Room();
        (int waitsNear, int waitsFar, double looks, int most) = Run(r, pace, near, far);
        Assert.Equal((longNear, longFar), (waitsNear, waitsFar));
        Assert.InRange(looks, 60, 125);
        Assert.InRange(most, 1, 250); // (they do not all look in the same tick, near ones that wait for nobody aside)
        Assert.Contains($"of 120 looks a tick, near x{longNear / 4} far x{longFar / 4}", pace.TakeStatus());
    }

    [Fact]
    public void ALargerBudgetActsAtOnce()
    {
        (T2Room r, LookPace pace) = Room();
        Run(r, pace, 0, 1500);
        Assert.True(pace.IsOver);
        pace.Looks = UpdateBudget.MostLooks;
        Assert.Equal(4, Run(r, pace, 0, 1500).Far);
        Assert.False(pace.IsOver);
    }
}
