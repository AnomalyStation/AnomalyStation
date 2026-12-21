// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated.

/**
 * Checks whether the cult has enough souls to revive and finds a raise_dead rune
 * with a dead cultist on it. Sets BB_OCCUPIED_RUNE.
 */
// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:5
public partial class datum_bt_node_ai_behavior_find_occupied_rune : datum_bt_node_ai_behavior
{
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:8
    public override object perform(object seconds_per_tick = null, datum_ai_controller controller = null)
    {
        if (((GLOB.sacrificed?.len ?? 0) - SOULS_TO_REVIVE - GLOB.sacrifices_used) < 0)
        {
            controller.clear_blackboard_key(BB_OCCUPIED_RUNE);
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
        }

        var cult_team = controller.blackboard[BB_CULT_TEAM] as datum_team_cult;
        if (cult_team == null)
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;

        foreach (obj_effect_rune_raise_dead target_rune in Dm.each<obj_effect_rune_raise_dead>(oview(9, controller.pawn)))
        {
            controller.set_blackboard_key(BB_NEARBY_RUNE, target_rune);
            var occupant = Dm.locate_type(typeof(mob_living_carbon_human), get_turf(target_rune)) as mob_living;
            if (occupant == null || !Dm.eq(occupant.stat, DEAD) || !Dm.truthy(IS_CULTIST(occupant)))
                continue;
            controller.set_blackboard_key(BB_OCCUPIED_RUNE, target_rune);
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_SUCCEEDED;
        }

        return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
    }
}

/**
 * Activates a raise_dead rune at BB_OCCUPIED_RUNE, reviving the dead cultist on it.
 * Must be adjacent. Clears BB_OCCUPIED_RUNE on finish.
 */
// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:31
public partial class datum_bt_node_ai_behavior_activate_rune : datum_bt_node_ai_behavior
{
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:34
    public override object perform(object seconds_per_tick = null, datum_ai_controller controller = null)
    {
        var target = controller.blackboard[BB_OCCUPIED_RUNE] as atom;
        if (QDELETED(target))
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
        if (!Dm.truthy(Waiting.NoSleep(controller.pawn.Adjacent(target))))
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
        var cult_team = controller.blackboard[BB_CULT_TEAM] as datum_team_cult;
        var revive_mob = Dm.locate_type(typeof(mob_living), get_turf(target)) as mob_living;
        if (revive_mob == null || !Dm.eq(revive_mob.stat, DEAD) || !Dm.@in(revive_mob.mind, cult_team.members))
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
        Waiting.Detach(controller.ai_interact(target));
        return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_SUCCEEDED;
    }

    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:47
    public override async DmTask finish_action(datum_ai_controller controller = null, object succeeded = null)
    {
        await base.finish_action(controller, succeeded);
        controller.clear_blackboard_key(BB_OCCUPIED_RUNE);
    }
}

/**
 * Finds a dead cultist that can be dragged to a rune for revival. Sets BB_DEAD_CULTIST.
 * Skips cultists that are already on a raise_dead rune or being pulled by someone else.
 */
// tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:56
public partial class datum_bt_node_ai_behavior_find_dead_cultist : datum_bt_node_ai_behavior
{
    // tg: code/modules/mob/living/basic/pets/pet_cult/pet_cult_bt.dm:59
    public override object perform(object seconds_per_tick = null, datum_ai_controller controller = null)
    {
        if (((GLOB.sacrificed?.len ?? 0) - SOULS_TO_REVIVE - GLOB.sacrifices_used) < 0)
        {
            controller.clear_blackboard_key(BB_DEAD_CULTIST);
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
        }

        var our_pawn = controller.pawn as mob_living;
        if (our_pawn.pulling != null)
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;

        var cult_team = controller.blackboard[BB_CULT_TEAM] as datum_team_cult;
        if (cult_team == null)
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;

        foreach (mob_living_carbon_human target in Dm.each<mob_living_carbon_human>(oview(9, our_pawn)))
        {
            if (!Dm.eq(target.stat, DEAD) || !Dm.truthy(IS_CULTIST(target)))
                continue;
            if (target.buckled != null || target.move_resist > our_pawn.move_force || target.pulledby != null)
                continue;
            if (Dm.locate_type(typeof(obj_effect_rune_raise_dead), target.loc) != null)
                continue;
            controller.set_blackboard_key(BB_DEAD_CULTIST, target);
            return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_SUCCEEDED;
        }

        return AI_BEHAVIOR_DELAY | AI_BEHAVIOR_FAILED;
    }
}
