// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/away_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_spawn_ghost_roles_away_roles;

namespace Anomaly.Core.Tg;

// The var blocks are generated.

//roles found on away missions, if you can remember to put them here.

//undead that protect a zlevel

// tg: code/modules/mob_spawn/ghost_roles/away_roles.dm:6
public partial class obj_effect_mob_spawn_ghost_role_human_skeleton : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/away_roles.dm:17
    [DmParams("new_spawn", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        to_chat(spawned_mob, I18n.T(Tx.you_have_this_horrible_lurching_feeling));
        Waiting.NoSleep(spawned_mob.AddComponent(typeof(datum_component_stationstuck), PUNISHMENT_MURDER, I18n.T(Tx.you_experience_a_feeling_like_a_stressed)));
    }
}

// tg: code/modules/mob_spawn/ghost_roles/away_roles.dm:22
public partial class obj_effect_mob_spawn_ghost_role_human_zombie : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/away_roles.dm:33
    [DmParams("new_spawn", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        to_chat(spawned_mob, I18n.T(Tx.you_have_this_horrible_lurching_feeling));
        Waiting.NoSleep(spawned_mob.AddComponent(typeof(datum_component_stationstuck), PUNISHMENT_MURDER, I18n.T(Tx.you_experience_a_feeling_like_a_stressed)));
    }
}
