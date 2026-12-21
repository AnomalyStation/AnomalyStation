// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/energized_jelly.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the energized jelly strain, which shrugs off tesla bolts and fears EMPs, and its reagent. The var blocks are
// generated (D111).

//does tons of oxygen damage and a little stamina, immune to tesla bolts, weak to EMP
// tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:3
public partial class datum_blobstrain_reagent_energized_jelly : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:12
    [DmParams("B", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if ((Dm.eq(damage_flag, MELEE) || Dm.eq(damage_flag, BULLET) || Dm.eq(damage_flag, LASER)) && Dm.num(B.get_integrity()) - Dm.num(damage) <= 0 && prob(10))
            do_sparks(rand(2, 4), FALSE, B);
        return await base.damage_reaction(B, damage, damage_type, damage_flag, coefficient);
    }

    // tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:17
    [DmParams("B", "power")]
    public override object tesla_reaction(obj_structure_blob B = null, object power = null, float? coefficient = null)
    {
        return FALSE;
    }

    // tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:20
    [DmParams("B", "severity")]
    public override async DmTask<object> emp_reaction(obj_structure_blob B = null, object severity = null, float? coefficient = null)
    {
        float damage = rand(30, 50) - Dm.num(severity) * rand(10, 15);
        await B.take_damage(damage, BURN, ENERGY);
        return null;
    }
}

// tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:24
public partial class datum_reagent_blob_energized_jelly : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/energized_jelly.dm:29
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        exposed_mob.losebreath += round(0.2f * Dm.num(reac_volume));
        await exposed_mob.adjust_stamina_loss(Dm.num(reac_volume) * 1.2f);
        if (exposed_mob != null)
            await exposed_mob.apply_damage(0.6f * Dm.num(reac_volume), OXY);
    }
}
