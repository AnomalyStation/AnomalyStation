// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/cult/constructs/artificer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/cult/constructs/artificer.dm:1
public partial class mob_living_basic_construct_artificer : mob_living_basic_construct
{
    // tg: code/modules/mob/living/basic/cult/constructs/artificer.dm:36
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_retaliate)));
        ADD_TRAIT(this, TRAIT_MEDICAL_HUD, INNATE_TRAIT);
        return dot;
    }
}

// tg: code/modules/mob/living/basic/cult/constructs/artificer.dm:53
public partial class mob_living_basic_construct_artificer_angelic : mob_living_basic_construct_artificer
{
    // tg: code/modules/mob/living/basic/cult/constructs/artificer.dm:54
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_ANGELIC, INNATE_TRAIT);
        return dot;
    }
}
