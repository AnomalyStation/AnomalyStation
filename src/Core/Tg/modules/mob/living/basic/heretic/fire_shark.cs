// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/fire_shark.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/heretic/fire_shark.dm:1
public partial class mob_living_basic_heretic_summon_fire_shark : mob_living_basic_heretic_summon
{
    // tg: code/modules/mob/living/basic/heretic/fire_shark.dm:26
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_death_gases), typeof(datum_gas_plasma), 40));
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        Waiting.NoSleep(AddElement(typeof(datum_element_venomous), typeof(datum_reagent_phlogiston), 2, Dm.named("injection_flags", INJECT_CHECK_PENETRATE_THICK)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_swarming)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_regenerator), Dm.named("outline_colour", COLOR_DARK_RED)));
        ADD_TRAIT(this, TRAIT_SPACEWALK, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_FREE_HYPERSPACE_MOVEMENT, INNATE_TRAIT);
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }
}

// tg: code/modules/mob/living/basic/heretic/fire_shark.dm:38
public partial class mob_living_basic_heretic_summon_fire_shark_wild : mob_living_basic_heretic_summon_fire_shark
{
}
