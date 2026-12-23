// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/devices/aicard_evil.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_devices_aicard_evil;

namespace Anomaly.Core.Tg;

// The whole file: the nuclear operatives' syndiCard, which polls the ghosts for a syndicate AI to ride in an operative's MODsuit,
// and the upgrade disk that widens that AI's interaction range. The var blocks are generated (D111).

/// One use AI card which downloads a ghost as a syndicate AI to put in your MODsuit
// tg: code/game/objects/items/devices/aicard_evil.dm:2
public partial class obj_item_aicard_syndie : obj_item_aicard
{
    // tg: code/game/objects/items/devices/aicard_evil.dm:11
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.str(base_icon_state);
        return await base.update_icon_state(__extra);
    }

    // tg: code/game/objects/items/devices/aicard_evil.dm:15
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        // tg calls the parent and drops its list: the card draws its own face and indicator instead of the intelliCard's
        await base.update_overlays(__extra);
        DmList dot = Dm.list();

        if (AI == null)
            return dot;

        string face_state = Dm.text("[][]", base_icon_state, Dm.eq(AI.stat, DEAD) ? "-404" : "-full");
        Dm.append(ref dot, mutable_appearance(icon, face_state));
        Dm.append(ref dot, emissive_appearance(icon, face_state, this, alpha: alpha));

        string indicator_state = Dm.text("[][]", base_icon_state, Dm.truthy(AI.control_disabled) ? "-off" : "-on");
        Dm.append(ref dot, mutable_appearance(icon, indicator_state));
        Dm.append(ref dot, emissive_appearance(icon, indicator_state, this, alpha: alpha));
        return dot;
    }
}

