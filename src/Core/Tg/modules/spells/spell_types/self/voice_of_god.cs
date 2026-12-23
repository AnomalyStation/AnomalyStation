// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/self/voice_of_god.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_self_voice_of_god;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/self/voice_of_god.dm:2  (the clown's subtype is data only)
public partial class datum_action_cooldown_spell_voice_of_god : datum_action_cooldown_spell
{
    // tg: code/modules/spells/spell_types/self/voice_of_god.dm:23
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (((int)Dm.num(dot) & SPELL_CANCEL_CAST) != 0)
            return dot;

        command = await tgui_input_text((mob)cast_on, I18n.T(Tx.speak_with_the_voice_of_god), I18n.T(Tx.command), max_length: MAX_MESSAGE_LEN);
        if (QDELETED(this) || QDELETED(cast_on) || !Dm.truthy(await can_cast_spell()))
            return (float)((int)Dm.num(dot) | SPELL_CANCEL_CAST);
        if (!Dm.truthy(command))
        {
            await reset_spell_cooldown();
            return (float)((int)Dm.num(dot) | SPELL_CANCEL_CAST);
        }
        return dot;
    }

    // tg: code/modules/spells/spell_types/self/voice_of_god.dm:35
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        object command_cooldown = await voice_of_god(uppertext(Dm.str(command)), (mob_living)cast_on, spans, base_multiplier: power_mod);
        cooldown_time = Dm.num(command_cooldown) * cooldown_mod;
        return dot;
    }

    // "Invocation" is done by the actual voice of god proc
    // tg: code/modules/spells/spell_types/self/voice_of_god.dm:41
    public override DmTask invocation__proc(mob_living invoker = null) => DmTask.CompletedTask;
}
