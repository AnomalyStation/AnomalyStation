// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/distributed_neurons.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blob_blobstrains_distributed_neurons;

namespace Anomaly.Core.Tg;

// The whole file: the distributed neurons strain, which kills the unconscious, turns them into spores and sometimes frees a weak
// spore from a dying tile, and its reagent. The var blocks are generated (D111).

//kills unconscious targets and turns them into blob zombies, produces fragile spores when killed.  Spore produced by factories are sentient.
// tg: code/modules/antagonists/blob/blobstrains/distributed_neurons.dm:3
public partial class datum_blobstrain_reagent_distributed_neurons : datum_blobstrain_reagent
{
    // tg: code/modules/antagonists/blob/blobstrains/distributed_neurons.dm:14
    [DmParams("blob_tile", "damage", "damage_type", "damage_flag")]
    public override async DmTask<object> damage_reaction(obj_structure_blob blob_tile = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null)
    {
        if ((Dm.eq(damage_flag, MELEE) || Dm.eq(damage_flag, BULLET) || Dm.eq(damage_flag, LASER)) && Dm.num(damage) <= 20 && Dm.num(blob_tile.get_integrity()) - Dm.num(damage) <= 0 && prob(15)) //if the cause isn't fire or a bomb, the damage is less than 21, we're going to die from that damage, 15% chance of a shitty spore.
        {
            blob_tile.visible_message(span_boldwarning(I18n.T(Tx.a_spore_floats_free_of_the_blob)));
            await blob_tile.overmind.create_spore(blob_tile.loc as turf, typeof(mob_living_basic_blob_minion_spore_minion_weak));
        }
        return await base.damage_reaction(blob_tile, damage, damage_type, damage_flag, coefficient);
    }
}

// tg: code/modules/antagonists/blob/blobstrains/distributed_neurons.dm:20
public partial class datum_reagent_blob_distributed_neurons : datum_reagent_blob
{
    // tg: code/modules/antagonists/blob/blobstrains/distributed_neurons.dm:25
    [DmParams("exposed_mob", "methods", "reac_volume", "show_message", "touch_protection", "overmind")]
    public override async DmTask expose_mob(mob_living exposed_mob = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null, params object[] __extra)
    {
        mob_eye_blob overmind = Dm.arg<mob_eye_blob>(__extra, 0);
        methods ??= TOUCH;
        await base.expose_mob(exposed_mob, methods, reac_volume, show_message, touch_protection, Dm.forward(__extra, overmind));
        reac_volume = return_mob_expose_reac_volume(exposed_mob, methods, reac_volume, show_message, touch_protection, overmind);
        await exposed_mob.apply_damage(0.6f * Dm.num(reac_volume), TOX);
        if (ishuman(exposed_mob))
        {
            if (IS_UNCONSCIOUS_AND_ALIVE(exposed_mob))
            {
                exposed_mob.investigate_log("has been killed by distributed neurons (blob).", INVESTIGATE_DEATHS);
                await exposed_mob.death(); //sleeping in a fight? bad plan.
            }
            if (exposed_mob.stat == DEAD && Dm.truthy(overmind.can_buy(5)))
            {
                var spore = (mob_living_basic_blob_minion_spore)await overmind.create_spore(get_turf(exposed_mob) as turf);
                await spore.zombify((mob_living_carbon_human)exposed_mob);
                to_chat(overmind, span_notice(I18n.T(Tx.spent_5_resources_for_the_zombification, exposed_mob)));
            }
        }
    }
}
