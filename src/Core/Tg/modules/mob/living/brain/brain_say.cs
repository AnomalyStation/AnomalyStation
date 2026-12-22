// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/brain/brain_say.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// The voice of a brain in a processor: only the processor lets it speak, and an EMP scrambles it.
// tg: code/modules/mob/living/brain/brain_say.dm:1
public partial class mob_living_brain : mob_living
{
    // tg: code/modules/mob/living/brain/brain_say.dm:1
    public override async DmTask<object> say(object message = null, object bubble_type = null, DmList spans = null, float? sanitize = null, object language = null, float? ignore_spam = null, object forced = null, float? filterproof = null, float? message_range = null, datum_saymode saymode = null, DmList message_mods = null)
    {
        if (prob(emp_damage * 4))
        {
            if (prob(10)) //10% chance to drop the message entirely
                return null;
            message = Gibberish(message, emp_damage >= 12 ? TRUE : FALSE); //scrambles the message, gets worse when emp_damage is higher
        }

        return await base.say(message, bubble_type, spans, sanitize, language, ignore_spam, forced, filterproof, message_range, saymode, message_mods);
    }

    // tg: code/modules/mob/living/brain/brain_say.dm:22
    public override object can_speak__proc(float? allow_mimes = null)
    {
        return container != null ? base.can_speak__proc(allow_mimes) : FALSE;
    }

    // tg: code/modules/mob/living/brain/brain_say.dm:25
    public override async DmTask<object> radio__proc(object message = null, DmList message_mods = null, DmList spans = null, object language = null)
    {
        if (!Dm.truthy(message_mods?[MODE_HEADSET]) || container == null)
            return await base.radio__proc(message, message_mods, spans, language);
        if (container.radio == null)
            return null;
        container.radio.talk_into(this, message, language: language, message_mods: message_mods);
        return Dm.bitor(ITALICS, REDUCE_RANGE);
    }

    // tg: code/modules/mob/living/brain/brain_say.dm:34
    public override object treat_message(object message = null, object tts_message = null, object tts_filter = null, float? capitalize_message = null)
    {
        if (Dm.truthy(capitalize_message ?? TRUE))
            message = capitalize(message);
        return Dm.list(Dm.kv("message", message), Dm.kv("tts_message", message), Dm.kv("tts_filter", Dm.list()));
    }
}
