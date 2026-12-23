// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_ninja/equipment/energy_katana.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_space_ninja_equipment_energy_katana;

namespace Anomaly.Core.Tg;

// The whole file: the energy katana (30 force, three right-click dashes that come back after 20 seconds, and a ninja's thrown katana is
// caught by its owner) and its dash action. The var blocks are generated.

// tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:12
public partial class obj_item_energy_katana : obj_item
{
    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:47
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        jaunt = Dm.@new<datum_action_innate_dash_ninja>(this);
        spark_system = Dm.@new<datum_effect_system_basic_spark_spread>(this, 5f, FALSE);
        spark_system.attach(this);
        return dot;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:53
    public override async DmTask<object> ranged_interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (isliving(interacting_with))
        {
            await jaunt.attack_teleport(user, interacting_with as mob_living);
            return ITEM_INTERACT_SUCCESS;
        }
        if (Dm.truthy(await jaunt.teleport(user, interacting_with)))
            return ITEM_INTERACT_SUCCESS;
        return NONE;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:61
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!QDELETED(jaunt))
            await jaunt.Grant(user, this);
    }

    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:66
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        if (!QDELETED(jaunt))
            await jaunt.Remove(user);
        return dot;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:71
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref spark_system);
        QDEL_NULL(ref jaunt);
        return base.Destroy(force);
    }
}

// tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:76
public partial class datum_action_innate_dash_ninja : datum_action_innate_dash
{
    // this action should be invisible, as its handled by right-click
    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:83
    public override async DmTask GiveAction(mob viewer = null)
    {
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:86
    public override void HideFrom(mob viewer = null)
    {
    }

    /// Teleports to a tile adjacent to a mob, then attacks it
    // tg: code/modules/antagonists/space_ninja/equipment/energy_katana.dm:90
    public virtual async DmTask attack_teleport(mob_living user = null, mob_living stabbing = null)
    {
        DmList line = get_line(user, stabbing) as DmList;
        var sword = target as obj_item;
        if (Dm.length(line) <= 1 || !Dm.truthy(await teleport(user, line[Dm.length(line) - 1] as atom))) // teleports to the second last turf, should be adjacent to the target
            return;
        if (!Dm.truthy(await stabbing.IsReachableBy(user, sword?.reach)))
            return;
        await sword.melee_attack_chain(user, stabbing);
        if (prob(5) && Dm.truthy(check_holidays(APRIL_FOOLS)))
            await user.say(I18n.T(Tx.heh_nothin_personnel_kid), forced: "*teleports behind you**");
    }
}
