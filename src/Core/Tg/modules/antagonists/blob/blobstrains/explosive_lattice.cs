// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/explosive_lattice.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the explosive lattice strain, whose attacks and dying spores explode, and its reagent. The var blocks are
// generated (D111).

//does aoe brute damage when hitting targets, is immune to explosions
// tg: code/modules/antagonists/blob/blobstrains/explosive_lattice.dm:3
public partial class datum_blobstrain_reagent_explosive_lattice : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/explosive_lattice.dm:14
    [DmParams("B", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if (Dm.eq(damage_flag, BOMB))
            return 0;
        else if (!Dm.eq(damage_flag, MELEE) && !Dm.eq(damage_flag, BULLET) && !Dm.eq(damage_flag, LASER))
            return Dm.num(damage) * 1.5f;
        return await base.damage_reaction(B, damage, damage_type, damage_flag, coefficient);
    }

    // tg: code/modules/antagonists/blob/blobstrains/explosive_lattice.dm:21
    [DmParams("dead_spore", "death_cloud_size")]
    public override async DmTask on_sporedeath(mob_living dead_spore = null, object death_cloud_size = null)
    {
        var effect = Dm.@new<obj_effect_temp_visual_explosion_fast>(get_turf(dead_spore));
        effect.alpha = 150;
        foreach (mob_living actor in Dm.each<mob_living>(orange(get_turf(dead_spore), death_cloud_size)))
        {
            if (Dm.truthy(actor.has_faction(ROLE_BLOB))) // No friendly fire
                continue;
            //increases damage to mobs if death_cloud_size is increased, but the damage falls off with distance.
            float damage_total = (10 + 10 * Dm.num(death_cloud_size)) / max(1, get_dist(get_turf(dead_spore), get_turf(actor)));
            //split damage between brute and burn
            await actor.take_overall_damage(damage_total / 2, damage_total / 2);
            playsound(dead_spore, Dm.resource("sound/effects/explosion/explosion2.ogg"), 20 + 20 * Dm.num(death_cloud_size), TRUE);
        }
    }
}

// tg: code/modules/antagonists/blob/blobstrains/explosive_lattice.dm:33
public partial class datum_reagent_blob_explosive_lattice : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/explosive_lattice.dm:38
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        float brute_loss = 0;
        float burn_loss = 0;
        float bomb_armor = 0;
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);

        if (Dm.num(reac_volume) > 10) // If it's not coming from a sporecloud, AOE 'explosion' damage
        {
            object epicenter_turf = get_turf(exposed_mob);
            var ex_effect = Dm.@new<obj_effect_temp_visual_explosion_fast>(get_turf(exposed_mob));
            ex_effect.alpha = 150;

            // Total damage to epicenter mob of 0.7*reac_volume, like a mid-tier strain
            brute_loss = Dm.num(reac_volume) * 0.35f;

            bomb_armor = Dm.num(exposed_mob.getarmor(null, BOMB));
            if (bomb_armor != 0) // Same calculation and proc that ex_act uses on mobs
                brute_loss = brute_loss * (2 - round(bomb_armor * 0.01f, 0.05f));

            burn_loss = brute_loss;

            await exposed_mob.take_overall_damage(brute_loss, burn_loss);

            foreach (mob_living nearby_mob in Dm.each<mob_living>(orange(epicenter_turf, 1)))
            {
                if (Dm.truthy(nearby_mob.has_faction(ROLE_BLOB))) // No friendly fire.
                    continue;
                if (nearby_mob == exposed_mob) // We've already hit the epicenter mob
                    continue;
                // AoE damage of 0.5*reac_volume to everyone in a 1 tile range
                brute_loss = Dm.num(reac_volume) * 0.25f;
                burn_loss = brute_loss;

                bomb_armor = Dm.num(nearby_mob.getarmor(null, BOMB));
                if (bomb_armor != 0) // Same calculation and prod that ex_act uses on mobs
                {
                    brute_loss = brute_loss * (2 - round(bomb_armor * 0.01f, 0.05f));
                    burn_loss = brute_loss;
                }

                await nearby_mob.take_overall_damage(brute_loss, burn_loss);
            }
        }
        else
        {
            await exposed_mob.apply_damage(0.6f * Dm.num(reac_volume), BRUTE, wound_bonus: CANT_WOUND);
        }
    }
}
