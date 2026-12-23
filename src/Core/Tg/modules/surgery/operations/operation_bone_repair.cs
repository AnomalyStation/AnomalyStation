// Translated from tgstation (snapshot 1d99bd7f): code/modules/surgery/operations/operation_bone_repair.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_surgery_operations_operation_bone_repair;

namespace Anomaly.Core.Tg;

// Gaps package P1 (D298): the whole file. The var blocks are generated.

// Surgical analog to manual dislocation treatment
// tg: code/modules/surgery/operations/operation_bone_repair.dm:2
public partial class datum_surgery_operation_limb_repair_dislocation : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:14
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_blunt_bone bone_wound in Dm.each<datum_wound_blunt_bone>(limb.wounds))
        {
            if (HAS_TRAIT(bone_wound, TRAIT_WOUND_SCANNED) && Dm.@in(TOOL_BONESET, bone_wound.treatable_tools))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:20
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_bonesetter));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:23
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_limb_must_be_dislocated)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:26
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        foreach (datum_wound_blunt_bone bone_wound in Dm.each<datum_wound_blunt_bone>(limb.wounds))
        {
            if (Dm.@in(TOOL_BONESET, bone_wound.treatable_tools))
                return TRUE;
        }

        return FALSE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:33
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_reset_the_dislocation_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_reset_the_dislocation_in_with, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.begins_to_reset_the_dislocation_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.your_aches_with_pain, limb.plaintext_zone));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:43
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        foreach (datum_wound_blunt_bone bone_wound in Dm.each<datum_wound_blunt_bone>(limb.wounds))
        {
            if (Dm.@in(TOOL_BONESET, bone_wound.treatable_tools))
                qdel(bone_wound);
        }

        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_reset_the_dislocation_i, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_resets_the_dislocation_in, surgeon, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_resets_the_dislocation_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.your_feels_much_better_now, limb.plaintext_zone));
        return null;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:57
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_fail_to_reset_the_dislocation_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.fails_to_reset_the_dislocation_in_causin, surgeon, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.fails_to_reset_the_dislocation_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.the_pain_in_your_intensifies, limb.plaintext_zone));
        await limb.receive_damage(25, damage_source: tool);
    }
}

// tg: code/modules/surgery/operations/operation_bone_repair.dm:67
public partial class datum_surgery_operation_limb_repair_hairline : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:81
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_blunt_bone_critical bone_wound in Dm.each<datum_wound_blunt_bone_critical>(limb.wounds))
        {
            if (HAS_TRAIT(bone_wound, TRAIT_WOUND_SCANNED))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:87
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_bonesetter));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:90
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_limb_must_have_a_hairline_fracture)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:93
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        if (!Dm.truthy(Dm.locate<datum_wound_blunt_bone_severe>(limb.wounds)))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:98
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_repair_the_fracture_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_repair_the_fracture_in_with, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.begins_to_repair_the_fracture_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.your_aches_with_pain, limb.plaintext_zone));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:108
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_blunt_bone fracture = Dm.locate<datum_wound_blunt_bone>(limb.wounds);
        qdel(fracture);

        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_repair_the_fracture_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_repairs_the_fracture_in, surgeon, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_repairs_the_fracture_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        return null;
    }
}

// tg: code/modules/surgery/operations/operation_bone_repair.dm:119
public partial class datum_surgery_operation_limb_reset_compound : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:133
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_blunt_bone_severe bone_wound in Dm.each<datum_wound_blunt_bone_severe>(limb.wounds))
        {
            if (HAS_TRAIT(bone_wound, TRAIT_WOUND_SCANNED))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:139
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_bonesetter));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:142
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_limb_must_have_a_compound_fracture)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:145
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_blunt_bone_critical fracture = Dm.locate<datum_wound_blunt_bone_critical>(limb.wounds);
        if (fracture == null || Dm.truthy(fracture.reset))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:151
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_reset_the_bone_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_reset_the_bone_in_with, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.begins_to_reset_the_bone_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.the_aching_pain_in_your_is_overwhelming, limb.plaintext_zone));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:161
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_blunt_bone_critical fracture = Dm.locate<datum_wound_blunt_bone_critical>(limb.wounds);
        if (fracture != null)
            fracture.reset = TRUE;

        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_reset_the_bone_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_resets_the_bone_in_with, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.successfully_resets_the_bone_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        return null;
    }
}

