// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/soultrapped_heretic.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_soultrapped_heretic;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated.

/// A heretic that got soultrapped by cultists. Does nothing, other than signify they suck.
// tg: code/modules/antagonists/heretic/soultrapped_heretic.dm:2
public partial class datum_antagonist_soultrapped_heretic : datum_antagonist
{
    // tg: code/modules/antagonists/heretic/soultrapped_heretic.dm:24
    public override async DmTask on_gain()
    {
        await base.on_gain();
        var policy = get_policy(ROLE_SOULTRAPPED_HERETIC);
        if (Dm.truthy(policy))
            to_chat(owner, policy);
        else
            to_chat(owner, span_ghostalert(I18n.T(Tx.you_are_the_trapped_soul_of_the)));
        owner.current.log_message("was sacrificed to Nar'sie as a Heretic, and sealed inside a longsword.", LOG_GAME);
        var epic_fail = Dm.@new<datum_objective_heretic_trapped>();
        epic_fail.completed = FALSE;
        Dm.append(ref objectives, epic_fail);
    }
}
