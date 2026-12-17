// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/smites/hitsplat.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/admin/smites/hitsplat.dm:1
public partial class datum_smite_hitsplat : datum_smite
{
    // tg: code/modules/admin/smites/hitsplat.dm:4
    public override async DmTask effect(client user = null, mob_living target = null)
    {
        await base.effect(user, target);
        await target.AddComponent(typeof(datum_component_hitsplat), typeof(obj_effect_overlay_vis_hitsplat_lore_accurate));
    }
}

// Dragon dagger spec spam.
// tg: code/modules/admin/smites/hitsplat.dm:11
public partial class datum_smite_hitsplat_stackout : datum_smite_hitsplat
{
    // tg: code/modules/admin/smites/hitsplat.dm:14
    public override async DmTask effect(client user = null, mob_living target = null)
    {
        await base.effect(user, target);
        for (float attack = 1; attack <= 4; attack++)
        {
            playsound(target, SFX_SWING_HIT, 50, TRUE);
            await target.apply_damage(rand(0, 50));
            await target.apply_damage(rand(0, 50));
            // dragon dagger has a 4 tick attack
            await sleep(2.4f * SECONDS);
        }
    }
}
