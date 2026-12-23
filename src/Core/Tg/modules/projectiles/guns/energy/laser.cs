// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/energy/laser.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_energy_laser;

namespace Anomaly.Core.Tg;

// The file whole: the laser gun, the pistol, the carbine and the practice lasers (M7x slice B), the cyborg's (silicons SI2), the Cybersun
// S-120's full auto and empty lore, the laser tag guns' empty lore (gaps CL1: the laser tag game, their tag pins and the vests' lasertag
// component); gaps GU1 (D333): the assault laser's seclight mount, the retro, old, soulful, hellfire, antique (captain's), scatter shot,
// scatter and X-ray lasers' lore, and the compact laser shotgun's pump rack after each shot. The laser cannon, the energy shotgun and the
// luxury paywall laser declare no procs. The var blocks are generated (D111).

// tg: code/modules/projectiles/guns/energy/laser.dm:1
public partial class obj_item_gun_energy_laser : obj_item_gun_energy
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:23
    public override async DmTask add_seclight_point()
    {
        Waiting.NoSleep(AddComponent(typeof(datum_component_seclite_attachable), Dm.named("light_overlay_icon", Dm.resource("icons/obj/weapons/guns/flashlights.dmi")), Dm.named("light_overlay", "flight"), Dm.named("overlay_x", 18), Dm.named("overlay_y", 12)));
    }

    // tg: code/modules/projectiles/guns/energy/laser.dm:12
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        // Only regular lasguns can be slapcrafted
        if (type != typeof(obj_item_gun_energy_laser))
            return dot;
        // var/static/list/slapcraft_recipe_list (a proc-level static, rules 10.6)
        Waiting.NoSleep(AddElement(
            typeof(datum_element_slapcrafting),
            Dm.named("slapcraft_recipes", TgState.Current.obj_item_gun_energy_laser__Initialize__slapcraft_recipe_list)));
        return dot;
    }
}

// Laser Gun
// tg: code/modules/projectiles/guns/energy/laser.dm:321 (interleaved types, rules 1.9)
public partial class obj_item_gun_energy_laser : obj_item_gun_energy
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:321
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_5_heat_delivery_system)));
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:30
public partial class obj_item_gun_energy_laser_pistol : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:40
    public override async DmTask add_seclight_point()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:67
public partial class obj_item_gun_energy_laser_practice : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:75
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// Laser Carbine
// tg: code/modules/projectiles/guns/energy/laser.dm:461 (interleaved types, rules 1.9)
public partial class obj_item_gun_energy_laser_carbine : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:461
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_5_r_rapid_heat)));
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:124
public partial class obj_item_gun_energy_laser_carbine_practice : obj_item_gun_energy_laser_carbine
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:132
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// The static lists of the laser gun (rules 10.6: type-level statics live in TgState).
public sealed partial class TgState
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:17  var/static/list/slapcraft_recipe_list
    internal DmList obj_item_gun_energy_laser__Initialize__slapcraft_recipe_list = Dm.list(typeof(datum_crafting_recipe_laser_xraylaser), typeof(datum_crafting_recipe_laser_hellgun), typeof(datum_crafting_recipe_laser_ioncarbine));
}

// tg: code/modules/projectiles/guns/energy/laser.dm:104
public partial class obj_item_gun_energy_laser_cybersun : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:114
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_automatic_fire), 0.15f * SECONDS, Dm.named("allow_akimbo", FALSE)));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/laser.dm:118
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:183
public partial class obj_item_gun_energy_laser_cyborg : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:189
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_empprotection), EMP_PROTECT_ALL));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/laser.dm:193
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

////////Laser Tag////////////////////

// tg: code/modules/projectiles/guns/energy/laser.dm:271
public partial class obj_item_gun_energy_laser_bluetag : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:286
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:289
public partial class obj_item_gun_energy_laser_redtag : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:301
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:43
public partial class obj_item_gun_energy_laser_assault : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:60
    public override async DmTask add_seclight_point()
    {
        await AddComponent(typeof(datum_component_seclite_attachable), Dm.named("light_overlay_icon", Dm.resource("icons/obj/weapons/guns/flashlights.dmi")), Dm.named("light_overlay", "flight"), Dm.named("overlay_x", 18), Dm.named("overlay_y", 30));
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:135
public partial class obj_item_gun_energy_laser_retro_old : obj_item_gun_energy_laser_retro
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:139
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:168
public partial class obj_item_gun_energy_laser_captain_scattershot : obj_item_gun_energy_laser_captain
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:180
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:196
public partial class obj_item_gun_energy_laser_scatter : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:202
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// tg: code/modules/projectiles/guns/energy/laser.dm:217
public partial class obj_item_gun_energy_laser_scatter_shotty_compact : obj_item_gun_energy_laser_scatter_shotty
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:228
    public override async DmTask<object> shoot_live_shot(mob_living user = null, float? pointblank = null, atom pbtarget = null, float? message = null)
    {
        object dot = await base.shoot_live_shot(user, pointblank, pbtarget, message);
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.playsound), this, Dm.resource("sound/items/weapons/gun/shotgun/rack.ogg"), 30, TRUE), 0.2f * SECONDS, file: "code/modules/projectiles/guns/energy/laser.dm", line: 230);
        return dot;
    }
}

// The Deep Lore //

// Retro Laser Gun
// tg: code/modules/projectiles/guns/energy/laser.dm:78
public partial class obj_item_gun_energy_laser_retro : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:341
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_1_heat_delivery_system)));
    }
}

// Soulful Laser Gun
// tg: code/modules/projectiles/guns/energy/laser.dm:85
public partial class obj_item_gun_energy_laser_soul : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:361
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_3_heat_delivery_system)));
    }
}

// hellfire laser gun
// tg: code/modules/projectiles/guns/energy/laser.dm:142
public partial class obj_item_gun_energy_laser_hellgun : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:383
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_4_heat_delivery_system)));
    }
}

// Antique Laser Gun
// tg: code/modules/projectiles/guns/energy/laser.dm:153
public partial class obj_item_gun_energy_laser_captain : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:411
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.for_a_brief_period_nanotrasen_produced_a)));
    }
}

// X-ray Laser Gun
// tg: code/modules/projectiles/guns/energy/laser.dm:250
public partial class obj_item_gun_energy_laser_xray : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/laser.dm:438
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.the_nt_type_6_heat_delivery_system)));
    }
}
