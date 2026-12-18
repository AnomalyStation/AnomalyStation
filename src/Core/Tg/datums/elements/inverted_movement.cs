// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/inverted_movement.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/elements/inverted_movement.dm:1
public partial class datum_element_inverted_movement : datum_element
{
    // tg: code/datums/elements/inverted_movement.dm:3
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;
        RegisterSignal(target, COMSIG_MOB_CLIENT_PRE_MOVE, nameof(invert_movement));
        return dot;
    }

    // tg: code/datums/elements/inverted_movement.dm:8
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_MOB_CLIENT_PRE_MOVE);
        return base.Detach(source, __extra);
    }

    // tg: code/datums/elements/inverted_movement.dm:12
    [SignalHandler]
    public virtual void invert_movement(mob_living source = null, DmList move_args = null)
    {
        float new_direct = REVERSE_DIR(Dm.num(move_args[MOVE_ARG_DIRECTION]));
        move_args[MOVE_ARG_DIRECTION] = new_direct;
        move_args[MOVE_ARG_NEW_LOC] = get_step(source, new_direct);
    }
}
