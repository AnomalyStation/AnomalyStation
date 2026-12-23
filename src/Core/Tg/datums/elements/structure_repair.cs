// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/structure_repair.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_structure_repair;

namespace Anomaly.Core.Tg;

/// Intercepts attacks from mobs with this element to instead repair specified structures.
// tg: code/datums/elements/structure_repair.dm:2
public partial class datum_element_structure_repair : datum_element
{
    // tg: code/datums/elements/structure_repair.dm:13
    [DmParams("target", "heal_amount", "structure_types_typecache")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        heal_amount = Dm.arg(__extra, 0) ?? 5f;
        structure_types_typecache = Dm.arg(__extra, 1) as DmList ?? (DmList)typecacheof(Dm.list(typeof(obj_structure)));
        RegisterSignals(target, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_HOSTILE_PRE_ATTACKINGTARGET), nameof(try_repair));
        return dot;
    }

    // tg: code/datums/elements/structure_repair.dm:26
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_HOSTILE_PRE_ATTACKINGTARGET));
        return base.Detach(source, __extra);
    }

    /// If the target is of a valid type, interrupt the attack chain to repair it instead
    // tg: code/datums/elements/structure_repair.dm:31
    [SignalHandler]
    public virtual object try_repair(mob_living fixer = null, atom target = null, object proximity = null)
    {
        if (!Dm.truthy(proximity) || !Dm.truthy(is_type_in_typecache(target, structure_types_typecache)))
            return NONE;

        if (Dm.num(target.get_integrity()) >= Dm.num(target.max_integrity))
        {
            target.balloon_alert(fixer, I18n.T(Tx.not_damaged));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        Waiting.NoSleep(target.repair_damage(heal_amount));
        fixer.Beam(target, icon_state: "sendbeam", time: 0.4f * SECONDS);
        fixer.visible_message(
            span_danger(I18n.T(Tx.repairs, fixer, target)),
            span_danger(I18n.T(Tx.you_repair_leaving_it_at_stability, target, round(Dm.num(target.get_integrity()) * 100 / Dm.num(target.max_integrity)))));

        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}
