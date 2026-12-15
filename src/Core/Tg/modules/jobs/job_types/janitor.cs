// Translated from tgstation (snapshot 1d99bd7f): code/modules/jobs/job_types/janitor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/jobs/job_types/janitor.dm:35
public partial class datum_outfit_job_janitor : datum_outfit_job
{
    // tg: code/modules/jobs/job_types/janitor.dm:48
    [DmParams("human_equipper", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human human_equipper = null, float? visuals_only = null)
    {
        await base.pre_equip(human_equipper, visuals_only);
        if (Dm.truthy(check_holidays(GARBAGEDAY)))
        {
            Dm.append(ref backpack_contents, Dm.list(typeof(obj_item_gun_ballistic_revolver)));
            r_pocket = typeof(obj_item_ammo_box_speedloader_c357);
        }
    }

    // tg: code/modules/jobs/job_types/janitor.dm:54
    public override object get_types_to_preload()
    {
        DmList dot = base.get_types_to_preload() as DmList;
        if (Dm.truthy(check_holidays(GARBAGEDAY)))
        {
            Dm.append(ref dot, typeof(obj_item_gun_ballistic_revolver));
            Dm.append(ref dot, typeof(obj_item_ammo_box_speedloader_c357));
        }
        return dot;
    }
}
