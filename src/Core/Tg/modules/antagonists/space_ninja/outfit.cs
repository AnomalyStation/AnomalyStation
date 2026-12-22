// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_ninja/outfit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space ninja's outfit and its post-equip (the spider charge's area, the suit's DNA lock and the katana the weapon
// recall module links to). The var blocks are generated.

// tg: code/modules/antagonists/space_ninja/outfit.dm:1
public partial class datum_outfit_ninja : datum_outfit
{
    // tg: code/modules/antagonists/space_ninja/outfit.dm:15
    public override async DmTask post_equip(mob_living_carbon_human ninja = null, float? visuals_only = null)
    {
        var charge = ninja.l_store as obj_item_grenade_c4_ninja;
        if (charge != null)
            charge.set_detonation_area(ninja.mind?.has_antag_datum(typeof(datum_antagonist_ninja)) as datum_antagonist_ninja);
        var mod = ninja.back as obj_item_mod_control;
        if (mod == null)
            return;
        var @lock = Dm.locate<obj_item_mod_module_dna_lock_reinforced>(mod.modules);
        @lock.dna = ninja.dna.unique_enzymes;
        var recall = Dm.locate<obj_item_mod_module_weapon_recall>(mod.modules);
        var weapon = Dm.locate_type(recall.accepted_type, ninja.get_all_contents()) as obj_item;
        if (weapon == null)
            return;
        recall.set_weapon(weapon);
    }
}
