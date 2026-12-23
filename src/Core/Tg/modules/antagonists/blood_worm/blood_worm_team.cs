// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_team.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_team;

namespace Anomaly.Core.Tg;

// The whole file: the blood worms' team (its four objectives, the blood eaten and the times reproduced, counted through the members'
// signals, and the round-end report). The var block and the constructor are generated; the objective list is kept here.

// tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:1
public partial class datum_team_blood_worm : datum_team
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:8  var/static/list/objective_types
    private static readonly System.Collections.Immutable.ImmutableArray<Type> objective_types = System.Collections.Immutable.ImmutableArray.Create(
        typeof(datum_objective_blood_worm_kill),
        typeof(datum_objective_blood_worm_consume),
        typeof(datum_objective_blood_worm_multiply),
        typeof(datum_objective_blood_worm_conquer));

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:15
    [DmParams("starting_members")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);

        foreach (Type objective_type in objective_types)
            Dm.append(ref objectives, await Dm.new_async(objective_type));

        foreach (datum_objective objective in Dm.each<datum_objective>(objectives))
            objective.team = this;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:24
    public override async DmTask add_member(datum_mind member = null)
    {
        await base.add_member(member);
        register_member_mob(member.current);
        RegisterSignal(member, COMSIG_MIND_TRANSFERRED, nameof(on_mind_transferred));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:29
    public override async DmTask remove_member(datum_mind member = null)
    {
        UnregisterSignal(member, COMSIG_MIND_TRANSFERRED);
        unregister_member_mob(member.current);
        await base.remove_member(member);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:34
    public virtual void on_mind_transferred(datum_mind member = null, mob previous_body = null)
    {
        unregister_member_mob(previous_body);
        register_member_mob(member.current);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:39
    public virtual void register_member_mob(mob member_mob = null)
    {
        if (member_mob == null)
            return;

        RegisterSignal(member_mob, COMSIG_BLOOD_WORM_CONSUMED_BLOOD, nameof(on_blood_worm_consumed_blood));
        RegisterSignal(member_mob, COMSIG_BLOOD_WORM_REPRODUCED, nameof(on_blood_worm_reproduced));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:46
    public virtual void unregister_member_mob(mob member_mob = null)
    {
        if (member_mob == null)
            return;

        UnregisterSignal(member_mob, Dm.list(COMSIG_BLOOD_WORM_CONSUMED_BLOOD, COMSIG_BLOOD_WORM_REPRODUCED));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:53
    public virtual void on_blood_worm_consumed_blood(mob_living_basic_blood_worm worm = null, float normal_blood_amount = 0, float synth_blood_amount = 0, float total_blood_amount = 0)
    {
        blood_consumed_total += normal_blood_amount;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:57
    public virtual void on_blood_worm_reproduced(mob_living_basic_blood_worm worm = null)
    {
        times_reproduced_total++;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:60
    public override object roundend_report()
    {
        DmList report = Dm.list();

        Dm.append(ref report, span_header(Dm.text("\\The []:", name)));
        Dm.append(ref report, printplayerlist(members));

        if (Dm.truthy(Dm.length(objectives)))
        {
            Dm.append(ref report, span_header(I18n.T(Tx.their_collective_goals)));
            Dm.append(ref report, print_objective_list());
        }

        Dm.append(ref report, "");

        Dm.append(ref report, Dm.truthy(did_we_win()) ? span_greentext(Dm.text("The [] were successful!", name)) : span_redtext(Dm.text("The [] have failed!", name)));

        return Dm.text("<div class='panel redborder'>[]</div>", report.Join("<br>"));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:76
    public virtual object print_objective_list()
    {
        DmList result = Dm.list();
        for (int i = 1; i <= Dm.length(objectives); i++)
        {
            datum_objective objective = objectives[i] as datum_objective;
            Dm.append(ref result, Dm.text("<B>Objective #[]</B>: [] []", i, objective.explanation_text, objective.get_roundend_success_suffix()));
        }
        return result;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_team.dm:82
    public virtual object did_we_win()
    {
        foreach (datum_objective objective in Dm.each<datum_objective>(objectives))
        {
            if (!Dm.truthy(objective.check_completion()))
                return FALSE;
        }
        return TRUE;
    }
}
