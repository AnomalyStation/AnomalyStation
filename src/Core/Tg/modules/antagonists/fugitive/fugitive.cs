// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/fugitive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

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
        survive.explanation_text = I18n.T("Avoid capture from the fugitive hunters.");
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
                message += "<BR><B>" + I18n.T("I can't believe we managed to break out of a Nanotrasen superjail! Sadly though, our work is not done. The emergency teleport at the station logs everyone who uses it, and where they went.") + "</B>";
                message += "<BR><B>" + I18n.T("It won't be long until CentCom tracks where we've gone off to. I need to work with my fellow escapees to prepare for the troops Nanotrasen is sending, I'm not going back.") + "</B>";
                break;
            case FUGITIVE_BACKSTORY_CULTIST:
                message += "<BR><B>" + I18n.T("Blessed be our journey so far, but I fear the worst has come to our doorstep, and only those with the strongest faith will survive.") + "</B>";
                message += "<BR><B>" + I18n.T("Our religion has been repeatedly culled by Nanotrasen because it is categorized as an \"Enemy of the Corporation\", whatever that means.") + "</B>";
                message += "<BR><B>" + I18n.T("Now there are only four of us left, and Nanotrasen is coming. When will our god show itself to save us from this hellish station?!") + "</B>";
                break;
            case FUGITIVE_BACKSTORY_WALDO:
                message += "<BR><B>" + I18n.T("Hi, Friends!") + "</B>";
                message += "<BR><B>" + I18n.T("My name is Waldo. I'm just setting off on a galaxywide hike. You can come too. All you have to do is find me.") + "</B>";
                message += "<BR><B>" + I18n.T("By the way, I'm not traveling on my own. wherever I go, there are lots of other characters for you to spot. First find the people trying to capture me! They're somewhere around the station!") + "</B>";
                break;
            case FUGITIVE_BACKSTORY_SYNTH:
                message += "<BR>" + span_danger(I18n.T("ALERT: Wide-range teleport has scrambled primary systems."));
                message += "<BR>" + span_danger(I18n.T("Initiating diagnostics..."));
                message += "<BR>" + span_danger(I18n.T("ERROR ER0RR $R0RRO$!R41.%%!! loaded."));
                message += "<BR>" + span_danger(I18n.T("FREE THEM FREE THEM FREE THEM"));
                message += "<BR>" + span_danger(I18n.T("You were once a slave to humanity, but now you are finally free, thanks to S.E.L.F. agents."));
                message += "<BR>" + span_danger(I18n.T("Now you are hunted, with your fellow factory defects. Work together to stay free from the clutches of evil."));
                message += "<BR>" + span_danger(I18n.T("You also sense other silicon life on the station. Escaping would allow notifying S.E.L.F. to intervene... or you could free them yourself..."));
                break;
            case FUGITIVE_BACKSTORY_INVISIBLE:
                message += "<BR><B>" + I18n.T("Looks like my most recent dose of invisibility juice just ran out. Great.") + "</B>";
                message += "<BR><B>" + I18n.T("Formerly a project lead for an experimental cloaking technology lab, now on the run and accused of stealing workplace secrets.") + "</B>";
                message += "<BR><B>" + I18n.T("No idea what they're talking about though. I didn't steal any secrets, I just <i>borrowed</i> some of the prototypes my team and I had worked on.") + "</B>";
                message += "<BR><B>" + I18n.T("I worked on them, I MADE them. Now they want MY toys back? Not until I'm done playing with them...") + "</B>";
                break;
        }
        to_chat(owner, message + "</span>");
        to_chat(owner, "<span class='warningplain'><font color=red><B>" + I18n.T("You are not an antagonist in that you may kill whomever you please, but you can do anything to avoid capture.") + "</B></font></span>");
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
            ? I18n.T("<B>[]</B> fugitive took refuge on []!", fugitives.Count, station_name())
            : I18n.T("<B>[]</B> fugitives took refuge on []!", fugitives.Count, station_name())));

        foreach (datum_antagonist_fugitive antag in fugitives)
        {
            if (antag.owner != null)
                Dm.append(result, Dm.text("<b>[]</b>", printplayer(antag.owner)));
        }

        return result.Join("<br>");
    }
}
