// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/debuffs/rust_corruption.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/status_effects/debuffs/rust_corruption.dm:2
public partial class datum_status_effect_rust_corruption : datum_status_effect
{
    // tg: code/datums/status_effects/debuffs/rust_corruption.dm:8
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        if (issilicon(owner) || isbot(owner))
        {
            await owner.adjust_brute_loss(10 * seconds);
            return dot;
        }
        owner.adjust_disgust(5 * seconds);
        if (owner.reagents is datum_reagents reagents)
            await reagents.remove_all(0.75f * seconds);
        if (owner is not mob_living_carbon carbon_owner)
            return dot;
        foreach (obj_item_bodypart robotic_limb in Dm.each_cast<obj_item_bodypart>(carbon_owner.get_bodyparts()))
        {
            if (Dm.truthy(IS_ROBOTIC_LIMB(robotic_limb)))
                await robotic_limb.receive_damage(10);
        }
        return dot;
    }
}
