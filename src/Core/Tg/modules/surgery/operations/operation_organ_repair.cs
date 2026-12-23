// Translated from tgstation (snapshot 1d99bd7f): code/modules/surgery/operations/operation_organ_repair.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_surgery_operations_operation_organ_repair;

namespace Anomaly.Core.Tg;

// Gaps package P1 (D298): the whole file. The var blocks are generated. The brain surgery clears a brainwashing (the
// brainwashed antagonist datum).

/// Repairing specific organs
// tg: code/modules/surgery/operations/operation_organ_repair.dm:2
public partial class datum_surgery_operation_organ_repair : datum_surgery_operation_organ
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:17
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (Dm.truthy(Dm.bitand(operation_flags, OPERATION_LOOPING)))
            repeatable = TRUE; // if it's looping it would necessitate being repeatable
        if (!Dm.truthy(repeatable))
            desc = Dm.text("[][]", desc, I18n.T(Tx.this_procedure_can_only_be_performed_onc));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:24
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        if (Dm.num(organ.damage) < (organ.maxHealth * heal_to_percent) || (!Dm.truthy(repeatable) && HAS_TRAIT(organ, TRAIT_ORGAN_OPERATED_ON)))
            return FALSE; // conditionally available so we don't spam the radial with useless options, alas
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:29
    public override object all_required_strings()
    {
        object dot = base.all_required_strings();
        if (!Dm.truthy(repeatable))
            Dm.append(ref dot, I18n.T(Tx.the_organ_must_be_moderately_damaged));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:34
    public override object all_blocked_strings()
    {
        object dot = base.all_blocked_strings();
        if (!Dm.truthy(repeatable))
            Dm.append(ref dot, I18n.T(Tx.the_organ_must_not_have_been_surgically));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:39
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await organ.set_organ_damage(organ.maxHealth * heal_to_percent);
        Dm.mask(ref organ.organ_flags, Dm.bitnot(ORGAN_EMP));
        ADD_TRAIT(organ, TRAIT_ORGAN_OPERATED_ON, TRAIT_GENERIC);
        return null;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:44
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await organ.apply_organ_damage(organ.maxHealth * failure_damage_percent);
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:47
public partial class datum_surgery_operation_organ_repair_lobectomy : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:64
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_make_an_incision_in, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_stabbing_pain_in_your));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:74
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_excise_s_most_damaged_l, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_excises_s_most_damaged_lobe, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_excises_s_most_damaged_lobe, surgeon, FORMAT_ORGAN_OWNER(organ))));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:83
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await base.on_failure(operating_on, surgeon, tool, operation_args);
        if (organ.owner != null)
            organ.owner.losebreath += 4;
        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_screw_up_failing_to_excise_s, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.screws_up, surgeon)),
            span_warning(I18n.T(Tx.screws_up, surgeon)));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_sharp_stab_in_your));
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:109
public partial class datum_surgery_operation_organ_repair_hepatectomy : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:127
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_cut_out_a_damaged, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_abdomen_burns_in_horrific_stabbing));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:137
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_remove_the_damaged_part, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_removes_the_damaged_part_of, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_removes_the_damaged_part_of, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_receeds_slightly));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:147
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await base.on_failure(operating_on, surgeon, tool, operation_args);
        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_cut_the_wrong_part_of_s, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.cuts_the_wrong_part_of_s_liver, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.cuts_the_wrong_part_of_s_liver, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_abdomen_intensifies));
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:172
public partial class datum_surgery_operation_organ_repair_coronary_bypass : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:187
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_graft_a_bypass_onto, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_graft_a_bypass_onto_s, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_graft_a_bypass_onto_s, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_chest_is_unbearable));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:197
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_graft_a_bypass_onto_s, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_grafts_a_bypass_onto_s_hear, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_grafts_a_bypass_onto_s_hear, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_chest_throbs_but));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:207
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await base.on_failure(operating_on, surgeon, tool, operation_args);
        organ.bodypart_owner?.adjustBleedStacks(30);
        object blood_name = (organ.owner?.get_bloodtype() as datum_blood_type)?.get_blood_name() is var bn && Dm.truthy(bn) ? LOWER_TEXT(bn) : null;
        if (!Dm.truthy(blood_name))
            blood_name = I18n.T(Tx.blood);
        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_screw_up_in_attaching_the_graft)),
            span_warning(I18n.T(Tx.screws_up_causing_to_spurt_out_of, surgeon, blood_name, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.screws_up_causing_to_spurt_out_of, surgeon, blood_name, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_chest_burns_you_feel_like_youre));
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:233
public partial class datum_surgery_operation_organ_repair_gastrectomy : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:252
    public override object get_any_tool()
    {
        return I18n.T(Tx.any_sharp_edged_item);
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:255
    public override object tool_check(obj_item tool = null)
    {
        // Require edged sharpness OR a tool behavior match
        return Dm.truthy(Dm.bitand(tool.get_sharpness(), SHARP_EDGED)) ? Dm.bitand(tool.get_sharpness(), SHARP_EDGED) : implements[tool.tool_behaviour];
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:259
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_cut_out_a_damaged_2, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_make_an_incision_in, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_horrible_stab_in_your));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:269
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_remove_the_damaged_part_2, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_removes_the_damaged_part_of_2, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_removes_the_damaged_part_of_2, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_gut_receeds_slightly));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:279
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        await base.on_failure(operating_on, surgeon, tool, operation_args);
        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_cut_the_wrong_part_of_s_2, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.cuts_the_wrong_part_of_s_stomach, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.cuts_the_wrong_part_of_s_stomach, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_gut_intensifies));
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:304
public partial class datum_surgery_operation_organ_repair_ears : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:321
    public override object all_blocked_strings()
    {
        return Dm.add(base.all_blocked_strings(), Dm.list(I18n.T(Tx.if_the_limb_has_bones_they_must)));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:324
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        // If bones are sawed, prevent the operation (unless we're operating on a limb with no bones)
        if (Dm.truthy(LIMB_HAS_ANY_SURGERY_STATE(organ.bodypart_owner, Dm.bitor(SURGERY_BONE_SAWED, SURGERY_BONE_DRILLED))) && Dm.truthy(LIMB_HAS_BONES(organ.bodypart_owner)))
            return FALSE;
        return TRUE; // always available so you can intentionally fail it
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:330
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_fix_s_ears, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_fix_s_ears, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_perform_surgery_on_s_ears, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_dizzying_pain_in_your));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:340
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ_ears organ = (obj_item_organ_ears)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        float deaf_change = 40 * SECONDS - organ.temporary_deafness;
        organ.adjust_temporary_deafness(deaf_change);
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_fix_s_ears, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_fixes_s_ears, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_fixes_s_ears, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_head_swims_but_it_seems_like));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:352
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        obj_item_organ_brain brain = Dm.locate<obj_item_organ_brain>(organ.bodypart_owner);
        if (brain == null)
        {
            display_results(
                surgeon,
                organ.owner,
                span_warning(I18n.T(Tx.you_accidentally_stab_right_in_the_brain, FORMAT_ORGAN_OWNER(organ), FORMAT_ORGAN_OWNER(organ))),
                span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain_or, surgeon, FORMAT_ORGAN_OWNER(organ), FORMAT_ORGAN_OWNER(organ))),
                span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
            return;
        }

        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_accidentally_stab_right_in_the_brain_2, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_visceral_stabbing_pain_right));
        await organ.apply_organ_damage(70);
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:373
public partial class datum_surgery_operation_organ_repair_eyes : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:390
    public override object all_blocked_strings()
    {
        return Dm.add(base.all_blocked_strings(), Dm.list(I18n.T(Tx.if_the_limb_has_bones_they_must)));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:393
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        // If bones are sawed, prevent the operation (unless we're operating on a limb with no bones)
        if (Dm.truthy(LIMB_HAS_ANY_SURGERY_STATE(organ.bodypart_owner, Dm.bitor(SURGERY_BONE_SAWED, SURGERY_BONE_DRILLED))) && Dm.truthy(LIMB_HAS_BONES(organ.bodypart_owner)))
            return FALSE;
        return TRUE; // always available so you can intentionally fail it
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:399
    public override async DmTask<object> get_default_radial_image()
    {
        return image(icon: Dm.resource("icons/obj/medical/surgery_ui.dmi"), icon_state: "surgery_eyes");
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:402
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_fix_s_eyes, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_fix_s_eyes, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_perform_surgery_on_s_eyes, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_stabbing_pain_in_your_2));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:412
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        organ.owner?.remove_status_effect(typeof(datum_status_effect_temporary_blindness));
        if (organ.owner != null)
            await organ.owner.set_eye_blur_if_lower(70 * SECONDS); //this will fix itself slowly.
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_successfully_fix_s_eyes, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_fixes_s_eyes, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_fixes_s_eyes, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_vision_blurs_but_it_seems_like));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:424
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        obj_item_organ_brain brain = Dm.locate<obj_item_organ_brain>(organ.bodypart_owner);
        if (brain == null)
        {
            display_results(
                surgeon,
                organ.owner,
                span_warning(I18n.T(Tx.you_accidentally_stab_right_in_the_brain, FORMAT_ORGAN_OWNER(organ), FORMAT_ORGAN_OWNER(organ))),
                span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain_or, surgeon, FORMAT_ORGAN_OWNER(organ), FORMAT_ORGAN_OWNER(organ))),
                span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
            return;
        }

        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_accidentally_stab_right_in_the_brain_2, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_warning(I18n.T(Tx.accidentally_stabs_right_in_the_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_a_visceral_stabbing_pain_right));
        await organ.apply_organ_damage(70);
    }
}

