// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/pick_and_drop_only.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a dextrous holder may pick items up and drop them, but not use them. The var block is generated.

/// Give to a human or other dextrous mob to have them only be able to pick up and drop items, and not use them on anything
// tg: code/datums/elements/pick_and_drop_only.dm:2
public partial class datum_element_pick_and_drop_only : datum_element
{
    private static DmList item_use_signals() => Dm.list(COMSIG_ITEM_ATTACK,
        COMSIG_ITEM_ATTACK_SECONDARY,
        COMSIG_ITEM_ATTACK_ATOM,
        COMSIG_ITEM_ATTACK_SELF,
        COMSIG_ITEM_ATTACK_SELF_SECONDARY,
        COMSIG_ITEM_INTERACTING_WITH_ATOM,
        COMSIG_ITEM_INTERACTING_WITH_ATOM_SECONDARY);

    // tg: code/datums/elements/pick_and_drop_only.dm:5
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);

        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        RegisterSignal(target, COMSIG_LIVING_PICKED_UP_ITEM, nameof(on_picked_up));
        return dot;
    }

    // tg: code/datums/elements/pick_and_drop_only.dm:13
    [SignalHandler]
    public virtual void on_picked_up(mob_living liver = null, obj_item item = null)
    {
        RegisterSignal(item, COMSIG_ITEM_DROPPED, nameof(on_dropped));

        RegisterSignals(item, item_use_signals(), nameof(on_item_use));
    }

    // tg: code/datums/elements/pick_and_drop_only.dm:28
    [SignalHandler]
    public virtual void on_dropped(obj_item item = null, mob user = null)
    {
        DmList signals = item_use_signals();
        Dm.append(ref signals, COMSIG_ITEM_DROPPED);
        UnregisterSignal(item, signals);
    }

    // tg: code/datums/elements/pick_and_drop_only.dm:41
    [SignalHandler]
    public virtual object on_item_use(params object[] __extra)
    {
        // CANCEL EVERYTHING, WAHAHAHA!!
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}
