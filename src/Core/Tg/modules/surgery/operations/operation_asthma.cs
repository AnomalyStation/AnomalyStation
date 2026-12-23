// Translated from tgstation (snapshot 1d99bd7f): code/modules/surgery/operations/operation_asthma.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_surgery_operations_operation_asthma;

namespace Anomaly.Core.Tg;

// Gaps package P1 (D298): the whole file. The var blocks are generated.

// tg: code/modules/surgery/operations/operation_asthma.dm:1
public partial class datum_surgery_operation_organ_asthmatic_bypass : datum_surgery_operation_organ
{
    // tg: code/modules/surgery/operations/operation_asthma.dm:20
    public override object all_required_strings()
    {
        return Dm.add(Dm.list(I18n.T(Tx.the_patient_must_be_asthmatic)), base.all_required_strings());
    }

    // tg: code/modules/surgery/operations/operation_asthma.dm:23
    public override object state_check(atom_movable operating_on = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        if (!Dm.truthy(organ.owner.has_quirk(typeof(datum_quirk_item_quirk_asthma))))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/surgery/operations/operation_asthma.dm:28
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_begin_to_stretch_s_windpipe_trying, organ.owner)),
            span_notice(I18n.T(Tx.begins_to_stretch_s_windpipe_taking_care, surgeon, organ.owner)),
            span_notice(I18n.T(Tx.begins_to_stretch_s_windpipe, surgeon, organ.owner)));
        await display_pain(organ.owner, I18n.T(Tx.you_feel_an_agonizing_stretching_sensati));
    }

    // tg: code/modules/surgery/operations/operation_asthma.dm:38
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        datum_quirk_item_quirk_asthma asthma = organ.owner.get_quirk(typeof(datum_quirk_item_quirk_asthma)) as datum_quirk_item_quirk_asthma;
        if (asthma == null)
            return null;

        asthma.adjust_inflammation(-inflammation_reduction);

        display_results(
            surgeon,
            organ.owner,
            span_notice(I18n.T(Tx.you_stretch_s_windpipe_with_managing_to, organ.owner, tool)),
            span_notice(I18n.T(Tx.succeeds_at_stretching_s_windpipe_with_a, surgeon, organ.owner, tool)),
            span_notice(I18n.T(Tx.finishes_stretching_s_windpipe, surgeon, organ.owner)));
        return null;
    }

    // tg: code/modules/surgery/operations/operation_asthma.dm:52
    public override async DmTask on_failure(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        obj_item_organ organ = (obj_item_organ)operating_on;
        datum_quirk_item_quirk_asthma asthma = organ.owner.get_quirk(typeof(datum_quirk_item_quirk_asthma)) as datum_quirk_item_quirk_asthma;
        if (asthma == null)
            return;

        asthma.adjust_inflammation(-inflammation_reduction);

        display_results(
            surgeon,
            organ.owner,
            span_warning(I18n.T(Tx.you_stretch_s_windpipe_with_but_accident, organ.owner, tool)),
            span_warning(I18n.T(Tx.succeeds_at_stretching_s_windpipe_with_b, surgeon, organ.owner, tool)),
            span_warning(I18n.T(Tx.finishes_stretching_s_windpipe_but_screw, surgeon, organ.owner)));

        organ.owner.losebreath++;

        if (prob(30))
            await organ.owner.cause_wound_of_type_and_severity(WOUND_SLASH, organ.bodypart_owner, WOUND_SEVERITY_MODERATE, WOUND_SEVERITY_CRITICAL, WOUND_PICK_LOWEST_SEVERITY, tool);
        await organ.bodypart_owner.receive_damage(brute: 10, wound_bonus: ((obj_item)tool).wound_bonus, sharpness: SHARP_EDGED, damage_source: tool);
    }
}
