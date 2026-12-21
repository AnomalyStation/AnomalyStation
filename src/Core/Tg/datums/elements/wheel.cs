// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/wheel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Element which spins you as you move
// tg: code/datums/elements/wheel.dm:2
public partial class datum_element_wheel : datum_element
{
    // tg: code/datums/elements/wheel.dm:4
    [DmParams("target")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!ismovable(target))
            return ELEMENT_INCOMPATIBLE;
        RegisterSignal(target, COMSIG_MOVABLE_MOVED, nameof(on_moved));
        return dot;
    }

    // tg: code/datums/elements/wheel.dm:9
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, COMSIG_MOVABLE_MOVED);
        return dot;
    }

    // tg: code/datums/elements/wheel.dm:13
    [SignalHandler]
    public virtual void on_moved(atom_movable moved = null, object oldloc = null, object direction = null, object forced = null)
    {
        if (Dm.truthy(forced) || Dm.truthy(CHECK_MOVE_LOOP_FLAGS(moved, MOVEMENT_LOOP_OUTSIDE_CONTROL)))
            return;
        if (moved is mob_living living_moved)
        {
            if (Dm.truthy(living_moved.incapacitated) || living_moved.body_position == LYING_DOWN)
                return;
        }
        float rotation_degree = 360 / 3;
        if (Dm.truthy(Dm.bitand(direction, SOUTHWEST)))
            rotation_degree *= -1;

        var to_turn = turn(moved.transform, rotation_degree) as matrix;
        animate(moved, Dm.named("transform", to_turn), Dm.named("time", 1), Dm.named("flags", ANIMATION_PARALLEL));
    }
}
