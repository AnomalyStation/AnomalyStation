// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/hunters/hunter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the fugitive hunter, a ghost woken in a pod of the hunters' ship (space cops, Russian smugglers, bounty hunters,
// psyker shikaris or MI13 agents); its backstory picks its greeting, and the Russians speak Spinwarder; its team's round end report
// grades the hunt from a badass victory (every fugitive captured alive) to a major fugitive victory. The var blocks are generated.

//The hunters!!
// tg: code/modules/antagonists/fugitive/hunters/hunter.dm:2
public partial class datum_antagonist_fugitive_hunter : datum_antagonist
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:15
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    //this isn't an actual objective because it's about round end rosters
    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:19
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective capture = await Dm.new_async<datum_objective>();
        capture.owner = owner;
        capture.explanation_text = I18n.T("Capture the fugitives in the station and put them into the bluespace capture machine on your ship.");
        Dm.append(ref objectives, capture);
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:25
    public override async DmTask greet()
    {
        switch (backstory)
        {
            case HUNTER_PACK_COPS:
                to_chat(owner, span_bolddanger(I18n.T("Justice has arrived. I am a member of the Spacepol!")));
                to_chat(owner, "<B>" + I18n.T("The criminals should be on the station, we have special huds implanted to recognize them.") + "</B>");
                to_chat(owner, "<B>" + I18n.T("As we have lost pretty much all power over these damned lawless megacorporations, it's a mystery if their security will cooperate with us.") + "</B>");
                break;
            case HUNTER_PACK_RUSSIAN:
                to_chat(owner, span_danger(I18n.T("Ay blyat. I am a space-russian smuggler! We were mid-flight when our cargo was beamed off our ship!")));
                to_chat(owner, span_danger(I18n.T("We were hailed by a man in a green uniform, promising the safe return of our goods in exchange for a favor:")));
                to_chat(owner, span_danger(I18n.T("There is a local station housing fugitives that the man is after, he wants them returned; dead or alive.")));
                to_chat(owner, span_danger(I18n.T("We will not be able to make ends meet without our cargo, so we must do as he says and capture them.")));
                break;
            case HUNTER_PACK_BOUNTY:
                to_chat(owner, span_danger(I18n.T("Time to clock in. I am a bounty hunter! We should be arriving at our mark's hideout shortly.")));
                to_chat(owner, span_danger(I18n.T("The briefing mentioned our destination was a research station. An unusual place for a target to try and lay low.")));
                to_chat(owner, span_danger(I18n.T("Our client promised us big bucks, and we intend to make good on our delivery. Let's hope this is an easy paycheck...")));
                break;
            case HUNTER_PACK_PSYKER:
                to_chat(owner, span_danger(I18n.T("GOOD EVENING, WE ARE PSYKER HUNTE- NO, PSYKER SHIKARIS!")));
                to_chat(owner, span_danger(I18n.T("A brainling hit us up on the holopad with an offer we could NOT pass up. We kidnap some fools for them, and in exchange we get a LIFETIME SUPPLY OF GORE.")));
                to_chat(owner, span_danger(I18n.T("Our gore supply has been running thin as of late -- How could we say no? The binge MUST go on!")));
                break;
            case HUNTER_PACK_MI13:
                to_chat(owner, span_danger(I18n.T("Agents, we have detected a wanted fugitive in Nanotrasen controlled space.")));
                to_chat(owner, span_danger(I18n.T("Your mission is simple. Infiltrate the facility and extract the target, dead or alive.")));
                to_chat(owner, span_danger(I18n.T("This is a stealth infiltration mission in hostile enemy territory. Be wary, and avoid being caught if possible.")));
                break;
        }

        to_chat(owner, span_bolddanger(I18n.T("You are not an antagonist in that you may kill whomever you please, but you can do anything to ensure the capture of the fugitives, even if that means going through the station.")));
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:52
    public override async DmTask create_team(datum_team new_team = null)
    {
        if (new_team == null)
        {
            foreach (datum_antagonist_fugitive_hunter H in Dm.each<datum_antagonist_fugitive_hunter>(GLOB.antagonists))
            {
                if (H.owner == null)
                    continue;
                if (H.hunter_team != null)
                {
                    hunter_team = H.hunter_team;
                    return;
                }
            }
            hunter_team = await Dm.new_async<datum_team_fugitive_hunters>();
            hunter_team.backstory = backstory;
            hunter_team.update_objectives();
            return;
        }
        if (new_team is not datum_team_fugitive_hunters)
            stack_trace(Dm.text("Wrong team type passed to [] initialization.", type), "code/modules/antagonists/fugitive/hunters/hunter.dm", 65);
        hunter_team = new_team as datum_team_fugitive_hunters;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:68
    public override object get_team()
    {
        return hunter_team;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:71
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        add_team_hud(mob_override ?? owner.current);
        if (backstory == HUNTER_PACK_RUSSIAN)
        {
            mob_living owner_mob = mob_override ?? owner.current as mob_living;
            owner_mob.grant_language(typeof(datum_language_spinwarder), source: LANGUAGE_BOUNTYHUNTER);
            owner_mob.set_active_language(typeof(datum_language_spinwarder));
        }
        return null;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:78
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living owner_mob = mob_override ?? owner.current as mob_living;
        owner_mob.remove_language(typeof(datum_language_spinwarder), source: LANGUAGE_BOUNTYHUNTER);
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter.dm:82
public partial class datum_team_fugitive_hunters : datum_team
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:85
    public virtual void update_objectives(float? initial = null)
    {
        objectives = Dm.list();
        datum_objective O = Dm.@new<datum_objective>();
        O.team = this;
        Dm.append(ref objectives, O);
    }

    /// The fugitives counted, those dead and those captured (hunter.dm:91)
    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:91
    public virtual DmList assemble_fugitive_results()
    {
        DmList fugitives_counted = Dm.list();
        DmList fugitives_dead = Dm.list();
        DmList fugitives_captured = Dm.list();
        foreach (datum_antagonist_fugitive A in Dm.each<datum_antagonist_fugitive>(GLOB.antagonists))
        {
            if (A.owner == null)
            {
                stack_trace(Dm.text("Antagonist datum without owner in GLOB.antagonists: []", A), "code/modules/antagonists/fugitive/hunters/hunter.dm", 97);
                continue;
            }
            Dm.append(fugitives_counted, A);
            if (Dm.num(A.owner.current.stat) == DEAD)
                Dm.append(fugitives_dead, A);
            if (Dm.truthy(A.is_captured))
                Dm.append(fugitives_captured, A);
        }
        //okay, check out how cool this is.
        DmList result = Dm.list();
        Dm.append(result, Dm.list(fugitives_counted));
        Dm.append(result, Dm.list(fugitives_dead));
        Dm.append(result, Dm.list(fugitives_captured));
        return result;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:106
    public virtual bool all_hunters_dead()
    {
        float dead_boys = 0;
        foreach (datum_mind hunter_mind in Dm.each_cast<datum_mind>(members))
        {
            // tg's check: a hunter counts as dead only when it is neither a human nor dead, so a dead human is alive here
            if (!(ishuman(hunter_mind.current) || Dm.num(hunter_mind.current.stat) == DEAD))
                dead_boys++;
        }
        return dead_boys >= Dm.length(members);
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:114
    public virtual int? get_result()
    {
        DmList fugitive_results = assemble_fugitive_results();
        DmList fugitives_counted = fugitive_results[1] as DmList;
        DmList fugitives_dead = fugitive_results[2] as DmList;
        DmList fugitives_captured = fugitive_results[3] as DmList;
        bool hunters_dead = all_hunters_dead();
        //this gets a little confusing so follow the comments if it helps
        if (Dm.length(fugitives_counted) == 0)
            return null;
        if (Dm.length(fugitives_captured) > 0)//any captured
        {
            if (Dm.length(fugitives_captured) == Dm.length(fugitives_counted))//if the hunters captured all the fugitives, there's a couple special wins
            {
                // DEVIATION(DV1495): tg tests the lists themselves (`!fugitives_dead`, `fugitives_dead < fugitives_counted`), which
                // never hold for a list; their lengths are compared, as the comments mean
                if (Dm.length(fugitives_dead) == 0)//specifically all of the fugitives alive
                    return FUGITIVE_RESULT_BADASS_HUNTER;
                else if (hunters_dead)//specifically all of the hunters died (while capturing all the fugitives)
                    return FUGITIVE_RESULT_POSTMORTEM_HUNTER;
                else//no special conditional wins, so just the normal major victory
                    return FUGITIVE_RESULT_MAJOR_HUNTER;
            }
            else if (!hunters_dead)//so some amount captured, and the hunters survived.
                return FUGITIVE_RESULT_HUNTER_VICTORY;
            else//so some amount captured, but NO survivors.
                return FUGITIVE_RESULT_MINOR_HUNTER;
        }
        else//from here on out, hunters lost because they did not capture any fugitive dead or alive. there are different levels of getting beat though:
        {
            if (Dm.length(fugitives_dead) == 0)//all fugitives survived
                return FUGITIVE_RESULT_MAJOR_FUGITIVE;
            else if (Dm.length(fugitives_dead) < Dm.length(fugitives_counted))//at least ANY fugitive lived
                return FUGITIVE_RESULT_FUGITIVE_VICTORY;
            else if (!hunters_dead)//all fugitives died, but none were taken in by the hunters. minor win
                return FUGITIVE_RESULT_MINOR_FUGITIVE;
            else//all fugitives died, all hunters died, nobody brought back. seems weird to not give fugitives a victory if they managed to kill the hunters but literally no progress to either goal should lead to a nobody wins situation
                return FUGITIVE_RESULT_STALEMATE;
        }
    }

    //shows the number of fugitives, but not if they won in case there is no security
    // tg: code/modules/antagonists/fugitive/hunters/hunter.dm:145
    public override object roundend_report()
    {
        if (Dm.length(members) == 0)
            return null;

        DmList result = Dm.list();

        Dm.append(result, Dm.text("<div class='panel redborder'>[]", I18n.T("...And <B>[]</B> []s tried to hunt them down!", Dm.length(members), backstory)));

        foreach (datum_mind M in Dm.each_cast<datum_mind>(members))
            Dm.append(result, Dm.text("<b>[]</b>", printplayer(M)));

        object cap = capitalize(backstory);
        switch (get_result())
        {
            case FUGITIVE_RESULT_BADASS_HUNTER://use defines
                Dm.append(result, "<span class='greentext big'>" + I18n.T("Badass [] Victory!", cap) + "</span>");
                Dm.append(result, "<B>" + I18n.T("The []s managed to capture every fugitive, alive!", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_POSTMORTEM_HUNTER:
                Dm.append(result, "<span class='greentext big'>" + I18n.T("Postmortem [] Victory!", cap) + "</span>");
                Dm.append(result, "<B>" + I18n.T("The []s managed to capture every fugitive, but all of them died! Spooky!", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_MAJOR_HUNTER:
                Dm.append(result, "<span class='greentext big'>" + I18n.T("Major [] Victory", cap) + "</span>");
                Dm.append(result, "<B>" + I18n.T("The []s managed to capture every fugitive, dead or alive.", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_HUNTER_VICTORY:
                Dm.append(result, "<span class='greentext big'>" + I18n.T("[] Victory", cap) + "</span>");
                Dm.append(result, "<B>" + I18n.T("The []s managed to capture a fugitive, dead or alive.", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_MINOR_HUNTER:
                Dm.append(result, "<span class='greentext big'>" + I18n.T("Minor [] Victory", cap) + "</span>");
                Dm.append(result, "<B>" + I18n.T("All the []s died, but managed to capture a fugitive, dead or alive.", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_STALEMATE:
                Dm.append(result, "<span class='neutraltext big'>" + I18n.T("Bloody Stalemate") + "</span>");
                Dm.append(result, "<B>" + I18n.T("Everyone died, and no fugitives were recovered!") + "</B>");
                break;
            case FUGITIVE_RESULT_MINOR_FUGITIVE:
                Dm.append(result, "<span class='redtext big'>" + I18n.T("Minor Fugitive Victory") + "</span>");
                Dm.append(result, "<B>" + I18n.T("All the fugitives died, but none were recovered!") + "</B>");
                break;
            case FUGITIVE_RESULT_FUGITIVE_VICTORY:
                Dm.append(result, "<span class='redtext big'>" + I18n.T("Fugitive Victory") + "</span>");
                Dm.append(result, "<B>" + I18n.T("A fugitive survived, and no bodies were recovered by the []s.", backstory) + "</B>");
                break;
            case FUGITIVE_RESULT_MAJOR_FUGITIVE:
                Dm.append(result, "<span class='redtext big'>" + I18n.T("Major Fugitive Victory") + "</span>");
                Dm.append(result, "<B>" + I18n.T("All of the fugitives survived and avoided capture!") + "</B>");
                break;
            default: //get_result returned null- either bugged or no fugitives showed
                Dm.append(result, "<span class='neutraltext big'>" + I18n.T("Prank Call!") + "</span>");
                Dm.append(result, "<B>" + I18n.T("[]s were called, yet there were no fugitives...?", cap) + "</B>");
                break;
        }

        Dm.append(result, "</div>");

        return result.Join("<br>");
    }
}
