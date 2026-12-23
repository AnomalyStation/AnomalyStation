// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_equipment_gear_abductor_clothing;

namespace Anomaly.Core.Tg;

// The abductor agent's vest: a combat mode with a stimulant and a stealth mode that dresses the wearer in a scanned crewman's
// appearance and visible name.

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:1
public partial class obj_item_clothing_suit_armor_abductor : obj_item_clothing_suit_armor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:177
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSobj, this);
        foreach (obj_machinery_abductor_console mothership_console in Dm.each_cast<obj_machinery_abductor_console>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_console))))
        {
            if (mothership_console.vest == this)
            {
                mothership_console.vest = null;
                break;
            }
        }
        return base.Destroy(force);
    }
}

// tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:16
public partial class obj_item_clothing_suit_armor_abductor_vest : obj_item_clothing_suit_armor_abductor
{
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:62
    public virtual void toggle_nodrop()
    {
        if (HAS_TRAIT_FROM(this, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT))
            REMOVE_TRAIT(this, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT);
        else
            ADD_TRAIT(this, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT);
        if (ismob(loc))
            to_chat(loc, span_notice(I18n.T(Tx.your_vest_is_now, HAS_TRAIT_FROM(this, TRAIT_NODROP, ABDUCTOR_VEST_TRAIT) ? I18n.T(Tx.locked) : I18n.T(Tx.unlocked))));
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:70
    public virtual void flip_mode()
    {
        switch (Dm.num(mode))
        {
            case VEST_STEALTH:
                mode = VEST_COMBAT;
                DeactivateStealth();
                set_armor(typeof(datum_armor_abductor_combat));
                icon_state = "vest_combat";
                break;
            case VEST_COMBAT: // TO STEALTH
                mode = VEST_STEALTH;
                set_armor(typeof(datum_armor_abductor_vest));
                icon_state = "vest_stealth";
                break;
        }
        if (ishuman(loc))
        {
            var human_target = loc as mob_living_carbon_human;
            Waiting.Detach(human_target.update_worn_oversuit());
        }
        Waiting.Detach(update_item_action_buttons());
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:88
    public virtual void SetDisguise(datum_icon_snapshot entry = null)
    {
        disguise = entry;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:91
    public virtual void ActivateStealth()
    {
        if (disguise == null)
            return;
        stealth_active = TRUE;
        if (!ishuman(loc))
            return;
        var wearer = loc as mob_living_carbon_human;
        Dm.@new<obj_effect_temp_visual_dir_setting_ninja_cloak>(get_turf(wearer), wearer.dir);
        RegisterSignal(wearer, COMSIG_HUMAN_GET_VISIBLE_NAME, nameof(return_disguise_name));
        // Reassert disguise after z-level transitions complete
        RegisterSignal(wearer, COMSIG_MOVABLE_Z_CHANGED, nameof(on_z_changed));
        wearer.icon = disguise.icon;
        wearer.icon_state = disguise.icon_state as string;
        wearer.cut_overlays();
        wearer.add_overlay(disguise.overlays);
        Waiting.Detach(wearer.update_held_items());
        wearer.update_visible_name();
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:108
    [SignalHandler]
    public virtual void return_disguise_name(mob_living_carbon_human source = null, DmList identity = null)
    {
        if (Dm.truthy(identity[VISIBLE_NAME_FORCED])) // name-forcing overrides disguise
            return;
        identity[VISIBLE_NAME_FACE] = disguise.name;
        identity[VISIBLE_NAME_ID] = "";
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:114
    public virtual void DeactivateStealth()
    {
        if (!Dm.truthy(stealth_active))
            return;
        stealth_active = FALSE;
        if (!ishuman(loc))
            return;
        var wearer = loc as mob_living_carbon_human;
        Dm.@new<obj_effect_temp_visual_dir_setting_ninja>(get_turf(wearer), wearer.dir);
        UnregisterSignal(wearer, COMSIG_HUMAN_GET_VISIBLE_NAME);
        UnregisterSignal(wearer, COMSIG_MOVABLE_Z_CHANGED);
        Waiting.Detach(wearer.regenerate_icons());
        wearer.update_visible_name();
    }

    /// After a z-level change, reapply the disguise overlays to override any rebuilt base overlays
    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:126
    [SignalHandler]
    public virtual void on_z_changed(datum source = null, turf old_turf = null, turf new_turf = null, float? same_z_layer = null)
    {
        if (!Dm.truthy(stealth_active) || !ishuman(loc) || disguise == null)
            return;
        _addtimer(Dm.@new<datum_callback>(this, nameof(reassert_disguise)), 0, file: "code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm", line: 130);
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:132
    public virtual void reassert_disguise()
    {
        if (!Dm.truthy(stealth_active) || !ishuman(loc) || disguise == null)
            return;
        var wearer = loc as mob_living_carbon_human;
        wearer.icon = disguise.icon;
        wearer.icon_state = disguise.icon_state as string;
        wearer.cut_overlays();
        wearer.add_overlay(disguise.overlays);
        wearer.update_visible_name();
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:143
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        DeactivateStealth();
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:146
    public override async DmTask<object> IsReflect(object def_zone = null)
    {
        DeactivateStealth();
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:150
    public override async DmTask<object> ui_action_click(mob user = null, object actiontype = null)
    {
        switch (Dm.num(mode))
        {
            case VEST_COMBAT:
                await Adrenaline();
                break;
            case VEST_STEALTH:
                if (Dm.truthy(stealth_active))
                    DeactivateStealth();
                else
                    ActivateStealth();
                break;
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:160
    public virtual async DmTask Adrenaline()
    {
        if (ishuman(loc))
        {
            if (combat_cooldown < Dm.initial(this, (obj_item_clothing_suit_armor_abductor_vest p) => p.combat_cooldown))
            {
                to_chat(loc, span_warning(I18n.T(Tx.combat_injection_is_still_recharging)));
                return;
            }
            var wearer = loc as mob_living_carbon_human;
            await wearer.adjust_stamina_loss(-75);
            await wearer.SetUnconscious(0);
            await wearer.SetStun(0);
            await wearer.SetKnockdown(0);
            await wearer.SetImmobilized(0);
            await wearer.SetParalyzed(0);
            combat_cooldown = 0;
            START_PROCESSING(SSobj, this);
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/gear/abductor_clothing.dm:174
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        combat_cooldown += Dm.num(seconds_per_tick);
        if (combat_cooldown >= Dm.initial(this, (obj_item_clothing_suit_armor_abductor_vest p) => p.combat_cooldown))
            STOP_PROCESSING(SSobj, this);
        return null;
    }
}
