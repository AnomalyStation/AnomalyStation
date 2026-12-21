// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/cocoon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the worm's growth action. A worm that has drunk enough blood grows a cocoon, sits in it for thirty seconds and
// comes out one stage older (an adult instead splits into four hatchlings, three of them ghosts). The var block, the three sizes
// and the cocoon structures' stats are generated; here are the procs and the structures' examine text.

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_cocoon : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:19
    public override async DmTask<object> create_button(mob viewer = null)
    {
        atom_movable_screen_movable_action_button button = await base.create_button(viewer) as atom_movable_screen_movable_action_button;
        button.maptext_x = 1;
        return button;
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:24
    public override async DmTask update_button_status(atom_movable_screen_movable_action_button button = null, float? force = null)
    {
        await base.update_button_status(button, force);
        if (total_blood_required <= 0)
            return; // DM stops here on its division by zero (the adult needs no growth), leaving the cooldown text alone
        mob_living_basic_blood_worm worm = owner as mob_living_basic_blood_worm;
        string percentage_shown = Dm.text("[]", Dm.round(worm.get_consumed_blood() / total_blood_required * 100, 0.1f));
        button.maptext_x = (Dm.num(length(percentage_shown)) >= 3) ? 0 : 1;
        button.maptext = MAPTEXT_TINY_UNICODE(Dm.text("<span style='text-align: center'>[]%</span>", percentage_shown));
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:31
    public override async DmTask<object> Grant(mob granted_to = null, params object[] __extra)
    {
        object dot = await base.Grant(granted_to, __extra);
        if (owner == null)
            return dot;

        RegisterSignal(owner, COMSIG_MOB_STATCHANGE, nameof(on_worm_stat_changed), @override: TRUE);
        RegisterSignal(owner, COMSIG_BLOOD_WORM_CONSUMED_BLOOD, nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:39
    public override async DmTask Remove(mob removed_from = null)
    {
        if (!QDELETED(cocoon))
            await cancel();
        UnregisterSignal(owner, COMSIG_BLOOD_WORM_CONSUMED_BLOOD);
        await base.Remove(removed_from);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:45
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!(owner is mob_living_basic_blood_worm))
            return FALSE;
        if (!ispath(cocoon_type, typeof(obj_structure_blood_worm_cocoon)))
            return FALSE;
        if (!ispath(new_worm_type, typeof(mob_living_basic_blood_worm)))
            return FALSE;
        if (HAS_TRAIT(owner, TRAIT_SHAPESHIFTED))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T("not while shapeshifted!"));
            return FALSE;
        }
        if (!isturf(owner.loc))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T("get on the ground!"));
            return FALSE;
        }
        if (!check_consumed_blood(feedback))
            return FALSE;
        if (!QDELETED(cocoon))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:66
    public override async DmTask<object> Activate(atom target = null)
    {
        owner.visible_message(
            message: span_danger(I18n.T("\\The [] start[] growing a cocoon!", owner, owner.p_s())),
            self_message: span_notice(I18n.T("You start growing a cocoon.")),
            blind_message: span_hear(I18n.T("You start hearing fleshy knitting!")));

        if (!Dm.truthy(await do_after(owner, 5 * SECONDS, extra_checks: Dm.@new<datum_callback>(this, nameof(check_consumed_blood)))))
            return FALSE;

        owner.visible_message(
            message: span_danger(I18n.T("\\The [] enter[] a cocoon!", owner, owner.p_s())),
            self_message: span_green(I18n.T("You enter your freshly grown cocoon!")),
            blind_message: span_hear(I18n.T("You stop hearing fleshy knitting!")));

        cocoon = Dm.@new(cocoon_type, get_turf(owner)) as obj_structure_blood_worm_cocoon;

        playsound(cocoon, Dm.resource("sound/effects/blob/blobattack.ogg"), 60, TRUE, ignore_walls: FALSE);

        await owner.forceMove(cocoon);

        owner.add_traits(Dm.list(TRAIT_INCAPACITATED, TRAIT_IMMOBILIZED, TRAIT_MUTE, TRAIT_EMOTEMUTE), REF(this));

        RegisterSignal(owner, COMSIG_MOVABLE_MOVED, nameof(on_worm_moved));
        RegisterSignal(cocoon, COMSIG_QDELETING, nameof(on_cocoon_qdel));

        Waiting.Detach(handle_timer());

        return TRUE;
    }

    /// <summary>Override this if you want special timer behaviors like polling ghosts for hatchling candidates.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:98
    public virtual DmTask handle_timer()
    {
        timer_id = _addtimer(Dm.@new<datum_callback>(this, nameof(finalize)), cocoon_time, Dm.bitor(Dm.bitor(TIMER_UNIQUE, TIMER_STOPPABLE), TIMER_DELETE_ME), file: "code/modules/antagonists/blood_worm/actions/cocoon.dm", line: 99);
        return DmTask.CompletedTask;
    }

    /// <summary>Called upon successfully finishing the incubation process.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:102
    public virtual async DmTask finalize()
    {
        mob_living_basic_blood_worm new_worm = Dm.@new(new_worm_type, get_turf(cocoon)) as mob_living_basic_blood_worm;

        await transfer(owner as mob_living_basic_blood_worm, new_worm);

        foreach (mob_living unfortunate_observer in Dm.each<mob_living>(view(3, cocoon)))
        {
            if (Dm.truthy(new_worm.faction_check_atom(unfortunate_observer)))
                continue; // Don't harm our siblings.
            if (unfortunate_observer.stat == DEAD)
                continue; // Harms potential hosts.

            unfortunate_observer.visible_message(
                message: span_danger(I18n.T("\\The [] is splashed with a wave of corrosive blood!", unfortunate_observer)),
                self_message: span_userdanger(I18n.T("You're splashed with a wave of corrosive blood! YEOWCH!")),
                blind_message: span_hear(I18n.T("You hear sizzling!")));

            await unfortunate_observer.Knockdown(3 * SECONDS);
            await unfortunate_observer.adjust_fire_loss(rand(30, 50));

            float range = 4 - Dm.num(get_dist(cocoon, unfortunate_observer));
            await unfortunate_observer.throw_at(get_ranged_target_turf_direct(cocoon, unfortunate_observer, range) as atom, range, 2);
        }

        foreach (turf turf in Dm.each<turf>(view(3, cocoon)))
        {
            if (prob(100 - Dm.num(get_dist(cocoon, turf)) * 20))
                Dm.@new<obj_effect_decal_cleanable_blood>(turf);
        }

        playsound(cocoon, Dm.resource("sound/effects/splat.ogg"), 100, TRUE, ignore_walls: FALSE);

        await shared_unregister_cocoon();

        qdel(owner);
    }

    /// <summary>Transfers the owning blood worm from one worm mob to another.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:136
    public virtual async DmTask transfer(mob_living_basic_blood_worm old_worm = null, mob_living_basic_blood_worm new_worm = null)
    {
        if (old_worm.mind != null)
            await old_worm.mind.transfer_to(new_worm);

        new_worm.id_number = old_worm.id_number;
        new_worm.update_name();

        // Safety check: If someone gets turned into a blood worm, they need to keep their old mind name.
        if (Dm.eq(new_worm.mind.name, old_worm.real_name))
            new_worm.mind.name = new_worm.real_name;

        new_worm.consumed_normal_blood = old_worm.consumed_normal_blood;
        new_worm.consumed_synth_blood = old_worm.consumed_synth_blood;

        // tg keeps the actions in typepath-typed vars it overwrites with instances; here the instances are the *_act fields
        await copy_key(new_worm.spit_act, old_worm.spit_act);
        await copy_key(new_worm.leech_act, old_worm.leech_act);
        await copy_key(new_worm.invade_action, old_worm.invade_action);
        await copy_key(new_worm.cocoon_act, old_worm.cocoon_act);

        await copy_key(new_worm.transfuse_act, old_worm.transfuse_act);
        await copy_key(new_worm.eject_action, old_worm.eject_action);
        await copy_key(new_worm.revive_action, old_worm.revive_action);

        new_worm.cocoon_act?.StartCooldown();
    }

    /// <summary>tg's <c>new?.set_key(old?.full_key)</c>.</summary>
    private static async DmTask copy_key(datum_action new_action, datum_action old_action)
    {
        if (new_action != null)
            await new_action.set_key(old_action?.full_key);
    }

    /// <summary>Cancels the incubation process, destroying the cocoon early.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:161
    public virtual async DmTask cancel()
    {
        cocoon.visible_message(
            message: span_danger(I18n.T("\\The [] fall[] apart, expelling \\the [] within.", cocoon, cocoon.p_s(), owner)),
            blind_message: span_danger(I18n.T("You hear a splat!")),
            ignored_mobs: owner);

        if (!QDELETED(owner) && owner.stat != DEAD)
            to_chat(owner, span_userdanger(I18n.T("Your cocoon falls apart!")));

        playsound(cocoon, Dm.resource("sound/effects/splat.ogg"), 60, TRUE, ignore_walls: FALSE);

        // A little less punishing since you need a do_after to set it up again after anyway, and because this can occur due to adults canceling Reproduce for meta reasons outside of their control.
        StartCooldown(10 * SECONDS);

        await shared_unregister_cocoon();
    }

    /// <summary>Unregisters the cocoon. Used by both <see cref="cancel"/> and <see cref="finalize"/>.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:179
    public virtual async DmTask shared_unregister_cocoon()
    {
        UnregisterSignal(owner, COMSIG_MOVABLE_MOVED);
        UnregisterSignal(cocoon, COMSIG_QDELETING);

        owner.remove_traits(Dm.list(TRAIT_INCAPACITATED, TRAIT_IMMOBILIZED, TRAIT_MUTE, TRAIT_EMOTEMUTE), REF(this));

        if (!QDELETED(owner))
            await owner.forceMove(cocoon.drop_location() as atom);

        if (!QDELETED(cocoon))
            qdel(cocoon);

        cocoon = null;

        if (timer_id != null)
        {
            deltimer(timer_id);
            timer_id = null;
        }
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:197
    [SignalHandler]
    public virtual void on_worm_stat_changed(datum source = null, object new_stat = null, object old_stat = null)
    {
        if (cocoon != null && !Dm.eq(old_stat, DEAD) && Dm.eq(new_stat, DEAD)) // Alive -> Dead
            Waiting.NoSleep(cancel());
        update_status_on_signal(source, new_stat, old_stat);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:203
    [SignalHandler]
    public virtual void on_worm_moved(datum source = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        Waiting.NoSleep(cancel());
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:207
    [SignalHandler]
    public virtual void on_cocoon_qdel(datum source = null)
    {
        Waiting.NoSleep(cancel());
    }

    /// <summary>Checks if the blood worm has consumed enough blood to use this action.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:212
    public virtual bool check_consumed_blood(object feedback = null)
    {
        mob_living_basic_blood_worm worm = owner as mob_living_basic_blood_worm;
        float total_consumed_blood = worm.get_consumed_blood();

        if (total_consumed_blood < total_blood_required)
        {
            if (Dm.truthy(feedback))
                worm.balloon_alert(worm, I18n.T("only at []% of required growth!", Dm.floor(total_consumed_blood / total_blood_required * 100)));
            return false;
        }
        return true;
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:230
public partial class datum_action_cooldown_mob_cooldown_blood_worm_cocoon_hatchling : datum_action_cooldown_mob_cooldown_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:241
    public override async DmTask<object> Activate(atom target = null)
    {
        if (!Dm.eq(await tgui_alert(owner, I18n.T("Are you sure? After [] seconds, you will become a juvenile, gaining stat increases and the ability to spit corrosive blood, but losing the ability to ventcrawl.", cocoon_time / 10), "Mature", Dm.list("Yes", "No"), 30 * SECONDS), "Yes"))
            return null;
        if (!Dm.truthy(await IsAvailable(feedback: TRUE)))
            return null;

        return await base.Activate(target);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:249
    public override async DmTask transfer(mob_living_basic_blood_worm old_worm = null, mob_living_basic_blood_worm new_worm = null)
    {
        await base.transfer(old_worm, new_worm);

        log_blood_worm(Dm.text("[] finished maturing into a juvenile blood worm", key_name(new_worm)));
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:263
public partial class obj_structure_blood_worm_cocoon_hatchling : obj_structure_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:263
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_warning(I18n.T("It can be broken to prevent the blood worm from maturing.")));
        return dot;
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:266
public partial class datum_action_cooldown_mob_cooldown_blood_worm_cocoon_juvenile : datum_action_cooldown_mob_cooldown_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:277
    public override async DmTask<object> Activate(atom target = null)
    {
        if (!Dm.eq(await tgui_alert(owner, I18n.T("Are you sure? After [] seconds, you will become an adult, gaining stat increases and the ability to spit bursts of corrosive blood by right-clicking with Spit Blood while outside of a host.", cocoon_time / 10), "Mature", Dm.list("Yes", "No"), 30 * SECONDS), "Yes"))
            return null;
        if (!Dm.truthy(await IsAvailable(feedback: TRUE)))
            return null;

        return await base.Activate(target);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:285
    public override async DmTask transfer(mob_living_basic_blood_worm old_worm = null, mob_living_basic_blood_worm new_worm = null)
    {
        await base.transfer(old_worm, new_worm);

        log_blood_worm(Dm.text("[] finished maturing into an adult blood worm", key_name(new_worm)));
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:299
public partial class obj_structure_blood_worm_cocoon_juvenile : obj_structure_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:299
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_warning(I18n.T("It can be broken to prevent the blood worm from maturing, but it looks rather tough.")));
        return dot;
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:302
public partial class datum_action_cooldown_mob_cooldown_blood_worm_cocoon_adult : datum_action_cooldown_mob_cooldown_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:317
    public override async DmTask<object> Grant(mob granted_to = null, params object[] __extra)
    {
        object dot = await base.Grant(granted_to, __extra);
        if (owner == null)
            return dot;

        RegisterSignal(SSdcs, COMSIG_GLOB_MOB_LOGGED_IN, nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:324
    public override async DmTask Remove(mob removed_from = null)
    {
        UnregisterSignal(SSdcs, COMSIG_GLOB_MOB_LOGGED_IN);

        await base.Remove(removed_from);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:329
    public override async DmTask<object> Activate(atom target = null)
    {
        if (!Dm.eq(await tgui_alert(owner, I18n.T("Are you sure? After [] seconds, you will create [] new hatchlings, including yourself.", cocoon_time / 10, num_hatchlings + 1), "Reproduce", Dm.list("Yes", "No"), 30 * SECONDS), "Yes"))
            return null;
        if (!Dm.truthy(await IsAvailable(feedback: TRUE)))
            return null;

        return await base.Activate(target);
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:337
    public override async DmTask handle_timer()
    {
        cocoon.balloon_alert(owner, I18n.T("polling ghosts"));

        object polled = await SSpolling.poll_ghost_candidates(
            question: I18n.T("Would you like to become a newly hatched blood worm? (x[])", num_hatchlings),
            role: ROLE_BLOOD_WORM_INFESTATION,
            check_jobban: ROLE_BLOOD_WORM,
            poll_time: cocoon_time,
            ignore_category: POLL_IGNORE_BLOOD_WORM,
            alert_pic: cocoon_type, // The hatchling icon is too small, and a well-cropped juvenile icon is already used for the main spawn event.
            jump_target: cocoon,
            role_name_text: I18n.T("blood worm"),
            amount_to_pick: num_hatchlings);

        // poll_ghost_candidates returns a single mob instead of a list when exactly 1 candidate signs up, even with amount_to_pick > 1.
        candidates = polled as DmList;
        if (candidates == null && polled != null)
            candidates = Dm.list(polled);

        float num_candidates = Dm.num(length(candidates));

        if (QDELETED(cocoon))
        {
            send_apology_to_candidates(); // If this is reached, then cancel, which normally handles apologizing to the candidates, has already been called before the poll was finished.
            return;
        }
        if (num_candidates <= 0)
        {
            await cancel();
            owner.balloon_alert(owner, I18n.T("no candidates!")); // We can't host this balloon alert on a deleted cocoon.
            return;
        }
        if (num_candidates < num_hatchlings && !Dm.eq(await tgui_alert(owner, I18n.T("There are only []/[] candidates for hatchlings, want to proceed anyway?", num_candidates, num_hatchlings), "Ghost Shortage", Dm.list("Yes", "No"), 10 * SECONDS), "Yes"))
        {
            await cancel();
            return;
        }

        await finalize(); // The poll is the timer.
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:371
    public override async DmTask finalize()
    {
        foreach (mob candidate in Dm.each_cast<mob>(candidates))
        {
            if (candidate == null || candidate.key == null || candidate.client == null)
                continue;

            // The crew now has 3 new problems to deal with.
            mob_living_basic_blood_worm_hatchling new_hatchling = Dm.@new<mob_living_basic_blood_worm_hatchling>(cocoon.drop_location());
            datum_mind fresh_mind = Dm.@new<datum_mind>(candidate.key);

            await fresh_mind.transfer_to(new_hatchling, force_key_move: TRUE);
            await fresh_mind.add_antag_datum(typeof(datum_antagonist_blood_worm_infestation));
        }

        await base.finalize();
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:385
    public override async DmTask transfer(mob_living_basic_blood_worm old_worm = null, mob_living_basic_blood_worm new_worm = null)
    {
        await base.transfer(old_worm, new_worm);

        new_worm.reset_consumed_blood();

        new_worm.SEND_SIGNAL(COMSIG_BLOOD_WORM_REPRODUCED, Dm.list(new_worm));

        log_blood_worm(Dm.text("[] finished reproducing, resetting their growth back into a hatchling blood worm", key_name(new_worm)));
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:394
    public override async DmTask cancel()
    {
        send_apology_to_candidates();

        await base.cancel();
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:399
    public override async DmTask shared_unregister_cocoon()
    {
        candidates = null;

        await base.shared_unregister_cocoon();
    }

    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:404
    public virtual void send_apology_to_candidates()
    {
        foreach (mob candidate in Dm.each_cast<mob>(candidates))
        {
            if (candidate == null || candidate.key == null || candidate.client == null)
                continue;

            // Sucks, but that's just how it is sometimes.
            to_chat(candidate, span_warning(I18n.T("The blood worm cocoon you rolled a hatchling spot for was canceled. Sorry.")));
        }
    }
}

// tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:421
public partial class obj_structure_blood_worm_cocoon_adult : obj_structure_blood_worm_cocoon
{
    // tg: code/modules/antagonists/blood_worm/actions/cocoon.dm:421
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_warning(I18n.T("It can be broken to prevent the blood worm from reproducing, but it looks extremely tough.")));
        return dot;
    }
}
