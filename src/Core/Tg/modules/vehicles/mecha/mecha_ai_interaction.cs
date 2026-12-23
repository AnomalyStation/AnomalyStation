// Translated from tgstation (snapshot 1d99bd7f): code/modules/vehicles/mecha/mecha_ai_interaction.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_vehicles_mecha_mecha_ai_interaction;

namespace Anomaly.Core.Tg;

// tg: code/modules/vehicles/mecha/_mecha.dm:22
public partial class obj_vehicle_sealed_mecha
{
    // tg: code/modules/vehicles/mecha/mecha_ai_interaction.dm:1
    public override async DmTask<object> attack_ai(mob user = null)
    {
        if (!isAI(user))
            return null;
        mob_living_silicon_ai ai = (mob_living_silicon_ai)user;

        obj_item_mecha_parts_mecha_tracking data_tracker = null;
        obj_item_mecha_parts_mecha_tracking_ai_control control_tracker = null;
        DmList output = Dm.list();

        foreach (obj_item_mecha_parts_mecha_tracking A in Dm.each<obj_item_mecha_parts_mecha_tracking>(trackers))
        {
            data_tracker = A;
            break;
        }

        foreach (obj_item_mecha_parts_mecha_tracking_ai_control B in Dm.each<obj_item_mecha_parts_mecha_tracking_ai_control>(trackers))
        {
            control_tracker = B;
            break;
        }

        if (data_tracker == null && !Dm.truthy(ai.can_dominate_mechs))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_cannot_interface_this_exosuit_withou)));
            return null;
        }

        if (data_tracker != null || Dm.truthy(ai.can_dominate_mechs))
        {
            output.Add(span_notice(Dm.text("[] []", icon2html(this, user), I18n.T(Tx.exosuit_status_report, name))));
            output.Add(data_tracker != null ? await data_tracker.get_mecha_info() : null);
        }

        if (Dm.truthy(ai.can_dominate_mechs))
        {
            if (data_tracker != null)
                output.Add(span_danger(I18n.T(Tx.warning_tracking_detected_enter_at_your)));
        }

        if (Dm.truthy(ai.can_dominate_mechs))
            output.Add(Dm.text("\n<a href='byond://?src=[];ai_take_control=[]'>[]</a>", REF(user), REF(this), span_warning(I18n.T(Tx.initialize_control_override))));
        else if (control_tracker == null)
            output.Add(span_warning(I18n.T(Tx.unable_to_control_no_ai_tracking_beacons)));
        else if (length(return_occupants()) >= max_occupants)
            output.Add(span_warning(I18n.T(Tx.unable_to_control_occupied)));
        else
            output.Add(Dm.text("\n<a href='byond://?src=[];ai_take_control=[]'>[]</a>", REF(user), REF(this), span_boldnotice(I18n.T(Tx.take_direct_control))));

        to_chat(user, boxed_message(jointext(output, "\n")));
        return null;
    }

    // tg: code/modules/vehicles/mecha/mecha_ai_interaction.dm:40
    public override async DmTask<object> transfer_ai(object interaction = null, mob user = null, mob_living_silicon_ai AI = null, obj_item_aicard card = null)
    {
        object dot = await base.transfer_ai(interaction, user, AI, card);
        if (!Dm.truthy(dot))
            return dot;

        //Transfer from core or card to mech. Proc is called by mech.
        if (Dm.eq(interaction, AI_TRANS_TO_CARD)) //Upload AI from mech to AI card.
        {
            if (!Dm.truthy(Dm.bitand(mecha_flags, PANEL_OPEN))) //Mech must be in maint mode to allow carding.
            {
                to_chat(user, span_warning(I18n.T(Tx.must_have_maintenance_protocols_active_i, name)));
                return dot;
            }
            DmList ai_pilots = Dm.list();
            foreach (mob_living_silicon_ai aipilot in Dm.each<mob_living_silicon_ai>(occupants))
                ai_pilots.Add(aipilot);
            if (length(ai_pilots) == 0) //Mech does not have an AI for a pilot
            {
                to_chat(user, span_warning(I18n.T(Tx.no_ai_detected_in_s_onboard_computer, this)));
                return dot;
            }
            if (length(ai_pilots) > 1) //Input box for multiple AIs, but if there's only one we'll default to them.
                AI = await tgui_input_list(user, I18n.T(Tx.which_ai_do_you_wish_to_card), I18n.T(Tx.ai_selection), sort_list(ai_pilots) as DmList) as mob_living_silicon_ai;
            else
                AI = ai_pilots[1] as mob_living_silicon_ai;
            if (AI == null)
                return dot;
            if (!Dm.@in(AI, occupants) || !Dm.truthy(await user.Adjacent(this)))
                return dot; //User sat on the selection window and things changed.

            AI.ai_restore_power();//So the AI initially has power.
            AI.set_control_disabled(TRUE);
            AI.radio_enabled = FALSE;
            AI.disconnect_shell();
            await remove_occupant(AI);
            Dm.mask(ref mecha_flags, Dm.bitnot(SILICON_PILOT));
            await AI.forceMove(card);
            card.AI = AI;
            AI.controlled_equipment = null;
            AI.remote_control = null;
            to_chat(AI, span_notice(I18n.T(Tx.you_have_been_downloaded_to_a_mobile)));
            to_chat(user, Dm.text("[]: [] ([].exe) removed from [] and stored within local memory.", span_boldnotice(I18n.T(Tx.transfer_successful)), AI.name, rand(1000, 9999), name));
            return dot;
        }
        else if (Dm.eq(interaction, AI_MECH_HACK)) //Called by AIs on the mech
        {
            AI.create_core_link(Dm.@new<obj_structure_ai_core>(AI.loc, CORE_STATE_FINISHED, AI.make_mmi()));
            if (Dm.truthy(AI.can_dominate_mechs) && Dm.truthy(LAZYLEN(occupants))) //Oh, I am sorry, were you using that?
            {
                to_chat(AI, span_warning(I18n.T(Tx.occupants_detected_forced_ejection_initi)));
                to_chat(occupants, span_danger(I18n.T(Tx.you_have_been_forcibly_ejected)));
                foreach (mob ejectee in Dm.each<mob>(occupants))
                    await mob_exit(ejectee, silent: TRUE, randomstep: TRUE, forced: TRUE); //IT IS MINE, NOW. SUCK IT, RD!
            }
        }
        else if (Dm.eq(interaction, AI_TRANS_FROM_CARD)) //Using an AI card to upload to a mech.
        {
            AI = card.AI;
            if (AI == null)
            {
                to_chat(user, span_warning(I18n.T(Tx.there_is_no_ai_currently_installed_on)));
                return dot;
            }
            if (!Dm.truthy(Dm.bitand(mecha_flags, AI_COMPATIBLE))) //If the mech isn't compatible with an AI transfer, early return.
            {
                to_chat(user, span_warning(I18n.T(Tx.an_ai_cannot_be_installed_into, this)));
                return dot;
            }
            if (AI.deployed_shell != null) //Recall AI if shelled so it can be checked for a client
                AI.disconnect_shell();
            if (IS_UNCONSCIOUS_OR_CRIT(AI) || AI.client == null)
            {
                to_chat(user, span_warning(I18n.T(Tx.is_currently_unresponsive_and_cannot_be, AI.name)));
                return dot;
            }
            if ((Dm.num(LAZYLEN(occupants)) >= max_occupants) || Dm.truthy(dna_lock)) //Normal AIs cannot steal mechs!
            {
                to_chat(user, span_warning(Dm.num(LAZYLEN(occupants)) >= max_occupants
                    ? I18n.T(Tx.access_denied_is_currently_fully_occupie, name)
                    : I18n.T(Tx.access_denied_is_secured_with_a_dna, name)));
                return dot;
            }
            AI.set_control_disabled(FALSE);
            AI.radio_enabled = TRUE;
            to_chat(user, Dm.text("[]: [] ([].exe) installed and executed successfully. Local copy has been removed.", span_boldnotice(I18n.T(Tx.transfer_successful)), AI.name, rand(1000, 9999)));
            card.AI = null;
        }
        await ai_enter_mech(AI);
        return dot;
    }

    ///Hack and From Card interactions share some code, so leave that here for both to use.
    // tg: code/modules/vehicles/mecha/mecha_ai_interaction.dm:111
    public virtual async DmTask ai_enter_mech(mob_living_silicon_ai AI = null)
    {
        AI.ai_restore_power();
        Dm.combine(ref mecha_flags, SILICON_PILOT);
        await moved_inside(AI);
        if (AI.eyeobj != null)
        {
            await AI.eyeobj.forceMove(this);
            AI.eyeobj.RegisterSignal(this, COMSIG_MOVABLE_MOVED, nameof(mob_eye_camera_ai.update_visibility));
        }
        AI.controlled_equipment = this;
        AI.remote_control = this;
        await add_occupant(AI);

        DmList output = Dm.list();
        output.Add(span_bold(I18n.T(Tx.you_have_been_uploaded_to_the_exosuits)));
        output.Add(I18n.T(Tx.press_the_middle_mouse_button_or_the));
        output.Add(I18n.T(Tx.clicks_with_safety_enabled_will_pass_ai));

        if (Dm.truthy(AI.can_dominate_mechs))
            output.Add(Dm.text("• []", span_warning(I18n.T(Tx.do_not_attempt_to_leave_the_station))));

        to_chat(AI, boxed_message(jointext(output, "\n")));
    }
}
