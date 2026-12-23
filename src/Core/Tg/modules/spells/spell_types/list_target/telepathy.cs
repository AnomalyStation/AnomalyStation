// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/list_target/telepathy.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_list_target_telepathy;

namespace Anomaly.Core.Tg;

// The whole file: a silent message to one nearby mob, which antimagic of the mind blocks; ghosts read every transmission. The
// var block is generated (D111).

// tg: code/modules/spells/spell_types/list_target/telepathy.dm:3
public partial class datum_action_cooldown_spell_list_target_telepathy : datum_action_cooldown_spell_list_target
{
    // tg: code/modules/spells/spell_types/list_target/telepathy.dm:20
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        message = await tgui_input_text(owner, I18n.T(Tx.what_do_you_wish_to_whisper_to, cast_on), Dm.text("[]", this), max_length: MAX_MESSAGE_LEN);
        if (QDELETED(this) || QDELETED(owner) || QDELETED(cast_on) || !Dm.truthy(await can_cast_spell()))
            return Dm.bitor(dot, SPELL_CANCEL_CAST);

        if (get_dist(cast_on, owner) > target_radius)
        {
            owner.balloon_alert(owner as mob, I18n.T(Tx.theyre_too_far));
            return Dm.bitor(dot, SPELL_CANCEL_CAST);
        }

        if (!Dm.truthy(message))
        {
            await reset_spell_cooldown();
            return Dm.bitor(dot, SPELL_CANCEL_CAST);
        }

        return dot;
    }

    // tg: code/modules/spells/spell_types/list_target/telepathy.dm:37
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        mob_living target = cast_on as mob_living;
        log_directed_talk(owner as atom, target, message, LOG_SAY, name);

        string formatted_message = Dm.text("<span class='[]'>[]</span>", telepathy_span, message);
        string failure_message_for_ghosts = "";

        to_chat(owner, Dm.text("<span class='[]'>[]</span> []", bold_telepathy_span, I18n.T(Tx.you_transmit_to, target), formatted_message));
        if (!Dm.truthy(target.can_block_magic(antimagic_flags, charge_cost: 0))) // hear no evil
        {
            target.balloon_alert(target, I18n.T(Tx.you_hear_a_voice));
            to_chat(target, Dm.text("<span class='[]'>[]</span> []", bold_telepathy_span, I18n.T(Tx.you_hear_a_voice_in_your_head), formatted_message));
        }
        else
        {
            owner.balloon_alert(owner as mob, I18n.T(Tx.transmission_blocked));
            to_chat(owner, span_warning(I18n.T(Tx.something_has_blocked_your_transmission)));
            failure_message_for_ghosts = Dm.text("<span class='[]'>[]</span>", bold_telepathy_span, I18n.T(Tx.blocked_by_antimagic));
        }

        foreach (mob_dead ghost in Dm.each<mob_dead>(GLOB.dead_mob_list))
        {
            if (!isobserver(ghost))
                continue;

            string from_link = FOLLOW_LINK(ghost, owner);
            string from_mob_name = Dm.text("<span class='[]'>[] []</span>", bold_telepathy_span, owner, this);
            from_mob_name += failure_message_for_ghosts;
            from_mob_name += Dm.text("<span class='[]'>:</span>", bold_telepathy_span);
            string to_link = FOLLOW_LINK(ghost, target);
            string to_mob_name = span_name(Dm.text("[]", target));
            to_chat(ghost, Dm.text("[] [] [] [] []", from_link, from_mob_name, formatted_message, to_link, to_mob_name));
        }
        return dot;
    }
}
