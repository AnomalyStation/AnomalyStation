// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_host_mob.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_host_mob;

namespace Anomaly.Core.Tg;

// The whole file: the backseat mob that holds a host's mind while a blood worm drives the body. The var block is generated.

// tg: code/modules/antagonists/blood_worm/blood_worm_host_mob.dm:2
public partial class mob_living_blood_worm_host : mob_living
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_host_mob.dm:7
    public override async DmTask<object> Login()
    {
        object dot = await base.Login();
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.truthy(IS_CHANGELING(this)))
        {
            to_chat(this, span_good(I18n.T(Tx.the_blood_worm_in_your_body_is)));
            if (expel_worm_action == null)
            {
                expel_worm_action = Dm.@new<datum_action_changeling_expel_worm>(this);
                await expel_worm_action.Grant(this);
            }
        }
        return dot;
    }
}
