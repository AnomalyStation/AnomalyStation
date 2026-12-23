// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/mark_effects.dm
// (the base mark; each path's mark comes with its path)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_status_effects_mark_effects;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:1
public partial class datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:14
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        marked_underlay = mutable_appearance(effect_icon, effect_icon_state, BELOW_MOB_LAYER) as mutable_appearance;
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:18
    public override object Destroy(float? force = null)
    {
        qdel(marked_underlay);
        marked_underlay = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:22
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (owner.mob_size >= MOB_SIZE_HUMAN)
        {
            RegisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(update_owner_underlay));
            await owner.update_icon(UPDATE_OVERLAYS);
            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:29
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_ATOM_UPDATE_OVERLAYS);
        await owner.update_icon(UPDATE_OVERLAYS);
        return await base.on_remove();
    }

    // We WANT to call on_remove when replaced, else effects might not be cleaned up in the case where a mark is applied while a
    // different mark is active.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:35
    public override async DmTask be_replaced()
    {
        qdel(this);
        await DmTask.CompletedTask;
    }

    /// Signal proc for COMSIG_ATOM_UPDATE_OVERLAYS: adds the generated mark overlay to the afflicted.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:43
    public virtual void update_owner_underlay(atom source = null, DmList overlays = null)
    {
        Dm.append(overlays, marked_underlay);
    }

    /// Called when the mark is activated by the heretic.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:51
    public virtual async DmTask on_effect()
    {
        playsound(owner, Dm.resource("sound/effects/magic/repulse.ogg"), 75, TRUE);
        qdel(this); //what happens when this is procced.
    }
}

// MARK OF ASH
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:74
public partial class datum_status_effect_eldritch_ash : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:79
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        repetitions = max(1, Dm.num(Dm.arg(__extra, 0) ?? 5));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:83
    public override async DmTask on_effect()
    {
        if (owner is mob_living_carbon carbon_owner)
        {
            await carbon_owner.adjust_stamina_loss(6 * repetitions); // first one = 30 stam
            await carbon_owner.adjust_fire_loss(3 * repetitions); // first one = 15 burn
            foreach (mob_living_carbon victim in Dm.each<mob_living_carbon>(shuffle(range(1, carbon_owner))))
            {
                if (IS_HERETIC(victim) || victim == carbon_owner)
                    continue;
                await victim.apply_status_effect(type, repetitions - 1);
                break;
            }
        }

        await base.on_effect();
    }
}

// MARK OF VOID
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:108
public partial class datum_status_effect_eldritch_void : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:111
    public override async DmTask on_effect()
    {
        await owner.apply_status_effect(typeof(datum_status_effect_void_chill), 3);
        await owner.adjust_silence(10 * SECONDS);
        await base.on_effect();
    }
}

// MARK OF RUST
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:98
public partial class datum_status_effect_eldritch_rust : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:101
    public override async DmTask on_effect()
    {
        owner.adjust_disgust(100);
        await owner.adjust_confusion(10 * SECONDS);
        await base.on_effect();
    }
}

// MARK OF FLESH
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:61
public partial class datum_status_effect_eldritch_flesh : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:64
    public override async DmTask on_effect()
    {
        if (ishuman(owner))
        {
            var human_owner = (mob_living_carbon_human)owner;
            var bodypart = pick(human_owner.get_bodyparts()) as obj_item_bodypart;
            await human_owner.cause_wound_of_type_and_severity(WOUND_SLASH, bodypart, WOUND_SEVERITY_SEVERE);
        }

        await base.on_effect();
    }
}

