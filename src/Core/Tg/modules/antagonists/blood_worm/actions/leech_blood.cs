// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/leech_blood.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Frozen;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the worm's leech action. A worm bites a living target (grabbing it) or a container of blood and drinks from it once a
// second until the grab or the blood is gone. The var block and the three sizes (hatchling, juvenile, adult) are generated.

// tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_leech : datum_action_cooldown_mob_cooldown_blood_worm
{
    /// <summary>Reagent types that are compatible for leeching from reagent containers.</summary>
    private static readonly FrozenSet<Type> compatible_container_reagent_types = FrozenSet.ToFrozenSet(new[] { typeof(datum_reagent_blood), typeof(datum_reagent_consumable_liquidelectricity) });

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:23
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!(owner is mob_living_basic_blood_worm))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:28
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom target = null)
    {
        DmList modifiers = params2list(@params);

        // Don't block examines, grabs, etc.
        if (Dm.truthy(modifiers[SHIFT_CLICK]) || Dm.truthy(modifiers[ALT_CLICK]) || Dm.truthy(modifiers[CTRL_CLICK]))
            return FALSE;

        return await base.InterceptClickOn(clicker, @params, target);
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:36
    public override async DmTask<object> Activate(atom target = null)
    {
        owner.face_atom(target);

        if (!ismovable(target))
            return FALSE;
        if (!Dm.truthy(await owner.Adjacent(target)))
        {
            target.balloon_alert(owner, I18n.T("too far away!"));
            return FALSE;
        }
        if (!Dm.truthy(await target.IsReachableBy(owner as atom_movable)))
        {
            target.balloon_alert(owner, I18n.T("can't reach!"));
            return FALSE;
        }

        // If you fail after this point, it's because your attempt got interrupted or because the victim is invalid.
        await unset_click_ability(owner, refund_cooldown: FALSE);

        if (isliving(target))
            await leech_living(owner as mob_living_basic_blood_worm, target as mob_living);
        else if (is_reagent_container(target))
            await leech_container(owner as mob_living_basic_blood_worm, target as obj_item_reagent_containers);
        else
            target.balloon_alert(owner, I18n.T("can't leech from this!"));

        return TRUE; // Prevents biting.
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:62
    public virtual async DmTask leech_living(mob_living_basic_blood_worm leech = null, mob_living target = null)
    {
        if (!leech_living_start_check(leech, target))
            return;

        leech.visible_message(
            message: span_danger(I18n.T("\\The [] start[] trying to bite into \\the []!", leech, leech.p_s(), target)),
            self_message: span_danger(I18n.T("You start trying to bite into \\the []!", target)),
            ignored_mobs: Dm.list(target));

        target.show_message(
            msg: span_userdanger(I18n.T("\\The [] start[] trying to bite into you!", leech, leech.p_s())),
            type: MSG_VISUAL);

        leech.changeNext_move(CLICK_CD_CLICK_ABILITY);

        if (!Dm.truthy(await do_after(leech, leech_grab_delay, target, extra_checks: Dm.@new<datum_callback>(this, nameof(leech_living_start_check), leech, target))))
            return;

        if (leech.pulling != target && !Dm.eq(await leech.grab(target), GRAB_SUCCESS))
        {
            target.balloon_alert(leech, I18n.T("unable to grab!"));
            return;
        }

        if (Dm.num(leech.grab_state) < GRAB_AGGRESSIVE)
            await leech.setGrabState(GRAB_AGGRESSIVE);

        // Flooring the target makes them treat our grab state as one higher, halving their escape chance.
        // Using a neck grab would reduce their escape chance to a third, which is too low.
        ADD_TRAIT(target, TRAIT_FLOORED, REF(this));

        // Prevents NPCs from resisting out of this.
        if (target.client == null)
            incapacitate_leech_living_target(target);

        // Remove incapacitation if a client logs into the target, and readd it if they log back out.
        RegisterSignal(target, COMSIG_MOB_CLIENT_LOGIN, nameof(deincapacitate_leech_living_target));
        RegisterSignal(target, COMSIG_MOB_LOGOUT, nameof(incapacitate_leech_living_target));

        leech.visible_message(
            message: span_danger(I18n.T("\\The [] bite[] into \\the []!", leech, leech.p_s(), target)),
            self_message: span_danger(I18n.T("You bite into \\the []!", target)),
            blind_message: span_hear(I18n.T("You hear a bite, followed by a sickening crunch!")),
            ignored_mobs: Dm.list(target));

        target.show_message(
            msg: span_userdanger(I18n.T("\\The [] bite[] into you!", leech, leech.p_s())),
            type: MSG_VISUAL,
            alt_msg: span_userdanger(I18n.T("You feel something bite into you!")),
            alt_type: MSG_AUDIBLE);

        playsound(target, Dm.resource("sound/items/weapons/bite.ogg"), 80, TRUE, ignore_walls: FALSE);
        playsound(target, Dm.resource("sound/effects/wounds/pierce3.ogg"), 100, TRUE, ignore_walls: FALSE);

        float synth_content = Dm.num(target.get_blood_synth_content());
        if (synth_content >= 1)
            target.balloon_alert(leech, I18n.T("fully synthetic"));
        else if (synth_content > 0)
            target.balloon_alert(leech, I18n.T("[]% synthetic", Dm.ceil(synth_content * 100)));

        // Because of DO_AFTER_CHECK_NEXT_MOVE
        leech.next_move = 0;

        while (Dm.truthy(await do_after(leech, 1 * SECONDS, target, Dm.bitor(Dm.bitor(IGNORE_USER_LOC_CHANGE, IGNORE_TARGET_LOC_CHANGE), DO_AFTER_CHECK_NEXT_MOVE), extra_checks: Dm.@new<datum_callback>(this, nameof(leech_living_active_check), leech, target))))
        {
            leech.consume_blood(-Dm.num(target.adjust_blood_volume(-leech_rate)), Dm.num(target.get_blood_synth_content()));

            if (target.stat != DEAD)
                await target.adjust_oxy_loss(oxyloss_rate); // It's really weird if they just stand there until they literally drop dead from going below BLOOD_VOLUME_SURVIVE.

            playsound(target, Dm.resource("sound/effects/wounds/splatter.ogg"), 80, TRUE, ignore_walls: FALSE);
        }

        if (leech.pulling == target && Dm.num(leech.grab_state) >= GRAB_AGGRESSIVE)
            await leech.setGrabState(GRAB_PASSIVE);

        UnregisterSignal(target, Dm.list(COMSIG_MOB_CLIENT_LOGIN, COMSIG_MOB_LOGOUT));

        REMOVE_TRAITS_IN(target, REF(this));

        StartCooldown();
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:143
    public virtual bool leech_living_start_check(mob_living_basic_blood_worm leech = null, mob_living target = null)
    {
        if (Dm.num(target.get_blood_volume()) <= 0)
        {
            target.balloon_alert(leech, I18n.T("no blood!"));
            return false;
        }
        if (HAS_TRAIT(target, TRAIT_BLOOD_WORM_HOST))
        {
            target.balloon_alert(leech, I18n.T("occupied by our kin!"));
            return false;
        }
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:151
    public virtual bool leech_living_active_check(mob_living_basic_blood_worm leech = null, mob_living target = null)
    {
        if (Dm.num(target.get_blood_volume()) <= 0)
        {
            target.balloon_alert(leech, I18n.T("no more blood!"));
            return false;
        }
        if (HAS_TRAIT(target, TRAIT_BLOOD_WORM_HOST))
        {
            target.balloon_alert(leech, I18n.T("occupied by our kin!"));
            return false;
        }
        if (!Dm.truthy(Waiting.NoSleep(leech.Adjacent(target))) || leech.pulling != target || Dm.num(leech.grab_state) < GRAB_AGGRESSIVE)
        {
            target.balloon_alert(leech, I18n.T("grab lost!"));
            return false;
        }
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:164
    [SignalHandler]
    public virtual void incapacitate_leech_living_target(mob_living target = null)
    {
        ADD_TRAIT(target, TRAIT_INCAPACITATED, REF(this));
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:168
    [SignalHandler]
    public virtual void deincapacitate_leech_living_target(mob_living target = null)
    {
        REMOVE_TRAIT(target, TRAIT_INCAPACITATED, REF(this));
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:172
    public virtual async DmTask leech_container(mob_living_basic_blood_worm leech = null, obj_item_reagent_containers target = null)
    {
        if (!leech_container_start_check(leech, target, feedback: TRUE))
            return;

        leech.visible_message(
            message: span_danger(I18n.T("\\The [] start[] trying to bite into \\the []!", leech, leech.p_s(), target)),
            self_message: span_danger(I18n.T("You start trying to bite into \\the []!", target)));

        leech.changeNext_move(CLICK_CD_CLICK_ABILITY);

        if (!Dm.truthy(await do_after(leech, leech_grab_delay, target, extra_checks: Dm.@new<datum_callback>(this, nameof(leech_container_start_check), leech, target))))
            return;

        leech.visible_message(
            message: span_danger(I18n.T("\\The [] bite[] into \\the []!", leech, leech.p_s(), target)),
            self_message: span_danger(I18n.T("You bite into \\the []!", target)),
            blind_message: span_hear(I18n.T("You hear a bite!")),
            ignored_mobs: Dm.list(target));

        playsound(target, Dm.resource("sound/items/weapons/bite.ogg"), 80, TRUE, ignore_walls: FALSE);

        leech_container_alert_synth_info(leech, target);

        // Because of DO_AFTER_CHECK_NEXT_MOVE
        leech.next_move = 0;

        while (Dm.truthy(await do_after(leech, 1 * SECONDS, target, DO_AFTER_CHECK_NEXT_MOVE, extra_checks: Dm.@new<datum_callback>(this, nameof(leech_container_active_check), leech, target))))
        {
            DmList blood = get_blood_in_container(target);

            float total_volume = 0;
            foreach (datum_reagent reagent in Dm.each_cast<datum_reagent>(blood))
                total_volume += Dm.num(reagent.volume);

            foreach (datum_reagent reagent in Dm.each_cast<datum_reagent>(blood))
            {
                object synth_content = (reagent.data as DmList)?[BLOOD_DATA_SYNTH_CONTENT];
                float amount_consumed = Dm.num(await ((datum_reagents)target.reagents).remove_reagent(reagent.GetType(), leech_rate * (Dm.num(reagent.volume) / total_volume)));

                leech.consume_blood(amount_consumed, Dm.num(synth_content));
            }

            playsound(target, Dm.resource("sound/effects/wounds/splatter.ogg"), 80, TRUE, ignore_walls: FALSE);
        }

        StartCooldown();
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:210
    public virtual void leech_container_alert_synth_info(mob_living_basic_blood_worm leech = null, obj_item_reagent_containers target = null)
    {
        DmList blood = get_blood_in_container(target);

        float total_volume = 0;
        float synth_content = 0;

        foreach (datum_reagent reagent in Dm.each_cast<datum_reagent>(blood))
        {
            total_volume += Dm.num(reagent.volume);
            synth_content += Dm.num((reagent.data as DmList)?[BLOOD_DATA_SYNTH_CONTENT]) * Dm.num(reagent.volume);
        }

        synth_content /= total_volume;

        if (synth_content >= 1)
            target.balloon_alert(leech, I18n.T("fully synthetic"));
        else if (synth_content > 0)
            target.balloon_alert(leech, I18n.T("[]% synthetic", Dm.ceil(synth_content * 100)));
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:227
    public virtual bool leech_container_start_check(mob_living_basic_blood_worm leech = null, obj_item_reagent_containers target = null, object feedback = null)
    {
        if (Dm.num(length(get_blood_in_container(target))) == 0)
        {
            if (Dm.truthy(feedback))
                target.balloon_alert(leech, I18n.T("no blood!"));
            return false;
        }
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:234
    public virtual bool leech_container_active_check(mob_living_basic_blood_worm leech = null, obj_item_reagent_containers target = null)
    {
        if (Dm.num(length(get_blood_in_container(target))) == 0)
        {
            target.balloon_alert(leech, I18n.T("no more blood!"));
            return false;
        }
        return true;
    }

    /// <summary>Returns all of the blood reagents in the given container.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/leech_blood.dm:241
    public virtual DmList get_blood_in_container(obj_item_reagent_containers target = null)
    {
        DmList dot = Dm.list();

        if (Dm.num(((datum_reagents)target.reagents).total_volume) <= 0)
            return dot;

        foreach (datum_reagent reagent in Dm.each_cast<datum_reagent>(((datum_reagents)target.reagents).reagent_list))
        {
            if (Dm.num(reagent.volume) <= 0)
                continue;
            if (!compatible_container_reagent_types.Contains(reagent.GetType()))
                continue;

            Dm.append(dot, reagent);
        }
        return dot;
    }
}
