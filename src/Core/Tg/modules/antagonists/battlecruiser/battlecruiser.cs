// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/battlecruiser/battlecruiser.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_battlecruiser_battlecruiser;

namespace Anomaly.Core.Tg;

// The whole file: the Syndicate battlecruiser's crew, their team (which owns the "nuke the station" objective and the self destruct
// terminal's code) and the crewman, ally and captain antagonists. The var blocks are generated.

// tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:2
public partial class datum_team_battlecruiser : datum_team
{
    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:9
    public virtual void update_objectives()
    {
        if (core_objective != null)
        {
            var objective = (datum_objective)Dm.@new(core_objective);
            objective.team = this;
            Dm.append(ref objectives, objective);
        }
    }
}

// tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:16
public partial class datum_antagonist_battlecruiser : datum_antagonist
{
    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:27
    public override object get_team()
    {
        return battlecruiser_team;
    }

    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:30
    public override async DmTask greet()
    {
        play_stinger();
        to_chat(owner, span_big(I18n.T(Tx.you_are_a, name)));
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:44
    public override async DmTask create_team(datum_team team = null)
    {
        if (team == null)
            return;
        if (team is not datum_team_battlecruiser)
            throw Dm.CRASH(Dm.text("Wrong team type passed to [] initialization.", type), "code/modules/antagonists/battlecruiser/battlecruiser.dm", 49);
        battlecruiser_team = team as datum_team_battlecruiser;
    }

    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:53
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        add_team_hud(mob_override ?? owner.current, typeof(datum_antagonist_battlecruiser));
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/antagonists/battlecruiser/battlecruiser.dm:56
    public override async DmTask on_gain()
    {
        if (battlecruiser_team == null)
        {
            await base.on_gain();
            return;
        }

        objectives = Dm.bitor(objectives, battlecruiser_team.objectives) as DmList;
        if (battlecruiser_team.nuke != null)
        {
            obj_machinery_nuclearbomb nuke = battlecruiser_team.nuke;
            antag_memory += Dm.text("<B>[] Code</B>: []<br>", nuke, nuke.r_code);
            owner.add_memory(typeof(datum_memory_key_nuke_code), Dm.named("nuclear_code", nuke.r_code));
            to_chat(owner, Dm.text("The nuclear authorization code is: <B>[]</B>", nuke.r_code));
        }
        await base.on_gain();
    }
}