// MARK OF BLADES
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:118
public partial class datum_status_effect_eldritch_blade : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:123
    public override object Destroy(float? force = null)
    {
        locked_to = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:127
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_MOVABLE_PRE_THROW, nameof(on_pre_throw));
        RegisterSignal(owner, COMSIG_MOVABLE_TELEPORTING, nameof(on_teleport));
        RegisterSignal(owner, COMSIG_MOVABLE_MOVED, nameof(on_move));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:133
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, Dm.list(
            COMSIG_MOVABLE_PRE_THROW,
            COMSIG_MOVABLE_TELEPORTING,
            COMSIG_MOVABLE_MOVED));

        return await base.on_remove();
    }

    /// Checks if the movement from moving_from to going_to leaves our [var/locked_to] area. Returns TRUE if so.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:143
    public virtual bool is_escaping_locked_area(atom moving_from = null, atom going_to = null)
    {
        if (locked_to == null)
            return false;

        // If moving_from isn't in our locked area, it means they've
        // somehow completely escaped, so we'll opt not to act on them.
        if (get_area(moving_from) != locked_to)
            return false;

        // If going_to is in our locked area,
        // they're just moving within the area like normal.
        if (get_area(going_to) == locked_to)
            return false;

        return true;
    }

    /// Signal proc for [COMSIG_MOVABLE_PRE_THROW] that prevents people from escaping our locked area via throw.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:160
    [SignalHandler]
    public virtual object on_pre_throw(mob_living source = null, DmList throw_args = null)
    {
        var throw_dest = throw_args[1] as atom;
        if (!is_escaping_locked_area(source, throw_dest))
            return null;

        if (throw_args[4] is mob thrower)
            to_chat(thrower, span_hypnophrase(I18n.T(Tx.an_otherworldly_force_prevents_you_from, source, get_area_name(locked_to))));

        to_chat(source, span_hypnophrase(I18n.T(Tx.an_otherworldly_force_prevents_you_from_2, get_area_name(locked_to))));

        return COMPONENT_CANCEL_THROW;
    }

    /// Signal proc for [COMSIG_MOVABLE_TELEPORTING] that blocks any teleports from our locked area.
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:176
    [SignalHandler]
    public virtual object on_teleport(mob_living source = null, atom destination = null, object channel = null)
    {
        if (!is_escaping_locked_area(source, destination))
            return null;

        to_chat(source, span_hypnophrase(I18n.T(Tx.an_otherworldly_force_prevents_your_esca, get_area_name(locked_to))));

        Waiting.NoSleep(source.Stun(1 * SECONDS));
        return TRUE;
    }

    /// Signal proc for [COMSIG_MOVABLE_MOVED] that blocks any movement out of our locked area
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:188
    [SignalHandler]
    public virtual void on_move(mob_living source = null, turf old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null)
    {
        // Let's not mess with heretics dragging a potential victim.
        if (source.pulledby != null && IS_HERETIC(source.pulledby))
            return;

        // If the movement's forced, just let it happen regardless.
        if (Dm.truthy(forced) || !is_escaping_locked_area(old_loc, source))
            return;

        to_chat(source, span_hypnophrase(I18n.T(Tx.an_otherworldly_force_prevents_your_esca, get_area_name(locked_to))));

        var further_behind_old_loc = get_edge_target_turf(old_loc, REVERSE_DIR(Dm.num(movement_dir))) as turf;

        Waiting.NoSleep(source.Stun(1 * SECONDS));
        Waiting.NoSleep(source.throw_at(further_behind_old_loc, 3, 1, gentle: TRUE)); // Keeping this gentle so they don't smack into the heretic max speed
    }
}

// MARK OF COSMOS
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:206
public partial class datum_status_effect_eldritch_cosmic : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:213
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        cosmic_diamond = Dm.@new<obj_effect_cosmic_diamond>(get_turf(owner));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:217
    public override object Destroy(float? force = null)
    {
        qdel(cosmic_diamond);
        cosmic_diamond = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:221
    public override async DmTask on_effect()
    {
        Dm.@new(teleport_effect, get_turf(owner));
        create_cosmic_field(get_turf(owner), owner);
        await do_teleport(
            owner,
            get_turf(cosmic_diamond),
            no_effects: TRUE,
            channel: TELEPORT_CHANNEL_MAGIC);
        Dm.@new(teleport_effect, get_turf(owner));
        await owner.Paralyze(2 * SECONDS);
        await base.on_effect();
    }
}

// MARK OF LOCK
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:236
public partial class datum_status_effect_eldritch_lock : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:240
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_MOB_TRIED_ACCESS, nameof(attempt_access));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:244
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_MOB_TRIED_ACCESS);
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:248
    [SignalHandler]
    public virtual object attempt_access(datum source = null, obj door_attempt = null)
        => ACCESS_DISALLOWED;
}

// MARK OF MOON
// tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:254
public partial class datum_status_effect_eldritch_moon : datum_status_effect_eldritch
{
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:259
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (Dm.truthy(owner.can_block_magic(MAGIC_RESISTANCE_MOON)))
            return FALSE;
        ADD_TRAIT(owner, TRAIT_PACIFISM, TRAIT_STATUS_EFFECT(id));
        Waiting.Detach(owner.emote(pick("giggle", "laugh")));
        owner.balloon_alert(owner, I18n.T(Tx.you_feel_unable_to_hurt_a_soul));
        RegisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE, nameof(on_damaged));
        return TRUE;
    }

    /// Checks for damage so the heretic can't just attack them with another weapon whilst they are unable to fight back
    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:270
    [SignalHandler]
    public virtual void on_damaged(datum source = null, object damage = null, object damagetype = null, params object[] __extra)
    {
        // The grasp itself deals stamina damage so we will ignore it
        if (Dm.eq(damagetype, STAMINA))
            return;

        damage_sustained += Dm.num(damage);

        if (damage_sustained < 15)
            return;

        // Removes the trait in here since we don't wanna destroy the mark before its detonated or allow detonation triggers with other weapons
        REMOVE_TRAIT(owner, TRAIT_PACIFISM, TRAIT_STATUS_EFFECT(id));
        owner.balloon_alert(owner, I18n.T(Tx.you_feel_able_to_once_again_strike));
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:286
    public override async DmTask on_effect()
    {
        await owner.adjust_confusion(30 * SECONDS);
        await owner.adjust_organ_loss(ORGAN_SLOT_BRAIN, 25, 160);
        Waiting.Detach(owner.emote(pick("giggle", "laugh")));
        await owner.add_mood_event("Moon Insanity", typeof(datum_mood_event_moon_insanity));
        await base.on_effect();
    }

    // tg: code/modules/antagonists/heretic/status_effects/mark_effects.dm:293
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        UnregisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE);

        // In case the trait was not removed earlier
        REMOVE_TRAIT(owner, TRAIT_PACIFISM, TRAIT_STATUS_EFFECT(id));
        return dot;
    }
}
