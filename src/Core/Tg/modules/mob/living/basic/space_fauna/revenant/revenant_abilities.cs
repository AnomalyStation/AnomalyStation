// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Partial: Mirror Talk, the action a revenant imprisoned in a mirror speaks through (revenant_prison.cs). The revenant's spells
// (:4-21, :49-491) are not translated yet. The var blocks are generated (D111).

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:23
public partial class datum_action_mirror_talk : datum_action
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:31
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        return Dm.truthy(await base.IsAvailable(feedback)) && istype(owner.loc, typeof(obj_structure_mirror)) ? TRUE : FALSE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:35
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        if (!Dm.truthy(await base.Trigger(clicker, trigger_flags, __extra)))
            return FALSE;
        obj_structure_mirror mirror = clicker.loc as obj_structure_mirror;
        if (mirror == null)
            return FALSE;
        object message = await tgui_input_text(clicker, I18n.T("What do you wish to say?"), I18n.T("Mirror Talk"), max_length: MAX_MESSAGE_LEN);
        if (!Dm.truthy(message) || QDELETED(this) || QDELETED(clicker) || !Dm.truthy(await IsAvailable()))
            return FALSE;
        clicker.log_message(Dm.text("\"[]\"", message), LOG_SAY);
        await mirror.say(message, spans: Dm.list(SPAN_REVENWARNING), sanitize: FALSE);
        return TRUE;
    }
}
