// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: the broken television (the meta central domain's), which shows its cracked screen, the institute's note that tells the
// number of the hotel's mystery room, and the hotel door's peek, exit prompt and clicks. Hilbert's hotel itself, its sphere, rooms and their keepers are not ported. The var blocks are generated.

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:752
public partial class obj_structure_showcase_machinery_tv_broken : obj_structure_showcase_machinery_tv
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:756
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_overlay("television_broken");
        return dot;
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:2  GLOBAL_VAR_INIT(hhMysteryRoomNumber, rand(1, 999999))
public partial class datum_controller_global_vars
{
    public object hhMysteryRoomNumber;

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:2
    public virtual void InitGlobalhhMysteryRoomNumber()
    {
        hhMysteryRoomNumber = rand(1, 999999);
        Dm.append(ref gvars_datum_init_order, nameof(hhMysteryRoomNumber));
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:651
public partial class obj_item_paper_crumpled_ruins_note_institute : obj_item_paper_crumpled_ruins
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:654
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        default_raw_text = Dm.text("Note to the Institute<br>\n\tIf you're reading this, I hope you're from the Institute. First things first, I should apologise. I won't be coming back to teach in the new semester.<br>\n\tWe've made some powerful enemies. Very powerful. More powerful than any of you can imagine, and so we can't come back.<br>\n\tSo, we've made the decision to vanish. Perhaps more literally than you might think. Do not try to find us- for your own safety.<br>\n\tI've left some of our effects in the Hotel. Room number <u>[]</u>. To anyone who should know, that should make sense.<br>\n\tBest of luck with the research. From all of us in the Hilbert Group, it's been a pleasure working with you.<br>\n\t- David, Phil, Fiona and Jen", uppertext(num2hex(GLOB.hhMysteryRoomNumber, 0)));
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:306  The hotel room's way out (and the peephole of the door on the
// hotel item's side). The var block is generated.
public partial class turf_closed_indestructible_hoteldoor : turf_closed_indestructible
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:314
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        register_context();
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:318
    public override object Destroy(float? force = null)
    {
        LAZYNULL(ref peeking_users);
        return base.Destroy(force);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:322
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        object dot = base.add_context(source, context, held_item, user);
        context[SCREENTIP_CONTEXT_ALT_LMB] = I18n.T("Peek through");
        return CONTEXTUAL_SCREENTIP_SET;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:328  Cancels the peeking of anyone peeking out of this door when the turf changes
    public override async DmTask<object> ChangeTurf(object path = null, DmList new_baseturfs = null, object flags = null)
    {
        foreach (mob user in Dm.each<mob>(peeking_users))
            cancel_peek(user);
        return await base.ChangeTurf(path, new_baseturfs, flags);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:334  Cancels the peeking of anyone peeking out of this door while they are deleted
    public virtual void on_peeker_qdeleted(datum source = null, object force = null)
    {
        LAZYREMOVE(ref peeking_users, source);
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:339  Cancels a user's peeking
    public virtual void cancel_peek(mob user = null)
    {
        foreach (datum_action_peephole_cancel cancel_action in Dm.each<datum_action_peephole_cancel>(user.actions))
            Waiting.Detach(cancel_action.Trigger()); // INVOKE_ASYNC(cancel_action, TYPE_PROC_REF(/datum/action/peephole_cancel, Trigger))
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:343
    public virtual async DmTask<object> promptExit(mob_living user = null)
    {
        if (!isliving(user))
            return null;
        if (user.mind == null)
            return null;
        if (parentSphere == null)
        {
            to_chat(user, span_warning(I18n.T("The door seems to be malfunctioning and refuses to operate!")));
            return null;
        }
        if (Dm.eq(await tgui_alert(user, I18n.T("Hilbert's Hotel would like to remind you that while we will do everything we can to protect the belongings you leave behind, we make no guarantees of their safety while you're gone, especially that of the health of any living creatures. With that in mind, are you ready to leave?"), I18n.T("Exit"), Dm.list("Leave", "Stay")), "Leave"))
        {
            if (HAS_TRAIT(user, TRAIT_IMMOBILIZED) || get_dist(get_turf(this), get_turf(user)) > 1) //no teleporting around if they're dead or moved away during the prompt.
                return null;
            await user.forceMove(get_turf(parentSphere));
            do_sparks(3, FALSE, get_turf(user));
        }
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:357
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        if (!isobserver(user) || parentSphere == null)
            return await base.attack_ghost(user);
        await user.forceMove(get_turf(parentSphere));
        return null;
    }

    //If only this could be simplified...
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:363
    public override async DmTask<object> attack_tk(mob user = null)
    {
        return null; //need to be close.
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:366
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:369
    public override async DmTask<object> attack_animal(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:372
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:375
    public override async DmTask<object> attack_hulk(mob_living_carbon_human user = null, params object[] __extra)
    {
        await promptExit(user);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:378
    public override async DmTask<object> attack_larva(mob user = null, DmList modifiers = null)
    {
        await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:381
    public override async DmTask<object> attack_robot(mob user = null, object modifiers = null)
    {
        if (get_dist(get_turf(this), get_turf(user)) <= 1)
            await promptExit(user as mob_living);
        return null;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:385
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        if (Dm.truthy(user.is_blind()))
        {
            to_chat(user, span_warning(I18n.T("Drats! Your vision is too poor to use this!")));
            return CLICK_ACTION_BLOCKING;
        }

        to_chat(user, span_notice(I18n.T("You peek through the door's bluespace peephole...")));
        await user.reset_perspective(parentSphere);
        var peephole_cancel_action = Dm.@new<datum_action_peephole_cancel>();
        peephole_cancel_action.door = this;
        user.overlay_fullscreen("remote_view", typeof(atom_movable_screen_fullscreen_impaired), 1);
        await peephole_cancel_action.Grant(user);
        LAZYADD(ref peeking_users, user);
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(check_eye));
        RegisterSignal(user, COMSIG_QDELETING, nameof(on_peeker_qdeleted));
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:401
    public virtual void check_eye(mob user = null, atom oldloc = null, object direction = null)
    {
        if (get_dist(get_turf(this), get_turf(user)) < 2)
            return;
        cancel_peek(user);
        UnregisterSignal(user, COMSIG_QDELETING);
    }
}

// tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:408
public partial class datum_action_peephole_cancel : datum_action
{
    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:415
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;
        to_chat(owner, span_warning(I18n.T("You move away from the peephole.")));
        await owner.reset_perspective();
        owner.clear_fullscreen("remote_view", 0);
        door?.UnregisterSignal(owner, COMSIG_MOVABLE_MOVED);
        if (door != null)
            LAZYREMOVE(ref door.peeking_users, owner);
        qdel(this);
        return dot;
    }

    // tg: code/modules/mapfluff/ruins/spaceruin_code/hilbertshotel.dm:426
    public override object Destroy(float? force = null)
    {
        door = null;
        return base.Destroy(force);
    }
}
