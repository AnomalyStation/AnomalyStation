// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_abilities.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_voidwalker_voidwalker_abilities;

namespace Anomaly.Core.Tg;

// The whole file: Unsettle (the stare that stuns), the voidwalker's and the sunwalker's telepathy and dashes. The var blocks and
// the purple circle wave are generated.

/// Remain in someones view without breaking line of sight
// tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:2
public partial class datum_action_cooldown_spell_pointed_unsettle : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:24
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        object dot = await base.is_valid_target(cast_on);

        if (!isliving(cast_on))
        {
            cast_on.balloon_alert(owner, I18n.T(Tx.cannot_be_targeted));
            return FALSE;
        }

        if (!Dm.truthy(check_if_staring(cast_on as mob_living)))
        {
            owner.balloon_alert(owner, I18n.T(Tx.cannot_see_you));
            return FALSE;
        }

        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:37
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);

        RegisterSignals(owner, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_LIVING_ATTACK_ATOM), nameof(is_combatting));

        if (Dm.truthy(await do_after(owner, stare_time, cast_on, Dm.bitor(IGNORE_TARGET_LOC_CHANGE, IGNORE_USER_LOC_CHANGE), extra_checks: Dm.@new<datum_callback>(this, nameof(check_if_staring), cast_on), cog_icon: null)))
            await spookify(cast_on as mob_living);

        else
            dot = SPELL_NO_IMMEDIATE_COOLDOWN;

        UnregisterSignal(owner, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_LIVING_ATTACK_ATOM));
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:50
    // (tg types the target as a human; any living target reaches it, and is_blind is /mob/living's)
    public virtual object check_if_staring(mob_living target = null)
    {
        if (Dm.truthy(target.is_blind()) || !Dm.@in(owner, view(target, Dm.world.view)))
        {
            owner.balloon_alert(owner, I18n.T(Tx.line_of_sight_broken));
            return FALSE;
        }
        if (Dm.truthy(in_combat))
        {
            owner.balloon_alert(owner, I18n.T(Tx.interrupted_by_combat));
            in_combat = FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:61
    public virtual async DmTask spookify(mob_living target = null)
    {
        await target.Paralyze(stun_time);
        await target.adjust_stamina_loss(stamina_damage);
        await target.apply_status_effect(typeof(datum_status_effect_speech_slurring_generic));
        await target.emote("scream");

        Dm.@new<obj_effect_temp_visual_circle_wave_unsettle>(get_turf(owner));
        Dm.@new<obj_effect_temp_visual_circle_wave_unsettle>(get_turf(target));
        owner.SEND_SIGNAL(COMSIG_ATOM_REVEAL, Dm.list(owner));
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:71
    public virtual void is_combatting(params object[] __extra)
    {
        in_combat = TRUE;
    }
}

// tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:90
public partial class datum_action_cooldown_mob_cooldown_charge_sunwalker : datum_action_cooldown_mob_cooldown_charge
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:98
    public override object on_move(atom source = null, atom new_loc = null, params object[] __extra)
    {
        object dot = base.on_move(source, new_loc, __extra);

        Dm.@new<obj_effect_hotspot>(get_turf(owner));
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:103
    public override void charge_end(datum source = null)
    {
        base.charge_end(source);

        foreach (turf_open tile in Dm.each<turf_open>(range(1, owner)))
            Dm.@new<obj_effect_hotspot>(tile);
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:109
    public override void do_charge_indicator(atom charger = null, atom charge_target = null)
    {
    }
}

// tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:112
public partial class datum_action_cooldown_mob_cooldown_charge_voidwalker : datum_action_cooldown_mob_cooldown_charge
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:126
    public override void do_charge_indicator(atom charger = null, atom charge_target = null)
    {
        playsound(owner, Dm.resource("sound/effects/curse/curse1.ogg"), 100);
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:130
    public override void on_moved(atom source = null)
    {
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_abilities.dm:133
    public override async DmTask<object> PreActivate(atom target = null)
    {
        if (istype(get_turf(target), valid_target_turf))
            return await base.PreActivate(target);

        owner.balloon_alert(owner, I18n.T(Tx.must_target, Dm.initial(valid_target_turf, (turf p) => p.name)));
        return FALSE;
    }
}
