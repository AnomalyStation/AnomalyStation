// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/pointed/abyssal_gaze.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_pointed_abyssal_gaze;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/pointed/abyssal_gaze.dm:3
public partial class datum_action_cooldown_spell_pointed_abyssal_gaze : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/spells/spell_types/pointed/abyssal_gaze.dm:26
    public override DmTask<object> is_valid_target(atom cast_on = null)
        => DmTask<object>.FromResult(iscarbon(cast_on) ? TRUE : FALSE);

    // tg: code/modules/spells/spell_types/pointed/abyssal_gaze.dm:29
    public override async DmTask<object> cast(atom cast_on = null)
    {
        await base.cast(cast_on);
        var victim = (mob_living_carbon)cast_on;
        if (Dm.truthy(victim.can_block_magic(antimagic_flags)))
        {
            to_chat(owner, span_warning(I18n.T(Tx.the_spell_had_no_effect)));
            to_chat(victim, span_warning(I18n.T(Tx.you_feel_a_freezing_darkness_closing_in)));
            return FALSE;
        }

        to_chat(victim, span_userdanger(I18n.T(Tx.a_freezing_darkness_surrounds_you)));
        victim.playsound_local(get_turf(victim), Dm.resource("sound/effects/hallucinations/i_see_you1.ogg"), 50, 1);
        owner.playsound_local(get_turf(owner), Dm.resource("sound/effects/ghost2.ogg"), 50, 1);
        await victim.adjust_temp_blindness(blind_duration);
        if (victim is mob_living_carbon_human human_cast_on)
            human_cast_on.adjust_coretemperature(-amount_to_cool);
        victim.adjust_bodytemperature(-amount_to_cool);
        return TRUE;
    }
}
