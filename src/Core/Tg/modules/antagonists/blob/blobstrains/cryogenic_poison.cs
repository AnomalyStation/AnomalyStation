// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/cryogenic_poison.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the cryogenic poison strain and its reagent, which chills its victims and poisons them over time. The var
// blocks are generated (D111).

//does brute, burn, and toxin damage, and cools targets down
// tg: code/modules/antagonists/blob/blobstrains/cryogenic_poison.dm:3
public partial class datum_blobstrain_reagent_cryogenic_poison : datum_blobstrain_reagent
{
}

// tg: code/modules/antagonists/blob/blobstrains/cryogenic_poison.dm:13
public partial class datum_reagent_blob_cryogenic_poison : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/cryogenic_poison.dm:19
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        if (exposed_mob.reagents != null)
        {
            await ((datum_reagents)exposed_mob.reagents).add_reagent(typeof(datum_reagent_consumable_frostoil), 0.3f * Dm.num(reac_volume));
            await ((datum_reagents)exposed_mob.reagents).add_reagent(typeof(datum_reagent_consumable_ice), 0.3f * Dm.num(reac_volume));
            await ((datum_reagents)exposed_mob.reagents).add_reagent(typeof(datum_reagent_blob_cryogenic_poison), 0.3f * Dm.num(reac_volume));
        }
        await exposed_mob.apply_damage(0.2f * Dm.num(reac_volume), BRUTE, wound_bonus: CANT_WOUND);
    }

    // tg: code/modules/antagonists/blob/blobstrains/cryogenic_poison.dm:28
    public override async DmTask<object> on_mob_life(object affected_mob = null, object seconds_per_tick = null, object metabolization_ratio = null)
    {
        object dot = await base.on_mob_life(affected_mob, seconds_per_tick, metabolization_ratio);
        var exposed_mob = (mob_living)affected_mob;
        float k = 0.25f * Dm.num(metabolization_ratio) * Dm.num(seconds_per_tick);
        float need_mob_update;
        need_mob_update = Dm.num(await exposed_mob.adjust_brute_loss(k, updating_health: FALSE));
        need_mob_update += Dm.num(await exposed_mob.adjust_fire_loss(k, updating_health: FALSE));
        need_mob_update += Dm.num(await exposed_mob.adjust_tox_loss(k, updating_health: FALSE));
        if (need_mob_update != 0)
            return UPDATE_MOB_HEALTH;
        return dot;
    }
}
