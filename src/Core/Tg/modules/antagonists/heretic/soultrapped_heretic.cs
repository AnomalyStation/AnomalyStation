// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/soultrapped_heretic.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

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
            to_chat(owner, span_ghostalert(I18n.T("You are the trapped soul of the Heretic you once were. You may attempt to convince your wielders to unbind you, granting you some degree of freedom, and them access to some of your powers. You were enslaved by the cult, but are not a member of it, and retain what remains of your free will. Besides this, there is little to be done but commentary. Try not to get trapped in a locker.")));
        owner.current.log_message("was sacrificed to Nar'sie as a Heretic, and sealed inside a longsword.", LOG_GAME);
        var epic_fail = Dm.@new<datum_objective_heretic_trapped>();
        epic_fail.completed = FALSE;
        Dm.append(ref objectives, epic_fail);
    }
}
