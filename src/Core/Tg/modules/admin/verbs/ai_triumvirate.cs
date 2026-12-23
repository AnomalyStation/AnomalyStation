// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/ai_triumvirate.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_admin_verbs_ai_triumvirate;

namespace Anomaly.Core.Tg;

///global reference to the current theme, if there is one.
// tg: code/modules/admin/verbs/ai_triumvirate.dm:2  GLOBAL_DATUM(triple_ai_controller, /datum/triple_ai_controller)
public partial class datum_controller_global_vars : datum_controller
{
    // tg: code/modules/admin/verbs/ai_triumvirate.dm:2
    public datum_triple_ai_controller triple_ai_controller;

    // tg: code/modules/admin/verbs/ai_triumvirate.dm:2  (GLOBAL_MANAGED(triple_ai_controller, null), __DEFINES/__globals.dm:5)
    public virtual void InitGlobaltriple_ai_controller()
    {
        triple_ai_controller = null;
        Dm.append(ref gvars_datum_init_order, "triple_ai_controller");
    }
}

/**
 * The triple ai controller handles the admin triple AI mode, if enabled.
 * It is first created when "Toggle AI Triumvirate" triggers it, and it can be referenced from GLOB.triple_ai_controller
 * After it handles roundstart business, it cleans itself up.
 */
// tg: code/modules/admin/verbs/ai_triumvirate.dm:9
public partial class datum_triple_ai_controller : datum
{
    // tg: code/modules/admin/verbs/ai_triumvirate.dm:12
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        RegisterSignal(SSjob, COMSIG_OCCUPATIONS_DIVIDED, nameof(on_occupations_divided));
    }

    // tg: code/modules/admin/verbs/ai_triumvirate.dm:16  SIGNAL_HANDLER
    public virtual void on_occupations_divided(datum source = null, object pure = null, object allow_all = null)
    {
        foreach (datum_job_ai ai_datum in Dm.each<datum_job_ai>(SSjob.joinable_occupations))
            ai_datum.spawn_positions = 3;
        if (!Dm.truthy(pure))
        {
            foreach (obj_effect_landmark_start_ai_secondary secondary_ai_spawn in Dm.each<obj_effect_landmark_start_ai_secondary>(GLOB.start_landmarks_list))
                secondary_ai_spawn.latejoin_active = TRUE;
            qdel(this);
        }
    }

    // tg: code/modules/admin/verbs/ai_triumvirate.dm:26
    public override object Destroy(float? force = null)
    {
        UnregisterSignal(SSjob, COMSIG_OCCUPATIONS_DIVIDED);
        GLOB.triple_ai_controller = null;
        return base.Destroy(force);
    }
}

public partial class client
{
    // tg: code/modules/admin/verbs/ai_triumvirate.dm:31  GAME_VERB_PROC(/client, triple_ai, "Toggle AI Triumvirate", "Admin.Events"): the body
    public virtual async DmTask<object> __gvb_triple_ai(DmList structured_args = null)
    {
        if (SSticker.current_state > GAME_STATE_PREGAME)
        {
            to_chat(usr, I18n.T(Tx.this_option_is_currently_only_usable_dur), confidential: TRUE);
            return null;
        }

        var job = SSjob.get_job_type(typeof(datum_job_ai)) as datum_job;
        if (job == null)
        {
            to_chat(usr, I18n.T(Tx.unable_to_locate_the_ai_job), confidential: TRUE);
            throw new System.InvalidOperationException("triple_ai() called, no /datum/job/ai to be found.");
        }

        if (GLOB.triple_ai_controller == null)
            GLOB.triple_ai_controller = Dm.@new<datum_triple_ai_controller>();
        else
            QDEL_NULL(ref GLOB.triple_ai_controller);
        to_chat(usr, I18n.T(Tx.there_will_be_an_ai_triumvirate_at, GLOB.triple_ai_controller != null ? "" : "not"));
        message_admins(span_adminnotice(I18n.T(Tx.has_toggled_triple_ais_at_round_start, key_name_admin(usr), GLOB.triple_ai_controller != null ? "on" : "off")));
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/admin/verbs/ai_triumvirate.dm:31  the verb proc (__DEFINES/verb.dm:105): it queues the verb through SSverbs
    public virtual object triple_ai(params object[] __extra)
    {
        Waiting.Detach(SSverbs.invoke_verb(this, "/client/proc/triple_ai", Dm.list(__extra), usr));
        return null;
    }
}
