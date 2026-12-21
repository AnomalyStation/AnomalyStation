// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/_base_action.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the base of every blood worm action. Its button icons are generated; the click ability redraws the button's overlay.

// tg: code/modules/antagonists/blood_worm/actions/_base_action.dm:2
public partial class datum_action_cooldown_mob_cooldown_blood_worm : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/antagonists/blood_worm/actions/_base_action.dm:14
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        object dot = await base.set_click_ability(on_who);
        await build_all_button_icons(UPDATE_BUTTON_OVERLAY);
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/_base_action.dm:18
    public override async DmTask<object> unset_click_ability(mob on_who = null, float? refund_cooldown = null)
    {
        object dot = await base.unset_click_ability(on_who, refund_cooldown);
        await build_all_button_icons(UPDATE_BUTTON_OVERLAY);
        return dot;
    }
}
