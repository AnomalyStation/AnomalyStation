// Translated from tgstation (snapshot 1d99bd7f): code/modules/jobs/job_types/lawyer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/jobs/job_types/lawyer.dm:32
public partial class datum_outfit_job_lawyer : datum_outfit_job
{
    // tg: code/modules/jobs/job_types/lawyer.dm:49
    [DmParams("H", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        visuals_only ??= FALSE;
        if (Dm.truthy(visuals_only))
        {
            await base.pre_equip(H, visuals_only);
            return;
        }

        //If there is one lawyer, they get the default blue suit. If another lawyer joins the round, they start with a purple suit.
        if (TgState.Current.datum_outfit_job_lawyer__pre_equip__use_purple_suit)
        {
            uniform = typeof(obj_item_clothing_under_rank_civilian_lawyer_purpsuit);
            suit = typeof(obj_item_clothing_suit_toggle_lawyer_purple);
        }
        else
            TgState.Current.datum_outfit_job_lawyer__pre_equip__use_purple_suit = true;
        await base.pre_equip(H, visuals_only);
    }

    // tg: code/modules/jobs/job_types/lawyer.dm:61
    public override object get_types_to_preload()
    {
        DmList dot = base.get_types_to_preload() as DmList;
        Dm.append(ref dot, typeof(obj_item_clothing_under_rank_civilian_lawyer_purpsuit));
        Dm.append(ref dot, typeof(obj_item_clothing_suit_toggle_lawyer_purple));
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/jobs/job_types/lawyer.dm:53  var/static/use_purple_suit
    internal bool datum_outfit_job_lawyer__pre_equip__use_purple_suit;
}
