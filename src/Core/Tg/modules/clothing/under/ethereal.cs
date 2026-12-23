// Translated from tgstation (snapshot 1d99bd7f): code/modules/clothing/under/ethereal.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_clothing_under_ethereal;

namespace Anomaly.Core.Tg;

// The whole file: the ethereal tunic and the trailwarden tunic that takes an ethereal wearer's colour. Its glow in the dark on
// the emissive plane is DV12. The var blocks are generated (D111).

// tg: code/modules/clothing/under/ethereal.dm:1
public partial class obj_item_clothing_under_ethereal_tunic : obj_item_clothing_under
{
    // tg: code/modules/clothing/under/ethereal.dm:14
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(update_icon(UPDATE_OVERLAYS));
        return dot;
    }

    // tg: code/modules/clothing/under/ethereal.dm:18
    public override object worn_overlays(mutable_appearance standing = null, float? isinhands = null, object icon_file = null, float? bodyshape = null)
    {
        bodyshape ??= NONE;
        object dot = base.worn_overlays(standing, isinhands, icon_file, bodyshape);
        if (!Dm.truthy(isinhands))
            Dm.append(dot as DmList, emissive_appearance(Dm.resource("icons/mob/clothing/under/ethereal.dmi"), "eth_tunic_emissive", this, alpha: alpha));
        return dot;
    }

    // tg: code/modules/clothing/under/ethereal.dm:23
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        object dot = await base.update_overlays(__extra);
        Dm.append(dot as DmList, emissive_appearance(Dm.resource("icons/obj/clothing/under/ethereal.dmi"), "eth_tunic_emissive", this, alpha: alpha));
        return dot;
    }
}

// tg: code/modules/clothing/under/ethereal.dm:27
public partial class obj_item_clothing_under_ethereal_tunic_trailwarden : obj_item_clothing_under_ethereal_tunic
{
    // tg: code/modules/clothing/under/ethereal.dm:33
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (isethereal(user) && Dm.truthy(Dm.bitand(slot, ITEM_SLOT_ICLOTHING)))
        {
            mob_living_carbon_human ethereal = user as mob_living_carbon_human;
            to_chat(ethereal, span_notice(I18n.T(Tx.gently_quivers_for_a_moment_as_you, this)));
            await set_greyscale((ethereal.dna.species as datum_species).fixed_mut_color);
            await ethereal.update_worn_undersuit();
        }
    }
}
