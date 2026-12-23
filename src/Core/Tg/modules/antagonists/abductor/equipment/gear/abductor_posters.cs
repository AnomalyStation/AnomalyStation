// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/gear/abductor_posters.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_equipment_gear_abductor_posters;

namespace Anomaly.Core.Tg;

// The abductors' posters: only an abductor can tear one down, and only with a tool sharp enough. The posters themselves are data
// (their var blocks are generated).

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_posters.dm:9
public partial class obj_structure_sign_poster_abductor : obj_structure_sign_poster
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_posters.dm:15
    public override async DmTask tear_poster(mob user = null)
    {
        if (!HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_KNOWLEDGE))
        {
            balloon_alert(user, I18n.T(Tx.it_wont_budge));
            return;
        }
        await base.tear_poster(user);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_posters.dm:21
    public override async DmTask<object> wirecutter_act(mob_living user = null, obj_item tool = null)
    {
        if (tool.toolspeed >= 0.2)
        {
            balloon_alert(user, I18n.T(Tx.tool_too_weak));
            return ITEM_INTERACT_BLOCKING;
        }
        return await base.wirecutter_act(user, tool);
    }
}
