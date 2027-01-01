using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tg.Lighting;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.M5x;

/// <summary>A creature's controller that only counts how often it decides, and the time it is told.</summary>
[DmPath("/datum/ai_controller/test_counting")]
public class test_counting_controller : datum_ai_controller
{
    public int Decided;
    public float Told;

    public override void SelectBehaviors(object seconds_per_tick = null)
    {
        Decided++;
        Told += Dm.num(seconds_per_tick);
    }
}

/// <summary>DV2071, DV2072: lighting, creatures' decisions and blasts take what is theirs of a tick and go on in the next, and nothing of it is left out.</summary>
public class SpreadWorkTests
{
    private const int W = 24, H = 16;

    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(W, H, seed: seed);
        r.In(() =>
        {
            for (int x = 3; x <= W - 2; x++)
                for (int y = 3; y <= H - 2; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
        });
        r.Step(20);
        return r;
    }

    [Fact]
    public void ALargeBlastTakesAtMostFourTicksFromTheMiddleOutwardAndHitsAll()
    {
        AudioRoom r = Room(7201);
        var crates = new List<obj>();
        r.In(() =>
        {
            for (int x = 3; x <= W - 2; x++)
                for (int y = 3; y <= H - 2; y++)
                    crates.Add(Dm.@new<obj_structure_closet_crate>(locate(x, y, 1)));
            Waiting.Detach(explosion(locate(12, 8, 1), 3, 14, 15, flash_range: 0, adminlog: FALSE, ignorecap: TRUE, silent: TRUE));
        });
        obj middle = crates.First(c => c.x == 12 && c.y == 8), edge = crates.First(c => c.x == W - 2 && c.y == H - 2);
        int ticks = 0, middleAt = -1, edgeAt = -1;
        float most = 0;
        float Whole(obj crate) => QDELETED(crate) ? 0 : Dm.num(crate.get_integrity());
        float whole = r.In(() => Whole(edge));
        while (r.In(() => Dm.truthy(SSexplosions.is_exploding()) && SSexplosions.highturf.len + SSexplosions.medturf.len + SSexplosions.lowturf.len + SSexplosions.held_throwturf.len > 0))
        {
            r.Step();
            ticks++;
            most = Math.Max(most, DmWorldState.Of(r.World).TickUsage);
            if (middleAt < 0 && r.In(() => Whole(middle)) < whole)
                middleAt = ticks;
            if (edgeAt < 0 && r.In(() => Whole(edge)) < whole)
                edgeAt = ticks;
            Assert.True(ticks <= 4, "the blast is not through after four ticks");
        }
        Assert.InRange(ticks, 2, 4);
        Assert.True(middleAt > 0 && edgeAt > middleAt, $"the middle was hit in tick {middleAt}, the edge in {edgeAt}");
        Assert.All(crates, crate => Assert.True(r.In(() => Whole(crate)) < whole, $"the crate at {crate.x}, {crate.y} was left out"));
        Assert.InRange(most, 1, TICK_LIMIT_RUNNING() + 5); // (the others had the rest of the tick)
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(SSexplosions.is_exploding())));
    }

    [Fact]
    public void ManyLampsAreWorkedOutOverSomeTicks()
    {
        AudioRoom r = Room(7202);
        r.Step(20);
        r.In(() =>
        {
            for (int i = 0; i < 400; i++)
                Dm.@new<test_lum_lamp>(locate(3 + i % 20, 3 + i / 20 % 12, 1));
        });
        int Left() => r.In(() => (int)(datum_controller_subsystem_lighting.sources_queue.len + datum_controller_subsystem_lighting.current_sources.len));
        Assert.True(Left() >= 400);
        r.Step(2);
        Assert.InRange(Left(), 1, 399);
        for (int i = 0; i < 20 && Left() > 0; i++)
            r.Step();
        Assert.Equal(0, Left());
    }

    [Fact]
    public void ManyCreaturesDecideOverSomeTicksAndNoneIsLeftOut()
    {
        AudioRoom r = Room(7203);
        r.Step(20);
        var all = new List<test_counting_controller>();
        r.In(() =>
        {
            for (int i = 0; i < 400; i++)
            {
                all.Add(new test_counting_controller());
                ((DmList)SSai_controllers.ai_controllers_by_status[AI_STATUS_ON]).Add(all[i]);
            }
        });
        bool some = false;
        for (int i = 0; i < 100; i++)
        {
            r.Step();
            some |= all.Any(c => c.Decided == 0) && all.Any(c => c.Decided > 0);
        }
        Assert.True(some, "all decided in the same tick");
        Assert.InRange(all.Min(c => c.Decided), 5, 20);
        Assert.InRange(all.Max(c => c.Decided) - all.Min(c => c.Decided), 0, 1);
        Assert.All(all, c => Assert.InRange(c.Told, 4f, 5.3f)); // (the time that it waited is told to it)
    }
}
