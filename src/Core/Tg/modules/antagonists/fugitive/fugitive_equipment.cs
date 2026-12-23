// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/fugitive_equipment.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_fugitive_fugitive_equipment;

namespace Anomaly.Core.Tg;

// The whole file: the invisible man's camouflage implant, whose action fades its owner to alpha 35 and back (with sparks), and which
// an EMP may overload; the invisibility pen has no procs. The var blocks are generated.

// tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:1
public partial class obj_item_implant_camouflage : obj_item_implant
{
    // tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:6
    public override async DmTask<object> emp_act(object severity = null, params object[] __extra)
    {
        object dot = await base.emp_act(severity, __extra);

        if (prob(15 * Dm.num(severity)))
        {
            visible_message(span_warning(I18n.T(Tx.the_cloaking_systems_inside_your_implant)), blind_message: span_hear(I18n.T(Tx.you_hear_a_fizzle_and_the_snapping)));
            foreach (datum_action_item_action_camouflage cloaking_ability in Dm.each<datum_action_item_action_camouflage>(actions))
                cloaking_ability.remove_cloaking();
        }
        return dot;
    }
}

// tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:14
public partial class datum_action_item_action_camouflage : datum_action_item_action
{
    // tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:24
    public override async DmTask Remove(mob remove_from = null)
    {
        if (owner != null)
            remove_cloaking();

        await base.Remove(remove_from);
    }

    // tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:30
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        object dot = await base.do_effect(trigger_flags);
        if (!Dm.truthy(dot))
            return dot;

        if (Dm.truthy(cloaking))
            remove_cloaking();
        else
        {
            owner.alpha = camouflage_alpha;
            to_chat(owner, span_notice(I18n.T(Tx.you_activate_your_camouflage_and_blend_i)));
            cloaking = TRUE;
        }
        return dot;
    }

    /**
     * Returns the owner's alpha value to its initial value,
     *
     * Disables cloaking and flashes sparks. Used when toggling the ability, as well as to
     * make sure the action properly resets its owner when removed.
     */
    // tg: code/modules/antagonists/fugitive/fugitive_equipment.dm:49
    public virtual void remove_cloaking()
    {
        do_sparks(2, FALSE, owner);
        owner.alpha = Dm.num(Dm.initial(owner, nameof(atom.alpha)));
        to_chat(owner, span_notice(I18n.T(Tx.you_disable_your_camouflage_and_become_v)));
        cloaking = FALSE;
    }
}