// tg: code/modules/surgery/operations/operation_organ_repair.dm:445
public partial class datum_surgery_operation_organ_repair_brain : datum_surgery_operation_organ_repair
{
    // tg: code/modules/surgery/operations/operation_organ_repair.dm:465
    public override object state_check(atom_movable operating_on = null)
    {
        return TRUE; // always available so you can intentionally fail it
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:468
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ_brain organ = (obj_item_organ_brain)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_fix_s_brain, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_fix_s_brain, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.begins_to_perform_surgery_on_s_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_head_pounds_with_unimaginable_pain));
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:478
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ_brain organ = (obj_item_organ_brain)operating_on;
        await organ.apply_organ_damage(-organ.maxHealth * heal_to_percent); // no parent call, special healing for this one
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_succeed_in_fixing_s_brain, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.successfully_fixes_s_brain, surgeon, FORMAT_ORGAN_OWNER(organ))),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.the_pain_in_your_head_receeds_thinking));
        if (organ.owner != null)
        {
            if (organ.owner.mind != null)
                await organ.owner.mind.remove_antag_datum(typeof(datum_antagonist_brainwashed));
        }
        else if (organ.brainmob != null && organ.brainmob.mind != null)
            await organ.brainmob.mind.remove_antag_datum(typeof(datum_antagonist_brainwashed));
        organ.cure_all_traumas(TRAUMA_RESILIENCE_SURGERY);
        if (Dm.num(organ.damage) > organ.maxHealth * 0.1f)
            to_chat(surgeon, I18n.T(Tx.s_brain_looks_like_it_could_be, FORMAT_ORGAN_OWNER(organ)));
        return null;
    }

    // tg: code/modules/surgery/operations/operation_organ_repair.dm:497
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ_brain organ = (obj_item_organ_brain)operating_on;
        await base.on_failure(operating_on, surgeon, tool, operation_args);
        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_screw_up_causing_more_damage)),
            span_warning(I18n.T(Tx.screws_up_causing_brain_damage, surgeon)),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, FORMAT_ORGAN_OWNER(organ))));
        await display_pain(organ.owner, I18n.T(Tx.your_head_throbs_with_horrible_pain_thin));
        await organ.gain_trauma_type(typeof(datum_brain_trauma_severe) /* BRAIN_TRAUMA_SEVERE, a typepath define */, TRAUMA_RESILIENCE_LOBOTOMY);
    }
}
