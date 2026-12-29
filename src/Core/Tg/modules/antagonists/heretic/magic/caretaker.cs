// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/caretaker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_caretaker;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/caretaker.dm:1
public partial class datum_action_cooldown_spell_caretaker : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/caretaker.dm:18
    public override async DmTask Remove(mob removed_from = null)
    {
        (removed_from as mob_living)?.remove_status_effect(typeof(datum_status_effect_caretaker_refuge));
        await base.Remove(removed_from);
    }

    // tg: code/modules/antagonists/heretic/magic/caretaker.dm:22
    public override DmTask<object> is_valid_target(atom cast_on = null)
        => DmTask<object>.FromResult(isliving(cast_on) ? TRUE : FALSE);

    // tg: code/modules/antagonists/heretic/magic/caretaker.dm:25
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        foreach (mob_living alive in Dm.each<mob_living>(orange_through_floors(5, owner)))
        {
            if (alive.stat != DEAD && alive.client != null && Dm.@in(owner, view(alive)))
            {
                (owner as atom).balloon_alert(owner as mob, I18n.T(Tx.other_minds_nearby));
                return Dm.bitor(dot, SPELL_CANCEL_CAST);
            }
        }

        if ((cast_on as mob_living).has_status_effect(typeof(datum_status_effect_caretaker_refuge)) == null)
            return SPELL_NO_IMMEDIATE_COOLDOWN; // cooldown only on exit
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/caretaker.dm:38
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);

        var carbon_user = (mob_living_carbon)owner;
        if (carbon_user.has_status_effect(typeof(datum_status_effect_caretaker_refuge)) != null)
            carbon_user.remove_status_effect(typeof(datum_status_effect_caretaker_refuge));
        else
            await carbon_user.apply_status_effect(typeof(datum_status_effect_caretaker_refuge));
        return TRUE;
    }
}
