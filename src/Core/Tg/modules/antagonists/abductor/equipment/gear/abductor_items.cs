// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/gear/abductor_items.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The abductors' gear: the alien firing pin (only a mind with the abductors' knowledge fires its gun), the shrink ray, the hard-light
// energy cuffs (the voidwalker's void cuffs are their subtype), the gizmo, the silencer, the mental interface device, the advanced
// baton with its four modes, the headset, the machine beacon, the agent headgear and the alien omnitool. The guide paper and the
// posters are not translated. The var blocks are generated.

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:236
public partial class obj_item_firing_pin_abductor : obj_item_firing_pin
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:242
    public override async DmTask<object> pin_auth(mob_living user = null)
    {
        await DmTask.CompletedTask;
        return HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_KNOWLEDGE) ? TRUE : FALSE;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:255
public partial class obj_item_gun_energy_recharge_shrink_ray : obj_item_gun_energy_recharge
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:269
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        await base.suicide_act(user);
        user.visible_message(span_suicide(I18n.T("[] points [] at [] head, it looks like [] going to commit suicide!", user, this, user.p_their(), user.p_theyre())));
        // we want an animation, so lets manually handle suicide.
        _addtimer(Dm.@new<datum_callback>(this, nameof(shrink_death), user), 0, file: "code/modules/antagonists/abductor/equipment/gear/abductor_items.dm", line: 273);
        return MANUAL_SUICIDE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:276
    public virtual async DmTask shrink_death(mob_living user = null)
    {
        matrix shrink = (user.transform as matrix ?? Dm.matrix()).Scale(0.1f, 0.1f);
        Dm.animate(user, 30 * SECONDS, Dm.named("transform", shrink));
        // Have to wait until the animate is done
        await Dm.sleep(30 * SECONDS);
        await user.gib(DROP_ALL_REMAINS);
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:491
public partial class obj_item_restraints_handcuffs_energy : obj_item_restraints_handcuffs
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:498
    [SignalHandler]
    public override void on_uncuffed(datum source = null, mob_living wearer = null)
    {
        base.on_uncuffed(source, wearer);
        wearer.visible_message(span_danger(I18n.T("[]'s [] breaks in a discharge of energy!", wearer, name)), span_userdanger(I18n.T("[]'s [] breaks in a discharge of energy!", wearer, name)));
        do_sparks(4, FALSE, wearer.loc);
        qdel(this);
    }
}

public partial class obj_item
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:8
    public virtual bool AbductorCheck(mob user = null)
    {
        if (HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_TRAINING))
            return true;

        balloon_alert(user, I18n.T("no idea how this works!"));
        return false;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:1
public partial class obj_item_abductor : obj_item
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:15
    public virtual bool ScientistCheck(mob user = null)
    {
        bool training = HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_TRAINING);
        bool sci_training = HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_SCIENTIST_TRAINING);

        if (training && !sci_training)
        {
            to_chat(user, span_warning(I18n.T("You're not trained to use this!")));
            return false;
        }
        if (!training && !sci_training)
        {
            to_chat(user, span_warning(I18n.T("You can't figure how this works!")));
            return false;
        }
        return true;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:28
