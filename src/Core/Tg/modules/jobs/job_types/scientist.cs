// Translated from tgstation (snapshot 1d99bd7f): code/modules/jobs/job_types/scientist.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/jobs/job_types/scientist.dm:40
public partial class datum_outfit_job_scientist : datum_outfit_job
{
    // tg: code/modules/jobs/job_types/scientist.dm:58
    [DmParams("H")]
    public override async DmTask pre_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        await base.pre_equip(H, visuals_only);
        try_giving_horrible_tie();
    }

    // tg: code/modules/jobs/job_types/scientist.dm:62
    public virtual void try_giving_horrible_tie()
    {
        if (prob(0.4f))
            neck = typeof(obj_item_clothing_neck_tie_horrible);
    }

    // tg: code/modules/jobs/job_types/scientist.dm:66
    public override object get_types_to_preload()
    {
        DmList dot = base.get_types_to_preload() as DmList;
        Dm.append(ref dot, typeof(obj_item_clothing_neck_tie_horrible));
        return dot;
    }
}

/// A version of the scientist outfit that is guaranteed to be the same every time
// tg: code/modules/jobs/job_types/scientist.dm:71
public partial class datum_outfit_job_scientist_consistent : datum_outfit_job_scientist
{
    // tg: code/modules/jobs/job_types/scientist.dm:74
    public override void try_giving_horrible_tie()
    {
        return;
    }
}
