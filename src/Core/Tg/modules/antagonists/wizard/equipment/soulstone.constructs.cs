// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/equipment/soulstone.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The soulstone's way into a construct: the empty shell a stone is put into, corrupting a stone for the cult, and the global procs that
// build a construct from a shade (by class and theme). The var blocks are generated.

///////////////////////////Transferring to constructs/////////////////////////////////////////////////////
// tg: code/modules/antagonists/wizard/equipment/soulstone.dm:276
public partial class obj_structure_constructshell : obj_structure
{
    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:287
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        var lines = dot as DmList ?? Dm.list();
        if (Dm.truthy(IS_CULTIST(user)) || HAS_MIND_TRAIT(user, TRAIT_MAGICALLY_GIFTED) || user.stat == DEAD)
            Dm.append(ref lines, extra_desc);
        return lines;
    }

    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:292
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (!(tool is obj_item_soulstone whispering_gem))
            return NONE;

        if (!Dm.truthy(IS_CULTIST(user)) && !HAS_MIND_TRAIT(user, TRAIT_MAGICALLY_GIFTED) && !Dm.eq(whispering_gem.theme, THEME_HOLY))
        {
            to_chat(user, span_danger(I18n.T("An overwhelming feeling of dread comes over you as you attempt to place [] into the shell. It would be wise to be rid of this quickly.", whispering_gem)));
            await user.set_dizzy_if_lower(1 * MINUTES);
            return ITEM_INTERACT_BLOCKING;
        }

        if (Dm.eq(whispering_gem.theme, THEME_HOLY) && Dm.truthy(IS_CULTIST(user)))
        {
            whispering_gem.hot_potato(user);
            return ITEM_INTERACT_BLOCKING;
        }

        await whispering_gem.transfer_to_construct(this, user);
        return ITEM_INTERACT_SUCCESS;
    }
}

public partial class obj_item_soulstone
{
    /**
     * corrupt: turns the soulstone into a cult one and turns the occupant shade, if any, into a cultist
     */
    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:120
    public virtual async DmTask<object> corrupt()
    {
        if (Dm.eq(theme, THEME_CULT))
            return FALSE;

        required_role = typeof(datum_antagonist_cult);
        theme = THEME_CULT;
        update_appearance();
        foreach (mob shade_to_convert in Dm.each<mob>(contents))
        {
            if (Dm.truthy(IS_CULTIST(shade_to_convert)))
                continue;
            if (shade_to_convert.mind != null)
                await shade_to_convert.mind.add_antag_datum(typeof(datum_antagonist_cult_shade));
        }

        // tg registers the signal with no proc: the bible no longer exorcises a corrupted stone
        UnregisterSignal(this, COMSIG_BIBLE_SMACKED);
        return TRUE;
    }

    ///transfer the mind of the shade to a construct mob selected by the user, then deletes both the shade and src.
    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:380
    public virtual async DmTask<object> transfer_to_construct(obj_structure_constructshell shell = null, mob user = null)
    {
        var shade = locate<mob_living_basic_shade>(this) as mob_living_basic_shade;
        if (shade == null)
        {
            to_chat(user, Dm.text("[]: []", span_userdanger(I18n.T("Creation failed!")), I18n.T("[] is empty! Go kill someone!", this)));
            return FALSE;
        }
        object construct_class = await show_radial_menu(user, this, GLOB.construct_radial_images, custom_check: Dm.@new<datum_callback>(this, nameof(check_menu), user, shell), require_near: TRUE, tooltips: TRUE);
        if (Dm.truthy(QDELETED(shell)) || !Dm.truthy(construct_class))
            return FALSE;
        if (shade.mind != null)
            await shade.mind.remove_antag_datum(typeof(datum_antagonist_cult));
        await make_new_construct_from_class(construct_class, theme, shade, user, FALSE, shell.loc);
        qdel(shell);
        qdel(this);
        return TRUE;
    }

    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:394
    public virtual async DmTask<object> check_menu(mob user = null, obj_structure_constructshell shell = null)
    {
        if (!(user is mob_living living))
            return FALSE;
        if (Dm.truthy(living.incapacitated) || !Dm.truthy(living.is_holding(this)) || !Dm.truthy(await shell.IsReachableBy(living, reach)))
            return FALSE;
        return TRUE;
    }
}

