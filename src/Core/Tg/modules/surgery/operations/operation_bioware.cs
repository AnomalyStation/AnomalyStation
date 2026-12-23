// Translated from tgstation (snapshot 1d99bd7f): code/modules/surgery/operations/operation_bioware.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_surgery_operations_operation_bioware;

namespace Anomaly.Core.Tg;

// Gaps package P1 (D298): the whole file. The var blocks are generated. The cortex folding's two on_success definitions are kept
// as tg has them: the later one's ..() calls the earlier (on_success__d0, rules 2.5).

// tg: code/modules/surgery/operations/operation_bioware.dm:1
public partial class datum_surgery_operation_limb_bioware : datum_surgery_operation_limb
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:16
    public override async DmTask<object> get_default_radial_image()
    {
        return image(Dm.resource("icons/hud/implants.dmi"), "lighting_bolt");
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:19
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.operate_on_target, parse_zone(required_zone), parse_zone(required_zone))), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:22
    public override object all_blocked_strings()
    {
        DmList incompatible_surgeries = Dm.list();
        foreach (Type other_bioware in Dm.each_cast<Type>(subtypesof(typeof(datum_surgery_operation_limb_bioware))))
        {
            Type other_effect = Dm.initial(other_bioware, (datum_surgery_operation_limb_bioware o) => o.status_effect_gained);
            if (!Dm.eq(Dm.initial(other_effect, (datum_status_effect o) => o.id), Dm.initial(status_effect_gained, (datum_status_effect o) => o.id)))
                continue;
            if (!Dm.eq(Dm.initial(other_bioware, (datum_surgery_operation_limb_bioware o) => o.required_bodytype), required_bodytype))
                continue;
            object other_rnd_name = Dm.initial(other_bioware, (datum_surgery_operation o) => o.rnd_name);
            Dm.append(ref incompatible_surgeries, Dm.truthy(other_rnd_name) ? other_rnd_name : Dm.initial(other_bioware, (datum_surgery_operation o) => o.name));
        }

        return Dm.add(base.all_blocked_strings(), Dm.list(I18n.T(Tx.the_patient_must_not_have_undergone_prio, english_list(incompatible_surgeries, and_text: I18n.T(Tx.or)))));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:33
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        if (!Dm.eq(limb.body_zone, required_zone))
            return FALSE;
        if (Dm.truthy(limb.owner.has_status_effect(status_effect_gained)))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:40
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        await limb.owner.apply_status_effect(status_effect_gained);
        if (Dm.truthy(limb.owner.ckey))
            SSblackbox.record_feedback("tally", "bioware", 1, status_effect_gained);
        return null;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:45
public partial class datum_surgery_operation_limb_bioware_vein_threading : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:51
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_weaving_s_blood_vessels, limb.owner)),
            span_notice(I18n.T(Tx.starts_weaving_s_blood_vessels, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_blood_vessels, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_entire_body_burns_in_agony));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:61
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_weave_s_blood_vessels_into_a, limb.owner)),
            span_notice(I18n.T(Tx.weaves_s_blood_vessels_into_a_resistant, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_blood_vessels, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.you_can_feel_your_blood_pumping_through));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:78
public partial class datum_surgery_operation_limb_bioware_muscled_veins : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:84
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_wrapping_muscles_around_s_bloo, limb.owner)),
            span_notice(I18n.T(Tx.starts_wrapping_muscles_around_s_blood_v, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_blood_vessels, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_entire_body_burns_in_agony));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:94
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_reshape_s_blood_vessels_adding_a, limb.owner)),
            span_notice(I18n.T(Tx.reshapes_s_blood_vessels_adding_a_muscle, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_blood_vessels, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.you_can_feel_your_heartbeats_powerful_pu));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:111
public partial class datum_surgery_operation_limb_bioware_nerve_splicing : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:118
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_splicing_together_s_nerves, limb.owner)),
            span_notice(I18n.T(Tx.starts_splicing_together_s_nerves, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_nervous_system, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_entire_body_goes_numb));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:128
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_splice_s_nervous_system, limb.owner)),
            span_notice(I18n.T(Tx.successfully_splices_s_nervous_system, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_nervous_system, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.you_regain_feeling_in_your_body_it));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:145
public partial class datum_surgery_operation_limb_bioware_nerve_grounding : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:152
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_rerouting_s_nerves, limb.owner)),
            span_notice(I18n.T(Tx.starts_rerouting_s_nerves, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_nervous_system, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_entire_body_goes_numb));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:162
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_successfully_reroute_s_nervous_syste, limb.owner)),
            span_notice(I18n.T(Tx.successfully_reroutes_s_nervous_system, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_nervous_system, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.you_regain_feeling_in_your_body_you));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:179
public partial class datum_surgery_operation_limb_bioware_ligament_hook : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:185
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_reshaping_s_ligaments_into_a, limb.owner)),
            span_notice(I18n.T(Tx.starts_reshaping_s_ligaments_into_a_hook, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_ligaments, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_limbs_burn_with_severe_pain));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:195
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_reshape_s_ligaments_into_a_connectiv, limb.owner)),
            span_notice(I18n.T(Tx.reshapes_s_ligaments_into_a_connective_h, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_ligaments, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_limbs_feel_strangely_loose));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:213
