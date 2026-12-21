// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the electromagnetic web strain, which pulses an EMP when its tiles die and burns whoever it touches, and its
// reagent. The var blocks are generated (D111).

//does burn damage and EMPs, slightly fragile
// tg: code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm:3
public partial class datum_blobstrain_reagent_electromagnetic_web : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm:12
    [DmParams("B", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if (Dm.eq(damage_type, BRUTE)) // take full brute, divide by the multiplier to get full value
            return Dm.num(damage) / B.brute_resist;
        return Dm.num(damage) * 1.25f; //a laser will do 25 damage, which will kill any normal blob
    }

    // tg: code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm:17
    [DmParams("B", "damage_flag")]
    public override async DmTask<object> death_reaction(obj_structure_blob B = null, object damage_flag = null, float? coefficient = null)
    {
        if (Dm.eq(damage_flag, MELEE) || Dm.eq(damage_flag, BULLET) || Dm.eq(damage_flag, LASER))
            await empulse(B.loc, 1, 3); //less than screen range, so you can stand out of range to avoid it
        return null;
    }
}

// tg: code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm:21
public partial class datum_reagent_blob_electromagnetic_web : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/electromagnetic_web.dm:26
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        if (prob(Dm.num(reac_volume) * 2))
            await exposed_mob.emp_act(EMP_LIGHT);
        if (exposed_mob != null)
            await exposed_mob.apply_damage(Dm.num(reac_volume), BURN, wound_bonus: CANT_WOUND);
    }
}
