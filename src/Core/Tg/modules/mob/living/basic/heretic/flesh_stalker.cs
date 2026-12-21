// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/heretic/flesh_stalker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Durable ambush mob with an EMP ability
// tg: code/modules/mob/living/basic/heretic/flesh_stalker.dm:2
public partial class mob_living_basic_heretic_summon_stalker : mob_living_basic_heretic_summon
{
    /// Actions to grant on spawn
    // tg: code/modules/mob/living/basic/heretic/flesh_stalker.dm:14
    static readonly ImmutableArray<object> actions_to_add =
    [
        Dm.kv(typeof(datum_action_cooldown_spell_emp_eldritch), BB_GENERIC_ACTION),
        typeof(datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash),
        Dm.kv(typeof(datum_action_cooldown_spell_shapeshift_eldritch), BB_SHAPESHIFT_ACTION),
    ];

    // tg: code/modules/mob/living/basic/heretic/flesh_stalker.dm:21
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_ai_target_timer)));
        grant_actions_by_list(Dm.list([.. actions_to_add]));
        return dot;
    }
}
