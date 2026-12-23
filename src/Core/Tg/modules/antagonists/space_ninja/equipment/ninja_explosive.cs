// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_space_ninja_equipment_ninja_explosive;

namespace Anomaly.Core.Tg;

// The whole file: the spider charge, the space ninja's c4: a stronger blast, only plantable and detonated in the one area the
// bombing objective names. The var block is generated.

// tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:10
public partial class obj_item_grenade_c4_ninja : obj_item_grenade_c4
{
    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:20
    public override object Destroy(float? force = null)
    {
        detonator = null;
        detonation_area = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:25
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (!Dm.truthy(IS_SPACE_NINJA(user)))
            return dot;
        if (detonation_area == null)
            Dm.append(ref dot, span_notice(I18n.T(Tx.this_one_was_provided_with_no_destinatio)));
        else
            Dm.append(ref dot, span_notice(I18n.T(Tx.this_device_will_only_function_in, detonation_area)));
        return dot;
    }

    /// Sets the allowed location for charge detonation from the ninja's bombing objective.
    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:42
    public virtual void set_detonation_area(datum_antagonist_ninja ninja_antag = null)
    {
        if (ninja_antag == null)
            return;
        var objective = Dm.locate<datum_objective_plant_explosive>(ninja_antag.objectives);
        if (objective == null)
            return;
        detonation_area = objective.detonation_location;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:50
    public override async DmTask<object> plant_c4(atom bomb_target = null, mob_living user = null)
    {
        if (!Dm.truthy(IS_SPACE_NINJA(user)))
        {
            await say(I18n.T(Tx.access_denied));
            return FALSE;
        }
        if (!Dm.truthy(check_loc(bomb_target, user)))
            return FALSE;
        if (!Dm.truthy(await base.plant_c4(bomb_target, user)))
            return FALSE;
        detonator = WEAKREF(user) as datum_weakref;
        return TRUE;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:59
    public override async DmTask<object> detonate(mob_living lanced_by = null)
    {
        if (!Dm.truthy(check_loc(target, detonator.resolve() as mob))) // if its moved, deactivate the c4
        {
            var new_c4 = Dm.@new<obj_item_grenade_c4_ninja>(target.loc);
            new_c4.detonation_area = detonation_area;
            await new_c4.say(I18n.T(Tx.invalid_location));
            target.cut_overlay(plastic_overlay);
            qdel(this);
            return null;
        }
        //Since we already did the checks in afterattack, the denonator must be a ninja with the bomb objective.
        if (detonator == null)
            return null;
        var ninja = detonator.resolve() as mob;
        object dot = await base.detonate(lanced_by);
        if (!Dm.truthy(dot))
            return dot;
        if (ninja == null)
            return dot;
        var ninja_antag = ninja.mind.has_antag_datum(typeof(datum_antagonist_ninja)) as datum_antagonist_ninja;
        var objective = Dm.locate<datum_objective_plant_explosive>(ninja_antag.objectives);
        if (objective != null)
            objective.completed = TRUE;
        return dot;
    }

    /// Checks to see if the c4 is in the correct place when being planted.
    // tg: code/modules/antagonists/space_ninja/equipment/ninja_explosive.dm:90
    public virtual object check_loc(atom bomb_target = null, mob user = null)
    {
        if (detonation_area == null)
        {
            balloon_alert(user, I18n.T(Tx.no_location_set));
            return FALSE;
        }
        if (get_area(bomb_target) != detonation_area)
        {
            if (!Dm.truthy(active))
                balloon_alert(user, I18n.T(Tx.wrong_location));
            return FALSE;
        }
        return TRUE;
    }
}
