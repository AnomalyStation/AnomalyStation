// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_equipment.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_capture_the_flag_ctf_equipment;

namespace Anomaly.Core.Tg;

// The whole file: the procs of the shared CTF types. The per-team types (red, blue, green, yellow) only change vars, so they stay
// generated. The var blocks are generated.

// tg: code/modules/capture_the_flag/ctf_equipment.dm:3
public partial class obj_projectile_beam_ctf : obj_projectile_beam
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:7
    public override async DmTask<object> prehit_pierce(atom target = null)
    {
        if (!is_ctf_target(target))
        {
            damage = 0;
            return PROJECTILE_PIERCE_NONE; /// hey uhhh don't hit anyone behind them
        }
        return await base.prehit_pierce(target);
    }

    // tg: code/modules/capture_the_flag/ctf_equipment.dm:13
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (is_ctf_target(target) && (blocked ?? 0) == 0)
        {
            if (iscarbon(target))
            {
                mob_living_carbon target_mob = target as mob_living_carbon;
                await target_mob.apply_damage(150);
            }
            return BULLET_ACT_HIT;
        }
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:23
public partial class obj_item_ammo_box_magazine_recharge_ctf : obj_item_ammo_box_magazine_recharge
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:26
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:30
public partial class obj_item_ammo_casing_laser_ctf : obj_item_ammo_casing_laser
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:33
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:37
public partial class obj_item_gun_ballistic_automatic_laser_ctf : obj_item_gun_ballistic_automatic_laser
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:45
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:61
public partial class obj_item_gun_ballistic_shotgun_ctf : obj_item_gun_ballistic_shotgun
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:74
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:94
public partial class obj_item_gun_ballistic_automatic_laser_ctf_marksman : obj_item_gun_ballistic_automatic_laser_ctf
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:101
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_scope), Dm.named("range_modifier", 1.7f)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:123
public partial class obj_item_gun_ballistic_automatic_pistol_deagle_ctf : obj_item_gun_ballistic_automatic_pistol_deagle
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:128
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:148
public partial class obj_item_gun_energy_laser_instakill : obj_item_gun_energy_laser
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:159
    public override async DmTask add_deep_lore()
    {
        return;
    }

    // tg: code/modules/capture_the_flag/ctf_equipment.dm:162
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_empprotection), EMP_PROTECT_ALL));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:166
public partial class obj_item_gun_energy_laser_instakill_ctf : obj_item_gun_energy_laser_instakill
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:166
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_delete_on_drop)));
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:177
public partial class obj_projectile_beam_instakill : obj_projectile_beam
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:183
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (iscarbon(target))
        {
            mob_living_carbon target_mob = target as mob_living_carbon;
            target_mob.visible_message(span_danger(I18n.T(Tx.explodes_into_a_shower_of_gibs, target_mob)));
            await target_mob.gib();
        }
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_equipment.dm:195
public partial class obj_item_clothing_suit_armor_vest_ctf : obj_item_clothing_suit_armor_vest
{
    // tg: code/modules/capture_the_flag/ctf_equipment.dm:217
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_shielded),
            Dm.named("max_charges", max_charges),
            Dm.named("recharge_start_delay", recharge_start_delay),
            Dm.named("charge_increment_delay", charge_increment_delay),
            Dm.named("charge_recovery", charge_recovery),
            Dm.named("lose_multiple_charges", lose_multiple_charges),
            Dm.named("show_charge_as_alpha", show_charge_as_alpha),
            Dm.named("shield_icon", team_shield_icon)));
        return dot;
    }
}
