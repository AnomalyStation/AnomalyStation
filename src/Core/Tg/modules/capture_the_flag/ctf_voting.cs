// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_voting.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_capture_the_flag_ctf_voting;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated.

public partial class datum_controller_global_vars : datum_controller
{
    // tg: code/modules/capture_the_flag/ctf_voting.dm:1  GLOBAL_LIST_EMPTY(ctf_voting_controllers)
    public DmList ctf_voting_controllers;

    // tg: code/modules/capture_the_flag/ctf_voting.dm:1  (GLOBAL_MANAGED(ctf_voting_controllers, list()), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalctf_voting_controllers()
    {
        ctf_voting_controllers = Dm.list();
        Dm.append(ref gvars_datum_init_order, "ctf_voting_controllers");
    }
}

// tg: code/modules/capture_the_flag/ctf_voting.dm:3
public partial class datum_ctf_voting_controller : datum
{
    // tg: code/modules/capture_the_flag/ctf_voting.dm:9
    [DmParams("game_id")]
    public override async DmTask New(params object[] __extra)
    {
        game_id = Dm.arg(__extra, 0);
        await DmTask.CompletedTask;
    }

    /// Casts a vote in favor of CTF for user.
    // tg: code/modules/capture_the_flag/ctf_voting.dm:13
    public virtual async DmTask vote(mob user = null)
    {
        if (Dm.@in(user.ckey, volunteers))
            return;

        volunteers.Add(user.ckey);

        int volunteer_count = volunteers.Count;
        int remaining = CTF_REQUIRED_PLAYERS - volunteer_count;

        if (remaining <= 0)
        {
            volunteers.Cut();
            await toggle_id_ctf(activated_id: game_id);
        }
        else
            to_chat(user, span_notice(I18n.T(Tx.ctf_has_been_requested_have_readied_up, volunteer_count, CTF_REQUIRED_PLAYERS)));
    }

    /// Removes an existing vote for user.
    // tg: code/modules/capture_the_flag/ctf_voting.dm:29
    public virtual void unvote(mob user = null)
    {
        if (!Dm.@in(user.ckey, volunteers))
            return;

        volunteers.Remove(user.ckey);
        to_chat(user, span_notice(I18n.T(Tx.removed_vote_for_ctf)));
    }
}

public static partial class GlobalProcs
{
    /// Returns the existing [/datum/ctf_voting_controller] for the given ID, or makes one
    // tg: code/modules/capture_the_flag/ctf_voting.dm:38
    public static datum_ctf_voting_controller get_ctf_voting_controller(object game_id = null)
    {
        datum_ctf_voting_controller controller = GLOB.ctf_voting_controllers[game_id] as datum_ctf_voting_controller;
        if (controller == null)
        {
            controller = Dm.@new<datum_ctf_voting_controller>(game_id);
            GLOB.ctf_voting_controllers[game_id] = controller;
        }
        return controller;
    }
}
