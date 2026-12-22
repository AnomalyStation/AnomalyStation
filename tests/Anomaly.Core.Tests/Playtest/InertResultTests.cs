using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.M4aTools.P4;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Playtest;

/// <summary>A reagent dispenser whose type has no port has no reagents, which a blast would trip over: none is left.</summary>
public class InertResultTests
{
    [Fact]
    public void EveryReagentDispenserIsLiveSoABlastBurstsItWithItsReagents()
    {
        // the full suite (2026-10-22): a singularity's blasts reached Meta's wall pepper tank, inert until its own procs are translated
        // (no Initialize, so no reagents), and boom() ran into its missing holder; boom guards an inert dispenser since. The pepper
        // tank went live with gaps SE1, and the serving dish, the last inert one, with gaps ST3: no reagent dispenser is inert now,
        // and a blast bursts the serving dish with its slop as tg's boom does.
        foreach (Type type in Dm.each_cast<Type>(Dm.typesof(typeof(obj_structure_reagent_dispensers))))
            Assert.False(InertSeam.IsInertType(type), type.Name + " is inert");
        var (room, _) = P4aToolTests.Room(9802);
        room.In(() =>
        {
            var dish = Dm.@new<obj_structure_reagent_dispensers_servingdish>(locate(6, 6, 1));
            Assert.False(InertSeam.IsInert(dish));
            Assert.True(Dm.num(((datum_reagents)dish.reagents).total_volume) > 0);
            Waiting.NoSleep(dish.boom());
            Assert.True(QDELETED(dish));
        });
        room.AssertNoRuntimes();
    }
}
