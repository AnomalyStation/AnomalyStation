// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/_heretic_summon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/heretic/_heretic_summon.dm:1
[DmPath("/mob/living/basic/heretic_summon")]
public partial class mob_living_basic_heretic_summon : mob_living_basic
{
    // tg: code/modules/mob/living/basic/heretic/_heretic_summon.dm:38
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), typeof(obj_effect_gibspawner_generic)));
        ADD_TRAIT(this, TRAIT_HERETIC_SUMMON, INNATE_TRAIT);
        return dot;
    }
}
