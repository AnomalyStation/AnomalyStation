// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/pirate/pirate.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space pirate, a ghost woken in a sleeper of the pirates' ship. Pirates speak their own pirate tongue, share one
// crew, and the crew's one objective is to store loot worth 50,000 credits on their ship's cargo hold pad; the round end report lists
// the five most valuable exports and the total. The var blocks are generated.

// tg: code/modules/antagonists/pirate/pirate.dm:1
public partial class datum_antagonist_pirate : datum_antagonist
{
    // tg: code/modules/antagonists/pirate/pirate.dm:14
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner, "<B>" + I18n.T("The station refused to pay for your protection. Protect the ship, siphon the [] from the station, and raid it for even more loot.", MONEY_NAME) + "</B>");
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:19
    public override object get_team()
    {
        return crew;
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:22
    public override async DmTask create_team(datum_team new_team = null)
    {
        if (new_team == null)
        {
            foreach (datum_antagonist_pirate P in Dm.each<datum_antagonist_pirate>(GLOB.antagonists))
            {
                if (P.owner == null)
                {
                    stack_trace(Dm.text("Antagonist datum without owner in GLOB.antagonists: []", P), "code/modules/antagonists/pirate/pirate.dm", 26);
                    continue;
                }
                if (P.crew != null)
                {
                    crew = P.crew;
                    return;
                }
            }
            if (new_team == null)
            {
                crew = await Dm.new_async<datum_team_pirate>();
                crew.forge_objectives();
                return;
            }
        }
        if (new_team is not datum_team_pirate)
            stack_trace(Dm.text("Wrong team type passed to [] initialization.", type), "code/modules/antagonists/pirate/pirate.dm", 37);
        crew = new_team as datum_team_pirate;
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:40
    public override async DmTask on_gain()
    {
        if (crew != null)
            Dm.combine(ref objectives, crew.objectives);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:45
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        object dot = await base.apply_innate_effects(mob_override);
        mob_living owner_mob = mob_override ?? owner.current as mob_living;
        datum_language_holder holder = owner_mob.get_language_holder();
        holder.grant_language(typeof(datum_language_piratespeak), source: LANGUAGE_PIRATE);
        holder.selected_language = typeof(datum_language_piratespeak);
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:52
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living owner_mob = mob_override ?? owner.current as mob_living;
        owner_mob.remove_language(typeof(datum_language_piratespeak), source: LANGUAGE_PIRATE);
    }
}

// tg: code/modules/antagonists/pirate/pirate.dm:56
public partial class datum_team_pirate : datum_team
{
    // tg: code/modules/antagonists/pirate/pirate.dm:59
    public virtual void forge_objectives()
    {
        var getbooty = Dm.@new<datum_objective_loot>();
        getbooty.team = this;
        foreach (obj_machinery_computer_piratepad_control P in Dm.each<obj_machinery_computer_piratepad_control>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_computer_piratepad_control)) as DmList))
        {
            var A = get_area(P) as area;
            if (A is area_shuttle_pirate)
            {
                getbooty.cargo_hold = P;
                break;
            }
        }
        getbooty.update_explanation_text();
        Dm.append(ref objectives, getbooty);
        foreach (datum_mind M in Dm.each_cast<datum_mind>(members))
        {
            var P = M.has_antag_datum(typeof(datum_antagonist_pirate)) as datum_antagonist_pirate;
            if (P != null)
                Dm.combine(ref P.objectives, objectives);
        }
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:107
    public override object roundend_report()
    {
        DmList parts = Dm.list();

        Dm.append(parts, span_header(I18n.T("Space Pirates were:")));

        bool all_dead = true;
        foreach (datum_mind M in Dm.each_cast<datum_mind>(members))
        {
            if (Dm.truthy(considered_alive(M)))
                all_dead = false;
        }
        Dm.append(parts, printplayerlist(members));

        Dm.append(parts, I18n.T("Loot stolen: "));
        var L = Dm.locate<datum_objective_loot>(objectives);
        Dm.append(parts, L.loot_listing());
        Dm.append(parts, I18n.T("Total loot value : []/[] []", L.get_loot_value(), L.target_value, MONEY_NAME));

        if (Dm.truthy(L.check_completion()) && !all_dead)
            Dm.append(parts, "<span class='greentext big'>" + I18n.T("The pirate crew was successful!") + "</span>");
        else
            Dm.append(parts, "<span class='redtext big'>" + I18n.T("The pirate crew has failed.") + "</span>");

        return Dm.text("<div class='panel redborder'>[]</div>", parts.Join("<br>"));
    }
}

// tg: code/modules/antagonists/pirate/pirate.dm:74
public partial class datum_objective_loot : datum_objective
{
    // tg: code/modules/antagonists/pirate/pirate.dm:80
    public override void update_explanation_text()
    {
        if (cargo_hold != null)
        {
            var storage_area = (area)get_area(cargo_hold);
            explanation_text = I18n.T("Acquire loot and store [] of [] worth in [] cargo hold.", target_value, MONEY_NAME, storage_area.name);
        }
    }

    // Lists notable loot.
    // tg: code/modules/antagonists/pirate/pirate.dm:85
    public virtual object loot_listing()
    {
        if (cargo_hold == null || cargo_hold.total_report == null)
            return I18n.T("Nothing");
        sortTim(cargo_hold.total_report.total_value, "/proc/" + nameof(GlobalProcs.cmp_numeric_dsc), associative: TRUE);
        int count = 0;
        DmList loot_texts = Dm.list();
        foreach (datum_export E in Dm.each<datum_export>(cargo_hold.total_report.total_value))
        {
            count++;
            if (count > 5)
                break;
            Dm.append(loot_texts, E.total_printout(cargo_hold.total_report, notes: FALSE));
        }
        return loot_texts.Join(", ");
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:100
    public virtual object get_loot_value()
    {
        return cargo_hold != null ? cargo_hold.points : 0;
    }

    // tg: code/modules/antagonists/pirate/pirate.dm:103
    public override object check_completion()
    {
        return Dm.num(Dm.truthy(base.check_completion()) || Dm.num(get_loot_value()) >= target_value);
    }
}
