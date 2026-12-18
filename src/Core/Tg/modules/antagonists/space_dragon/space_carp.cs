// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_dragon/space_carp.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the antagonist of a ghost who came through a carp rift, and its objective to protect that rift. The var blocks are
// generated.

// tg: code/modules/antagonists/space_dragon/space_carp.dm:1
public partial class datum_antagonist_space_carp : datum_antagonist
{
    // tg: code/modules/antagonists/space_dragon/space_carp.dm:11
    [DmParams("rift")]
    public override async DmTask New(params object[] __extra)
    {
        obj_structure_carp_rift rift = Dm.arg(__extra, 0) as obj_structure_carp_rift;
        await base.New(__extra);
        this.rift = WEAKREF(rift) as datum_weakref;
    }

    // tg: code/modules/antagonists/space_dragon/space_carp.dm:15
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/space_dragon/space_carp.dm:19
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/space_dragon/space_carp.dm:32
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective_space_carp objective = await Dm.new_async<datum_objective_space_carp>();
        objective.owner = owner;
        objective.rift = rift;
        Dm.append(ref objectives, objective);
    }
}

// tg: code/modules/antagonists/space_dragon/space_carp.dm:23
public partial class datum_objective_space_carp : datum_objective
{
    // tg: code/modules/antagonists/space_dragon/space_carp.dm:27
    public override object check_completion()
    {
        if (rift.resolve() == null)
            return FALSE;
        return TRUE;
    }
}
