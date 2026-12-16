// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/ghost_roles/fugitive_hunter_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the fugitive hunters' sleeper pods on their ships. A ghost woken in one becomes a fugitive hunter of the pod's
// backstory and is greeted with it; a bounty hunter's pod leaves an empty sleeper behind. The var blocks are generated.

// tg: code/modules/mob_spawn/ghost_roles/fugitive_hunter_roles.dm:2
public partial class obj_effect_mob_spawn_ghost_role_human_fugitive : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/mob_spawn/ghost_roles/fugitive_hunter_roles.dm:11
    [DmParams("spawned_human", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        var fughunter = Dm.@new<datum_antagonist_fugitive_hunter>();
        fughunter.backstory = back_story;
        Waiting.NoSleep(spawned_mob.mind.add_antag_datum(fughunter));
        Waiting.NoSleep(fughunter.greet());
        message_admins(Dm.text("[] has been made into a Fugitive Hunter by an event.", ADMIN_LOOKUPFLW(spawned_mob)));
        spawned_mob.log_message("was spawned as a Fugitive Hunter by an event.", LOG_GAME);
    }
}

// tg: code/modules/mob_spawn/ghost_roles/fugitive_hunter_roles.dm:49
public partial class obj_effect_mob_spawn_ghost_role_human_fugitive_bounty : obj_effect_mob_spawn_ghost_role_human_fugitive
{
    // tg: code/modules/mob_spawn/ghost_roles/fugitive_hunter_roles.dm:59
    public override object Destroy(float? force = null)
    {
        var S = Dm.@new<obj_structure_fluff_empty_sleeper>(drop_location());
        Waiting.NoSleep(S.setDir(dir));
        return base.Destroy(force);
    }
}
