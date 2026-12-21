// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/buffs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The mawed crucible's three brews (buffs.dm:1-142) and Wave of Desperation's last resort (buffs.dm:365-383). The protective
// blades (buffs.dm:144-270) are here too; the caretaker's refuge and the moon's hiding wait for their paths. 
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// CRUCIBLE SOUL
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:5
public partial class datum_status_effect_crucible_soul : datum_status_effect
{
    ///Stores the location where the mob drank the potion, used to teleport the drinker back to the spot after expiration
    public turf location; // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:11

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:5
    public datum_status_effect_crucible_soul()
    {
        id = "Blessing of Crucible Soul";
        status_type = STATUS_EFFECT_REFRESH;
        duration = 40 * SECONDS;
        alert_type = typeof(atom_movable_screen_alert_status_effect_crucible_soul);
        show_duration = TRUE;
    }

    private const int crucible_soul_passes = PASSCLOSEDTURF | PASSGLASS | PASSGRILLE | PASSMACHINE | PASSSTRUCTURE | PASSTABLE | PASSMOB | PASSDOORS | PASSVEHICLE;

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:13
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        to_chat(owner, span_notice(I18n.T("You phase through reality, nothing is out of bounds!")));
        owner.alpha = 180;
        owner.pass_flags = Dm.bitor(owner.pass_flags, crucible_soul_passes);
        location = get_turf(owner);
        var cancel_button = Dm.@new<datum_action_cancel_crucible_soul>(this);
        await cancel_button.Grant(owner);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:22
    public override async DmTask<object> on_remove()
    {
        to_chat(owner, span_notice(I18n.T("You regain your physicality, returning you to your original location...")));
        owner.alpha = Dm.initial(owner, (mob_living p) => p.alpha);
        owner.pass_flags = Dm.bitand(owner.pass_flags, ~crucible_soul_passes);
        await owner.forceMove(location);
        await owner.apply_status_effect(typeof(datum_status_effect_crucible_soul_cooldown));
        location = null;
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:30
    public override object get_examine_text(mob examiner = null)
        => span_notice(I18n.T("[] []n't seem to be all here.", owner.p_They(), owner.p_do()));
}

// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:33
public partial class datum_action_cancel_crucible_soul : datum_action
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:39
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;
        var active_effect = ((mob_living)owner).has_status_effect(typeof(datum_status_effect_crucible_soul)) as datum;
        target = active_effect;
        qdel(target);
        return dot;
    }
}

// DUSK AND DAWN
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:56
public partial class datum_status_effect_duskndawn : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:63
    public override DmTask<object> on_apply(params object[] __extra)
    {
        ADD_TRAIT(owner, TRAIT_XRAY_VISION, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:67
    public override DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_XRAY_VISION, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(null);
    }
}

// WOUNDED SOLDIER
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:71
public partial class datum_status_effect_marshal : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:79
    public override DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_movespeed_mod_immunities(id, typeof(datum_movespeed_modifier_damage_slowdown));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:83
    public override async DmTask<object> on_remove()
    {
        owner.remove_movespeed_mod_immunities(id, typeof(datum_movespeed_modifier_damage_slowdown));
        if (owner is not mob_living_carbon drinker)
            return null;
        foreach (obj_item_bodypart potentially_wounded in Dm.each<obj_item_bodypart>(drinker.get_bodyparts()))
        {
            foreach (datum_wound found_wound in Dm.each<datum_wound>(potentially_wounded.wounds))
                await found_wound.remove_wound();
        }
        if (Dm.length(drinker.get_missing_limbs()) > 0)
        {
            await drinker.regenerate_limbs();
            to_chat(drinker, span_hypnophrase(I18n.T("The mansus has given you new limbs.")));
        }
        playsound(drinker, Dm.resource("sound/effects/chemistry/ahaha.ogg"), 50, TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, frequency: 0.5f);
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:98
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        if (owner is not mob_living_carbon carbie)
            return null;
        float seconds = Dm.num(seconds_between_ticks);

        await carbie.adjust_brute_loss(-0.5f * seconds, updating_health: FALSE);
        await carbie.adjust_fire_loss(-0.5f * seconds, updating_health: FALSE);
        foreach (obj_item_bodypart part in Dm.each<obj_item_bodypart>(carbie.get_bodyparts()))
        {
            foreach (datum_wound wound in Dm.each<datum_wound>(part.wounds))
            {
                float heal_amt = 0;

                switch (Dm.num(wound.severity))
                {
                    case WOUND_SEVERITY_MODERATE:
                        heal_amt = 1;
                        break;
                    case WOUND_SEVERITY_SEVERE:
                        heal_amt = 3;
                        break;
                    case WOUND_SEVERITY_CRITICAL:
                        heal_amt = 6;
                        break;
                }
                var pregen_data = (datum_wound_pregen_data)GLOB.all_wound_pregen_data[wound.type];
                if (Dm.truthy(pregen_data.wounding_types_valid(WOUND_BURN)))
                {
                    await carbie.adjust_fire_loss(-heal_amt);
                }
                else
                {
                    await carbie.adjust_brute_loss(-heal_amt);
                    carbie.adjust_blood_volume(heal_amt * 3, maximum: BLOOD_VOLUME_NORMAL);
                }
            }
        }
        return null;
    }
}

