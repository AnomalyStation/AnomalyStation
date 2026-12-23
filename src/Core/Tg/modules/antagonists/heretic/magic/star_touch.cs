// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/star_touch.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_star_touch;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/star_touch.dm:1
public partial class datum_action_cooldown_spell_touch_star_touch : datum_action_cooldown_spell_touch
{
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:24
    public override DmTask<object> is_valid_target(atom cast_on = null)
        => DmTask<object>.FromResult(isliving(cast_on) ? TRUE : FALSE);

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:29
    public override DmTask on_antimagic_triggered(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        victim.visible_message(span_danger(I18n.T(Tx.the_spell_bounces_off_of_you)));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:34
    public override async DmTask<object> cast_on_hand_hit(obj_item_melee_touch_attack hand = null, atom victim_atom = null, mob_living_carbon caster = null)
    {
        var victim = (mob_living)victim_atom;
        if (!Dm.truthy(victim.has_status_effect(typeof(datum_status_effect_star_mark))))
        {
            await victim.apply_status_effect(typeof(datum_status_effect_star_mark), caster);
            return TRUE;
        }
        victim.remove_status_effect(typeof(datum_status_effect_star_mark));
        await victim.adjust_drowsiness(8 * SECONDS);
        foreach (turf cast_turf in Dm.each<turf>(get_turfs(victim)))
            create_cosmic_field(cast_turf, caster);
        await caster.apply_status_effect(typeof(datum_status_effect_cosmic_beam), victim);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:45
    public virtual DmList get_turfs(mob_living victim = null)
    {
        var target_turfs = Dm.list(get_turf(owner));
        int range = Dm.truthy(ascended) ? 2 : 1;
        var directions = Dm.list(turn(owner.dir, 90), turn(owner.dir, 270));
        foreach (var direction in Dm.each<object>(directions))
        {
            for (int i = 1; i <= range; i++)
                Dm.append(target_turfs, get_ranged_target_turf(owner, direction, i));
        }
        return target_turfs;
    }

    /// To set the star gazer
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:56
    public virtual void set_star_gazer(mob_living_basic_heretic_summon_star_gazer star_gazer_mob = null)
    {
        star_gazer = WEAKREF(star_gazer_mob) as datum_weakref;
    }

    /// To obtain the star gazer if there is one
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:60
    public virtual object get_star_gazer()
    {
        var star_gazer_resolved = star_gazer?.resolve() as mob_living_basic_heretic_summon_star_gazer;
        if (star_gazer_resolved != null)
            return star_gazer_resolved;
        return FALSE;
    }
}

// tg: code/modules/antagonists/heretic/magic/star_touch.dm:66
public partial class obj_item_melee_touch_attack_star_touch : obj_item_melee_touch_attack
{
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:72
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_effect_remover),
            Dm.named("success_feedback", "You remove %THEEFFECT."),
            Dm.named("tip_text", I18n.T(Tx.clear_rune)),
            Dm.named("on_clear_callback", Dm.@new<datum_callback>(this, nameof(after_clear_rune))),
            Dm.named("effects_we_clear", Dm.list(typeof(obj_effect_cosmic_rune)))));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:82
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        object dot = await base.ranged_interact_with_atom(interacting_with, user, modifiers);
        if (!isliving(interacting_with))
            return dot;
        var living_target = (mob_living)interacting_with;
        if (Dm.num(get_dist(living_target, user)) > 3)
            return dot;
        return await melee_attack_chain(user, living_target, modifiers);
    }

    /*
     * Callback for effect_remover component.
     */
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:97
    public virtual void after_clear_rune(obj_effect target = null, mob_living user = null)
    {
        Dm.@new<obj_effect_temp_visual_cosmic_rune_fade>(get_turf(target));
        var star_touch_spell = spell_which_made_us?.resolve() as datum_action_cooldown_spell_touch_star_touch;
        if (star_touch_spell != null)
            Waiting.NoSleep(star_touch_spell.spell_feedback(user));
        if (!QDELETED(star_touch_spell))
            qdel(star_touch_spell);
        var rune_spell = Dm.locate<datum_action_cooldown_spell_cosmic_rune>(user.actions);
        var first_rune = rune_spell.first_rune?.resolve() as obj_effect_cosmic_rune;
        var second_rune = rune_spell.second_rune?.resolve() as obj_effect_cosmic_rune;
        if (!QDELETED(first_rune))
        {
            Dm.@new<obj_effect_temp_visual_cosmic_rune_fade>(get_turf(first_rune));
            qdel(first_rune);
        }
        if (!QDELETED(second_rune))
        {
            Dm.@new<obj_effect_temp_visual_cosmic_rune_fade>(get_turf(second_rune));
            qdel(second_rune);
        }
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:112
    public override async DmTask<object> ignition_effect(atom to_light = null, mob user = null)
    {
        object result = span_rose(I18n.T(Tx.effortlessly_snaps_fingers_near_igniting, user, user.p_their(), to_light));
        await remove_hand_with_no_refund(user);
        return result;
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:116
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        var star_touch_spell = spell_which_made_us?.resolve() as datum_action_cooldown_spell_touch_star_touch;
        var star_gazer_mob = star_touch_spell?.get_star_gazer() as mob_living_basic_heretic_summon_star_gazer;
        if (star_gazer_mob == null)
        {
            user.balloon_alert(user, I18n.T(Tx.no_linked_star_gazer));
            return await base.attack_self(user, modifiers, __extra);
        }
        Dm.@new<obj_effect_temp_visual_cosmic_explosion>(get_turf(user));
        await do_teleport(
            user,
            get_turf(star_gazer_mob),
            no_effects: TRUE,
            channel: TELEPORT_CHANNEL_MAGIC,
            asoundin: Dm.resource("sound/effects/magic/cosmic_energy.ogg"),
            asoundout: Dm.resource("sound/effects/magic/cosmic_energy.ogg"));
        await remove_hand_with_no_refund(user);
        return null;
    }
}

