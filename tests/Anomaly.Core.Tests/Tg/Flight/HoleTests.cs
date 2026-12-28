using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

/// <summary>DV2018: the singularity drifts evenly, and eats what flies into it at that moment, so nothing comes out on the other side.</summary>
public class HoleTests(ITestOutputHelper output)
{
    private const int Size = 34, Middle = 17;

    private static AudioRoom Room(bool space, int levels = 1)
    {
        var r = new AudioRoom(Size, Size, seed: 77, levels: levels);
        r.In(() =>
        {
            LocomotionSeam.Install(r.World);
            for (int x = 2; space && x < Size; x++)
                for (int y = 2; y < Size; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space)));
        });
        r.Step(2);
        return r;
    }

    private static datum_component_singularity Pull(obj_singularity hole) => (datum_component_singularity)hole.singularity_component.resolve();

    private static (double X, double Y) PlaceOf(AudioRoom r, atom_movable thing)
    {
        if (thing.dm_flight.IsNone)
            return (thing.x, thing.y);
        (double x, double y, _) = thing.dm_flight.At(r.World.Tick);
        return (x, y);
    }

    [Theory]
    [InlineData(600, true)]
    [InlineData(1200, true)]
    [InlineData(3000, false)]
    public void What_flies_into_a_singularity_is_eaten_at_that_moment(int energy, bool space)
    {
        AudioRoom r = Room(space);
        obj_singularity hole = null;
        var things = new List<atom_movable>();
        r.In(() =>
        {
            hole = (obj_singularity)Dm.@new(typeof(obj_singularity), locate(Middle, Middle, 1), (float)energy);
            for (int i = 0; i < 60; i++)
            {
                double way = i * 2.39996, far = 4 + 10.0 * i / 60;
                turf on = locate((int)Math.Round(Middle + far * Math.Cos(way)), (int)Math.Round(Middle + far * Math.Sin(way)), 1);
                things.Add(i % 3 == 2 ? Dm.@new<obj_structure_girder_displaced>(on) : i % 3 == 1 ? Dm.@new<obj_item_stack_rods>(on) : Dm.@new<obj_item_wrench>(on));
            }
        });
        (int moved, int inside) = (0, 0);
        for (int t = 0; t < 240; t++)
        {
            r.Step(1);
            r.In(() =>
            {
                double range = Dm.num(Pull(hole).consume_range) + 0.5;
                (double hx, double hy) = PlaceOf(r, hole);
                foreach (atom_movable thing in things.Where(t => !QDELETED(t) && t.dm_flight.IsMoving))
                {
                    (double x, double y) = PlaceOf(r, thing);
                    moved++;
                    inside += Math.Sqrt((x - hx) * (x - hx) + (y - hy) * (y - hy)) < range - 0.01 ? 1 : 0;
                }
            });
        }
        int eaten = things.Count(t => QDELETED(t));
        output.WriteLine($"{eaten} of {things.Count} eaten, seen on its way {moved} times, inside {inside}");
        Assert.True(eaten > 25);
        Assert.True(moved > 200);
        Assert.Equal(0, inside);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(300)] // three tiles wide
    [InlineData(1200)] // seven tiles
    public void It_drifts_evenly_and_never_jumps(int energy)
    {
        AudioRoom r = Room(space: false);
        obj_singularity hole = null;
        r.In(() => hole = (obj_singularity)Dm.@new(typeof(obj_singularity), locate(Middle, Middle, 1), (float)energy));
        r.Step(30);
        ((double X, double Y) at, (double X, double Y) speed) = (PlaceOf(r, hole), default);
        (double jolt, double off, double way) = (0, 0, 0);
        for (int t = 0; t < 400; t++)
        {
            r.Step(1);
            (double X, double Y) now = PlaceOf(r, hole), step = (now.X - at.X, now.Y - at.Y);
            jolt = t == 0 ? 0 : Math.Max(jolt, Math.Max(Math.Abs(step.X - speed.X), Math.Abs(step.Y - speed.Y)));
            off = Math.Max(off, Math.Max(Math.Abs(hole.x - now.X), Math.Abs(hole.y - now.Y)));
            way += Math.Sqrt(step.X * step.X + step.Y * step.Y);
            (at, speed) = (now, step);
        }
        output.WriteLine($"{way:0.0} tiles in 400 ticks, at most {off:0.00} tiles off its tile's middle, its speed changes by at most {jolt:0.0000} tiles a tick");
        Assert.InRange(way, 25, 62);
        Assert.InRange(off, 0.2, 1.1);
        Assert.InRange(jolt, 0, 0.035); // it turns round in ten ticks, and slows down before the edge of the map
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_it_pulls_flies_to_where_it_will_be()
    {
        AudioRoom r = Room(space: false);
        (obj_singularity hole, obj_item_wrench wrench) = (null, null);
        r.In(() =>
        {
            hole = (obj_singularity)Dm.@new(typeof(obj_singularity), locate(8, 8, 1), 300f);
            Pull(hole).roaming = FALSE;
            Assert.True(LocomotionSeam.Roam(hole, EAST));
            wrench = Dm.@new<obj_item_wrench>(locate(10, 22, 1));
        });
        r.Step(12);
        r.In(() => Waiting.Detach(wrench.throw_at(hole, 20, 3, spin: 0)));
        r.Step(28);
        Assert.True(hole.x > 12, $"the hole is at {hole.x}");
        Assert.True(QDELETED(wrench), $"the wrench lies at {wrench.x}, {wrench.y}, the hole is at {hole.x}, {hole.y}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Whoever_touches_it_is_gone_at_once()
    {
        AudioRoom r = Room(space: false);
        (obj_singularity hole, mob_living near, mob_living far) = (null, null, null);
        r.In(() =>
        {
            hole = (obj_singularity)Dm.@new(typeof(obj_singularity), locate(Middle, Middle, 1), 300f);
            datum_component_singularity pull = Pull(hole);
            pull.roaming = FALSE;
            Assert.Equal(1f, Dm.num(pull.consume_range));
            near = r.Dummy(Middle + 1, Middle);
            far = r.Dummy(Middle + 3, Middle);
        });
        r.Step(1);
        Assert.True(QDELETED(near));
        Assert.False(QDELETED(far));
        r.AssertNoRuntimes();
    }
}