// Last Resort
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:365
public partial class datum_status_effect_heretic_lastresort : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:377
    public override DmTask<object> on_apply(params object[] __extra)
    {
        ADD_TRAIT(owner, TRAIT_IGNORESLOWDOWN, TRAIT_STATUS_EFFECT(id));
        to_chat(owner, span_userdanger(I18n.T("You won't give up that easily!")));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:382
    public override DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_IGNORESLOWDOWN, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(null);
    }
}

// BLADES

/// Summons multiple foating knives around the owner.
/// Each knife will block an attack straight up.
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:148
public partial class datum_status_effect_protective_blades : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:166
    [DmParams("new_owner", "new_duration", "max_num_blades", "blade_orbit_radius", "time_between_initial_blades", "blade_type")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        duration = Dm.arg(__extra, 0) is { } d ? Dm.num(d) : STATUS_EFFECT_PERMANENT;
        max_num_blades = Dm.arg(__extra, 1) is { } n ? Dm.num(n) : 4;
        blade_orbit_radius = Dm.arg(__extra, 2) is { } r ? Dm.num(r) : 20;
        time_between_initial_blades = Dm.arg(__extra, 3) is { } t ? Dm.num(t) : 0.25f * SECONDS;
        blade_type = Dm.arg(__extra, 4) as Type ?? typeof(obj_effect_floating_blade);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:182
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        RegisterSignal(owner, COMSIG_LIVING_CHECK_BLOCK, nameof(on_shield_reaction));
        for (int blade_num = 1; blade_num <= max_num_blades; blade_num++)
        {
            float time_until_created = (blade_num - 1) * time_between_initial_blades;
            if (time_until_created <= 0)
                await create_blade();
            else
                _addtimer(Dm.@new<datum_callback>(this, nameof(create_blade)), time_until_created, file: "code/modules/antagonists/heretic/status_effects/buffs.dm", line: 189);
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:193
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_LIVING_CHECK_BLOCK);
        QDEL_LIST(blades);

        return await base.on_remove();
    }

    /// Creates a floating blade, adds it to our blade list, and makes it orbit our owner.
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:200
    public virtual async DmTask create_blade()
    {
        if (QDELETED(this) || QDELETED(owner))
            return;

        var blade = Dm.@new(blade_type, get_turf(owner)) as obj_effect_floating_blade;
        Dm.append(blades, blade);
        await blade.orbit(owner, blade_orbit_radius);
        RegisterSignal(blade, COMSIG_QDELETING, nameof(remove_blade));
        playsound(get_turf(owner), "sound/items/unsheath.ogg", 33, TRUE);
    }

    /// Signal proc for [COMSIG_LIVING_CHECK_BLOCK].
    /// If we have a blade in our list, consume it and block the incoming attack (shield it)
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:212
    [SignalHandler]
    public virtual object on_shield_reaction(mob_living_carbon_human source = null, atom_movable hitby = null, object damage = null, object attack_text = null, object attack_type = null, object armour_penetration = null, object damage_type = null)
    {
        attack_text ??= "the attack";
        if (Dm.length(blades) == 0)
            return null;

        if (HAS_TRAIT(source, TRAIT_BEING_BLADE_SHIELDED))
            return null;

        this.SEND_SIGNAL(COMSIG_BLADE_BARRIER_TRIGGERED, Dm.list(this));
        source.SEND_SIGNAL(COMSIG_MOB_BLADE_BARRIER_TRIGGERED, Dm.list(source, this));
        ADD_TRAIT(source, TRAIT_BEING_BLADE_SHIELDED, TRAIT_STATUS_EFFECT(id));
        _addtimer(TRAIT_CALLBACK_REMOVE(source, TRAIT_BEING_BLADE_SHIELDED, TRAIT_STATUS_EFFECT(id)), 0.1f * SECONDS, file: "code/modules/antagonists/heretic/status_effects/buffs.dm", line: 235);

        var to_remove = blades[1] as obj_effect_floating_blade;

        playsound(get_turf(source), "sound/items/weapons/parry.ogg", 100, TRUE);
        source.visible_message(
            span_warning(I18n.T("[] orbiting [] snaps in front of [], blocking it before vanishing!", to_remove, source, attack_text)),
            span_warning(I18n.T("[] orbiting you snaps in front of [], blocking it before vanishing!", to_remove, attack_text)),
            span_hear(I18n.T("You hear a clink.")));

        qdel(to_remove);

        return SUCCESSFUL_BLOCK;
    }

    /// Remove deleted blades from our blades list properly.
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:248
    [SignalHandler]
    public virtual object remove_blade(obj_effect_floating_blade to_remove = null, object force = null)
    {
        if (LAZYFIND(blades, to_remove) == null)
            throw new System.InvalidOperationException(Dm.text("[] called remove_blade() with a blade that was not in its blades list.", type));

        Waiting.NoSleep(to_remove.stop_orbit(owner.orbiters));
        Dm.remove(blades, to_remove);

        if (Dm.length(blades) == 0 && !QDELETED(this) && Dm.truthy(delete_on_blades_gone))
            qdel(this);

        return TRUE;
    }
}