// tg: code/game/objects/items/devices/aicard_evil.dm:32
public partial class obj_item_aicard_syndie_loaded : obj_item_aicard_syndie
{
    // tg: code/game/objects/items/devices/aicard_evil.dm:35
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        Dm.append(ref dot, span_notice(I18n.T(Tx.this_one_has_a_little_s_e)));
        return dot;
    }

    // tg: code/game/objects/items/devices/aicard_evil.dm:39
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (AI != null)
            return await base.attack_self(user, modifiers, __extra);
        if (Dm.truthy(finding_candidate))
        {
            balloon_alert(user, I18n.T(Tx.loading));
            return TRUE;
        }
        finding_candidate = TRUE;
        to_chat(user, span_notice(I18n.T(Tx.connecting_to_s_e_l_f_dispatch)));
        await procure_ai(user);
        finding_candidate = FALSE;
        return TRUE;
    }

    /// Sets up the ghost poll
    // tg: code/game/objects/items/devices/aicard_evil.dm:52
    public virtual async DmTask procure_ai(mob user = null)
    {
        datum_antagonist_nukeop op_datum = user.mind?.has_antag_datum(typeof(datum_antagonist_nukeop), TRUE) as datum_antagonist_nukeop;
        if (op_datum == null)
        {
            balloon_alert(user, I18n.T(Tx.invalid_access));
            return;
        }
        mob chosen_one = await SSpolling.poll_ghosts_for_target(
            check_jobban: Dm.list(ROLE_OPERATIVE, JOB_AI),
            poll_time: 20 * SECONDS,
            checked_target: this,
            ignore_category: POLL_IGNORE_SYNDICATE,
            alert_pic: this,
            role_name_text: I18n.T(Tx.nuclear_operative_modsuit_ai),
            chat_text_border_icon: mutable_appearance(icon, "syndicard-full")) as mob;
        await on_poll_concluded(user, op_datum, chosen_one);
    }

    /// Poll has concluded with a ghost, create the AI
    // tg: code/game/objects/items/devices/aicard_evil.dm:69
    public virtual async DmTask on_poll_concluded(mob user = null, datum_antagonist_nukeop op_datum = null, mob ghost = null)
    {
        if (!ismob(ghost))
        {
            to_chat(user, span_warning(I18n.T(Tx.unable_to_connect_to_s_e_l)));
            return;
        }

        // pick ghost, create AI and transfer
        // DEVIATION(DV878): tg makes the AI in nullspace (new(null, ...)), where its HUD's floor indicator and its built-in camera
        // runtime on the missing turf; it is made on the card's turf here and moves into the card at once, as in tg
        mob_living_silicon_ai_weak_syndie new_ai = Dm.@new<mob_living_silicon_ai_weak_syndie>(get_turf(this), ghost, typeof(datum_ai_laws_syndicate_override));
        // create and apply syndie datum
        datum_antagonist_nukeop nuke_datum = Dm.@new<datum_antagonist_nukeop>();
        nuke_datum.send_to_spawnpoint = FALSE;
        nuke_datum.give_bonus_tc = FALSE;
        await new_ai.mind.add_antag_datum(nuke_datum, op_datum.nuke_team);
        LAZYADD(ref new_ai.mind.special_roles, "Syndicate AI");
        new_ai.add_faction(ROLE_SYNDICATE);

        // Make it look evil!!!
        new_ai.hologram_appearance = mutable_appearance(Dm.resource("icons/mob/silicon/ai.dmi"), "xeno_queen") as mutable_appearance; //good enough

        await new_ai.set_core_display_icon("hades");

        // Hide PDA from messenger
        datum_computer_file_program_messenger msg = Dm.locate<datum_computer_file_program_messenger>(new_ai.modularInterface?.stored_files);
        if (msg != null)
            msg.invisible = TRUE;

        // Transfer the AI from the core we created into the card, then delete the core
        await new_ai.transfer_ai(AI_TRANS_TO_CARD, user, null, this);
        update_appearance();

        obj_structure_ai_core detritus = Dm.locate<obj_structure_ai_core>(get_turf(this));
        qdel(detritus);

        if (AI != null)
        {
            AI.set_control_disabled(FALSE);
            AI.radio_enabled = TRUE;
        }

        do_sparks(4, TRUE, this);
        playsound(this, Dm.resource("sound/machines/chime.ogg"), 25, TRUE);
    }

    // tg: code/game/objects/items/devices/aicard_evil.dm:109
    public override async DmTask<bool> upload_ai(atom to_what = null, mob_living user = null)
    {
        bool dot = await base.upload_ai(to_what, user);
        if (!dot)
            return dot;
        visible_message(span_warning(I18n.T(Tx.the_expended_card_incinerates_itself)));
        do_sparks(3, cardinal_only: FALSE, source: this);
        Dm.@new<obj_effect_decal_cleanable_ash>(get_turf(this));
        qdel(this);
        return dot;
    }
}

/// Upgrade disk used to increase the range of a syndicate AI
// tg: code/game/objects/items/devices/aicard_evil.dm:119
public partial class obj_item_disk_computer_syndie_ai_upgrade : obj_item_disk_computer
{
    // tg: code/game/objects/items/devices/aicard_evil.dm:126
    public override async DmTask<object> pre_attack(atom target = null, mob_living user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        mob_living_silicon_ai AI;
        if (isAI(target))
            AI = (mob_living_silicon_ai)target;
        else
            AI = Dm.locate<mob_living_silicon_ai>(target);
        if (AI == null || AI.interaction_range == INFINITY)
        {
            playsound(this, Dm.resource("sound/machines/buzz/buzz-sigh.ogg"), 50, FALSE);
            to_chat(user, span_notice(I18n.T(Tx.error_incompatible_object)));
            return await base.pre_attack(target, user, modifiers, attack_modifiers);
        }
        AI.interaction_range += 2;
        if (AI.interaction_range > 7)
            AI.interaction_range = INFINITY;
        playsound(this, Dm.resource("sound/machines/beep/twobeep.ogg"), 50, FALSE);
        to_chat(user, span_notice(I18n.T(Tx.you_insert_into_s_compartment_and_it, this, AI)));
        to_chat(AI, span_notice(I18n.T(Tx.you_process_and_find_yourself_able_to, this, AI.interaction_range)));
        qdel(this);
        return null;
    }
}
