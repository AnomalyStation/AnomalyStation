// Translated from tgstation (snapshot 1d99bd7f): code/modules/paperwork/paperwork.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_paperwork_paperwork;

namespace Anomaly.Core.Tg;

// The whole file (gaps S3, D298). The documents are made by the paperwork event and sold by cargo (P4): until then they come from
// the ancient paperwork folder and the photocopier. The var blocks are generated.

/**
 * # Paperwork
 *
 * Paperwork documents that can be stamped by their associated stamp to provide a bonus to cargo.
 *
 * Paperwork documents are a cargo item meant to provide the opportunity to make money.
 * Each piece of paperwork has its own associated stamp it needs to be stamped with. Selling a
 * properly stamped piece of paperwork will provide a cash bonus to the cargo budget. If a document is
 * not properly stamped it will instead drain a small stipend from the cargo budget.
 *
 */
// tg: code/modules/paperwork/paperwork.dm:13
public partial class obj_item_paperwork : obj_item
{
    // tg: code/modules/paperwork/paperwork.dm:41
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc = span_notice(I18n.T(Tx.as_you_sift_through_the_papers_you));
        return dot;
    }

    // tg: code/modules/paperwork/paperwork.dm:46
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (!istype(tool, typeof(obj_item_stamp)))
            return NONE;

        if (Dm.truthy(stamped))
            return ITEM_INTERACT_BLOCKING;

        if (istype(tool, stamp_requested))
        {
            add_stamp();
            to_chat(user, span_notice(I18n.T(Tx.you_skim_through_the_papers_until_you)));
            return ITEM_INTERACT_SUCCESS;
        }

        datum_action_item_action_chameleon_change_stamp stamp_action = Dm.locate<datum_action_item_action_chameleon_change_stamp>(tool.actions);
        if (stamp_action == null)
        {
            to_chat(user, span_warning(I18n.T(Tx.you_hunt_through_the_papers_for_somewher, tool)));
            return ITEM_INTERACT_BLOCKING;
        }

        to_chat(user, span_notice(I18n.T(Tx.morphs_into_the_appropriate_stamp_which, tool)));
        await stamp_action.update_look(stamp_requested as Type);
        add_stamp();
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/paperwork/paperwork.dm:69
    public override async DmTask<object> examine_more(mob user = null)
    {
        object dot = await base.examine_more(user);

        if (ishuman(user))
        {
            mob_living_carbon_human viewer = (mob_living_carbon_human)user;
            if (stamp_job != null && istype(viewer.mind?.assigned_role, stamp_job)) //Examining the paperwork as the proper job gets you some bonus details
                Dm.append(ref dot, detailed_desc);
            else
            {
                if (Dm.truthy(stamped))
                    Dm.append(ref dot, span_info(I18n.T(Tx.it_looks_like_these_documents_have_alrea)));
                else
                {
                    object title = stamp_job == null ? null : Dm.initial(stamp_job, (datum_job j) => j.title);
                    Dm.append(ref dot, span_info(I18n.T(Tx.trying_to_read_through_it_makes_your, title)));
                }
            }
        }
        return dot;
    }

    // tg: code/modules/paperwork/paperwork.dm:84
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        user.visible_message(span_suicide(I18n.T(Tx.begins_insulting_the_inefficiency_of_pap, user, user.p_theyre())));

        obj_item_paper new_paper = Dm.@new<obj_item_paper>(get_turf(this));
        turf turf_to_throw_at = get_ranged_target_turf(get_turf(this), pick(GLOB.alldirs)) as turf;
        await new_paper.throw_at(turf_to_throw_at, 2);

        obj_item_bodypart BP = user.get_bodypart(pick(BODY_ZONE_HEAD) as string) as obj_item_bodypart;
        if (BP != null && Dm.truthy(await BP.dismember()))
            new_paper.visible_message(span_alert(I18n.T(Tx.the_launches_a_sheet_of_paper_instantly, this, user)));
        else
        {
            user.visible_message(span_suicide(I18n.T(Tx.panics_and_starts_choking_to_death, user)));
            return OXYLOSS;
        }

        return MANUAL_SUICIDE;
    }

    /**
     * Adds the stamp overlay and sets "stamped" to true
     *
     * Adds the stamp overlay to a piece of paperwork, and sets "stamped" to true.
     * Handled as a proc so that an object may be marked as "stamped" even when a stamp isn't present (like the photocopier)
     */
    // tg: code/modules/paperwork/paperwork.dm:108
    public virtual void add_stamp()
    {
        stamp_overlay = mutable_appearance(Dm.resource("icons/obj/service/bureaucracy.dmi"), stamp_icon) as mutable_appearance;
        add_overlay(stamp_overlay);
        stamped = TRUE;
    }

    /**
     * Copies the requested stamp, associated job, and associated icon of a given paperwork type
     *
     * Copies the stamp/job related info of a given paperwork type to the object
     * Used to mutate photocopied/ancient paperwork into behaving like their subtype counterparts without the extra details
     */
    // tg: code/modules/paperwork/paperwork.dm:119  (paperwork_type is object, Appendix A: the ancient paperwork passes a typepath, the
    // photocopier an instance; initial() reads either)
    public virtual void copy_stamp_info(object paperwork_type = null)
    {
        stamp_requested = Dm.initial(paperwork_type, (obj_item_paperwork p) => p.stamp_requested);
        stamp_job = Dm.initial(paperwork_type, (obj_item_paperwork p) => p.stamp_job);
        stamp_icon = Dm.initial(paperwork_type, (obj_item_paperwork p) => p.stamp_icon);
    }
}

