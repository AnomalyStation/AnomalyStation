// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/mind_gate.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_mind_gate;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/mind_gate.dm:1
public partial class datum_action_cooldown_spell_pointed_mind_gate : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/mind_gate.dm:22
    public override async DmTask<object> can_cast_spell(float? feedback = null)
        => Dm.truthy(await base.can_cast_spell(feedback ?? TRUE)) && isliving(owner) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/mind_gate.dm:25
    public override async DmTask<object> is_valid_target(atom cast_on = null)
        => Dm.truthy(await base.is_valid_target(cast_on)) && ishuman(cast_on) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/mind_gate.dm:28
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        var cast_on = (mob_living_carbon_human)cast_on_atom;
        await base.cast(cast_on);
        if (Dm.truthy(cast_on.can_block_magic(antimagic_flags)))
        {
            to_chat(cast_on, span_notice(I18n.T(Tx.your_mind_feels_closed)));
            to_chat(owner, span_warning(I18n.T(Tx.their_mind_doesnt_swing_open_but_neither)));
            return FALSE;
        }

        var living_owner = (mob_living)owner;
        await living_owner.adjust_organ_loss(ORGAN_SLOT_BRAIN, 20, 140);

        await cast_on.adjust_confusion(10 * SECONDS);
        await cast_on.adjust_oxy_loss(30);
        await cast_on.cause_hallucination(get_random_valid_hallucination_subtype(typeof(datum_hallucination_body)), Dm.text("Mind gate, cast by []", owner));
        await cast_on.cause_hallucination(typeof(datum_hallucination_delusion_preset_heretic_gate), "Caused by mindgate");
        await cast_on.adjust_organ_loss(ORGAN_SLOT_BRAIN, 30);

        /// The duration of these effects are based on sanity, mainly for flavor but also to make it a weaker alpha strike
        float maximum_duration = 15 * SECONDS;
        float mind_gate_duration = ((SANITY_MAXIMUM - Dm.num(cast_on.mob_mood.sanity)) / (SANITY_MAXIMUM - SANITY_INSANE)) * maximum_duration + 1 * SECONDS;
        to_chat(cast_on, span_warning(I18n.T(Tx.your_eyes_cry_out_in_pain_your)));
        await cast_on.adjust_temp_blindness(mind_gate_duration);
        await cast_on.set_eye_blur_if_lower(mind_gate_duration + 1 * SECONDS);

        await cast_on.sound_damage(0, mind_gate_duration);

        await cast_on.adjust_silence(mind_gate_duration);
        await cast_on.add_mood_event("moon_smile", typeof(datum_mood_event_moon_smile));

        // Only knocksdown if the target has a low enough sanity
        if (Dm.num(cast_on.mob_mood.sanity) < 40)
            await cast_on.AdjustKnockdown(2 * SECONDS);
        //Lowers sanity
        await cast_on.mob_mood.adjust_sanity(-20);

        //If our moon heretic has their level 3 passive, we channel the amulet effect
        var our_passive = living_owner.has_status_effect(typeof(datum_status_effect_heretic_passive_moon)) as datum_status_effect_heretic_passive_moon;
        if (our_passive?.amulet != null)
            await our_passive.amulet.channel_amulet(owner as mob, cast_on);

        return TRUE;
    }
}
