// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/changeling/powers/expel_worm.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_changeling_powers_expel_worm;

namespace Anomaly.Core.Tg;

// The whole file: Expel Worm, the changeling host's action that forces a blood worm out of its body. The var block is generated.

// tg: code/modules/antagonists/changeling/powers/expel_worm.dm:1
public partial class datum_action_changeling_expel_worm : datum_action
{
    // tg: code/modules/antagonists/changeling/powers/expel_worm.dm:10
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!Dm.truthy(IS_CHANGELING(owner)))
            return FALSE;
        if (!(owner is mob_living_blood_worm_host))
            return FALSE;
        if (!HAS_TRAIT(owner.loc, TRAIT_BLOOD_WORM_HOST))
            return FALSE;
        if (!Dm.truthy(Dm.locate<mob_living_basic_blood_worm>(owner.loc)))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/changeling/powers/expel_worm.dm:21
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = null;
        dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;
        mob_living_basic_blood_worm invader = Dm.locate<mob_living_basic_blood_worm>(owner.loc);
        to_chat(owner, span_danger(I18n.T(Tx.you_expel_from_your_body, invader)));
        to_chat(invader, span_userdanger(I18n.T(Tx.you_are_forcefully_expelled_by_the_body, owner.loc)));
        invader.leave_host(); // hasta la vista, worm
        return TRUE;
    }
}
