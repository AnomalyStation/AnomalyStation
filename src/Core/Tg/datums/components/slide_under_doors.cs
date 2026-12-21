// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/slide_under_doors.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a basic mob right-clicks a door to slide under it, stays under it as long as it likes, and is pushed out when the
// door opens. The var block is generated.

// A component for basic mobs that makes them able to slide under doors by right-clicking on them.
// tg: code/datums/components/slide_under_doors.dm:6
public partial class datum_component_slide_under_doors : datum_component
{
    // tg: code/datums/components/slide_under_doors.dm:19
    [DmParams("slide_in_delay", "slide_out_delay")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        object slide_in_delay = Dm.arg(__extra, 0) ?? 5 * SECONDS;
        object slide_out_delay = Dm.arg(__extra, 1) ?? 1 * SECONDS;
        object dot = await base.Initialize(__extra);
        if (!isbasicmob(parent))
            return COMPONENT_INCOMPATIBLE;

        this.slide_in_delay = Dm.num(slide_in_delay);
        this.slide_out_delay = Dm.num(slide_out_delay);
        return dot;
    }

    // tg: code/datums/components/slide_under_doors.dm:26
    public override async DmTask RegisterWithParent()
    {
        await base.RegisterWithParent();
        RegisterSignal(parent, COMSIG_MOB_CLIENT_LOGIN, nameof(on_user_login));
        RegisterSignal(parent, COMSIG_LIVING_UNARMED_ATTACK, nameof(on_user_unarmed_attack));

        notify_user();
    }

    // tg: code/datums/components/slide_under_doors.dm:32
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await base.UnregisterFromParent(__extra);
        UnregisterSignal(parent, Dm.list(COMSIG_MOB_CLIENT_LOGIN, COMSIG_LIVING_UNARMED_ATTACK));

