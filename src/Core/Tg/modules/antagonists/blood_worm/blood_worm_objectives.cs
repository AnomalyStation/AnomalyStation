// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_objectives;

namespace Anomaly.Core.Tg;

// The whole file: the blood worms' four team objectives (KILL, CONSUME, MULTIPLY, CONQUER). The var blocks are generated. As in tg,
// the three counting objectives' New does not call the parent, so they never enter GLOB.objectives.

// tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:1
public partial class datum_objective_blood_worm : datum_objective
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:4
    public virtual datum_team_blood_worm get_blood_worm_team()
    {
        return team as datum_team_blood_worm;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:9
public partial class datum_objective_blood_worm_kill : datum_objective_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:13
    public override object check_completion()
    {
        foreach (mob player_mob in Dm.each<mob>(GLOB.player_list))
        {
            if (!Dm.truthy(Dm.bitand(player_mob.mind?.assigned_role?.departments_bitflags, DEPARTMENT_BITFLAG_COMMAND)))
                continue;
            if (!Dm.truthy(considered_alive(player_mob.mind)))
                continue;
            if (Dm.truthy(considered_exiled(player_mob.mind)))
                continue;
            // Counts whiteship as escaped, but not pods.
            if (Dm.truthy(player_mob.onCentCom()) || Dm.truthy(player_mob.onSyndieBase()))
                return FALSE;
        }

        return TRUE;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:27
public partial class datum_objective_blood_worm_consume : datum_objective_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:31
    public override async DmTask New(params object[] __extra)
    {
        await DmTask.CompletedTask;
        blood_required = rand(20, 30) * 100;
        update_explanation_text();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:35
    public override void update_explanation_text()
    {
        explanation_text = I18n.Kept(Tx.we_must_consume_a_total_of_at, blood_required);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:38
    public override object check_completion()
    {
        return Dm.num(get_blood_worm_team().blood_consumed_total >= blood_required);
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:42
public partial class datum_objective_blood_worm_multiply : datum_objective_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:46
    public override async DmTask New(params object[] __extra)
    {
        await DmTask.CompletedTask;
        times_required = rand(2, 3);
        update_explanation_text();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:50
    public override void update_explanation_text()
    {
        explanation_text = I18n.Kept(Tx.at_least_of_us_must_reproduce_to, times_required);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:53
    public override object check_completion()
    {
        return Dm.num(get_blood_worm_team().times_reproduced_total >= times_required);
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:57
public partial class datum_objective_blood_worm_conquer : datum_objective_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:61
    public override async DmTask New(params object[] __extra)
    {
        await DmTask.CompletedTask;
        worms_required = rand(3, 4);
        update_explanation_text();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:65
    public override void update_explanation_text()
    {
        explanation_text = I18n.Kept(Tx.at_least_of_us_must_escape_alive, worms_required);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_objectives.dm:68
    public override object check_completion()
    {
        float conquerors = 0;

        foreach (datum_mind member in Dm.each<datum_mind>(team.members))
        {
            if (QDELETED(member.current))
                continue;
            if (!isbloodworm(member.current) && !HAS_TRAIT(member.current, TRAIT_BLOOD_WORM_HOST))
                continue;
            if (member.current.stat == DEAD) // This assumes that the mind of a blood worm that is inhabiting a dead host is in their blood worm mob.
                continue;
            if (Dm.truthy(member.current.onCentCom()) || Dm.truthy(member.current.onSyndieBase()))
                conquerors++;
        }

        return Dm.num(conquerors >= worms_required);
    }
}