public partial class obj_item_abductor_gizmo : obj_item_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:37
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!ScientistCheck(user))
            return null;
        if (console == null)
        {
            to_chat(user, span_warning(I18n.T("The device is not linked to console!")));
            return null;
        }

        if (Dm.num(mode) == GIZMO_SCAN)
        {
            mode = GIZMO_MARK;
            icon_state = "gizmo_mark";
        }
        else
        {
            mode = GIZMO_SCAN;
            icon_state = "gizmo_scan";
        }
        to_chat(user, span_notice(I18n.T("You switch the device to [] MODE", Dm.num(mode) == GIZMO_SCAN ? "SCAN" : "MARK")));
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:52
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!ScientistCheck(user))
            return ITEM_INTERACT_SKIP_TO_ATTACK; // So you slap them with it
        if (console == null)
        {
            to_chat(user, span_warning(I18n.T("The device is not linked to console!")));
            return ITEM_INTERACT_BLOCKING;
        }

        switch (Dm.num(mode))
        {
            case GIZMO_SCAN:
                await scan(interacting_with, user);
                break;
            case GIZMO_MARK:
                await mark(interacting_with, user);
                break;
        }

        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:68
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!ismob(interacting_with))
            return NONE;
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:73
    public virtual async DmTask scan(atom target = null, mob_living user = null)
    {
        if (ishuman(target))
        {
            await console.AddSnapshot(target as mob_living_carbon_human);
            to_chat(user, span_notice(I18n.T("You scan [] and add [] to the database.", target, target.p_them())));
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:79
    public virtual async DmTask mark(atom target = null, mob_living user = null)
    {
        var marked = marked_target_weakref?.resolve() as mob_living;
        if (marked == target)
        {
            to_chat(user, span_warning(I18n.T("This specimen is already marked!")));
            return;
        }
        if (HAS_TRAIT(target, TRAIT_ABDUCTOR_QUICK_SCAN))
        {
            marked_target_weakref = WEAKREF(target) as datum_weakref;
            to_chat(user, span_notice(I18n.T("You mark [] for future retrieval.", target)));
        }
        else
            await prepare(target, user);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:89
    public virtual async DmTask prepare(atom target = null, mob_living user = null)
    {
        if (Dm.num(get_dist(target, user)) > 1)
        {
            to_chat(user, span_warning(I18n.T("You need to be next to the specimen to prepare it for transport!")));
            return;
        }
        to_chat(user, span_notice(I18n.T("You begin preparing [] for transport...", target)));
        if (Dm.truthy(await do_after(user, 10 * SECONDS, target: target)))
        {
            marked_target_weakref = WEAKREF(target) as datum_weakref;
            to_chat(user, span_notice(I18n.T("You finish preparing [] for transport.", target)));
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:98
    public override object Destroy(float? force = null)
    {
        if (console != null)
        {
            console.gizmo = null;
            console = null;
        }
        return base.Destroy(force);
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:105
public partial class obj_item_abductor_silencer : obj_item_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:111
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!AbductorCheck(user))
            return ITEM_INTERACT_SKIP_TO_ATTACK; // So you slap them with it

        await radio_off(interacting_with, user);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:118
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!ismob(interacting_with))
            return NONE;
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:123
    public virtual async DmTask radio_off(atom target = null, mob_living user = null)
    {
        if (!Dm.@in(user, viewers(7, target)))
            return;

        var targloc = get_turf(target);

        foreach (mob_living_carbon_human human_target in Dm.each<mob_living_carbon_human>(view(2, targloc)))
        {
            if (human_target == user)
                continue;
            to_chat(user, span_notice(I18n.T("You silence []'s radio devices.", human_target)));
            await radio_off_mob(human_target);
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:135
    public virtual async DmTask radio_off_mob(mob_living_carbon_human target = null)
    {
        DmList all_items = target.get_all_contents() as DmList;

        foreach (obj_item_radio radio in Dm.each<obj_item_radio>(all_items))
        {
            radio.set_listening(FALSE);
            if (radio is not obj_item_radio_headset)
                radio.set_broadcasting(FALSE); //goddamned headset hacks
        }
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:143
public partial class obj_item_abductor_mind_device : obj_item_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:153
    [DmParams("user")]
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!ScientistCheck(user))
            return null;

        if (Dm.eq(mode, MIND_DEVICE_MESSAGE))
        {
            mode = MIND_DEVICE_CONTROL;
            icon_state = "mind_device_control";
        }
        else
        {
            mode = MIND_DEVICE_MESSAGE;
            icon_state = "mind_device_message";
        }
        to_chat(user, span_notice(I18n.T("You switch the device to [] MODE", Dm.eq(mode, MIND_DEVICE_MESSAGE) ? "TRANSMISSION" : "COMMAND")));
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:166
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!ismob(interacting_with))
            return NONE;
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:171
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!ScientistCheck(user))
            return ITEM_INTERACT_BLOCKING;

        if (Dm.eq(mode, MIND_DEVICE_CONTROL))
            await mind_control(interacting_with, user);
        else if (Dm.eq(mode, MIND_DEVICE_MESSAGE))
            await mind_message(interacting_with, user);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:182
    public virtual async DmTask mind_control(atom target = null, mob_living user = null)
    {
        if (iscarbon(target))
        {
            var carbon_target = target as mob_living_carbon;
            var target_gland = carbon_target.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ_heart_gland;
            if (target_gland == null)
            {
                to_chat(user, span_warning(I18n.T("Your target does not have an experimental gland!")));
                return;
            }
            if (!Dm.truthy(target_gland.mind_control_uses))
            {
                to_chat(user, span_warning(I18n.T("Your target's gland is spent!")));
                return;
            }
            if (Dm.truthy(target_gland.active_mind_control))
            {
                to_chat(user, span_warning(I18n.T("Your target is already under a mind-controlling influence!")));
                return;
            }

            var command = await tgui_input_text(
                user,
                I18n.T("Enter the command for your target to follow. Uses Left: [], Duration: []", target_gland.mind_control_uses, DisplayTimeText(target_gland.mind_control_duration)),
                I18n.T("Enter command"),
                max_length: MAX_MESSAGE_LEN);

            if (!Dm.truthy(command))
                return;

            if (QDELETED(user) || user.get_active_held_item() != this || loc != user)
                return;

            if (QDELETED(target_gland))
                return;

            if (Dm.truthy(carbon_target.can_block_magic(MAGIC_RESISTANCE_MIND, charge_cost: 0)))
            {
                user.balloon_alert(user, I18n.T("foiled!"));
                to_chat(user, span_warning(I18n.T("Your target seems to have some sort of mental blockage, preventing the message from being sent! It seems you've been foiled.")));
                return;
            }

            await target_gland.mind_control(command, user);
            to_chat(user, span_notice(I18n.T("You send the command to your target.")));
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:217
    public virtual async DmTask mind_message(atom target = null, mob_living user = null)
    {
        if (isliving(target))
        {
            var living_target = target as mob_living;
            if (Dm.eq(living_target.stat, DEAD))
            {
                to_chat(user, span_warning(I18n.T("Your target is dead!")));
                return;
            }
            var message = await tgui_input_text(user, I18n.T("Message to send to your target's brain"), I18n.T("Enter message"), max_length: MAX_MESSAGE_LEN);
            if (!Dm.truthy(message))
                return;
            if (QDELETED(living_target) || Dm.eq(living_target.stat, DEAD))
                return;

            living_target.balloon_alert(living_target, I18n.T("you hear a voice"));
            to_chat(living_target, span_hear(I18n.T("You hear a voice in your head saying: []", span_abductor(Dm.text("[]", message)))));
            to_chat(user, span_notice(I18n.T("You send the message to your target.")));
            log_directed_talk(user, living_target, message, LOG_SAY, "abductor whisper");
        }
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:322
public partial class obj_item_melee_baton_abductor : obj_item_melee_baton
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:349
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_update_icon_updates_onmob)));
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:353
    public virtual void toggle(mob_living user = null)
    {
        user ??= usr as mob_living;
        if (!AbductorCheck(user))
            return;
        mode = (mode + 1) % BATON_MODES;
        string txt = null;
        if (Dm.eq(mode, BATON_STUN))
            txt = "stunning";
        else if (Dm.eq(mode, BATON_SLEEP))
            txt = "sleep inducement";
        else if (Dm.eq(mode, BATON_CUFF))
            txt = "restraining";
        else if (Dm.eq(mode, BATON_PROBE))
            txt = "probing";

        bool is_stun_mode = Dm.eq(mode, BATON_STUN);
        bool is_stun_or_sleep = is_stun_mode || Dm.eq(mode, BATON_SLEEP);

        affect_cyborg = is_stun_mode ? TRUE : FALSE;
        log_stun_attack = is_stun_mode ? TRUE : FALSE; // other modes have their own log entries.
        on_stun_sound = is_stun_or_sleep ? Dm.resource("sound/items/weapons/egloves.ogg") : null;

        to_chat(usr, span_notice(I18n.T("You switch the baton to [] mode.", txt)));
        update_appearance();
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:378
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        string state = Dm.eq(mode, BATON_SLEEP) ? "wonderprodSleep" : Dm.eq(mode, BATON_CUFF) ? "wonderprodCuff" : Dm.eq(mode, BATON_PROBE) ? "wonderprodProbe" : "wonderprodStun";
        icon_state = state;
        inhand_icon_state = state;
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:396
    public override object try_stun(mob_living target = null, mob_living user = null, object harmbatonning = null)
    {
        return AbductorCheck(user) && Dm.truthy(base.try_stun(target, user, harmbatonning)) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:399
    public override async DmTask<object> baton_effect(mob_living target = null, mob_living user = null, object stun_override = null, object clumsy = null, params object[] __extra)
    {
        if (Dm.eq(mode, BATON_STUN))
        {
            target.visible_message(span_danger(I18n.T("[] stuns [] with []!", user, target, this)),
                span_userdanger(I18n.T("[] stuns you with []!", user, this)), visible_message_flags: ALWAYS_SHOW_SELF_MESSAGE);
            await target.set_jitter_if_lower(40 * SECONDS);
            await target.set_confusion_if_lower(10 * SECONDS);
            await target.set_stutter_if_lower(16 * SECONDS);
            if (Dm.truthy(target._listen_lookup?[COMSIG_LIVING_MINOR_SHOCK]))
                target._SendSignal(COMSIG_LIVING_MINOR_SHOCK, Dm.list(target));
            await target.Paralyze(knockdown_time * (HAS_TRAIT(target, TRAIT_BATON_RESISTANCE) ? 0.1f : 1));
        }
        else if (Dm.eq(mode, BATON_SLEEP))
            await SleepAttack(target, user);
        else if (Dm.eq(mode, BATON_CUFF))
            await CuffAttack(target, user);
        else if (Dm.eq(mode, BATON_PROBE))
            ProbeAttack(target, user);
        return TRUE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:418
    public override object get_stun_description(mob_living target = null, mob_living user = null)
    {
        return null; // chat messages are handled in their own procs.
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:421
    public override object get_cyborg_stun_description(mob_living target = null, mob_living user = null)
    {
        return null; // same as above.
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:424
    [DmParams("user")]
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        toggle(user as mob_living);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:428
    public virtual async DmTask SleepAttack(mob_living target = null, mob_living user = null)
    {
        playsound(this, on_stun_sound, 50, TRUE, -1);
        if (Dm.truthy(INCAPACITATED_IGNORING(target, INCAPABLE_RESTRAINTS | INCAPABLE_GRAB)))
        {
            if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_MIND)))
            {
                to_chat(user, span_warning(I18n.T("The specimen has some kind of mental protection that is interfering with the sleep inducement! It seems you've been foiled.")));
                target.visible_message(span_danger(I18n.T("[] tried to induced sleep in [] with [], but is unsuccessful!", user, target, this)),
                    span_userdanger(I18n.T("You feel a strange wave of heavy drowsiness wash over you!")));
                await target.adjust_drowsiness(4 * SECONDS);
                return;
            }
            target.visible_message(span_danger(I18n.T("[] induces sleep in [] with []!", user, target, this)),
                span_userdanger(I18n.T("You suddenly feel very drowsy!")));
            await target.Sleeping(sleep_time);
            log_combat(user, target, "put to sleep");
        }
        else
        {
            if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_MIND, charge_cost: 0)))
            {
                to_chat(user, span_warning(I18n.T("The specimen has some kind of mental protection that is completely blocking our sleep inducement methods! It seems you've been foiled.")));
                target.visible_message(span_danger(I18n.T("[] tried to induce sleep in [] with [], but is unsuccessful!", user, target, this)),
                    span_userdanger(I18n.T("Any sense of drowsiness is quickly diminished!")));
                return;
            }
            await target.adjust_drowsiness(2 * SECONDS);
            to_chat(user, span_warning(I18n.T("Sleep inducement works fully only on stunned specimens! ")));
            target.visible_message(span_danger(I18n.T("[] tried to induce sleep in [] with []!", user, target, this)),
                span_userdanger(I18n.T("You suddenly feel drowsy!")));
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:453
    public virtual async DmTask CuffAttack(mob_living victim = null, mob_living user = null)
    {
        if (!iscarbon(victim))
            return;
        var carbon_victim = victim as mob_living_carbon;
        if (carbon_victim.handcuffed == null)
        {
            if (Dm.truthy(carbon_victim.canBeHandcuffed()))
            {
                playsound(this, "sound/items/weapons/cablecuff.ogg", 30, TRUE, -2);
                carbon_victim.visible_message(span_danger(I18n.T("[] begins restraining [] with []!", user, carbon_victim, this)),
                    span_userdanger(I18n.T("[] begins shaping an energy field around your hands!", user)));
                if (Dm.truthy(await do_after(user, time_to_cuff, carbon_victim)) && Dm.truthy(carbon_victim.canBeHandcuffed()))
                {
                    if (carbon_victim.handcuffed == null)
                    {
                        await carbon_victim.set_handcuffed(await Dm.new_async<obj_item_restraints_handcuffs_energy>(carbon_victim));
                        to_chat(user, span_notice(I18n.T("You restrain [].", carbon_victim)));
                        log_combat(user, carbon_victim, "handcuffed");
                    }
                }
                else
                    to_chat(user, span_warning(I18n.T("You fail to restrain [].", carbon_victim)));
            }
            else
                to_chat(user, span_warning(I18n.T("[] doesn't have two hands...", carbon_victim)));
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:474
    public virtual void ProbeAttack(mob_living victim = null, mob_living user = null)
    {
        victim.visible_message(span_danger(I18n.T("[] probes [] with []!", user, victim, this)),
            span_userdanger(I18n.T("[] probes you!", user)));

        string species = span_warning(I18n.T("Unknown species"));
        string helptext = span_warning(I18n.T("Species unsuitable for experiments."));

        if (ishuman(victim))
        {
            var human_victim = victim as mob_living_carbon_human;
            species = span_notice(Dm.text("[]", (human_victim.dna.species as datum_species).name));
            if (IS_CHANGELING(human_victim) != null)
                species = span_warning(I18n.T("Changeling lifeform"));
            obj_item_organ_heart_gland temp = null;
            foreach (obj_item_organ_heart_gland gland in Dm.each<obj_item_organ_heart_gland>(human_victim.organs))
            {
                temp = gland;
                break;
            }
            if (temp != null)
                helptext = span_warning(I18n.T("Experimental gland detected!"));
            else if (human_victim.get_organ_slot(ORGAN_SLOT_HEART) != null)
                helptext = span_notice(I18n.T("Subject suitable for experiments."));
            else
                helptext = span_warning(I18n.T("Subject unsuitable for experiments."));
        }

        to_chat(user, Dm.text("[][]", span_notice(I18n.T("Probing result:")), species));
        to_chat(user, Dm.text("[]", helptext));
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:507
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (AbductorCheck(user))
        {
            if (Dm.eq(mode, BATON_STUN))
                Dm.append(ref dot, span_warning(I18n.T("The baton is in stun mode.")));
            else if (Dm.eq(mode, BATON_SLEEP))
                Dm.append(ref dot, span_warning(I18n.T("The baton is in sleep inducement mode.")));
            else if (Dm.eq(mode, BATON_CUFF))
                Dm.append(ref dot, span_warning(I18n.T("The baton is in restraining mode.")));
            else if (Dm.eq(mode, BATON_PROBE))
                Dm.append(ref dot, span_warning(I18n.T("The baton is in probing mode.")));
        }
        return dot;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:522
public partial class obj_item_radio_headset_abductor : obj_item_radio_headset
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:529
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_wearertargeting_earprotection)));
        make_syndie();
        return dot;
    }

    // Stops humans from disassembling abductor headsets.
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:535
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null)
    {
        return ITEM_INTERACT_SUCCESS;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:538
public partial class obj_item_abductor_machine_beacon : obj_item
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:543
    [DmParams("user")]
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        user.visible_message(span_notice(I18n.T("[] places down [] and activates it.", user, this)), span_notice(I18n.T("You place down [] and activate it.", this)));
        await user.dropItemToGround(this);
        playsound(this, "sound/machines/terminal/terminal_alert.ogg", 50);
        _addtimer(Dm.@new<datum_callback>(this, nameof(try_spawn_machine)), 3 * SECONDS, file: "code/modules/antagonists/abductor/equipment/gear/abductor_items.dm", line: 547);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:550
    public virtual async DmTask try_spawn_machine()
    {
        bool viable = false;
        if (isfloorturf(loc))
        {
            var T = loc as turf;
            viable = true;
            foreach (obj thing in Dm.each<obj>(T.contents))
            {
                if (Dm.truthy(thing.density) || ismachinery(thing) || isstructure(thing))
                    viable = false;
            }
        }
        if (viable)
        {
            playsound(this, "sound/effects/phasein.ogg", 50, TRUE);
            var new_machine = await Dm.new_async(spawned_machine, loc);
            visible_message(span_notice(I18n.T("[] warps on top of the beacon!", new_machine as atom)));
            qdel(this);
        }
        else
            playsound(this, "sound/machines/buzz/buzz-two.ogg", 50);
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:622
public partial class obj_item_clothing_head_helmet_abductor : obj_item_clothing_head_helmet
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:630
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.truthy(Dm.bitand(slot_flags, slot)))
            RegisterSignal(user, COMSIG_LIVING_CAN_TRACK, nameof(can_track));
        else
            UnregisterSignal(user, COMSIG_LIVING_CAN_TRACK);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:636
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        UnregisterSignal(user, COMSIG_LIVING_CAN_TRACK);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:640
    [SignalHandler]
    public virtual object can_track(datum source = null, mob user = null)
    {
        return COMPONENT_CANT_TRACK;
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:651
public partial class obj_item_abductor_alien_omnitool : obj_item_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:665
    public override object get_all_tool_behaviours()
    {
        return Dm.list(TOOL_BLOODFILTER, TOOL_BONESET, TOOL_CAUTERY, TOOL_CROWBAR, TOOL_DRILL, TOOL_HEMOSTAT, TOOL_MULTITOOL, TOOL_RETRACTOR,
            TOOL_SAW, TOOL_SCALPEL, TOOL_SCREWDRIVER, TOOL_WELDER, TOOL_WIRECUTTER, TOOL_WRENCH);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:682
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        set_toolset(); //This populates the tool list, and sets it to the hacking configuration.
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:686
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, I18n.T(" The mode is: []", tool_behaviour));
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:690
    [DmParams("user")]
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (user == null)
            return null;

        object tool_result = await show_radial_menu(user, this, tool_list, custom_check: Dm.@new<datum_callback>(this, nameof(check_menu), user), require_near: TRUE, tooltips: TRUE);
        if (!Dm.truthy(await check_menu(user)))
            return null;
        switch (tool_result as string)
        {
            case "Retractor": tool_behaviour = TOOL_RETRACTOR; break;
            case "Hemostat": tool_behaviour = TOOL_HEMOSTAT; break;
            case "Cautery": tool_behaviour = TOOL_CAUTERY; break;
            case "Drill": tool_behaviour = TOOL_DRILL; break;
            case "Scalpel": tool_behaviour = TOOL_SCALPEL; break;
            case "Saw": tool_behaviour = TOOL_SAW; break;
            case "Bonesetter": tool_behaviour = TOOL_BONESET; break;
            case "Blood Filter": tool_behaviour = TOOL_BLOODFILTER; break;
            case "Crowbar": tool_behaviour = TOOL_CROWBAR; break;
            case "Multitool": tool_behaviour = TOOL_MULTITOOL; break;
            case "Screwdriver": tool_behaviour = TOOL_SCREWDRIVER; break;
            case "Wirecutters": tool_behaviour = TOOL_WIRECUTTER; break;
            case "Wrench": tool_behaviour = TOOL_WRENCH; break;
            case "Welding Tool": tool_behaviour = TOOL_WELDER; break;
        }

        playsound(loc, "sound/machines/click.ogg", 50, TRUE);
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:722
    public override async DmTask<object> attack_self_secondary(mob user = null, object modifiers = null)
    {
        if (user == null)
            return null;

        set_toolset(user);
        playsound(loc, "sound/machines/click.ogg", 50, TRUE);
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:730
    public virtual async DmTask<object> check_menu(mob user = null)
    {
        if (!(user is mob))
            return FALSE;
        if (Dm.truthy(user.incapacitated) || !Dm.truthy(await user.Adjacent(this)))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:737
    public virtual void set_toolset(mob user = null)
    {
        var abductor_dmi = Dm.resource("icons/obj/antags/abductor.dmi");
        var surgery_dmi = Dm.resource("icons/obj/medical/surgery_tools.dmi");
        if (Dm.eq(active_toolset, TOOLSET_MEDICAL))
        {
            tool_list = Dm.list(
                Dm.kv("Crowbar", image(icon: abductor_dmi, icon_state: "crowbar")),
                Dm.kv("Multitool", image(icon: abductor_dmi, icon_state: "multitool")),
                Dm.kv("Screwdriver", image(icon: abductor_dmi, icon_state: "screwdriver_a")),
                Dm.kv("Wirecutters", image(icon: abductor_dmi, icon_state: "cutters")),
                Dm.kv("Wrench", image(icon: abductor_dmi, icon_state: "wrench")),
                Dm.kv("Welding Tool", image(icon: abductor_dmi, icon_state: "welder")));
            active_toolset = TOOLSET_HACKING;
            if (user != null)
                balloon_alert(user, I18n.T("hacking toolset selected"));
        }
        else
        {
            tool_list = Dm.list(
                Dm.kv("Retractor", image(icon: abductor_dmi, icon_state: "retractor")),
                Dm.kv("Hemostat", image(icon: abductor_dmi, icon_state: "hemostat")),
                Dm.kv("Cautery", image(icon: abductor_dmi, icon_state: "cautery")),
                Dm.kv("Drill", image(icon: abductor_dmi, icon_state: "drill")),
                Dm.kv("Scalpel", image(icon: abductor_dmi, icon_state: "scalpel")),
                Dm.kv("Saw", image(icon: abductor_dmi, icon_state: "saw")),
                Dm.kv("Bonesetter", image(icon: surgery_dmi, icon_state: "bonesetter")),
                Dm.kv("Blood Filter", image(icon: surgery_dmi, icon_state: "bloodfilter")));
            active_toolset = TOOLSET_MEDICAL;
            if (user != null)
                balloon_alert(user, I18n.T("medical toolset selected"));
        }
    }
}

// The abductors' guide: a click on it with alt does not fold it into a paper plane.

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:284
public partial class obj_item_paper_guides_antag_abductor : obj_item_paper_guides_antag
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_items.dm:318
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        return CLICK_ACTION_BLOCKING; //otherwise it would fold into a paperplane.
    }
}