public static partial class GlobalProcs
{
    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:482
    public static async DmTask make_new_construct_from_class(object construct_class = null, object theme = null, mob target = null, mob creator = null, object cultoverride = null, object loc_override = null)
    {
        string wanted = Dm.str(construct_class);
        if (wanted == CONSTRUCT_JUGGERNAUT)
        {
            if (Dm.truthy(IS_CULTIST(creator)))
            {
                await make_new_construct(typeof(mob_living_basic_construct_juggernaut), target, creator, cultoverride, loc_override); // ignore themes, the actual giving of cult info is in the make_new_construct proc
                SSblackbox.record_feedback("tally", "cult_shade_to_jugger", 1);
                return;
            }
            if (Dm.eq(theme, THEME_WIZARD))
                await make_new_construct(typeof(mob_living_basic_construct_juggernaut_mystic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_HOLY))
                await make_new_construct(typeof(mob_living_basic_construct_juggernaut_angelic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_CULT))
                await make_new_construct(typeof(mob_living_basic_construct_juggernaut), target, creator, cultoverride, loc_override);
        }
        else if (wanted == CONSTRUCT_WRAITH)
        {
            if (Dm.truthy(IS_CULTIST(creator)))
            {
                await make_new_construct(typeof(mob_living_basic_construct_wraith), target, creator, cultoverride, loc_override);
                SSblackbox.record_feedback("tally", "cult_shade_to_wraith", 1);
                return;
            }
            if (Dm.eq(theme, THEME_WIZARD))
                await make_new_construct(typeof(mob_living_basic_construct_wraith_mystic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_HOLY))
                await make_new_construct(typeof(mob_living_basic_construct_wraith_angelic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_CULT))
                await make_new_construct(typeof(mob_living_basic_construct_wraith), target, creator, cultoverride, loc_override);
        }
        else if (wanted == CONSTRUCT_ARTIFICER)
        {
            if (Dm.truthy(IS_CULTIST(creator)))
            {
                await make_new_construct(typeof(mob_living_basic_construct_artificer), target, creator, cultoverride, loc_override);
                SSblackbox.record_feedback("tally", "cult_shade_to_arti", 1);
                return;
            }
            if (Dm.eq(theme, THEME_WIZARD))
                await make_new_construct(typeof(mob_living_basic_construct_artificer_mystic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_HOLY))
                await make_new_construct(typeof(mob_living_basic_construct_artificer_angelic), target, creator, cultoverride, loc_override);
            else if (Dm.eq(theme, THEME_CULT))
                await make_new_construct(typeof(mob_living_basic_construct_artificer_noncult), target, creator, cultoverride, loc_override);
        }
        else if (wanted == CONSTRUCT_HARVESTER)
        {
            if (Dm.truthy(IS_HERETIC_OR_MONSTER(creator)))
                await make_new_construct(typeof(mob_living_basic_construct_harvester_heretic), target, creator, cultoverride, loc_override);
            else
                await make_new_construct(typeof(mob_living_basic_construct_harvester), target, creator, cultoverride, loc_override);
        }
    }

    // tg: code/modules/antagonists/wizard/equipment/soulstone.dm:526
    public static async DmTask make_new_construct(Type ctype = null, mob target = null, mob stoner = null, object cultoverride = null, object loc_override = null, float? ghost_activated = null)
    {
        if (Dm.truthy(QDELETED(target)))
            return;
        var newstruct = Dm.@new(ctype, loc_override ?? get_turf(target)) as mob_living_basic_construct;
        string makeicon = newstruct.icon_state;
        object theme = newstruct.theme;
        flick(Dm.text("make_[][]", makeicon, theme), newstruct);
        playsound(newstruct, Dm.resource("sound/effects/constructform.ogg"), 50);
        if (stoner != null)
        {
            newstruct.add_ally(stoner);
            newstruct.construct_master = stoner;
            var seek_master = Dm.@new<datum_action_innate_seek_master>();
            await seek_master.Grant(newstruct);
        }

        if (Dm.truthy(ghost_activated))
        {
            if (target.mind == null)
                newstruct.PossessByPlayer(target.ckey);
            else
                await target.mind.transfer_to(newstruct, force_key_move: TRUE);
        }
        else if (!Dm.truthy(target.ckey) || target.mind == null || Dm.truthy(is_banned_from(target.ckey, ROLE_CULTIST)))
        {
            to_chat(stoner, span_userdanger(I18n.T("Shell imbuement failed!")));
            to_chat(stoner, span_warning(I18n.T("The soul has already fled its mortal frame. You attempt to bring it back...")));
            target = await SSpolling.poll_ghosts_for_target(
                I18n.T("Do you want to play as []?", span_danger(Dm.str(newstruct.real_name))),
                check_jobban: ROLE_CULTIST,
                role: ROLE_CULTIST,
                poll_time: 10 * SECONDS,
                checked_target: newstruct,
                alert_pic: newstruct,
                role_name_text: "inactive construct",
                ignore_category: POLL_IGNORE_SHADE) as mob;

            if (Dm.truthy(QDELETED(newstruct)))
                return;

            if (target?.client == null)
            {
                if (!Dm.truthy(QDELETED(stoner)))
                    to_chat(stoner, span_danger(I18n.T("There were no spirits willing to become a construct.")));
                Dm.@new<obj_structure_constructshell>(newstruct.drop_location());
                qdel(newstruct);
                return;
            }

            if (!Dm.truthy(QDELETED(stoner)))
                to_chat(stoner, span_notice(I18n.T("A new soul has possessed []!", newstruct)));
            newstruct.PossessByPlayer(target.ckey);
        }
        else
            await target.mind.transfer_to(newstruct, force_key_move: TRUE);

        if (newstruct.mind != null && !Dm.truthy(IS_CULTIST(newstruct)) && ((stoner != null && Dm.truthy(IS_CULTIST(stoner))) || Dm.truthy(cultoverride)) && Dm.truthy(SSticker.HasRoundStarted()))
            await newstruct.mind.add_antag_datum(typeof(datum_antagonist_cult_construct));
        if (Dm.truthy(cultoverride) || (stoner != null && Dm.truthy(IS_CULTIST(stoner))))
            to_chat(newstruct, span_cult_bold(I18n.T("You are still bound to serve the cult[], follow [] orders and help [] complete [] goals at all costs.",
                stoner != null ? Dm.text(" and []", stoner) : "", stoner?.p_their() ?? "their", stoner?.p_them() ?? "them", stoner?.p_their() ?? "their")));
        else if (stoner != null)
            to_chat(newstruct, span_boldwarning(I18n.T("You are still bound to serve your creator, [], follow [] orders and help [] complete [] goals at all costs.", stoner, stoner.p_their(), stoner.p_them(), stoner.p_their())));
        newstruct.clear_alert("bloodsense");
        var sense_alert = newstruct.throw_alert("bloodsense", typeof(atom_movable_screen_alert_bloodsense)) as atom_movable_screen_alert_bloodsense;
        if (sense_alert != null)
            sense_alert.construct_owner = newstruct;
        await newstruct.cancel_camera();
    }
}
