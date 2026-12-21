// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/blazing_oil.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the blazing oil strain, which sets its targets on fire and bursts into flame when burnt, and its reagent. The
// var blocks are generated (D111).

//sets you on fire, does burn damage, explodes into flame when burnt, weak to water
// tg: code/modules/antagonists/blob/blobstrains/blazing_oil.dm:4
public partial class datum_blobstrain_reagent_blazing_oil : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/blazing_oil.dm:16
    public override async DmTask<object> extinguish_reaction(obj_structure_blob B = null, float? coefficient = null)
    {
        await B.take_damage(4.5f, BURN, ENERGY);
        return null;
    }

    // tg: code/modules/antagonists/blob/blobstrains/blazing_oil.dm:19
    [DmParams("B", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if (Dm.eq(damage_type, BURN) && !Dm.eq(damage_flag, ENERGY))
        {
            foreach (turf_open T in Dm.each<turf_open>(range(1, B)))
            {
                obj_structure_blob C = Dm.locate<obj_structure_blob>(T);
                if (!(C != null && C.overmind != null && C.overmind.blobstrain.type == B.overmind.blobstrain.type) && prob(80))
                    Dm.@new<obj_effect_hotspot>(T);
            }
        }
        if (Dm.eq(damage_flag, FIRE))
            return 0;
        return await base.damage_reaction(B, damage, damage_type, damage_flag, coefficient);
    }
}

// tg: code/modules/antagonists/blob/blobstrains/blazing_oil.dm:29
public partial class datum_reagent_blob_blazing_oil : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/blazing_oil.dm:34
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        await exposed_mob.adjust_fire_stacks(round(Dm.num(reac_volume) / 10));
        exposed_mob.ignite_mob();
        if (exposed_mob != null)
            await exposed_mob.apply_damage(0.8f * Dm.num(reac_volume), BURN, wound_bonus: CANT_WOUND);
        if (iscarbon(exposed_mob))
            await exposed_mob.emote("scream");
    }
}
