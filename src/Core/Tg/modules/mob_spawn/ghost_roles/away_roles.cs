// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/away_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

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
        to_chat(spawned_mob, I18n.T("<b>You have this horrible lurching feeling deep down that your binding to this world will fail if you abandon this zone... Were you reanimated to protect something?</b>"));
        Waiting.NoSleep(spawned_mob.AddComponent(typeof(datum_component_stationstuck), PUNISHMENT_MURDER, I18n.T("You experience a feeling like a stressed twine being pulled until it snaps. Then, merciful nothing.")));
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
        to_chat(spawned_mob, I18n.T("<b>You have this horrible lurching feeling deep down that your binding to this world will fail if you abandon this zone... Were you reanimated to protect something?</b>"));
        Waiting.NoSleep(spawned_mob.AddComponent(typeof(datum_component_stationstuck), PUNISHMENT_MURDER, I18n.T("You experience a feeling like a stressed twine being pulled until it snaps. Then, merciful nothing.")));
    }
}
