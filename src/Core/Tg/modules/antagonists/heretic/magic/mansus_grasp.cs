// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/mansus_grasp.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:1
public partial class datum_action_cooldown_spell_touch_mansus_grasp : datum_action_cooldown_spell_touch
{
    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:20
    public override DmTask<object> is_valid_target(atom cast_on = null)
        => DmTask<object>.FromResult(TRUE); // This baby can hit anything

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:23
    public override async DmTask<object> can_cast_spell(float? feedback = null)
        => Dm.truthy(await base.can_cast_spell(feedback ?? TRUE)) && (IS_HERETIC(owner) || IS_LUNATIC(owner)) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:26
    public override DmTask on_antimagic_triggered(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        victim.visible_message(
            span_danger(I18n.T("The spell bounces off of []!", victim)),
            span_danger(I18n.T("The spell bounces off of you!")));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:32
    public override async DmTask<object> cast_on_hand_hit(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        if (!isliving(victim))
            return FALSE;

        if (Dm.truthy(Dm.bitand(caster.SEND_SIGNAL(COMSIG_HERETIC_MANSUS_GRASP_ATTACK, Dm.list(caster, victim)), COMPONENT_BLOCK_HAND_USE)))
            return FALSE;

        var living_hit = victim as mob_living;
        await living_hit.apply_damage(10, BRUTE, wound_bonus: CANT_WOUND);
        if (victim is not mob_living_carbon carbon_hit)
            return TRUE;

        // Cultists are momentarily disoriented by the stunning aura. Enough for both parties to go 'oh shit' but only a mild combat ability.
        // Cultists have an identical effect on their stun hand. The heretic's faster spell charge time is made up for by their lack of teammates.
        if (Dm.truthy(IS_CULTIST(carbon_hit)))
        {
            await carbon_hit.AdjustKnockdown(0.5f * SECONDS);
            await carbon_hit.adjust_confusion_up_to(1.5f * SECONDS, 3 * SECONDS);
            await carbon_hit.adjust_dizzy_up_to(1.5f * SECONDS, 3 * SECONDS);
            ADD_TRAIT(carbon_hit, TRAIT_NO_SIDE_KICK, REF(this)); // We don't want this to be a good stunning tool, just minor disorientation
            _addtimer(TRAIT_CALLBACK_REMOVE(carbon_hit, TRAIT_NO_SIDE_KICK, REF(this)), 1 * SECONDS, file: "code/modules/antagonists/heretic/magic/mansus_grasp.dm", line: 54);

            object old_color = carbon_hit.color;
            carbon_hit.color = COLOR_CULT_RED;
            animate(carbon_hit, Dm.named("color", old_color), Dm.named("time", 4 * SECONDS), Dm.named("easing", (int)SINE_EASING | (int)EASE_IN));
            carbon_hit.mob_light(range: 1.5f, power: 2.5f, color: COLOR_CULT_RED, duration: 0.5f * SECONDS);
            playsound(carbon_hit, Dm.resource("sound/effects/magic/curse.ogg"), 50, TRUE);

            to_chat(caster, span_warning(I18n.T("An unholy force intervenes as you grasp [], absorbing most of the effects!", carbon_hit)));
            to_chat(carbon_hit, span_warning(I18n.T("As [] grasps you with eldritch forces, your blood magic absorbs most of the effects!", caster)));
            carbon_hit.balloon_alert_to_viewers(I18n.T("absorbed!"));
            return TRUE;
        }

        await carbon_hit.adjust_timed_status_effect(4 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
        await carbon_hit.AdjustKnockdown(5 * SECONDS, daze_amount: 3 * SECONDS);
        await carbon_hit.adjust_stamina_loss(80);

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:74
    public override DmTask<object> cast_on_secondary_hand_hit(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        if (isliving(victim)) // if it's a living mob, go with our normal afterattack
            return DmTask<object>.FromResult(SECONDARY_ATTACK_CALL_NORMAL);

        if (Dm.truthy(Dm.bitand(caster.SEND_SIGNAL(COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY, Dm.list(caster, victim)), COMPONENT_USE_HAND)))
            return DmTask<object>.FromResult(SECONDARY_ATTACK_CONTINUE_CHAIN);

        return DmTask<object>.FromResult(SECONDARY_ATTACK_CANCEL_ATTACK_CHAIN);
    }
}

// tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:83
public partial class obj_item_melee_touch_attack_mansus_fist : obj_item_melee_touch_attack
{
    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:91
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_effect_remover),
            Dm.named("success_feedback", "You remove %THEEFFECT."),
            Dm.named("tip_text", "Clear rune"),
            Dm.named("on_clear_callback", Dm.@new<datum_callback>(this, nameof(after_clear_rune))),
            Dm.named("effects_we_clear", Dm.list(typeof(obj_effect_heretic_rune))),
            Dm.named("time_to_remove", 0.4f * SECONDS)));
        return result;
    }

    /*
     * Callback for effect_remover component.
     */
    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:103
    public virtual void after_clear_rune(obj_effect target = null, mob_living user = null)
    {
        Dm.@new<obj_effect_temp_visual_drawing_heretic_rune_fail>(target.loc, target.greyscale_colors);
        var grasp = spell_which_made_us?.resolve() as datum_action_cooldown_spell_touch_mansus_grasp;
        if (grasp != null)
            Waiting.NoSleep(grasp.spell_feedback(user));

        Waiting.NoSleep(remove_hand_with_no_refund(user));
    }

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:110
    public override async DmTask<object> ignition_effect(atom A = null, mob user = null)
    {
        object result = span_rose(I18n.T("[] effortlessly snaps [] fingers near [], igniting it with eldritch energies. Fucking badass!", user, user.p_their(), A));
        await remove_hand_with_no_refund(user);
        return result;
    }

    // tg: code/modules/antagonists/heretic/magic/mansus_grasp.dm:114
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        user.visible_message(span_suicide(I18n.T("[] covers [] face with [] sickly-looking hand! It looks like [] trying to commit suicide!", user, user.p_their(), user.p_their(), user.p_theyre())));
        var carbon_user = user as mob_living_carbon; //iscarbon already used in spell's parent
        var source = spell_which_made_us?.resolve() as datum_action_cooldown_spell_touch_mansus_grasp;
        if (QDELETED(source) || !IS_HERETIC(user))
            return SHAME;

        if (Dm.truthy(user.can_block_magic(source.antimagic_flags)))
            return SHAME;

        int escape_our_torment = 0;
        while (!IS_UNCONSCIOUS_OR_CRIT(carbon_user))
        {
            if (QDELETED(this) || QDELETED(user))
                return SHAME;
            if (escape_our_torment > 20) //Stops us from infinitely stunning ourselves if we're just not taking the damage
                return FIRELOSS;

            if (prob(70))
            {
                await carbon_user.adjust_fire_loss(20);
                playsound(carbon_user, Dm.resource("sound/effects/wounds/sizzle1.ogg"), 70, vary: TRUE);
                if (prob(50))
                {
                    await carbon_user.emote("scream");
                    await carbon_user.adjust_stutter(26 * SECONDS);
                }
            }

            await source.cast_on_hand_hit(this, user, carbon_user);

            escape_our_torment++;
            await stoplag(0.4f * SECONDS);
        }
        return FIRELOSS;
    }
}