/// A subtype that doesn't self-delete / disappear when all blades are gone
/// It instead regenerates over time back to the max after blades are consumed
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:264
public partial class datum_status_effect_protective_blades_recharging : datum_status_effect_protective_blades
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:269
    [DmParams("new_owner", "new_duration", "max_num_blades", "blade_orbit_radius", "time_between_initial_blades", "blade_type", "blade_recharge_time")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        blade_recharge_time = Dm.arg(__extra, 5) is { } t ? Dm.num(t) : 1 * MINUTES;
        // the recharging default blade type is the projectile, as in tg; the callers pass the effect they want
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:281
    public override object remove_blade(obj_effect_floating_blade to_remove = null, object force = null)
    {
        object dot = base.remove_blade(to_remove, force);
        if (!Dm.truthy(dot))
            return dot;

        _addtimer(Dm.@new<datum_callback>(this, nameof(create_blade)), blade_recharge_time, file: "code/modules/antagonists/heretic/status_effects/buffs.dm", line: 285);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:290
public partial class datum_status_effect_caretaker_refuge : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:295
    private static DmList caretaking_traits => TgState.Current.datum_status_effect_caretaker_refuge__caretaking_traits ??= Dm.list(
        TRAIT_GODMODE, TRAIT_HANDS_BLOCKED, TRAIT_IGNORESLOWDOWN, TRAIT_SECLUDED_LOCATION);

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:297
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        animate(owner, Dm.named("alpha", 45), Dm.named("time", 0.5f * SECONDS));
        owner.set_density(FALSE);
        RegisterSignal(owner, COMSIG_MOB_BEFORE_SPELL_CAST, nameof(prevent_spell_usage));
        RegisterSignal(owner, COMSIG_ATOM_HOLYATTACK, nameof(nullrod_handler));
        RegisterSignal(owner, COMSIG_CARBON_CUFF_ATTEMPTED, nameof(prevent_cuff));
        RegisterSignal(owner, COMSIG_BEING_STRIPPED, nameof(no_strip));
        owner.add_traits(caretaking_traits, TRAIT_STATUS_EFFECT(id));
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:307
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(caretaking_traits, TRAIT_STATUS_EFFECT(id));
        owner.alpha = Dm.num(Dm.initial(owner, (mob_living p) => p.alpha));
        owner.density = Dm.num(Dm.initial(owner, (mob_living p) => p.density));
        UnregisterSignal(owner, COMSIG_MOB_BEFORE_SPELL_CAST);
        UnregisterSignal(owner, COMSIG_ATOM_HOLYATTACK);
        UnregisterSignal(owner, COMSIG_CARBON_CUFF_ATTEMPTED);
        UnregisterSignal(owner, COMSIG_BEING_STRIPPED);
        owner.visible_message(
            span_warning(I18n.T("The haze around [] disappears, leaving them materialized!", owner)),
            span_notice(I18n.T("You exit the refuge.")));
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:320
    public override object get_examine_text(mob examiner = null)
        => span_warning(I18n.T("[]'re enveloped in an unholy haze!", owner.p_Theyre()));

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:323
    [SignalHandler]
    public virtual object nullrod_handler(datum source = null, obj_item weapon = null)
    {
        playsound(get_turf(owner), Dm.resource("sound/effects/curse/curse1.ogg"), 80, TRUE);
        owner.visible_message(span_warning(I18n.T("[] repels the haze around []!", weapon, owner)));
        owner.remove_status_effect(type);
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:329
    [SignalHandler]
    public virtual object no_strip(atom source = null, mob user = null, obj_item equipping = null)
    {
        to_chat(user, span_warning(I18n.T("You fail to put anything on [] as they are incorporeal!", source)));
        return COMPONENT_CANT_STRIP;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:334
    [SignalHandler]
    public virtual object prevent_spell_usage(datum source = null, datum spell = null)
    {
        if (spell is not datum_action_cooldown_spell_caretaker)
        {
            owner.balloon_alert(owner, I18n.T("may not cast spells in refuge!"));
            return SPELL_CANCEL_CAST;
        }
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:340
    [SignalHandler]
    public virtual object prevent_cuff(datum source = null, mob attemptee = null)
        => COMSIG_CARBON_CUFF_PREVENT;
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:295
    internal DmList datum_status_effect_caretaker_refuge__caretaking_traits;
}

// Path Of Moon status effect which hides the identity of the heretic
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:345
public partial class datum_status_effect_moon_grasp_hide : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:352
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_traits(Dm.list(TRAIT_UNKNOWN_APPEARANCE, TRAIT_UNKNOWN_VOICE, TRAIT_SILENT_FOOTSTEPS), TRAIT_STATUS_EFFECT(id));
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:356
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_UNKNOWN_APPEARANCE, TRAIT_UNKNOWN_VOICE, TRAIT_SILENT_FOOTSTEPS), TRAIT_STATUS_EFFECT(id));
        return await base.on_remove();
    }
}