// tg: code/modules/surgery/operations/operation_bone_repair.dm:172
public partial class datum_surgery_operation_limb_repair_compound : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:185
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_blunt_bone_critical bone_wound in Dm.each<datum_wound_blunt_bone_critical>(limb.wounds))
        {
            if (HAS_TRAIT(bone_wound, TRAIT_WOUND_SCANNED))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:191
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_stack_medical_bone_gel));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:194
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_limbs_compound_fracture_has_been_res)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:197
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_blunt_bone_critical fracture = Dm.locate<datum_wound_blunt_bone_critical>(limb.wounds);
        if (fracture == null || !Dm.truthy(fracture.reset))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:203
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_repair_the_fracture_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_repair_the_fracture_in_with, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.begins_to_repair_the_fracture_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.the_aching_pain_in_your_is_overwhelming, limb.plaintext_zone));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:213
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_blunt_bone_critical fracture = Dm.locate<datum_wound_blunt_bone_critical>(limb.wounds);
        qdel(fracture);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_repair_the_fracture_in, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.successfully_repairs_the_fracture_in_wit, surgeon, FORMAT_LIMB_OWNER(limb), tool)),
            span_notice(I18n.T(Tx.successfully_repairs_the_fracture_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        return null;
    }
}

// tg: code/modules/surgery/operations/operation_bone_repair.dm:223
public partial class datum_surgery_operation_limb_prepare_cranium_repair : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:235
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_cranial_fissure fissure in Dm.each<datum_wound_cranial_fissure>(limb.wounds))
        {
            if (HAS_TRAIT(fissure, TRAIT_WOUND_SCANNED))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:241
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_hemostat));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:244
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_cranium_must_be_fractured)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:247
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_cranial_fissure fissure = Dm.locate<datum_wound_cranial_fissure>(limb.wounds);
        if (fissure == null || Dm.truthy(fissure.prepped))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:253
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_discard_the_smaller_skull, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_discard_the_smaller_skull_debr, surgeon, FORMAT_LIMB_OWNER(limb))),
            span_notice(I18n.T(Tx.begins_to_poke_around_in, surgeon, FORMAT_LIMB_OWNER(limb))));
        await display_pain(limb.owner, I18n.T(Tx.your_brain_feels_like_its_getting_stabbe));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:263
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        datum_wound_cranial_fissure fissure = Dm.locate<datum_wound_cranial_fissure>(limb.wounds);
        if (fissure != null)
            fissure.prepped = TRUE;
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bone_repair.dm:268
public partial class datum_surgery_operation_limb_repair_cranium : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bone_repair.dm:280
    public override object get_time_modifiers(atom_movable operating_on = null, mob_living surgeon = null, object tool = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        float dot = Dm.num(base.get_time_modifiers(operating_on, surgeon, tool));
        foreach (datum_wound_cranial_fissure fissure in Dm.each<datum_wound_cranial_fissure>(limb.wounds))
        {
            if (HAS_TRAIT(fissure, TRAIT_WOUND_SCANNED))
                dot *= 0.5f;
        }
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:286
    public override async DmTask<object> get_default_radial_image()
    {
        return image(typeof(obj_item_stack_medical_bone_gel));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:289
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_debris_has_been_cleared_from_the)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:292
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_cranial_fissure fissure = Dm.locate<datum_wound_cranial_fissure>(limb.wounds);
        if (fissure == null || !Dm.truthy(fissure.prepped))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:298
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_begin_to_repair_s_skull_as, (object)limb.owner ?? limb)),
            span_notice(I18n.T(Tx.begins_to_repair_s_skull_with, surgeon, (object)limb.owner ?? limb, tool)),
            span_notice(I18n.T(Tx.begins_to_repair_s_skull, surgeon, (object)limb.owner ?? limb)));

        await display_pain(limb.owner, I18n.T(Tx.you_can_feel_pieces_of_your_skull));
    }

    // tg: code/modules/surgery/operations/operation_bone_repair.dm:309
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        datum_wound_cranial_fissure fissure = Dm.locate<datum_wound_cranial_fissure>(limb.wounds);
        qdel(fissure);

        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_repair_s_skull, (object)limb.owner ?? limb)),
            span_notice(I18n.T(Tx.successfully_repairs_s_skull_with, surgeon, (object)limb.owner ?? limb, tool)),
            span_notice(I18n.T(Tx.successfully_repairs_s_skull, surgeon, (object)limb.owner ?? limb)));
        return null;
    }
}