//HEAD OF STAFF DOCUMENTS

// tg: code/modules/paperwork/paperwork.dm:126
public partial class obj_item_paperwork_cargo : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:131
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.the_papers_are_a_mess_of_shipping));
        detailed_desc += span_info(I18n.T(Tx.by_the_looks_of_it_theres_nothing));
        detailed_desc += span_info(I18n.T(Tx.the_priority_request_reason_field_is_scr));
        detailed_desc += span_info(I18n.T(Tx.despite_how_disorganized_the_documents_a));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:139
public partial class obj_item_paperwork_security : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:144
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.the_stack_of_documents_is_related_to));
        detailed_desc += span_info(I18n.T(Tx.the_document_requests_that_you_review_a));
        detailed_desc += span_info(I18n.T(Tx.the_case_file_details_accusations_agains));
        detailed_desc += span_info(I18n.T(Tx.what_a_bunch_of_crap_the_security));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:152
public partial class obj_item_paperwork_service : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:157
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.you_begin_scanning_over_the_document_thi));
        detailed_desc += span_info(I18n.T(Tx.looks_like_a_nearby_station_has_sent));
        detailed_desc += span_info(I18n.T(Tx.the_reason_listed_for_the_request_seems));
        detailed_desc += span_info(I18n.T(Tx.a_maximum_priority_request_like_this_is));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:165
public partial class obj_item_paperwork_medical : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:170
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.the_stack_of_documents_appears_to_be));
        detailed_desc += span_info(I18n.T(Tx.skipping_to_the_end_of_the_report));
        detailed_desc += span_info(I18n.T(Tx.the_specimen_had_been_exposed_to_radiati));
        detailed_desc += span_info(I18n.T(Tx.regardless_the_autopsy_results_look_like));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:179
public partial class obj_item_paperwork_engineering : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:184
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.these_papers_are_a_power_output_report));
        detailed_desc += span_info(I18n.T(Tx.checking_the_logs_you_notice_the_energy));
        detailed_desc += span_info(I18n.T(Tx.clearly_the_stations_engineering_departm));
        detailed_desc += span_info(I18n.T(Tx.damn_thats_impressive_stuff_you_should_p));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:192
public partial class obj_item_paperwork_research : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:197
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.the_documents_detail_the_results_of_a));
        detailed_desc += span_info(I18n.T(Tx.as_you_read_further_you_realize_somethin));
        detailed_desc += span_info(I18n.T(Tx.if_your_math_is_correct_this_explosion));
        detailed_desc += span_info(I18n.T(Tx.regardless_theyre_still_perfectly_usable));
        return dot;
    }
}