        if (!QDELETED(current_user) && !QDELETED(current_door))
            await slide_out_from_under_door();
        else if (current_user != null || current_door != null)
            unregister_user_and_door();
    }

    // tg: code/datums/components/slide_under_doors.dm:40
    [SignalHandler]
    public virtual void on_user_login(mob_living user = null, object user_client = null)
    {
        notify_user();
    }

    // tg: code/datums/components/slide_under_doors.dm:44
    public virtual void notify_user()
    {
        to_chat(parent, span_notice(I18n.T("You can slide under doors! <b>Right-click on a door to slide under it.</b>")));
    }

    // tg: code/datums/components/slide_under_doors.dm:47
    [SignalHandler]
    public virtual object on_user_unarmed_attack(mob_living user = null, atom target = null, object is_adjacent = null, DmList modifiers = null)
    {
        if (!Dm.truthy(modifiers?[RIGHT_CLICK]))
            return null;
        if (!(target is obj_machinery_door))
            return null;

        Waiting.Detach(try_slide_under_door(user, target as obj_machinery_door)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/datums/components/slide_under_doors.dm:56
    public virtual async DmTask try_slide_under_door(mob_living user = null, obj_machinery_door door = null)
    {
        if (!Dm.truthy(await can_slide_under_door(user, door)))
            return;

        user.visible_message(
            message: span_danger(I18n.T("\\The [] start[] sliding under \\the []!", user, user.p_s(), door)),
            self_message: span_notice(I18n.T("You start sliding under \\the [].", door)),
            blind_message: span_hear(I18n.T("You hear squeezing.")));

        playsound(user, Dm.resource("sound/effects/footstep/gib_step.ogg"), 50, TRUE, ignore_walls: FALSE);

        if (!Dm.truthy(await do_after(user, slide_in_delay, door, extra_checks: Dm.@new<datum_callback>(this, nameof(can_slide_under_door), user, door))))
            return;

        await slide_under_door(user, door);
    }

    // tg: code/datums/components/slide_under_doors.dm:70
    public virtual async DmTask<object> can_slide_under_door(mob_living user = null, obj_machinery_door door = null)
    {
        if (!Dm.truthy(await user.Adjacent(door)))
            return FALSE;
        if (user.loc == door)
            return FALSE;
        if (!isturf(user.loc))
        {
            user.balloon_alert(user, I18n.T("not on the ground!"));
            return FALSE;
        }
        if (!Dm.truthy(await door.IsReachableBy(user)))
        {
            user.balloon_alert(user, I18n.T("can't reach!"));
            return FALSE;
        }
        if (HAS_TRAIT(user, TRAIT_INCAPACITATED))
        {
            user.balloon_alert(user, I18n.T("incapacitated!"));
            return FALSE;
        }
        if (!Dm.truthy(Dm.bitand(door.pass_flags_self, PASSDOORS)))
        {
            door.balloon_alert(user, I18n.T("impassable!"));
            return FALSE;
        }
        if (!Dm.truthy(door.density))
        {
            door.balloon_alert(user, I18n.T("already open!"));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/datums/components/slide_under_doors.dm:96
    public virtual async DmTask slide_under_door(mob_living user = null, obj_machinery_door door = null)
    {
        user.visible_message(
            message: span_danger(I18n.T("\\The [] slide[] under \\the [] with a pop!", user, user.p_s(), door)),
            self_message: span_notice(I18n.T("You slide under \\the [] with a pop!", door)),
            blind_message: span_hear(I18n.T("You hear a pop.")));

        playsound(user, Dm.resource("sound/effects/meatslap.ogg"), 50, TRUE, ignore_walls: FALSE);

        await user.forceMove(door);

        register_user_and_door(user, door);
    }

    // tg: code/datums/components/slide_under_doors.dm:108
    public virtual async DmTask try_slide_out_from_under_door(object move_dir = null)
    {
        if (Dm.truthy(DOING_INTERACTION_WITH_TARGET(current_user, current_door)))
            return;

        turf visible_turf = get_step(current_user, Dm.num(move_dir));

        if (visible_turf != null)
        {
            visible_turf.visible_message(
                message: span_danger(I18n.T("Something starts sliding out from under \\the []!", current_door)),
                blind_message: span_hear(I18n.T("You hear squeezing.")),
                ignored_mobs: current_user);

            playsound(visible_turf, Dm.resource("sound/effects/footstep/gib_step.ogg"), 50, TRUE, ignore_walls: FALSE);
        }

        to_chat(current_user, span_notice(I18n.T("You start sliding out from under \\the [].", current_door)));

        if (!Dm.truthy(await do_after(current_user, slide_out_delay, current_door, timed_action_flags: IGNORE_INCAPACITATED)))
            return;

        await slide_out_from_under_door(move_dir);
    }

    // tg: code/datums/components/slide_under_doors.dm:129
    public virtual async DmTask slide_out_from_under_door(object move_dir = null)
    {
        // We need to store local references to the user and the door before unregistering them.
        mob_living user = current_user;
        obj_machinery_door door = current_door;

        unregister_user_and_door();

        await user.forceMove(door.drop_location() as atom);

        if (Dm.truthy(move_dir))
            await user.Move(get_step(user, Dm.num(move_dir)), move_dir);

        user.visible_message(
            message: span_danger(I18n.T("\\The [] slide[] out from under \\the [] with a pop!", user, user.p_s(), door)),
            self_message: span_notice(I18n.T("You slide out from under \\the [] with a pop!", door)),
            blind_message: span_hear(I18n.T("You hear a pop.")));

        playsound(user, Dm.resource("sound/effects/meatslap.ogg"), 50, TRUE, ignore_walls: FALSE);
    }

    // tg: code/datums/components/slide_under_doors.dm:148
    public virtual void register_user_and_door(mob_living user = null, obj_machinery_door door = null)
    {
        ADD_TRAIT(user, TRAIT_INCAPACITATED, UNDER_DOOR_TRAIT);
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(on_user_moved));
        current_user = user;

        RegisterSignal(door, COMSIG_QDELETING, nameof(on_door_qdeleting));
        RegisterSignal(door, COMSIG_ATOM_DENSITY_CHANGED, nameof(on_door_density_changed));
        RegisterSignal(door, COMSIG_ATOM_RELAYMOVE, nameof(on_door_relaymove));
        current_door = door;
    }

    // tg: code/datums/components/slide_under_doors.dm:157
    public virtual void unregister_user_and_door()
    {
        if (current_user != null)
        {
            REMOVE_TRAITS_IN(current_user, UNDER_DOOR_TRAIT);
            UnregisterSignal(current_user, COMSIG_MOVABLE_MOVED);
            current_user = null;
        }

        if (current_door != null)
        {
            UnregisterSignal(current_door, Dm.list(COMSIG_QDELETING, COMSIG_ATOM_DENSITY_CHANGED, COMSIG_ATOM_RELAYMOVE));
            current_door = null;
        }
    }

    // tg: code/datums/components/slide_under_doors.dm:169
    [SignalHandler]
    public virtual void on_user_moved(mob_living user = null, obj_machinery_door door = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        if (user.loc != door)
            unregister_user_and_door();
    }

    // tg: code/datums/components/slide_under_doors.dm:174
    [SignalHandler]
    public virtual void on_door_qdeleting(obj_machinery_door door = null, object force = null)
    {
        unregister_user_and_door();
    }

    // tg: code/datums/components/slide_under_doors.dm:178
    [SignalHandler]
    public virtual void on_door_density_changed(obj_machinery_door door = null)
    {
        if (!Dm.truthy(door.density))
            Waiting.Detach(slide_out_from_under_door());
    }

    // tg: code/datums/components/slide_under_doors.dm:183
    [SignalHandler]
    public virtual object on_door_relaymove(obj_machinery_door door = null, mob_living user = null, object move_dir = null)
    {
        Waiting.Detach(try_slide_out_from_under_door(move_dir)); // INVOKE_ASYNC
        return COMSIG_BLOCK_RELAYMOVE;
    }
}
