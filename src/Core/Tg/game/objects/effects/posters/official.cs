// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/posters/official.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_effects_posters_official;

namespace Anomaly.Core.Tg;

// The official posters are data (their var blocks are generated); the procs of the file are the "Plasma and the Body" poster's closer
// look at its text, and the "No ERP" poster's: once in a hundred rips, or on April Fools' Day, it peels off to show "Yes ERP" beneath
// it (and back again).

// tg: code/game/objects/effects/posters/official.dm:254
public partial class obj_structure_sign_poster_official_no_erp : obj_structure_sign_poster_official
{
    // tg: code/game/objects/effects/posters/official.dm:261
    public override async DmTask tear_poster(mob user = null)
    {
        if (prob(99) && !Dm.truthy(check_holidays(APRIL_FOOLS)))
        {
            await base.tear_poster(user);
            return;
        }

        visible_message(span_notice(I18n.T(Tx.rips_in_a_single_decisive_motion_reveali, user, this)));
        playsound(this, Dm.resource("sound/items/poster/poster_ripped.ogg"), 100, TRUE);
        if (Dm.truthy(corrupted))
        {
            name = Dm.initial(type, (obj_structure_sign_poster_official_no_erp p) => p.name);
            desc = Dm.initial(type, (obj_structure_sign_poster_official_no_erp p) => p.desc);
            icon_state = Dm.initial(type, (obj_structure_sign_poster_official_no_erp p) => p.icon_state);
            corrupted = FALSE;
        }
        else
        {
            name = "Yes ERP";
            desc = "This poster reminds the crew that Enterprise Resource Planning is both effective and critical for the station's operations.";
            icon_state = "yes_erp";
            corrupted = TRUE;
        }
    }
}

// tg: code/game/objects/effects/posters/official.dm:309
public partial class obj_structure_sign_poster_official_plasma_effects : obj_structure_sign_poster_official
{
    // tg: code/game/objects/effects/posters/official.dm:314
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.plasma_scientific_name_amenthium_is_clas)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.plasma_is_known_to_cross_the_blood)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.in_small_doses_plasma_induces_confusion)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.in_individuals_with_chronic_exposure_sev)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.it_is_recommended_that_all_individuals_i)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.for_more_information_please_check_with_t)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.nanotrasen_always_looking_after_your_hea)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/official.dm:347
public partial class obj_structure_sign_poster_official_jim_nortons : obj_structure_sign_poster_official
{
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.from_our_roots_in_trois_rivi_res)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.so_stop_by_jims_today_have_a)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.jim_nortons_qu_b_cois_coffee_toujours)));
        return dot;
    }
}
