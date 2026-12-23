// Translated from tgstation (snapshot 1d99bd7f): code/modules/surgery/operations/operation_implant_removal.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_surgery_operations_operation_implant_removal;

namespace Anomaly.Core.Tg;

// Gaps package P1 (D298): the whole file. The var blocks are generated.

// tg: code/modules/surgery/operations/operation_implant_removal.dm:1
public partial class datum_surgery_operation_basic_implant_removal : datum_surgery_operation_basic
{
    // tg: code/modules/surgery/operations/operation_implant_removal.dm:17
    public override async DmTask<object> get_default_radial_image()
    {
        return image(Dm.resource("icons/obj/medical/syringe.dmi"), "implantcase-b");
    }

    // tg: code/modules/surgery/operations/operation_implant_removal.dm:20
    public override object any_optional_strings()
    {
        return Dm.add(base.any_optional_strings(), Dm.list(I18n.T(Tx.have_an_implant_case_below_or_inhand)));
    }

    // tg: code/modules/surgery/operations/operation_implant_removal.dm:23
    public override async DmTask on_preop(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null)
    {
        mob_living patient = (mob_living)operating_on;
        display_results(
            surgeon,
            patient,
            span_notice(I18n.T(Tx.you_search_for_implants_in, patient)),
            span_notice(I18n.T(Tx.searches_for_implants_in, surgeon, patient)),
            span_notice(I18n.T(Tx.searches_for_something_in, surgeon, patient)));
        if (Dm.truthy(LAZYLEN(patient.implants)))
            await display_pain(patient, I18n.T(Tx.you_feel_a_serious_pain_as_digs, surgeon));
    }

    // tg: code/modules/surgery/operations/operation_implant_removal.dm:34
    public override async DmTask<object> on_success(atom_movable operating_on = null, mob_living surgeon = null, object tool = null, DmList operation_args = null, params object[] __extra)
    {
        mob_living patient = (mob_living)operating_on;
        obj_item_implant implant = LAZYACCESS(patient.implants, 1) as obj_item_implant;
        if (implant == null)
        {
            display_results(
                surgeon,
                patient,
                span_warning(I18n.T(Tx.you_find_no_implant_to_remove_from, patient)),
                span_warning(I18n.T(Tx.finds_no_implant_to_remove_from, surgeon, patient)),
                span_warning(I18n.T(Tx.finds_nothing_to_remove_from, surgeon, patient)));
            return null;
        }

        display_results(
            surgeon,
            patient,
            span_notice(I18n.T(Tx.you_successfully_remove_from, implant, patient)),
            span_notice(I18n.T(Tx.successfully_removes_from, surgeon, implant, patient)),
            span_notice(I18n.T(Tx.successfully_removes_something_from, surgeon, patient)));
        await display_pain(patient, I18n.T(Tx.you_can_feel_your_pulled_out_of, implant.name));
        await implant.removed(patient);

        if (QDELETED(implant))
            return null;

        obj_item_implantcase @case = get_case(surgeon, patient) as obj_item_implantcase;
        if (@case == null)
            return null;

        @case.imp = implant;
        await implant.forceMove(@case);
        @case.update_appearance();
        display_results(
            surgeon,
            patient,
            span_notice(I18n.T(Tx.you_place_into, implant, @case)),
            span_notice(I18n.T(Tx.places_into, surgeon, implant, @case)),
            span_notice(I18n.T(Tx.places_something_into, surgeon, @case)));
        return null;
    }

    // tg: code/modules/surgery/operations/operation_implant_removal.dm:73
    public virtual object get_case(mob_living surgeon = null, mob_living target = null)
    {
        DmList locations = Dm.list(
            surgeon.is_holding_item_of_type(typeof(obj_item_implantcase)),
            Dm.locate<obj_item_implantcase>(surgeon.loc),
            Dm.locate<obj_item_implantcase>(target.loc));

        foreach (obj_item_implantcase @case in Dm.each<obj_item_implantcase>(locations))
        {
            if (!Dm.truthy(@case.imp))
                return @case;
        }

        return null;
    }
}
