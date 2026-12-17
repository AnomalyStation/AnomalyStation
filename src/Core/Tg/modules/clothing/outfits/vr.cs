// Translated from tgstation (snapshot 1d99bd7f): code/modules/clothing/outfits/vr.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/clothing/outfits/vr.dm:1
public partial class datum_outfit_vr : datum_outfit
{
    // tg: code/modules/clothing/outfits/vr.dm:10
    public override async DmTask pre_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        await (H.dna.species as datum_species).pre_equip_species_outfit(null, H);
    }
}

// tg: code/modules/clothing/outfits/vr.dm:13
public partial class datum_outfit_vr_syndicate : datum_outfit_vr
{
    // tg: code/modules/clothing/outfits/vr.dm:26
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        await base.post_equip(H, visuals_only);
        var U = Dm.@new<obj_item_uplink_nuclear_restricted>(H, H.key, 80);
        H.equip_to_storage(U, ITEM_SLOT_BACK, indirect_action: TRUE, del_on_fail: TRUE);
        var W = Dm.@new<obj_item_implant_weapons_auth>(H);
        await W.implant(H);
        var E = Dm.@new<obj_item_implant_explosive>(H);
        await E.implant(H);
        H.add_faction(ROLE_SYNDICATE);
        await H.update_icons();
    }
}
