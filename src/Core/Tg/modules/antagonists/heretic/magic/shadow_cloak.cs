// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/shadow_cloak.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_shadow_cloak;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:1
public partial class datum_action_cooldown_spell_shadow_cloak : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:25
    public override async DmTask Remove(mob removed_from = null)
    {
        if (active_cloak != null)
            uncloak_mob(removed_from as mob_living, show_message: FALSE);
        await base.Remove(removed_from);
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:30
    public override DmTask<object> is_valid_target(atom cast_on = null)
    {
        if (HAS_TRAIT(cast_on, TRAIT_HULK)) // Hulks are not stealthy. Need not apply
        {
            cast_on.balloon_alert(cast_on as mob, I18n.T(Tx.cannot_cast_while_hulk));
            return DmTask<object>.FromResult(FALSE);
        }
        return DmTask<object>.FromResult(isliving(cast_on) ? TRUE : FALSE);
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:36
    public override object is_action_active(atom_movable_screen_movable_action_button current_button = null)
        => active_cloak != null ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:39
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        sound = pick(
            Dm.resource("sound/effects/curse/curse1.ogg"),
            Dm.resource("sound/effects/curse/curse2.ogg"),
            Dm.resource("sound/effects/curse/curse3.ogg"),
            Dm.resource("sound/effects/curse/curse4.ogg"),
            Dm.resource("sound/effects/curse/curse5.ogg"),
            Dm.resource("sound/effects/curse/curse6.ogg"));
        // We handle the CD on our own
        return Dm.bitor(dot, SPELL_NO_IMMEDIATE_COOLDOWN);
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:52
    public override async DmTask<object> cast(atom target = null)
    {
        object dot = await base.cast(target);
        var cast_on = (mob_living)target;
        if (active_cloak != null)
        {
            float new_cd = max(uncloak_time - Dm.num(timeleft(uncloak_timer)), Dm.num(cooldown_time));
            uncloak_mob(cast_on);
            StartCooldown(new_cd);
        }
        else
        {
            uncloak_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(timed_uncloak), cast_on), uncloak_time, TIMER_STOPPABLE,
                file: "code/modules/antagonists/heretic/magic/shadow_cloak.dm", line: 60);
            await cloak_mob(cast_on);
            StartCooldown();
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:64
    public virtual void timed_uncloak(mob_living cast_on = null)
    {
        if (QDELETED(this) || QDELETED(cast_on))
            return;

        uncloak_mob(cast_on);
        // tg passes the (already cleared) timer id; StartCooldown(null) is the default cooldown.
        StartCooldown(uncloak_timer);
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:71
    public virtual async DmTask cloak_mob(mob_living cast_on = null)
    {
        playsound(cast_on, Dm.resource("sound/effects/chemistry/ahaha.ogg"), 50, TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, frequency: 0.5f);
        cast_on.visible_message(
            span_warning(I18n.T(Tx.disappears_into_the_shadows, cast_on)),
            span_notice(I18n.T(Tx.you_disappear_into_the_shadows_becoming)));

        active_cloak = await cast_on.apply_status_effect(typeof(datum_status_effect_shadow_cloak)) as datum_status_effect_shadow_cloak;
        RegisterSignal(active_cloak, COMSIG_QDELETING, nameof(on_early_cloak_loss));
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:81
    public virtual void uncloak_mob(mob_living cast_on = null, float? show_message = null)
    {
        show_message ??= TRUE;
        if (!QDELETED(active_cloak))
        {
            UnregisterSignal(active_cloak, COMSIG_QDELETING);
            qdel(active_cloak);
        }
        active_cloak = null;

        playsound(cast_on, Dm.resource("sound/effects/curse/curseattack.ogg"), 50);
        if (Dm.truthy(show_message))
        {
            cast_on.visible_message(
                span_warning(I18n.T(Tx.appears_from_the_shadows, cast_on)),
                span_notice(I18n.T(Tx.you_appear_from_the_shadows_identifiable)));
        }

        // Clear up the timer
        deltimer(uncloak_timer);
        uncloak_timer = null;
    }

    /// Signal proc for [COMSIG_QDELETING], if our cloak is deleted early, impart negative effects
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:99
    [SignalHandler]
    public virtual void on_early_cloak_loss(datum_status_effect source = null)
    {
        mob_living removed = source.owner;
        uncloak_mob(removed, show_message: FALSE);
        removed.visible_message(
            span_warning(I18n.T(Tx.is_pulled_from_the_shadows, removed)),
            span_userdanger(I18n.T(Tx.you_are_pulled_out_of_the_shadows)));

        Waiting.NoSleep(removed.Knockdown(0.5f * SECONDS));
        Waiting.NoSleep(removed.add_movespeed_modifier(typeof(datum_movespeed_modifier_shadow_cloak_early_remove)));
        _addtimer(Dm.@new<datum_callback>(removed, nameof(mob.remove_movespeed_modifier), typeof(datum_movespeed_modifier_shadow_cloak_early_remove)),
            2 * MINUTES, Dm.num(Dm.bitor(TIMER_UNIQUE, TIMER_OVERRIDE)), file: "code/modules/antagonists/heretic/magic/shadow_cloak.dm", line: 111);
        StartCooldown(uncloak_time);
    }
}

/// Shadow cloak effect. Conceals the owner in a cloud of purple smoke, making them unidentifiable.
/// Also comes with some other buffs and debuffs - faster movespeed, slower actionspeed, etc.
// tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:116
public partial class datum_status_effect_shadow_cloak : datum_status_effect
{
    private static DmList cloak_traits() => Dm.list(TRAIT_UNKNOWN_APPEARANCE, TRAIT_UNKNOWN_VOICE, TRAIT_SILENT_FOOTSTEPS, TRAIT_NO_SNOWPRINTS);

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:127
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        cloak_image = image(icon: Dm.resource("icons/effects/effects.dmi"), loc: owner, icon_state: "curse", dir: owner.dir);
        cloak_image.@override = TRUE;
        cloak_image.alpha = 0;
        Dm.animate(cloak_image, Dm.named("alpha", 255), Dm.named("time", 0.2f * SECONDS));
        owner.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_everyone), id, cloak_image);
        // Add the relevant traits and modifiers
        owner.add_traits(cloak_traits(), TRAIT_STATUS_EFFECT(id));
        await owner.add_movespeed_modifier(typeof(datum_movespeed_modifier_shadow_cloak));
        await owner.add_actionspeed_modifier(typeof(datum_actionspeed_modifier_shadow_cloak));
        // Register signals to cause effects
        RegisterSignal(owner, COMSIG_ATOM_DIR_CHANGE, nameof(on_dir_change));
        RegisterSignal(owner, COMSIG_LIVING_SET_BODY_POSITION, nameof(on_body_position_change));
        RegisterSignal(owner, SIGNAL_ADDTRAIT(TRAIT_KNOCKEDOUT), nameof(on_stat_change));
        RegisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE, nameof(on_damaged));
        RegisterSignal(owner, COMSIG_MOVABLE_MOVED, nameof(on_move));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:145
    public override async DmTask<object> on_remove()
    {
        // Remove image
        owner.remove_alt_appearance(id);
        QDEL_NULL(ref cloak_image);
        // Remove traits and modifiers
        owner.remove_traits(cloak_traits(), TRAIT_STATUS_EFFECT(id));
        owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_shadow_cloak));
        owner.remove_actionspeed_modifier(typeof(datum_actionspeed_modifier_shadow_cloak));
        // Clear signals
        UnregisterSignal(owner, Dm.list(
            COMSIG_ATOM_DIR_CHANGE,
            COMSIG_LIVING_SET_BODY_POSITION,
            SIGNAL_ADDTRAIT(TRAIT_KNOCKEDOUT),
            COMSIG_MOB_APPLY_DAMAGE,
            COMSIG_MOVABLE_MOVED));
        return null;
    }

    /// Signal proc for [COMSIG_ATOM_DIR_CHANGE], handles turning the effect as we turn
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:163
    [SignalHandler]
    public virtual void on_dir_change(datum source = null, object old_dir = null, object new_dir = null)
    {
        cloak_image.dir = Dm.num(new_dir);
    }

    /// Signal proc for [COMSIG_LIVING_SET_BODY_POSITION], handles rotating the effect when we're downed
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:169
    [SignalHandler]
    public virtual void on_body_position_change(datum source = null, object new_value = null, object old_value = null)
    {
        if (Dm.num(new_value) == LYING_DOWN)
            cloak_image.transform = turn(cloak_image.transform ?? Dm.matrix(), 90);
        else
            cloak_image.transform = turn(cloak_image.transform ?? Dm.matrix(), -90);
    }

    /// Signal proc for [SIGNAL_ADDTRAIT(TRAIT_KNOCKEDOUT], falling unconscious (from hard crit or otherwise) will stop the effect
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:178
    [SignalHandler]
    public virtual void on_stat_change(datum source = null, object new_stat = null, object old_stat = null)
    {
        // Going above unconscious will self-delete
        qdel(this);
    }

    /// Signal proc for [COMSIG_MOB_APPLY_DAMAGE], being damaged past a threshold will roll a chance to stop the effect
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:185
    [SignalHandler]
    public virtual void on_damaged(datum source = null, object damage = null, object damagetype = null, params object[] __extra)
    {
        float amount = Dm.num(damage);
        // Stam damage is generally bursty, so we'll half it
        if (Dm.Equals(damagetype, STAMINA))
            amount *= 0.5f;

        // Add incoming damage to the total damage sustained
        damage_sustained += amount;
        // If we're not past the threshold, return
        if (damage_sustained < damage_before_reveal)
            return;

        // Otherwise, we have a probability based on how much damage sustained to self delete
        if (prob(damage_sustained))
            qdel(this);
    }

    /// Signal proc for [COMSIG_MOVABLE_MOVED], leaves a cool looking trail behind us as we walk
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:202
    [SignalHandler]
    public virtual void on_move(datum source = null, atom old_loc = null, object movement_dir = null, params object[] __extra)
    {
        if (owner.loc == old_loc)
            return;

        // Only create an effect every other step, starting without one
        var trail = Dm.@new<obj_effect_temp_visual_dir_setting_cloak_walk>(old_loc, movement_dir);
        if (owner.body_position == LYING_DOWN)
            trail.transform = turn(trail.transform ?? Dm.matrix(), 90);
    }
}

// Visual effect for the shadow cloak "trail"
// tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:214
public partial class obj_effect_temp_visual_dir_setting_cloak_walk : obj_effect_temp_visual_dir_setting
{
    // tg: code/modules/antagonists/heretic/magic/shadow_cloak.dm:218
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.animate(this, Dm.named("alpha", 0), Dm.named("time", duration - 1));
        return dot;
    }
}
