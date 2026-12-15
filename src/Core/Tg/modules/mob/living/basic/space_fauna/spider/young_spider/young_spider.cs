// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * # Young Spider
 *
 * A mob which can be created by spiderlings/spider eggs.
 * The basic type is the guard, which is slow but sturdy and outputs good damage.
 * All spiders can produce webbing.
 */
// tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider.dm:8
public partial class mob_living_basic_spider_growing_young : mob_living_basic_spider_growing
{
    // The earlier of the two definitions tg gives this type (the later one, young_spider_subtypes.dm:75, calls it as its ..()).
    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider.dm:24
    public object Initialize__d0(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_retaliate)));
        Waiting.NoSleep(AddElement(typeof(datum_element_ai_flee_while_injured)));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/young_spider/young_spider.dm:45
    public override async DmTask<object> start_pulling(atom_movable pulled_atom = null, object state = null, object force = null, float? supress_message = null) // we're TOO FUCKING WEAK
    {
        return null;
    }
}
