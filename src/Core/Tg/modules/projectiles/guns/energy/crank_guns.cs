// Translated from tgstation (snapshot 1d99bd7f): code/modules/projectiles/guns/energy/crank_guns.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_projectiles_guns_energy_crank_guns;

namespace Anomaly.Core.Tg;

// The whole file (gaps GU1, D333): the hand-cranked guns (datums/components/crank_recharge.dm): the laser musket and its heroic
// prime (the "charged" in-hand look at a full cell, the bayonet mount, the lore), the smoothbore disabler and its elite prime (the
// seclight mount), the thermal pistols, inferno and cryo, spun to charge (EMP-proof, the bayonet and seclight mounts, the lore),
// and the iconoclast's repeater (a two-round burst on full auto). The var blocks are generated (D111).

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:1
public partial class obj_item_gun_energy_laser_musket : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:14
    public override async DmTask add_bayonet_point()
    {
        await AddComponent(typeof(datum_component_bayonet_attachable), Dm.named("offset_x", 22), Dm.named("offset_y", 11));
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:17
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_crank_recharge),
            Dm.named("charging_cell", get_cell()),
            Dm.named("charge_amount", STANDARD_CELL_CHARGE * 0.5f),
            Dm.named("cooldown_time", 2 * SECONDS),
            Dm.named("charge_sound", Dm.resource("sound/items/weapons/laser_crank.ogg")),
            Dm.named("charge_sound_cooldown_time", 1.8f * SECONDS),
            Dm.named("charge_move", IGNORE_USER_LOC_CHANGE)));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:29
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        inhand_icon_state = Dm.text("[][]", Dm.initial(this, (obj_item p) => p.inhand_icon_state), Dm.eq(get_charge_ratio(), 4) ? "charged" : "");
        return await base.update_icon_state(__extra);
    }
}

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:48
public partial class obj_item_gun_energy_disabler_smoothbore : obj_item_gun_energy_disabler
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:65
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_crank_recharge),
            Dm.named("charging_cell", get_cell()),
            Dm.named("charge_amount", STANDARD_CELL_CHARGE),
            Dm.named("cooldown_time", 2 * SECONDS),
            Dm.named("charge_sound", Dm.resource("sound/items/weapons/laser_crank.ogg")),
            Dm.named("charge_sound_cooldown_time", 1.8f * SECONDS),
            Dm.named("charge_move", IGNORE_USER_LOC_CHANGE)));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:77
    public override async DmTask add_seclight_point()
    {
        await AddComponent(typeof(datum_component_seclite_attachable),
            Dm.named("light_overlay_icon", Dm.resource("icons/obj/weapons/guns/flashlights.dmi")),
            Dm.named("light_overlay", "flight"),
            Dm.named("overlay_x", 18),
            Dm.named("overlay_y", 12)); //i swear 1812 being the overlay numbers was accidental
    }
}

//Inferno and Cryo Pistols

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:105
public partial class obj_item_gun_energy_laser_thermal : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:117
    public override async DmTask add_bayonet_point()
    {
        await AddComponent(typeof(datum_component_bayonet_attachable), Dm.named("offset_x", 19), Dm.named("offset_y", 13));
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:120
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_empprotection), EMP_PROTECT_SELF | EMP_PROTECT_CONTENTS));
        Waiting.NoSleep(AddComponent(typeof(datum_component_crank_recharge),
            Dm.named("charging_cell", get_cell()),
            Dm.named("spin_to_win", TRUE),
            // LASER_SHOTS(8, STANDARD_CELL_CHARGE) (__DEFINES/projectiles.dm:89), inline (rules 11.1)
            Dm.named("charge_amount", ((100 * STANDARD_CELL_CHARGE) - Dm.mod(100 * STANDARD_CELL_CHARGE, 8)) / (100 * 8)),
            Dm.named("cooldown_time", 0.8f * SECONDS),
            Dm.named("charge_sound", Dm.resource("sound/items/weapons/kinetic_reload.ogg")),
            Dm.named("charge_sound_cooldown_time", 0.8f * SECONDS)));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:133
    public override async DmTask add_seclight_point()
    {
        await AddComponent(typeof(datum_component_seclite_attachable),
            Dm.named("light_overlay_icon", Dm.resource("icons/obj/weapons/guns/flashlights.dmi")),
            Dm.named("light_overlay", "flight"),
            Dm.named("overlay_x", 15),
            Dm.named("overlay_y", 9));
    }
}

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:158
public partial class obj_item_gun_energy_laser_musket_repeater : obj_item_gun_energy_laser_musket
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:177
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_crank_recharge),
            Dm.named("charging_cell", get_cell()),
            // LASER_SHOTS(6, STANDARD_CELL_CHARGE) (__DEFINES/projectiles.dm:89), inline (rules 11.1)
            Dm.named("charge_amount", ((100 * STANDARD_CELL_CHARGE) - Dm.mod(100 * STANDARD_CELL_CHARGE, 6)) / (100 * 6)),
            Dm.named("cooldown_time", 0.4f * SECONDS),
            Dm.named("charge_sound", Dm.resource("sound/machines/clockcult/integration_cog_install.ogg")),
            Dm.named("charge_sound_cooldown_time", 3 * SECONDS)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_automatic_fire), 0.5f * SECONDS));
        return dot;
    }

    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:189
    public override async DmTask add_deep_lore()
    {
        return;
    }
}

// The Deep Lore //

// Laser Musket

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:196 (interleaved types, rules 1.9)
public partial class obj_item_gun_energy_laser_musket : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:196
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.think_carefully)), this))),
            Dm.named("lore", I18n.T(Tx.the_first_examples_of_laser_muskets_emer)));
    }
}

// Thermal Pistols

// tg: code/modules/projectiles/guns/energy/crank_guns.dm:214 (interleaved types, rules 1.9)
public partial class obj_item_gun_energy_laser_thermal : obj_item_gun_energy_laser
{
    // tg: code/modules/projectiles/guns/energy/crank_guns.dm:214
    public override async DmTask add_deep_lore()
    {
        await AddElement(typeof(datum_element_examine_lore),
            Dm.named("lore_hint", span_notice(I18n.T(Tx.you_can_to_learn_a_little_more, EXAMINE_HINT(I18n.T(Tx.look_closer)), this))),
            Dm.named("lore", I18n.T(Tx.a_weapon_with_no_name_more_a)));
    }
}
