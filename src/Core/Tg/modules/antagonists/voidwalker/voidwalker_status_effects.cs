// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_status_effects.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the crushing gravity a voidwalker (or a voided victim) feels on a planet, and the void chomp that keeps a victim
// alive while the voidwalker drags them off. The var blocks, the grounded slowdown and the gravity alert are generated.

// tg: code/modules/antagonists/voidwalker/voidwalker_status_effects.dm:5
public partial class datum_status_effect_planet_allergy : datum_status_effect
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_status_effects.dm:10
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        await owner.adjust_brute_loss(1);
        return null;
    }
}

// tg: code/modules/antagonists/voidwalker/voidwalker_status_effects.dm:19
public partial class datum_status_effect_void_chomped : datum_status_effect
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_status_effects.dm:26
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        ADD_TRAIT(owner, TRAIT_NODEATH, TRAIT_STATUS_EFFECT(id));
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_status_effects.dm:30
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        REMOVE_TRAIT(owner, TRAIT_NODEATH, TRAIT_STATUS_EFFECT(id));
        return dot;
    }
}
