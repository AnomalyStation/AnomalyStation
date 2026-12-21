// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/regenerative_materia.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the regenerative materia strain, whose poison makes its victims believe they are healthy, and its reagent. The
// var blocks are generated (D111).

//does toxin damage, hallucination, targets think they're not hurt at all
// tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:3
public partial class datum_blobstrain_reagent_regenerative_materia : datum_blobstrain_reagent
{
}

// tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:13
public partial class datum_reagent_blob_regenerative_materia : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:19
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        if (iscarbon(exposed_mob))
            await exposed_mob.adjust_drugginess(Dm.num(reac_volume) * 2 * SECONDS);
        if (exposed_mob.reagents != null)
        {
            await ((datum_reagents)exposed_mob.reagents).add_reagent(typeof(datum_reagent_blob_regenerative_materia), 0.2f * Dm.num(reac_volume));
            await ((datum_reagents)exposed_mob.reagents).add_reagent(typeof(datum_reagent_toxin_spore), 0.2f * Dm.num(reac_volume));
        }
        await exposed_mob.apply_damage(0.7f * Dm.num(reac_volume), TOX);
    }

    // tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:29
    public override async DmTask<object> on_mob_life(object affected_mob = null, object seconds_per_tick = null, object metabolization_ratio = null)
    {
        object dot = await base.on_mob_life(affected_mob, seconds_per_tick, metabolization_ratio);
        var metabolizer = (mob_living)affected_mob;
        if (Dm.truthy(await metabolizer.adjust_tox_loss(0.5f * Dm.num(metabolization_ratio) * Dm.num(seconds_per_tick), updating_health: FALSE)))
            return UPDATE_MOB_HEALTH;
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:34
    public override async DmTask on_mob_metabolize(mob_living metabolizer = null, params object[] __extra)
    {
        await base.on_mob_metabolize(metabolizer, __extra);
        await metabolizer.apply_status_effect(typeof(datum_status_effect_grouped_screwy_hud_fake_healthy), type);
    }

    // tg: code/modules/antagonists/blob/blobstrains/regenerative_materia.dm:38
    public override async DmTask on_mob_end_metabolize(mob_living metabolizer = null, object metabolization_ratio = null)
    {
        await base.on_mob_end_metabolize(metabolizer, metabolization_ratio);
        metabolizer.remove_status_effect(typeof(datum_status_effect_grouped_screwy_hud_fake_healthy), type);
    }
}
