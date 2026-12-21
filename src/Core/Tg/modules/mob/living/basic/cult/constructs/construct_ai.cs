// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/cult/constructs/construct_ai.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Targeting strategy that will only allow mobs that constructs can heal.
// tg: code/modules/mob/living/basic/cult/constructs/construct_ai.dm:59
public partial class datum_targeting_strategy_basic_same_faction_construct : datum_targeting_strategy_basic_same_faction
{
    // tg: code/modules/mob/living/basic/cult/constructs/construct_ai.dm:62
    public override async DmTask<object> is_valid_target(mob_living living_mob = null, atom target = null, object vision_range = null, datum_ai_controller controller = null)
    {
        if (isconstruct(target) || target is mob_living_basic_shade)
            return await base.is_valid_target(living_mob, target, vision_range, controller);
        return FALSE;
    }
}
