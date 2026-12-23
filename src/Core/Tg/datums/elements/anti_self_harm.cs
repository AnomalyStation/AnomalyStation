// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/anti_self_harm.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_anti_self_harm;

namespace Anomaly.Core.Tg;

// The whole file: stops a basic mob from biting itself by accident (right-click still does it).

// Prevents a basic mob from hitting themselves by accident.
// tg: code/datums/elements/anti_self_harm.dm:6
public partial class datum_element_anti_self_harm : datum_element
{
    // tg: code/datums/elements/anti_self_harm.dm:8
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isbasicmob(target))
            return ELEMENT_INCOMPATIBLE;
        RegisterSignal(target, COMSIG_HOSTILE_PRE_ATTACKINGTARGET, nameof(on_hostile_pre_attackingtarget));
        return dot;
    }

    // tg: code/datums/elements/anti_self_harm.dm:14
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_HOSTILE_PRE_ATTACKINGTARGET);
        return base.Detach(source, __extra);
    }

    // tg: code/datums/elements/anti_self_harm.dm:18
    [SignalHandler]
    public virtual object on_hostile_pre_attackingtarget(mob_living_basic parent_mob = null, atom target = null, object is_adjacent = null, DmList modifiers = null)
    {
        if (parent_mob != target)
            return null;
        if (Dm.truthy(modifiers?[RIGHT_CLICK]))
            return null;

        // A balloon alert would be too distracting mid-combat.
        to_chat(parent_mob, span_warning(I18n.T(Tx.you_decide_against_attacking_yourself_yo)));
        return COMPONENT_HOSTILE_NO_ATTACK;
    }
}
