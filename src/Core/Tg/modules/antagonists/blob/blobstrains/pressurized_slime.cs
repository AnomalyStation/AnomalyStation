// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/pressurized_slime.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blob_blobstrains_pressurized_slime;

namespace Anomaly.Core.Tg;

// The whole file: the pressurized slime strain, which wets the floor around it when it is hurt, and its reagent. The var blocks
// are generated (D111).

//does low brute damage, oxygen damage, and stamina damage and wets tiles when damaged
// tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:3
public partial class datum_blobstrain_reagent_pressurized_slime : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:15
    [DmParams("B", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if ((Dm.eq(damage_flag, MELEE) || Dm.eq(damage_flag, BULLET) || Dm.eq(damage_flag, LASER)) || !Dm.eq(damage_type, BURN))
            await extinguisharea(B, damage);
        if (Dm.eq(damage_type, BRUTE))
            return Dm.num(damage) * 0.5f;
        return await base.damage_reaction(B, damage, damage_type, damage_flag, coefficient);
    }

    // tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:22
    [DmParams("B", "damage_flag")]
    public override async DmTask<object> death_reaction(obj_structure_blob B = null, object damage_flag = null, float? coefficient = null)
    {
        if (Dm.eq(damage_flag, MELEE) || Dm.eq(damage_flag, BULLET) || Dm.eq(damage_flag, LASER))
        {
            B.visible_message(span_boldwarning(I18n.T(Tx.the_blob_ruptures_spraying_the_area_with)));
            await extinguisharea(B, 50);
        }
        return null;
    }

    // tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:27
    public virtual async DmTask extinguisharea(obj_structure_blob B = null, object probchance = null)
    {
        foreach (turf_open T in Dm.each<turf_open>(range(1, B)))
        {
            if (prob(Dm.num(probchance)))
            {
                await T.MakeSlippery(TURF_WET_LUBE, min_wet_time: 10 * SECONDS, wet_time_to_add: 5 * SECONDS);
                foreach (obj O in Dm.each<obj>(T.contents))
                    await O.extinguish();
                foreach (mob_living L in Dm.each<mob_living>(T.contents))
                {
                    await L.adjust_wet_stacks(2.5f);
                    L.extinguish_mob();
                }
            }
        }
    }
}

// tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:37
public partial class datum_reagent_blob_pressurized_slime : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/pressurized_slime.dm:42
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        turf_open location_turf = get_turf(exposed_mob) as turf_open;
        if (location_turf != null && prob(Dm.num(reac_volume)))
        {
            await location_turf.MakeSlippery(TURF_WET_LUBE, min_wet_time: 10 * SECONDS, wet_time_to_add: 5 * SECONDS);
            await exposed_mob.adjust_wet_stacks(Dm.num(reac_volume) / 10);
        }
        await exposed_mob.apply_damage(0.4f * Dm.num(reac_volume), BRUTE, wound_bonus: CANT_WOUND);
        if (exposed_mob != null)
        {
            await exposed_mob.adjust_stamina_loss(reac_volume, FALSE);
            await exposed_mob.apply_damage(0.4f * Dm.num(reac_volume), OXY);
        }
    }
}
