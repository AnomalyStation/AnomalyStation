// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_comms.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Contains cult communion, guide, and cult master abilities. The var blocks are generated.

// tg: code/modules/antagonists/cult/cult_comms.dm:4
public partial class datum_action_innate_cult : datum_action_innate
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:12
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!Dm.truthy(IS_CULTIST(owner)))
            return FALSE;
        return await base.IsAvailable(feedback ?? FALSE);
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:17
public partial class datum_action_innate_cult_comm : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:24
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (isshade(owner) && Dm.truthy(IS_CULTIST(owner)))
            return TRUE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:29
    public override async DmTask<object> Activate()
    {
        var user = owner as mob_living;
        object input = await tgui_input_text(user, "Message to tell to the other acolytes", "Voice of Blood", max_length: MAX_MESSAGE_LEN);
        if (!Dm.truthy(input) || !Dm.truthy(await IsAvailable(TRUE)))
            return null;

        DmList filter_result = CAN_BYPASS_FILTER(user) ? null : is_ic_filtered(input);
        if (filter_result != null)
        {
            REPORT_CHAT_FILTER_TO_USER(user, filter_result);
            return null;
        }

        DmList soft_filter_result = CAN_BYPASS_FILTER(user) ? null : is_soft_ic_filtered(input);
        if (soft_filter_result != null)
        {
            if (!Dm.eq(await tgui_alert(user, Dm.text("Your message contains \"[]\". \"[]\", Are you sure you want to say it?", soft_filter_result[CHAT_FILTER_INDEX_WORD], soft_filter_result[CHAT_FILTER_INDEX_REASON]), "Soft Blocked Word", Dm.list("Yes", "No")), "Yes"))
                return null;
            message_admins(Dm.text("[] has passed the soft filter for \"[]\" they may be using a disallowed term. Message: \"[]\"", ADMIN_LOOKUPFLW(user), soft_filter_result[CHAT_FILTER_INDEX_WORD], html_encode(input)));
            log_admin_private(Dm.text("[] has passed the soft filter for \"[]\" they may be using a disallowed term. Message: \"[]\"", key_name(user), soft_filter_result[CHAT_FILTER_INDEX_WORD], input));
        }
        await cultist_commune(user, input);
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:48
    public virtual async DmTask cultist_commune(mob_living user = null, object message = null)
    {
        if (!Dm.truthy(message) || user.mind == null)
            return;
        await user.whisper(Dm.text("O bidai nabora se[]sma!", pick("'", "`")), language: typeof(datum_language_common), forced: "cult invocation");
        await user.whisper(html_decode(message), filterproof: TRUE);
        string title = "Acolyte";
        string span = "cult italic";
        var cult_datum = user.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        if (cult_datum.is_cult_leader())
        {
            span = "cult_large";
            title = "Master";
        }
        else if (!ishuman(user))
            title = "Construct";
        string my_message = Dm.text("<span class='[]'><b>[] []:</b> []</span>", span, title, Dm.truthy(findtextEx(user.name, user.real_name)) ? user.name : Dm.text("[] (as [])", user.real_name, user.name), message);
        foreach (mob listener in Dm.each<mob>(GLOB.player_list))
        {
            if (Dm.truthy(IS_CULTIST(listener)))
                to_chat(listener, my_message, type: MESSAGE_TYPE_RADIO, avoid_highlighting: listener == user ? TRUE : FALSE);
            else if (Dm.@in(listener, GLOB.dead_mob_list))
            {
                string link = FOLLOW_LINK(listener, user);
                to_chat(listener, Dm.text("[] []", link, my_message), type: MESSAGE_TYPE_RADIO);
            }
        }

        user.log_talk(message, LOG_SAY, tag: "cult");
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:72
public partial class datum_action_innate_cult_comm_spirit : datum_action_innate_cult_comm
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:77
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (Dm.truthy(IS_CULTIST(owner.mind.current)))
            return TRUE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:82
    public override async DmTask cultist_commune(mob_living user = null, object message = null)
    {
        if (!Dm.truthy(message))
            return;
        string my_message = span_cult_bold_italic(Dm.text("\\The []: []", user, message));
        foreach (mob player_list in Dm.each<mob>(GLOB.player_list))
        {
            if (Dm.truthy(IS_CULTIST(player_list)))
                to_chat(player_list, my_message);
            else if (Dm.@in(player_list, GLOB.dead_mob_list))
            {
                string link = FOLLOW_LINK(player_list, user);
                to_chat(player_list, Dm.text("[] []", link, my_message));
            }
        }
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:97
public partial class datum_action_innate_cult_master : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:97
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (owner.mind == null || GLOB.cult_narsie != null)
            return FALSE;
        var cult_datum = owner.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        if (!cult_datum.is_cult_leader())
            return FALSE;
        return await base.IsAvailable(feedback);
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:106
public partial class datum_action_innate_cult_master_pass_role : datum_action_innate_cult_master
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:112
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return dot;
        var mind_cult_datum = owner.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        if (mind_cult_datum == null || Dm.truthy(mind_cult_datum.cult_team.leader_passed_on))
            return FALSE;
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:120
    public override async DmTask<object> Activate()
    {
        DmList choices = Dm.list();
        var owner_datum = owner.mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        foreach (datum_mind team_member in Dm.each<datum_mind>(owner_datum.cult_team.members))
        {
            if (team_member.current == null || !ishuman(team_member.current) || team_member.current == owner || Dm.eq(team_member.current.stat, DEAD))
                continue;

            choices[team_member.current.real_name] = team_member;
        }

        object new_master = await tgui_input_list(owner, "Select another cult member to pass the cult's Master role onto.", "Pass the Mantle", choices);
        if (!Dm.truthy(new_master) || !Dm.truthy(await IsAvailable()))
            return null;

        object confirmation = await tgui_alert(owner, Dm.text("Are you sure that you want to make [] the new Master? This can only be done once!", new_master), "Pass the Mantle", Dm.list("Yes", "No"));
        if (!Dm.eq(confirmation, "Yes") || !Dm.truthy(await IsAvailable()))
            return null;

        var master_mind = choices[new_master] as datum_mind;
        var master = master_mind.current as mob_living_carbon_human;
        if (master == null || Dm.eq(master.stat, DEAD) || master.client == null)
        {
            to_chat(owner, span_cult(Dm.text("[] can no longer take on the role of a Master.", new_master)));
            return null;
        }

        var target_datum = master_mind.has_antag_datum(typeof(datum_antagonist_cult)) as datum_antagonist_cult;
        if (target_datum == null || owner_datum.cult_team != target_datum.cult_team)
        {
            to_chat(owner, span_cult(Dm.text("[] can no longer take on the role of a Master.", new_master)));
            return null;
        }

        Dm.output_to(master, sound(Dm.resource("sound/effects/magic.ogg"), volume: 33)); // SEND_SOUND
        confirmation = await tgui_alert(master, Dm.text("[] is offering their role as the cult's Master to you! Do you wish to accept it?", owner.real_name), "Take the Mantle", Dm.list("Yes", "No"));

        if (!Dm.eq(confirmation, "Yes"))
        {
            to_chat(owner, span_cult(Dm.text("[] has declined your offer.", new_master)));
            return null;
        }

        if (!Dm.truthy(await IsAvailable()) || !Dm.truthy(master_mind.has_antag_datum(typeof(datum_antagonist_cult))) || master.client == null)
        {
            to_chat(owner, span_cult(Dm.text("[] can no longer take on the role of a Master.", new_master)));
            return null;
        }

        target_datum.cult_team.leader_passed_on = TRUE;
        await owner_datum.demote_from_leader();
        await target_datum.make_cult_leader();
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:171
public partial class datum_action_innate_cult_master_finalreck : datum_action_innate_cult_master
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:176
    public override async DmTask<object> Activate()
    {
        var antag = owner.mind.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        if (antag == null)
            return null;
        object place = get_area(owner);
        var summon_objective = Dm.locate<datum_objective_eldergod>(antag.cult_team.objectives);
        if (Dm.@in(place, summon_objective.summon_spots)) //cant do final reckoning in the summon area to prevent abuse, you'll need to get everyone to stand on the circle!
        {
            to_chat(owner, span_cult_large(I18n.T("The veil is too weak here! Move to an area where it is strong enough to support this magic.")));
            return null;
        }
        for (int i = 1; i <= 4; i++)
        {
            chant(i);
            DmList destinations = Dm.list();
            foreach (turf T in Dm.each<turf>(orange(1, owner)))
            {
                if (!Dm.truthy(await T.is_blocked_turf(TRUE)))
                    Dm.append(ref destinations, T);
            }
            if (destinations.len == 0)
            {
                to_chat(owner, span_warning(I18n.T("You need more space to summon your cult!")));
                return null;
            }
            if (Dm.truthy(await do_after(owner, 3 * SECONDS, target: owner)))
            {
                foreach (datum_mind B in Dm.each<datum_mind>(antag.cult_team.members))
                {
                    if (B.current != null && !Dm.eq(B.current.stat, DEAD))
                    {
                        var mobloc = get_turf(B.current);
                        switch (i)
                        {
                            case 1:
                                Dm.@new<obj_effect_temp_visual_cult_sparks>(mobloc, B.current.dir);
                                playsound(mobloc, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                                break;
                            case 2:
                                Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase_out>(mobloc, B.current.dir);
                                playsound(mobloc, SFX_PORTAL_ENTER, 75, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                                break;
                            case 3:
                                Dm.@new<obj_effect_temp_visual_dir_setting_cult_phase>(mobloc, B.current.dir);
                                playsound(mobloc, SFX_PORTAL_ENTER, 100, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                                break;
                            case 4:
                                playsound(mobloc, "sound/effects/magic/exit_blood.ogg", 100, TRUE);
                                if (B.current != owner)
                                {
                                    var final = pick(destinations) as turf;
                                    if (B.current.loc is obj_item_soulstone S)
                                        await S.release_shades(owner);
                                    await B.current.setDir(SOUTH);
                                    Dm.@new<obj_effect_temp_visual_cult_blood>(final);
                                    _addtimer(Dm.@new<datum_callback>(B.current, nameof(mob.reckon), final), 1 * SECONDS, file: "code/modules/antagonists/cult/cult_comms.dm", line: 210);
                                }
                                break;
                        }
                    }
                }
            }
            else
                return null;
        }
        antag.cult_team.reckoning_complete = TRUE;
        await Remove(owner);
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:223
    public virtual void chant(float chant_number = 0)
    {
        switch ((int)chant_number)
        {
            case 1:
                Waiting.Detach(owner.say("C'arta forbici!", language: typeof(datum_language_common), forced: "cult invocation"));
                break;
            case 2:
                Waiting.Detach(owner.say("Pleggh e'ntrath!", language: typeof(datum_language_common), forced: "cult invocation"));
                playsound(get_turf(owner), "sound/effects/magic/clockwork/narsie_attack.ogg", 50, TRUE);
                break;
            case 3:
                Waiting.Detach(owner.say("Barhah hra zar'garis!", language: typeof(datum_language_common), forced: "cult invocation"));
                playsound(get_turf(owner), "sound/effects/magic/clockwork/narsie_attack.ogg", 75, TRUE);
                break;
            case 4:
                Waiting.Detach(owner.say("N'ath reth sh'yro eth d'rekkathnor!!!", language: typeof(datum_language_common), forced: "cult invocation"));
                playsound(get_turf(owner), "sound/effects/magic/clockwork/narsie_attack.ogg", 100, TRUE);
                break;
        }
    }
}

public partial class mob
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:216
    public virtual async DmTask reckon(turf final = null)
    {
        Dm.@new<obj_effect_temp_visual_cult_blood_out>(get_turf(this));
        await forceMove(final);
    }
}

// tg: code/modules/antagonists/cult/cult_comms.dm:232
public partial class datum_action_innate_cult_master_cultmark : datum_action_innate_cult_master
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:241
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        return Dm.truthy(await base.IsAvailable(feedback)) && cult_mark_cooldown <= world.time ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:244
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom clicked_on = null)
    {
        var clicker_turf = get_turf(clicker);
        if (!isturf(clicker_turf))
            return FALSE;

        if (!Dm.@in(clicked_on, view(7, clicker_turf)))
            return FALSE;

        return await base.InterceptClickOn(clicker, @params, clicked_on);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:253
    public override async DmTask<object> do_ability(mob_living clicker = null, atom clicked_on = null)
    {
        var cultist = clicker.mind.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        if (cultist == null)
            throw Dm.CRASH(Dm.text("[] was casted by someone without a cult antag datum.", GetType()), "code/modules/antagonists/cult/cult_comms.dm", 255);

        var cult_team = cultist.get_team() as datum_team_cult;
        if (cult_team == null)
            throw Dm.CRASH(Dm.text("[] was casted by a cultist without a cult team datum.", GetType()), "code/modules/antagonists/cult/cult_comms.dm", 259);

        if (cult_team.blood_target != null)
        {
            to_chat(clicker, span_cult(I18n.T("The cult has already designated a target!")));
            return FALSE;
        }

        if (Dm.truthy(await cult_team.set_blood_target(clicked_on, clicker, cult_mark_duration)))
        {
            unset_ranged_ability(clicker, span_cult(I18n.T("The marking rite is complete! It will last for [] seconds.", DisplayTimeText(cult_mark_duration))));
            cult_mark_cooldown = world.time + cult_mark_cooldown_duration; // COOLDOWN_START
            await build_all_button_icons();
            _addtimer(Dm.@new<datum_callback>(this, nameof(build_all_button_icons)), cult_mark_cooldown_duration + 1, file: "code/modules/antagonists/cult/cult_comms.dm", line: 270);
            return TRUE;
        }

        unset_ranged_ability(clicker, span_cult(I18n.T("The marking rite failed!")));
        return TRUE;
    }
}

// Ghost version
// tg: code/modules/antagonists/cult/cult_comms.dm:277
public partial class datum_action_innate_cult_ghostmark : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:289
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        return Dm.truthy(await base.IsAvailable(feedback)) && isobserver(owner) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:292
    public override async DmTask<object> Activate()
    {
        var cultist = owner.mind?.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        if (cultist == null)
            throw Dm.CRASH(Dm.text("[] was casted by someone without a cult antag datum.", GetType()), "code/modules/antagonists/cult/cult_comms.dm", 294);

        var cult_team = cultist.get_team() as datum_team_cult;
        if (cult_team == null)
            throw Dm.CRASH(Dm.text("[] was casted by a cultist without a cult team datum.", GetType()), "code/modules/antagonists/cult/cult_comms.dm", 298);

        if (cult_team.blood_target != null)
        {
            if (!(cult_mark_cooldown <= world.time))
            {
                cult_team.unset_blood_target_and_timer();
                to_chat(owner, span_cult_bold(I18n.T("You have cleared the cult's blood target!")));
                return TRUE;
            }

            to_chat(owner, span_cult_bold(I18n.T("The cult has already designated a target!")));
            return FALSE;
        }

        if (!(cult_mark_cooldown <= world.time))
        {
            to_chat(owner, span_cult_bold(I18n.T("You aren't ready to place another blood mark yet!")));
            return FALSE;
        }

        atom mark_target = ((owner as mob_dead_observer)?.orbiting?.parent as atom) ?? get_turf(owner);
        if (mark_target == null)
            return FALSE;

        if (Dm.truthy(await cult_team.set_blood_target(mark_target, owner, 60 * SECONDS)))
        {
            to_chat(owner, span_cult_bold(I18n.T("You have marked [] for the cult! It will last for [].", mark_target, DisplayTimeText(cult_mark_duration))));
            cult_mark_cooldown = world.time + cult_mark_cooldown_duration; // COOLDOWN_START
            await build_all_button_icons(UPDATE_BUTTON_NAME | UPDATE_BUTTON_ICON);
            _addtimer(Dm.@new<datum_callback>(this, nameof(reset_button)), cult_mark_cooldown_duration + 1, file: "code/modules/antagonists/cult/cult_comms.dm", line: 321);
            return TRUE;
        }

        to_chat(owner, span_cult(I18n.T("The marking failed!")));
        return FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:327
    public override void update_button_name(atom_movable_screen_movable_action_button current_button = null, float? force = null, params object[] __extra)
    {
        // tg tests the cooldown of cult_mark_duration (a length, not a cooldown: it reads as finished once the round is a minute old)
        if (cult_mark_duration <= world.time)
        {
            name = Dm.initial(GetType(), (datum_action_innate_cult_ghostmark p) => p.name) as string;
            desc = Dm.initial(GetType(), (datum_action_innate_cult_ghostmark p) => p.desc) as string;
        }
        else
        {
            name = "Clear the Blood Mark";
            desc = "Remove the Blood Mark you previously set.";
        }
        base.update_button_name(current_button, force, __extra);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:337
    public override void apply_button_icon(atom_movable_screen_movable_action_button current_button = null, float? force = null)
    {
        button_icon_state = cult_mark_duration <= world.time ? Dm.initial(GetType(), (datum_action_innate_cult_ghostmark p) => p.button_icon_state) as string : "emp";
        base.apply_button_icon(current_button, force);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:345
    public virtual async DmTask reset_button()
    {
        if (QDELETED(owner) || QDELETED(this))
            return;

        Dm.output_to(owner, sound(Dm.resource("sound/effects/magic/enter_blood.ogg"))); // SEND_SOUND
        to_chat(owner, span_cult_bold(I18n.T("Your previous mark is gone - you are now ready to create a new blood mark.")));
        await build_all_button_icons(UPDATE_BUTTON_NAME | UPDATE_BUTTON_ICON);
    }
}

//////// ELDRITCH PULSE /////////

// tg: code/modules/antagonists/cult/cult_comms.dm:354
public partial class datum_action_innate_cult_master_pulse : datum_action_innate_cult_master
{
    // tg: code/modules/antagonists/cult/cult_comms.dm:371
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        return Dm.truthy(await base.IsAvailable(feedback)) && pulse_cooldown <= world.time ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:374
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom clicked_on = null)
    {
        var clicker_turf = get_turf(clicker);
        if (!isturf(clicker_turf))
            return FALSE;

        if (!Dm.@in(clicked_on, view(7, clicker_turf)))
            return FALSE;

        if (clicked_on == clicker)
            return FALSE;

        return await base.InterceptClickOn(clicker, @params, clicked_on);
    }

    // tg: code/modules/antagonists/cult/cult_comms.dm:387
    public override async DmTask<object> do_ability(mob_living clicker = null, atom clicked_on = null)
    {
        var throwee = throwee_ref?.resolve() as atom;
        if (throwee != null && QDELING(throwee))
        {
            to_chat(clicker, span_cult(I18n.T("You lost your target!")));
            throwee = null;
            throwee_ref = null;
            return FALSE;
        }

        if (throwee != null)
        {
            if (get_dist(throwee, clicked_on) >= 16)
            {
                to_chat(clicker, span_cult(I18n.T("You can't teleport [] that far!", clicked_on.p_them())));
                return FALSE;
            }

            var throwee_turf = get_turf(throwee);

            playsound(throwee_turf, "sound/effects/magic/exit_blood.ogg", 50);
            Dm.@new<obj_effect_temp_visual_cult_sparks>(throwee_turf, clicker.dir);
            throwee.visible_message(
                span_warning(I18n.T("A pulse of magic whisks [] away!", throwee)),
                span_cult(I18n.T("A pulse of blood magic whisks you away...")));

            if (!Dm.truthy(await do_teleport(throwee as atom_movable, clicked_on, channel: TELEPORT_CHANNEL_CULT)))
            {
                to_chat(clicker, span_cult(I18n.T("The teleport fails!")));
                throwee.visible_message(
                    span_warning(I18n.T("...Except they don't go very far")),
                    span_cult(I18n.T("...Except you don't appear to have moved very far.")));
                return FALSE;
            }

            throwee_turf.Beam(clicked_on, icon_state: "sendbeam", time: 0.4f * SECONDS);
            Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(clicked_on), clicker.dir);
            throwee.visible_message(
                span_warning(I18n.T("[] appears suddenly in a pulse of magic!", throwee)),
                span_cult(I18n.T("...And you appear elsewhere.")));

            pulse_cooldown = world.time + pulse_cooldown_duration; // COOLDOWN_START
            to_chat(clicker, span_cult(I18n.T("A pulse of blood magic surges through you as you shift [] through time and space.", throwee)));
            clicker.click_intercept = null;
            throwee_ref = null;
            await build_all_button_icons();
            _addtimer(Dm.@new<datum_callback>(this, nameof(build_all_button_icons)), pulse_cooldown_duration + 1, file: "code/modules/antagonists/cult/cult_comms.dm", line: 434);

            return TRUE;
        }

        if (isliving(clicked_on))
        {
            var living_clicked = clicked_on as mob_living;
            if (!Dm.truthy(IS_CULTIST(living_clicked)))
                return FALSE;
            Dm.output_to(clicker, sound(Dm.resource("sound/items/weapons/thudswoosh.ogg"))); // SEND_SOUND
            to_chat(clicker, span_cult_bold(I18n.T("You reach through the veil with your mind's eye and seize []! <b>Click anywhere nearby to teleport []!</b>", clicked_on, clicked_on.p_them())));
            throwee_ref = WEAKREF(clicked_on) as datum_weakref;
            return TRUE;
        }

        if (clicked_on is obj_structure_destructible_cult)
        {
            to_chat(clicker, span_cult_bold(I18n.T("You reach through the veil with your mind's eye and lift []! <b>Click anywhere nearby to teleport it!</b>", clicked_on)));
            throwee_ref = WEAKREF(clicked_on) as datum_weakref;
            return TRUE;
        }
        return FALSE;
    }
}