// tg: code/modules/paperwork/paperwork.dm:205
public partial class obj_item_paperwork_captain : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:210
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc += span_info(I18n.T(Tx.the_documents_are_an_unsigned_correspond));
        detailed_desc += span_info(I18n.T(Tx.it_seems_to_be_a_standard_check));
        detailed_desc += span_info(I18n.T(Tx.the_message_repeatedly_asserts_that_the));
        detailed_desc += span_info(I18n.T(Tx.everything_checks_out_you_should_probabl));
        return dot;
    }
}

//Photocopied paperwork. These are created when paperwork, whether stamped or otherwise, is printed. If it is stamped, it can be sold to cargo at the risk of the paperwork not being accepted (which takes a small fee from cargo).
//If it is unstamped it will lose you money like normal, unless it has been marked with a VOID stamp
// tg: code/modules/paperwork/paperwork.dm:220
public partial class obj_item_paperwork_photocopy : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:227
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc = span_notice(I18n.T(Tx.the_print_job_on_this_paperwork_has));
        return dot;
    }

    // tg: code/modules/paperwork/paperwork.dm:232
    public override async DmTask<object> examine_more(mob user = null)
    {
        object dot = await base.examine_more(user);

        if (Dm.truthy(stamped))
        {
            if (Dm.truthy(voided))
                Dm.append(ref dot, span_notice(I18n.T(Tx.it_looks_like_its_been_marked_as)));
            else
                Dm.append(ref dot, span_notice(I18n.T(Tx.the_stamp_on_the_front_appears_to)));
        }
        else
            Dm.append(ref dot, span_notice(I18n.T(Tx.these_appear_to_just_be_a_photocopy)));
        return dot;
    }

    // tg: code/modules/paperwork/paperwork.dm:244
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (!istype(tool, typeof(obj_item_stamp_void)) || Dm.truthy(stamped) || Dm.truthy(voided))
            return await base.item_interaction(user, tool, modifiers, __extra);
        to_chat(user, span_notice(I18n.T(Tx.you_plant_the_firmly_onto_the_front, tool)));
        stamp_overlay = mutable_appearance(Dm.resource("icons/obj/service/bureaucracy.dmi"), "paper_stamp-void") as mutable_appearance;
        add_overlay(stamp_overlay);
        voided = TRUE;
        stamped = TRUE; //It won't get you any money, but it also can't LOSE you money now.
        return ITEM_INTERACT_SUCCESS;
    }
}

//Ancient paperwork is a subtype of paperwork, meant to be used for any paperwork not spawned by the event.
//It doesn't have any of the flavor text that the event ones spawn with.
// tg: code/modules/paperwork/paperwork.dm:258
public partial class obj_item_paperwork_ancient : obj_item_paperwork
{
    // tg: code/modules/paperwork/paperwork.dm:262
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        detailed_desc = span_notice(I18n.T(Tx.its_impossible_to_really_tell_how_old));

        //Make the ancient paperwork function like one of the main types
        if (Initialize__paperwork_to_use == null)
        {
            Initialize__paperwork_to_use = subtypesof(typeof(obj_item_paperwork)) as DmList;
            Initialize__paperwork_to_use.Remove(Dm.list(typeof(obj_item_paperwork_ancient), typeof(obj_item_paperwork_photocopy))); //Get rid of the uncopiable paperwork types
        }

        object paperwork_type = pick(Initialize__paperwork_to_use);
        copy_stamp_info(paperwork_type);
        return dot;
    }

    // tg: code/modules/paperwork/paperwork.dm:267  Initialize's var/static/list/paperwork_to_use (rules 10.6)
    private static ref DmList Initialize__paperwork_to_use => ref TgState.Current.obj_item_paperwork_ancient__Initialize__paperwork_to_use;
}

public sealed partial class TgState
{
    // tg: code/modules/paperwork/paperwork.dm:267  /obj/item/paperwork/ancient/Initialize's var/static/list/paperwork_to_use (made on the first call)
    internal DmList obj_item_paperwork_ancient__Initialize__paperwork_to_use;
}
