// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/revenant/revenant_skill.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_revenant_revenant_skill;

namespace Anomaly.Core.Tg;

// The whole file: a revenant spell starts locked behind an essence price, then costs essence to cast and reveals and stuns its
// caster afterwards. The var block is generated (D111).

/// Attach to revenant spells to make them cost essence to cast
// tg: code/modules/antagonists/revenant/revenant_skill.dm:2
public partial class datum_component_revenant_ability : datum_component
{
    // tg: code/modules/antagonists/revenant/revenant_skill.dm:17
    [DmParams("unlock_amount", "cast_amount", "reveal_duration", "stun_duration")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        float unlock_amount = Dm.num(Dm.arg(__extra, 0) ?? 100);
        float cast_amount = Dm.num(Dm.arg(__extra, 1) ?? 50);
        float reveal_duration = Dm.num(Dm.arg(__extra, 2) ?? 8 * SECONDS);
        float stun_duration = Dm.num(Dm.arg(__extra, 3) ?? 2 * SECONDS);

        if (!(parent is datum_action_cooldown_spell))
            return COMPONENT_INCOMPATIBLE;

        set_unlock_amount(unlock_amount);
        set_cast_amount(cast_amount);
        set_durations(reveal_duration, stun_duration);

        RegisterSignal(parent, COMSIG_SPELL_CAN_CAST_CHECK, nameof(can_cast));
        RegisterSignal(parent, COMSIG_SPELL_BEFORE_CAST, nameof(before_cast));
        RegisterSignal(parent, COMSIG_SPELL_AFTER_CAST, nameof(after_cast));
        RegisterSignal(parent, COMSIG_ACTION_OVERLAY_APPLY, nameof(add_locked_overlay));

        locked_overlay = image(Dm.resource("icons/mob/actions/actions_revenant.dmi"), icon_state: "locked");
        return null;
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:40
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object dot = await base.vv_edit_var(var_name, var_value);
        switch (var_name as string)
        {
            case nameof(unlock_amount):
                set_unlock_amount(Dm.num(var_value));
                break;
            case nameof(cast_amount):
                set_cast_amount(Dm.num(var_value));
                break;
            case nameof(reveal_duration):
            case nameof(stun_duration):
                set_durations(reveal_duration, stun_duration);
                break;
            case nameof(locked):
                update_spell_name();
                break;
        }
        return dot;
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:53
    public virtual void update_spell_name()
    {
        datum_action_cooldown_spell spell = (datum_action_cooldown_spell)parent;
        if (Dm.truthy(locked))
            spell.name = Dm.text("[] ([]SE)", Dm.initial(spell, nameof(spell.name)), unlock_amount);
        else
            spell.name = Dm.text("[] ([]E)", Dm.initial(spell, nameof(spell.name)), cast_amount);
        Waiting.NoSleep(spell.build_all_button_icons());
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:61
    public virtual void set_unlock_amount(float new_value)
    {
        unlock_amount = new_value;
        update_spell_name();
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:65
    public virtual void set_cast_amount(float new_value)
    {
        cast_amount = new_value;
        update_spell_name();
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:69
    public virtual void set_durations(float new_reveal_duration, float new_stun_duration)
    {
        reveal_duration = new_reveal_duration;
        stun_duration = new_stun_duration;
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:73
    [SignalHandler]
    public virtual object can_cast(datum_action_cooldown_spell source = null, object feedback = null)
    {
        if (!(source.owner is mob_living_basic_revenant ghost))
            return NONE; // just allow it anyways

        if (Dm.truthy(locked))
        {
            if (ghost.essence_excess >= unlock_amount)
                return NONE;
            if (Dm.truthy(feedback))
                to_chat(ghost, span_revenwarning(I18n.T(Tx.you_dont_have_enough_essence_to_unlock, Dm.initial(source, nameof(source.name)))));
            return SPELL_CANCEL_CAST;
        }

        if (!Dm.truthy(ghost.cast_check(cast_amount, deduct_essence: FALSE, silent: Dm.truthy(feedback) ? FALSE : TRUE)))
            return SPELL_CANCEL_CAST;

        return NONE;
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:90
    [SignalHandler]
    public virtual object before_cast(datum_action_cooldown_spell source = null, atom cast_on = null)
    {
        if (!(source.owner is mob_living_basic_revenant ghost))
            return NONE; // just allow it anyways

        if (Dm.truthy(locked))
        {
            if (ghost.unlock(unlock_amount))
            {
                to_chat(ghost, span_revennotice(I18n.T(Tx.you_have_unlocked, Dm.initial(source, nameof(source.name)))));
                locked = FALSE;
                update_spell_name();
            }
            else
            {
                to_chat(ghost, span_revenwarning(I18n.T(Tx.you_dont_have_enough_essence_to_unlock, Dm.initial(source, nameof(source.name)))));
            }
            return SPELL_CANCEL_CAST;
        }

        if (!Dm.truthy(ghost.cast_check(cast_amount, deduct_essence: TRUE, silent: FALSE)))
            return SPELL_CANCEL_CAST;

        return NONE;
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:110
    [SignalHandler]
    public virtual void after_cast(datum_action_cooldown_spell source = null, atom cast_on = null)
    {
        mob_living caster = source.owner as mob_living;
        if (reveal_duration > 0 * SECONDS)
            Waiting.NoSleep(caster.apply_status_effect(typeof(datum_status_effect_revenant_revealed), reveal_duration));
        if (stun_duration > 0 * SECONDS)
            Waiting.NoSleep(caster.apply_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant), stun_duration));
    }

    // tg: code/modules/antagonists/revenant/revenant_skill.dm:118
    [SignalHandler]
    public virtual void add_locked_overlay(datum_action_cooldown_spell source = null, atom_movable_screen_movable_action_button current_button = null, params object[] __extra)
    {
        current_button.cut_overlay(locked_overlay);
        if (Dm.truthy(locked))
            current_button.add_overlay(locked_overlay);
    }
}
