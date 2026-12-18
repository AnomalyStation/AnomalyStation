// Translated from tgstation (snapshot 1d99bd7f): code/modules/jobs/job_types/shaft_miner.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/jobs/job_types/shaft_miner.dm:86
public partial class datum_outfit_job_miner_equipped_combat : datum_outfit_job_miner_equipped
{
    // tg: code/modules/jobs/job_types/shaft_miner.dm:104
    [DmParams("miner", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human miner = null, float? visuals_only = null)
    {
        visuals_only ??= FALSE;
        await base.post_equip(miner, visuals_only);
        if (Dm.truthy(visuals_only))
            return;
        DmList miner_contents = miner.get_all_contents() as DmList;
        obj_item_clothing_suit_hooded_explorer explorer_suit = Dm.locate<obj_item_clothing_suit_hooded_explorer>(miner_contents);
        if (explorer_suit != null)
        {
            for (int i = 1; i <= 3; i++)
            {
                obj_item_stack_sheet_animalhide_goliath_hide plating = Dm.@new<obj_item_stack_sheet_animalhide_goliath_hide>();
                await explorer_suit.attackby(plating);
            }
            for (int i = 1; i <= 3; i++)
            {
                obj_item_stack_sheet_animalhide_goliath_hide plating = Dm.@new<obj_item_stack_sheet_animalhide_goliath_hide>();
                await explorer_suit.hood.attackby(plating);
            }
        }
        foreach (obj_item_gun_energy_recharge_kinetic_accelerator accelerator in Dm.each<obj_item_gun_energy_recharge_kinetic_accelerator>(miner_contents))
        {
            datum_component_bayonet_attachable bayonet = accelerator.GetComponent(typeof(datum_component_bayonet_attachable)) as datum_component_bayonet_attachable;
            await bayonet.add_bayonet(Dm.@new<obj_item_knife_combat_survival>(accelerator));
            obj_item_flashlight_seclite flashlight = Dm.@new<obj_item_flashlight_seclite>();
            datum_component_seclite_attachable light_component = accelerator.GetComponent(typeof(datum_component_seclite_attachable)) as datum_component_seclite_attachable;
            light_component.add_light(flashlight);
        }
    }
}
