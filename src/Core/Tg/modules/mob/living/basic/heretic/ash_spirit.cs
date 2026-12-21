// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/ash_spirit.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Player-only mob which is fast, can jaunt a short distance, and is dangerous at close range
 */
// tg: code/modules/mob/living/basic/heretic/ash_spirit.dm:5
public partial class mob_living_basic_heretic_summon_ash_spirit : mob_living_basic_heretic_summon
{
    // tg: code/modules/mob/living/basic/heretic/ash_spirit.dm:16
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        grant_actions_by_list(Dm.list(
            typeof(datum_action_cooldown_spell_fire_sworn),
            typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash)));
        return dot;
    }

    // tg: code/modules/mob/living/basic/heretic/ash_spirit.dm:24
    public override object Life(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.Life(seconds_per_tick, __extra);
        Waiting.NoSleep(adjust_brute_loss(-3)); // 3 health passively healing
        return dot;
    }
}
