// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/fugitive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_fugitive_fugitive;

namespace Anomaly.Core.Tg;

// The whole file: the fugitive, a ghost who arrives on the station on the run from the hunters the Fugitive ruleset sends after it
// ten minutes later; its backstory (a prison escapee, a cultist of Yalp Elor, Waldo, a factory error synth or the invisible man)
// picks its greeting and its outfit; its team's round end report lists the fugitives. The var blocks are generated.

// tg: code/modules/antagonists/fugitive/fugitive.dm:2
public partial class datum_antagonist_fugitive : datum_antagonist
{
    // tg: code/modules/antagonists/fugitive/fugitive.dm:17
    public override async DmTask<object> get_preview_icon()
    {
        //start with prisoner at the front
        icon final_icon = await render_preview_outfit(preview_outfit) as icon;

        //then to the left add cultists of yalp elor
        final_icon.Blend(await make_background_fugitive_icon(typeof(datum_outfit_yalp_cultist)), ICON_UNDERLAY, -8, 0);
        //to the right add waldo (we just had to, okay?)
        final_icon.Blend(await make_background_fugitive_icon(typeof(datum_outfit_waldo)), ICON_UNDERLAY, 8, 0);

        final_icon.Scale(64, 64);

        return finish_preview_icon(final_icon);
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:30
    public virtual async DmTask<icon> make_background_fugitive_icon(object fugitive_fit = null)
    {
        mob_living_carbon_human_dummy_consistent fugitive = await Dm.new_async<mob_living_carbon_human_dummy_consistent>();

        icon fugitive_icon = await render_preview_outfit(fugitive_fit, fugitive) as icon;
        // change_opacity(0.5): the alpha channel halved
        fugitive_icon.MapColors(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0.5f, 0, 0, 0, 0);
        qdel(fugitive);

        return fugitive_icon;
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:39
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
        owner.set_assigned_role(SSjob.get_job_type(typeof(datum_job_fugitive)) as datum_job);
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:44
    public override async DmTask on_removal()
    {
        await base.on_removal();
        owner?.set_assigned_role(SSjob.get_job_type(typeof(datum_job_unassigned)) as datum_job);
    }

    //this isn't the actual survive objective because it's about who in the team survives
    // tg: code/modules/antagonists/fugitive/fugitive.dm:48
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective survive = await Dm.new_async<datum_objective>();
        survive.owner = owner;
        survive.explanation_text = I18n.T(Tx.avoid_capture_from_the_fugitive_hunters);
        Dm.append(ref objectives, survive);
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:54
    public override async DmTask greet()
    {
        await base.greet();
        string message = "<span class='warningplain'>";
        switch (backstory)
        {
            case FUGITIVE_BACKSTORY_PRISONER:
                message += "<BR><B>" + I18n.T(Tx.i_cant_believe_we_managed_to_break) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.it_wont_be_long_until_centcom_tracks) + "</B>";
                break;
            case FUGITIVE_BACKSTORY_CULTIST:
                message += "<BR><B>" + I18n.T(Tx.blessed_be_our_journey_so_far_but) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.our_religion_has_been_repeatedly_culled) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.now_there_are_only_four_of_us) + "</B>";
                break;
            case FUGITIVE_BACKSTORY_WALDO:
                message += "<BR><B>" + I18n.T(Tx.hi_friends) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.my_name_is_waldo_im_just_setting) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.by_the_way_im_not_traveling_on) + "</B>";
                break;
            case FUGITIVE_BACKSTORY_SYNTH:
                message += "<BR>" + span_danger(I18n.T(Tx.alert_wide_range_teleport_has_scrambled));
                message += "<BR>" + span_danger(I18n.T(Tx.initiating_diagnostics));
                message += "<BR>" + span_danger(I18n.T(Tx.error_er0rr_r0rro_r41_loaded));
                message += "<BR>" + span_danger(I18n.T(Tx.free_them_free_them_free_them));
                message += "<BR>" + span_danger(I18n.T(Tx.you_were_once_a_slave_to_humanity));
                message += "<BR>" + span_danger(I18n.T(Tx.now_you_are_hunted_with_your_fellow));
                message += "<BR>" + span_danger(I18n.T(Tx.you_also_sense_other_silicon_life_on));
                break;
            case FUGITIVE_BACKSTORY_INVISIBLE:
                message += "<BR><B>" + I18n.T(Tx.looks_like_my_most_recent_dose_of) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.formerly_a_project_lead_for_an_experimen) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.no_idea_what_theyre_talking_about_though) + "</B>";
                message += "<BR><B>" + I18n.T(Tx.i_worked_on_them_i_made_them) + "</B>";
                break;
        }
        to_chat(owner, message + "</span>");
        to_chat(owner, "<span class='warningplain'><font color=red><B>" + I18n.T(Tx.you_are_not_an_antagonist_in_that) + "</B></font></span>");
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:86
    public override async DmTask create_team(datum_team new_team = null)
    {
        if (new_team == null)
        {
            foreach (datum_antagonist_fugitive H in Dm.each<datum_antagonist_fugitive>(GLOB.antagonists))
            {
                if (H.owner == null)
                    continue;
                if (H.fugitive_team != null)
                {
                    fugitive_team = H.fugitive_team;
                    return;
                }
            }
            fugitive_team = await Dm.new_async<datum_team_fugitive>();
            return;
        }
        if (new_team is not datum_team_fugitive)
            stack_trace(Dm.text("Wrong team type passed to [] initialization.", type), "code/modules/antagonists/fugitive/fugitive.dm", 97);
        fugitive_team = new_team as datum_team_fugitive;
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:100
    public override object get_team()
    {
        return fugitive_team;
    }

    // tg: code/modules/antagonists/fugitive/fugitive.dm:103
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        add_team_hud(mob_override ?? owner.current);
        return null;
    }
}

// tg: code/modules/antagonists/fugitive/fugitive.dm:106
public partial class datum_team_fugitive : datum_team
{
    //shows the number of fugitives, but not if they won in case there is no security
    // tg: code/modules/antagonists/fugitive/fugitive.dm:106
    public override object roundend_report()
    {
        var fugitives = new List<datum_antagonist_fugitive>();
        foreach (datum_antagonist_fugitive fugitive_antag in Dm.each<datum_antagonist_fugitive>(GLOB.antagonists))
        {
            if (fugitive_antag.owner == null)
                continue;
            fugitives.Add(fugitive_antag);
        }
        if (fugitives.Count == 0)
            return null;

        DmList result = Dm.list();

        Dm.append(result, Dm.text("<div class='panel redborder'>[]", fugitives.Count == 1
            ? I18n.T(Tx.fugitive_took_refuge_on, fugitives.Count, station_name())
            : I18n.T(Tx.fugitives_took_refuge_on, fugitives.Count, station_name())));

        foreach (datum_antagonist_fugitive antag in fugitives)
        {
            if (antag.owner != null)
                Dm.append(result, Dm.text("<b>[]</b>", printplayer(antag.owner)));
        }

        return result.Join("<br>");
    }
}