// tg: code/modules/antagonists/heretic/magic/star_touch.dm:132
public partial class datum_status_effect_cosmic_beam : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:151
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        var new_target = Dm.arg(__extra, 0) as mob_living;
        cosmic_effect_trail = cosmic_trail_based_on_passive(new_owner);
        start_beam(new_target, new_owner);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:156
    public override async DmTask<object> on_remove()
    {
        if (current_target != null && Dm.num(get_dist(owner, current_target)) <= Dm.num(max_range))
        {
            await yoink_victim();
            successful_teleport = TRUE;
        }
        lose_target();
        return await base.on_remove();
    }

    /// Puts the victim to sleep and teleports them to the casters' location
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:164
    public virtual async DmTask yoink_victim()
    {
        await current_target.apply_effect(8 * SECONDS, effecttype: EFFECT_UNCONSCIOUS);
        await do_teleport(current_target, owner, channel: TELEPORT_CHANNEL_MAGIC, forced: TRUE);
        await current_target.apply_status_effect(typeof(datum_status_effect_star_mark));
    }

    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:169
    public override async DmTask be_replaced()
    {
        if (Dm.truthy(active))
        {
            qdel(current_beam);
            current_beam = null;
            active = FALSE;
        }
        await base.be_replaced();
    }

    /**
     * Proc that always is called when we want to end the beam and makes sure things are cleaned up, see beam_died()
     */
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:178
    public virtual void lose_target()
    {
        deltimer(teleport_timer);
        if (Dm.truthy(active))
        {
            qdel(current_beam);
            current_beam = null;
            active = FALSE;
        }
        if (current_target != null)
            on_beam_release(current_target);
        current_target = null;
    }

    /**
     * Proc that is only called when the beam fails due to something, so not when manually ended.
     * manual disconnection = lose_target, so it can silently end
     * automatic disconnection = beam_died, so we can give a warning message first
     */
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:192
    [SignalHandler]
    public virtual void beam_died()
    {
        if (Dm.truthy(successful_teleport))
            return;
        to_chat(owner, span_warning(I18n.T(Tx.your_cosmic_tether_to_has_been_broken, current_target)));
        active = FALSE;
        lose_target();
        duration = 0;
    }

    /// Used for starting the beam when a target has been acquired
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:200
    public virtual void start_beam(atom target = null, mob_living user = null)
    {
        if (current_target != null)
            lose_target();
        if (!isliving(target))
            return;
        current_target = (mob_living)target;
        active = TRUE;
        current_beam = user.Beam(current_target, icon_state: "cosmic_beam", maxdistance: max_range, beam_type: typeof(obj_effect_ebeam_cosmic)) as datum_beam;
        RegisterSignal(current_beam, COMSIG_QDELETING, nameof(beam_died));
        RegisterSignal(current_target, COMSIG_QDELETING, nameof(beam_died));
        if (current_target != null)
            on_beam_hit(current_target, user);
    }

    /// What to add when the beam connects to a target
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:214
    public virtual void on_beam_hit(mob_living target = null, mob_living user = null)
    {
        if (isstargazer(target))
            return;
        ADD_TRAIT(target, TRAIT_NO_TELEPORT, REF(this));
        Waiting.NoSleep(target.AddElement(cosmic_effect_trail, typeof(obj_effect_forcefield_cosmic_field_star_touch)));
    }

    /// What to remove when the beam disconnects from a target
    // tg: code/modules/antagonists/heretic/magic/star_touch.dm:220
    public virtual void on_beam_release(mob_living target = null)
    {
        if (isstargazer(target))
            return;
        REMOVE_TRAIT(target, TRAIT_NO_TELEPORT, REF(this));
        target.RemoveElement(cosmic_effect_trail, typeof(obj_effect_forcefield_cosmic_field_star_touch));
    }
}
