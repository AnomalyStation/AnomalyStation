// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/delete_on_drop.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated.

/**
 * Attaches to an item, if that item is dropped on the floor delete it
 */
// tg: code/datums/elements/delete_on_drop.dm:4
public partial class datum_element_delete_on_drop : datum_element
{
    // tg: code/datums/elements/delete_on_drop.dm:8
    [DmParams("target")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isitem(target))
            return COMPONENT_INCOMPATIBLE;
        RegisterSignals(target, Dm.list(COMSIG_ITEM_DROPPED, COMSIG_CASING_EJECTED), nameof(del_on_drop));
        return dot;
    }

    // tg: code/datums/elements/delete_on_drop.dm:13
    [DmParams("source")]
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, Dm.list(COMSIG_ITEM_DROPPED, COMSIG_CASING_EJECTED));
        return dot;
    }

    // tg: code/datums/elements/delete_on_drop.dm:18
    [SignalHandler]
    public virtual void del_on_drop(atom source = null, params object[] __extra)
    {
        if (isturf(source.loc))
            qdel(source);
    }
}
