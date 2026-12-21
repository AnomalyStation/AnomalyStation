// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The cult's two objectives: sacrifice a crewmember, then summon Nar'Sie. The var blocks are generated.

// tg: code/modules/antagonists/cult/cult_objectives.dm:3
public partial class datum_objective_sacrifice : datum_objective
{
    private const int SUMMON_POSSIBILITIES = 3;

    /// Unregister signals from the old target so it doesn't cause issues when sacrificed of when a new target is found.
    // tg: code/modules/antagonists/cult/cult_objectives.dm:8
    public virtual void clear_sacrifice()
    {
        if (target == null)
            return;
        UnregisterSignal(target, COMSIG_MIND_TRANSFERRED);
        if (target.current != null)
            UnregisterSignal(target.current, Dm.list(COMSIG_QDELETING, COMSIG_MOB_MIND_TRANSFERRED_INTO));
        target = null;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:17
    public override async DmTask<object> find_target(object dupe_search_range = null, DmList blacklist = null)
    {
        clear_sacrifice();
        if (team is not datum_team_cult cult)
            return null;
        DmList target_candidates = Dm.list();
        foreach (mob_living_carbon_human player in Dm.each<mob_living_carbon_human>(GLOB.player_list))
        {
            if (player.mind != null && !Dm.truthy(IS_CULTIST(player)) && !Dm.truthy(is_convertable_to_cult(player)) && !Dm.eq(player.stat, DEAD) && Dm.truthy(is_station_level((player.loc as atom)?.z ?? 0)))
                Dm.append(ref target_candidates, player.mind);
        }
        if (target_candidates.len == 0)
        {
            message_admins("Cult Sacrifice: Could not find unconvertible target, checking for convertible target.");
            foreach (mob_living_carbon_human player in Dm.each<mob_living_carbon_human>(GLOB.player_list))
            {
                if (player.mind != null && !Dm.truthy(IS_CULTIST(player)) && !Dm.eq(player.stat, DEAD) && Dm.truthy(is_station_level((player.loc as atom)?.z ?? 0)))
                    Dm.append(ref target_candidates, player.mind);
            }
        }
        list_clear_nulls(target_candidates);
        if (target_candidates.len > 0)
        {
            target = pick(target_candidates) as datum_mind;
            update_explanation_text();
            // Register a bunch of signals to both the target mind and its body
            // to stop cult from softlocking everytime the target is deleted before being actually sacrificed.
            RegisterSignal(target, COMSIG_MIND_TRANSFERRED, nameof(on_mind_transfer));
            RegisterSignal(target.current, COMSIG_QDELETING, nameof(on_target_body_del));
            RegisterSignal(target.current, COMSIG_MOB_MIND_TRANSFERRED_INTO, nameof(on_possible_mindswap));
        }
        else
        {
            message_admins("Cult Sacrifice: Could not find unconvertible or convertible target. WELP!");
            sacced = TRUE; // Prevents another hypothetical softlock. This basically means every PC is a cultist.
        }
        if (!Dm.truthy(sacced))
            await cult.make_image(this);
        foreach (datum_mind mind in Dm.each<datum_mind>(cult.members))
        {
            if (mind.current != null)
            {
                mind.current.clear_alert("bloodsense");
                mind.current.throw_alert("bloodsense", typeof(atom_movable_screen_alert_bloodsense));
            }
        }
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:48
    public virtual object on_target_body_del(object source = null)
    {
        Waiting.Detach(find_target());
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:53
    public virtual object on_mind_transfer(object source = null, mob previous_body = null)
    {
        //If, for some reason, the mind was transferred to a ghost (better safe than sorry), find a new target.
        if (!isliving(target.current))
        {
            Waiting.Detach(find_target());
            return null;
        }
        UnregisterSignal(previous_body, Dm.list(COMSIG_QDELETING, COMSIG_MOB_MIND_TRANSFERRED_INTO));
        RegisterSignal(target.current, COMSIG_QDELETING, nameof(on_target_body_del));
        RegisterSignal(target.current, COMSIG_MOB_MIND_TRANSFERRED_INTO, nameof(on_possible_mindswap));
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:62
    public virtual object on_possible_mindswap(object source = null, params object[] __extra)
    {
        UnregisterSignal(target.current, Dm.list(COMSIG_QDELETING, COMSIG_MOB_MIND_TRANSFERRED_INTO));
        //we check if the mind is bodyless only after mindswap shenanigans to avoid issues.
        _addtimer(Dm.@new<datum_callback>(this, nameof(do_we_have_a_body)), 0, file: "code/modules/antagonists/cult/cult_objectives.dm", line: 65);
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:67
    public virtual async DmTask do_we_have_a_body()
    {
        if (target.current == null) //The player was ghosted and the mind isn't probably going to be transferred to another mob at this point.
        {
            await find_target();
            return;
        }
        RegisterSignal(target.current, COMSIG_QDELETING, nameof(on_target_body_del));
        RegisterSignal(target.current, COMSIG_MOB_MIND_TRANSFERRED_INTO, nameof(on_possible_mindswap));
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:75
    public override object check_completion()
    {
        return Dm.truthy(sacced) ? sacced : completed;
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:78
    public override void update_explanation_text()
    {
        if (target != null)
            explanation_text = I18n.T("Sacrifice [], the [] via invoking an Offer rune with [] on it and three acolytes around it.", target, target.assigned_role.title, target.p_them());
        else
            explanation_text = I18n.T("The veil has already been weakened here, proceed to the final objective.");
    }
}

// tg: code/modules/antagonists/cult/cult_objectives.dm:85
public partial class datum_objective_eldergod : datum_objective
{
    // tg: code/modules/antagonists/cult/cult_objectives.dm:90
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        int sanity = 0;
        while (summon_spots.len < 3 && sanity < 100)
        {
            var summon_area = pick(Dm.sub(GLOB.areas, summon_spots)) as area;
            if (summon_area != null && Dm.truthy(is_station_level(summon_area.z)) && Dm.truthy(Dm.bitand(summon_area.area_flags, VALID_TERRITORY)))
                Dm.append(ref summon_spots, summon_area);
            sanity++;
        }
        update_explanation_text();
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:99
    public override void update_explanation_text()
    {
        explanation_text = I18n.T("Summon Nar'Sie by invoking the rune 'Summon Nar'Sie'. The summoning can only be accomplished in [] - where the veil is weak enough for the ritual to begin.", english_list(summon_spots));
    }

    // tg: code/modules/antagonists/cult/cult_objectives.dm:102
    public override object check_completion()
    {
        if (Dm.truthy(killed))
            return CULT_NARSIE_KILLED; // You failed so hard that even the code went backwards.
        return Dm.truthy(summoned) ? summoned : completed;
    }
}
