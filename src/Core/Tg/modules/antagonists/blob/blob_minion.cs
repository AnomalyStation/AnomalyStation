// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blob_minion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the antagonist a blob minion's player gets and its objective. The var blocks are generated.

// tg: code/modules/antagonists/blob/blob_minion.dm:1
public partial class datum_antagonist_blob_minion : datum_antagonist
{
    // tg: code/modules/antagonists/blob/blob_minion.dm:10
    [DmParams("overmind")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        overmind = WEAKREF(Dm.arg(__extra, 0) as datum) as datum_weakref;
    }

    // tg: code/modules/antagonists/blob/blob_minion.dm:14
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/blob/blob_minion.dm:18
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/blob/blob_minion.dm:37
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective_blob_minion objective = Dm.@new<datum_objective_blob_minion>();
        objective.owner = owner;
        objective.overmind = overmind;
        Dm.append(ref objectives, objective);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/blob/blob_minion.dm:22
public partial class datum_objective_blob_minion : datum_objective
{
    // tg: code/modules/antagonists/blob/blob_minion.dm:26
    public override object check_completion()
    {
        mob_eye_blob resolved_overmind = overmind.resolve() as mob_eye_blob;
        if (resolved_overmind == null)
            return FALSE;
        return Dm.num(resolved_overmind.stat != DEAD);
    }
}