public partial class datum_surgery_operation_limb_bioware_ligament_reinforcement : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:219
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_reinforcing_s_ligaments, limb.owner)),
            span_notice(I18n.T(Tx.starts_reinforcing_s_ligaments, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_manipulating_s_ligaments, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_limbs_burn_with_severe_pain));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:229
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_reinforce_s_ligaments, limb.owner)),
            span_notice(I18n.T(Tx.reinforces_s_ligaments, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.finishes_manipulating_s_ligaments, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_limbs_feel_more_secure_but_also));
        return dot;
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:246
public partial class datum_surgery_operation_limb_bioware_cortex_folding : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:254
    public override object state_check(atom_movable operating_on = null)
    {
        object dot = base.state_check(operating_on);
        if (!Dm.truthy(dot))
            return dot;
        obj_item_organ_brain brain = Dm.locate<obj_item_organ_brain>(operating_on);
        if (brain == null)
            return FALSE;
        return Dm.num(!HAS_TRAIT_FROM(brain, TRAIT_SPECIAL_TRAUMA_BOOST, BIOWARE_TRAIT));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:263  (the earlier of the type's two on_success definitions, rules 2.5)
    public async DmTask<object> on_success__d0(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        obj_item_organ_brain brain = Dm.locate<obj_item_organ_brain>(operating_on);
        if (brain != null)
            ADD_TRAIT(brain, TRAIT_SPECIAL_TRAUMA_BOOST, BIOWARE_TRAIT);
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:269
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_folding_s_cerebral_cortex, limb.owner)),
            span_notice(I18n.T(Tx.starts_folding_s_cerebral_cortex, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_performing_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_head_throbs_with_gruesome_pain_its));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:279
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await on_success__d0(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_fold_s_cerebral_cortex_into_a, limb.owner)),
            span_notice(I18n.T(Tx.folds_s_cerebral_cortex_into_a_fractal, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_brain_feels_stronger_and_more_flexi));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:290
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        obj_item_organ_brain brain = Dm.locate<obj_item_organ_brain>(limb);
        if (brain == null)
        {
            await base.on_failure(operating_on, surgeon, tool, operation_args);
            return;
        }
        display_results(
            surgeon,
            limb.owner,
            span_warning(I18n.T(Tx.you_screw_up_damaging_the_brain)),
            span_warning(I18n.T(Tx.screws_up_damaging_the_brain, surgeon)),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_head_throbs_with_excruciating_pain));
        await brain.apply_organ_damage(60);
        await brain.gain_trauma_type(typeof(datum_brain_trauma_severe) /* BRAIN_TRAUMA_SEVERE */, TRAUMA_RESILIENCE_LOBOTOMY);
    }
}

// tg: code/modules/surgery/operations/operation_bioware.dm:311
public partial class datum_surgery_operation_limb_bioware_cortex_imprint : datum_surgery_operation_limb_bioware
{
    // tg: code/modules/surgery/operations/operation_bioware.dm:318
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_start_carving_s_outer_cerebral_corte, limb.owner)),
            span_notice(I18n.T(Tx.starts_carving_s_outer_cerebral_cortex_i, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.starts_performing_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_head_throbs_with_gruesome_pain_its));
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:328
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        object dot = await base.on_success(operating_on, surgeon, tool, operation_args, __extra);
        display_results(
            surgeon,
            limb.owner,
            span_notice(I18n.T(Tx.you_reshape_s_outer_cerebral_cortex_into, limb.owner)),
            span_notice(I18n.T(Tx.reshapes_s_outer_cerebral_cortex_into_a, surgeon, limb.owner)),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_brain_feels_stronger_and_more_resil));
        return dot;
    }

    // tg: code/modules/surgery/operations/operation_bioware.dm:339
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_bodypart limb = (obj_item_bodypart)operating_on;
        if (!Dm.truthy(limb.owner.get_organ_slot(ORGAN_SLOT_BRAIN)))
        {
            await base.on_failure(operating_on, surgeon, tool, operation_args);
            return;
        }
        display_results(
            surgeon,
            limb.owner,
            span_warning(I18n.T(Tx.you_screw_up_damaging_the_brain)),
            span_warning(I18n.T(Tx.screws_up_damaging_the_brain, surgeon)),
            span_notice(I18n.T(Tx.completes_the_surgery_on_s_brain, surgeon, limb.owner)));
        await display_pain(limb.owner, I18n.T(Tx.your_brain_throbs_with_intense_pain_thin));
        await limb.owner.adjust_organ_loss(ORGAN_SLOT_BRAIN, 60);
        await limb.owner.gain_trauma_type(typeof(datum_brain_trauma_severe) /* BRAIN_TRAUMA_SEVERE */, TRAUMA_RESILIENCE_LOBOTOMY);
    }
}
