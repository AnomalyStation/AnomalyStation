// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/revenant/revenant_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's antagonist datum. It has no ui_name of its own, so its info window is the base's
// AntagInfoGeneric. The var block is generated.

// tg: code/modules/antagonists/revenant/revenant_antag.dm:1
public partial class datum_antagonist_revenant : datum_antagonist
{
    // tg: code/modules/antagonists/revenant/revenant_antag.dm:8
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/revenant/revenant_antag.dm:12
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/revenant/revenant_antag.dm:16
    public override async DmTask<object> get_preview_icon()
    {
        return finish_preview_icon(Dm.icon(Dm.resource("icons/mob/simple/mob.dmi"), "revenant_idle")); // uni_icon: the port's icons are BYOND's
    }

    // tg: code/modules/antagonists/revenant/revenant_antag.dm:19
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective_revenant objective = await Dm.new_async<datum_objective_revenant>();
        objective.owner = owner;
        Dm.append(ref objectives, objective);
        datum_objective_revenant_fluff objective2 = await Dm.new_async<datum_objective_revenant_fluff>();
        objective2.owner = owner;
        Dm.append(ref objectives, objective2);
    }
}
