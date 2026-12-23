// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/separatist/objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_separatist_objectives;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/separatist/objectives.dm:7
public partial class datum_objective_destroy_nation : datum_objective
{
    // tg: code/modules/antagonists/separatist/objectives.dm:7
    [DmParams("text", "target_department")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        target_team = Dm.arg(__extra, 1) as datum_team_nation;
        update_explanation_text();
    }

    // tg: code/modules/antagonists/separatist/objectives.dm:12
    public override object Destroy(float? force = null)
    {
        target_team = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/separatist/objectives.dm:17
    public override void update_explanation_text()
    {
        base.update_explanation_text();
        explanation_text = target_team != null ? I18n.T(Tx.make_sure_no_member_of_nation_escapes, target_team, target_team.department.department_name) : I18n.T(Tx.free_objective);
    }

    // tg: code/modules/antagonists/separatist/objectives.dm:24
    public override object check_completion()
    {
        if (target_team == null)
            return TRUE;
        foreach (var separatist in Dm.each<datum_antagonist_separatist>(GLOB.antagonists))
        {
            if (separatist.nation.department != target_team.department)
                continue;
            var target = separatist.owner;
            if (target != null && Dm.truthy(considered_alive(target)) && (Dm.truthy(target.current.onCentCom()) || Dm.truthy(target.current.onSyndieBase())))
                return FALSE;
        }
        return TRUE;
    }
}

// tg: code/modules/antagonists/separatist/objectives.dm:38
public partial class datum_objective_separatist_fluff : datum_objective
{
    // tg: code/modules/antagonists/separatist/objectives.dm:38
    [DmParams("text", "nation_name")]
    public override async DmTask New(params object[] __extra)
    {
        object nation_name = Dm.arg(__extra, 1);
        explanation_text = Dm.str(pick(Dm.list(
            I18n.T(Tx.the_rest_of_the_station_must_be, nation_name),
            I18n.T(Tx.make_statues_everywhere_of_your_glorious, nation_name),
            I18n.T(Tx.must_be_absolutely_blinged_out, nation_name),
            I18n.T(Tx.damage_as_much_of_the_station_as, nation_name),
            I18n.T(Tx.heavily_reinforce_against_the_dangers_of, nation_name),
            I18n.T(Tx.make_sure_is_fully_off_the_grid, nation_name),
            I18n.T(Tx.use_a_misaligned_teleporter_to_make_you, nation_name),
            I18n.T(Tx.save_the_station_when_it_needs_you, nation_name),
            I18n.T(Tx.arm_up_the_citizens_of_have_a, nation_name))));
        await base.New(__extra);
    }

    // tg: code/modules/antagonists/separatist/objectives.dm:52
    public override object check_completion() => TRUE;
}

// tg: code/modules/antagonists/separatist/objectives.dm:57
public partial class datum_objective_united_nations : datum_objective
{
    // tg: code/modules/antagonists/separatist/objectives.dm:59
    public override object check_completion()
    {
        var all = Dm.list();
        var alive = Dm.list();
        foreach (var nation in Dm.each<datum_team_nation>(GLOB.antagonist_teams))
        {
            Dm.combine(all, nation.department);
            foreach (var member in Dm.each<datum_mind>(nation.members))
            {
                if (!Dm.truthy(considered_escaped(member)))
                    continue;
                Dm.combine(alive, nation.department);
                break;
            }
        }
        return all.len == alive.len ? TRUE : FALSE;
    }
}
