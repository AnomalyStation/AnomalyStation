using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.Infrastructure_ClientSeam_UseHeldEquips;

namespace Anomaly.Core.Tg;

public partial class client
{
    /// <summary>DV1086: whether this player's use in hand puts on what it can wear when tg's use in hand would do nothing (SS14 faithful control preset). Presentation state of the client's choice.</summary>
    [NotHashed]
    public bool use_held_equips;
}

public static partial class ClientSeam
{
    /// <summary>DV1086: the verb path the SS14 faithful preset sends to turn the use in hand's equip rule on (<see cref="client.use_held_equips"/>); a port verb the stat panel never lists.</summary>
    public const string UseHeldEquipsOnVerb = "/mob/proc/use_held_equips_on";

    /// <summary>DV1086: the verb path that turns the use in hand's equip rule off again.</summary>
    public const string UseHeldEquipsOffVerb = "/mob/proc/use_held_equips_off";

    // DEVIATION(DV1086): only Z may replace a garment. Keep tg's quick equip, including its key listeners and storage
    // fallback, unless a garment is already in a matching worn slot (inventory.dm:574, before suit storage and pockets).
    private static void EquipHeldClothing(client player, obj_item_clothing held)
    {
        if (player.mob is not mob_living_carbon_human user || QDELETED(user) || CarriedStorages.IsClaimed(user, held))
            return;
        DmList priority = held.slot_equipment_priority ?? Dm.list(
            ITEM_SLOT_BACK, ITEM_SLOT_ID, ITEM_SLOT_ICLOTHING, ITEM_SLOT_OCLOTHING, ITEM_SLOT_MASK, ITEM_SLOT_HEAD,
            ITEM_SLOT_NECK, ITEM_SLOT_FEET, ITEM_SLOT_GLOVES, ITEM_SLOT_EARS, ITEM_SLOT_EYES, ITEM_SLOT_BELT);
        var slots = new List<int>();
        bool occupied = false;
        foreach (object entry in Dm.each(priority))
        {
            int slot = (int)Dm.num(entry);
            if (!CarriedStorages.WornSlots.Contains(slot) || slot is ITEM_SLOT_SUITSTORE or ITEM_SLOT_LPOCKET or ITEM_SLOT_RPOCKET
                || !Dm.truthy(Dm.bitand(held.slot_flags, slot)))
                continue;
            slots.Add(slot);
            if (user.get_item_by_slot(slot) is obj_item_clothing)
                occupied = true;
        }
        if (!occupied || Dm.truthy(user._listen_lookup?[COMSIG_KB_HUMAN_QUICKEQUIP_DOWN]))
        {
            PressKeybinding(player, typeof(datum_keybinding_human_quick_equip));
            return;
        }

        World world = World.Current;
        object caller = world.usr;
        try
        {
            world.usr = user;
            Waiting.Detach(EquipOrExchange(player, user, held, slots));
        }
        finally
        {
            world.usr = caller;
        }
    }

    private static async DmTask EquipOrExchange(client player, mob_living_carbon_human user, obj_item_clothing held, List<int> slots)
    {
        // As for tg's slot highlight, ask without starting a delay. The actual move or exchange pays it once.
        foreach (int slot in slots)
        {
            if (user.get_item_by_slot(slot) == null && Dm.truthy(await held.mob_can_equip(user, slot, disable_warning: TRUE, bypass_equip_delay_self: TRUE)))
            {
                CarriedStorages.Move(player, held.dm_id, MoveTarget.Slot, 0, slot);
                return;
            }
        }
        int hand = (int)Dm.num(user.active_hand_index);
        foreach (int slot in slots)
        {
            if (slot is ITEM_SLOT_BACK or ITEM_SLOT_ID or ITEM_SLOT_BELT || user.get_item_by_slot(slot) is not obj_item_clothing worn
                || !CanExchange(player, user, hand, held, slot, worn))
                continue;
            if (slots.Count > 1 && !Dm.truthy(await held.mob_can_equip(user, slot, disable_warning: TRUE, bypass_equip_delay_self: TRUE, ignore_equipped: TRUE)))
                continue;
            if (!CarriedStorages.Claim(user, held, worn))
                return;
            try
            {
                // Both items stay where they are throughout tg's interruptible equip delay. A failed or stale
                // attempt ends here, even if the player has an open bag or another available slot.
                float delay = held.equip_delay_self;
                if (!Dm.truthy(await held.mob_can_equip(user, slot, ignore_equipped: TRUE)))
                    return;
                if (delay != held.equip_delay_self || !CanExchange(player, user, hand, held, slot, worn))
                    return;
                if (delay > 0 && !Dm.truthy(await held.mob_can_equip(user, slot, disable_warning: TRUE, bypass_equip_delay_self: TRUE, ignore_equipped: TRUE)))
                    return;
                await ExchangeClothing(user, hand, held, slot, worn);
            }
            finally
            {
                CarriedStorages.Release(user, held, worn);
            }
            return;
        }
        to_chat(user, span_warning(I18n.T(Tx.you_are_unable_to_swap_those_clothes)));
    }

    private static bool CanExchange(client player, mob_living_carbon_human user, int hand, obj_item_clothing held, int slot, obj_item_clothing worn)
    {
        if (!player.dm_connected || player.gc_destroyed != null || player.mob != user || user.client != player || QDELETED(user)
            || QDELETED(held) || QDELETED(worn) || held.loc != user || worn.loc != user || held == worn
            || !Dm.eq(user.active_hand_index, hand) || user.get_active_held_item() != held || user.get_item_by_slot(slot) != worn
            || !Dm.truthy(Dm.bitand(worn.slot_flags, slot)) || HeldUseOf(held, Ss14Faithful(user), player.use_held_equips) != HeldUse.Equip)
            return false;
        // Slot click and attempt_pickup. Heavy gravity needs a separate pickup delay.
        if (user.stat == DEAD || Dm.truthy(user.incapacitated) || world.time <= Dm.num(user.next_move) || user.loc is obj_vehicle_sealed_mecha
            || Dm.truthy(Dm.bitand(hidden_slots_to_inventory_slots(user.obscured_slots), slot)) || !Dm.truthy(user.can_unarmed_attack())
            || Dm.gt(user.has_gravity(), STANDARD_GRAVITY)
            || (slot is ITEM_SLOT_HEAD or ITEM_SLOT_MASK && (user.@internal != null || user.external != null)))
            return false;
        // Custom hand handlers can refuse or replace an item between placements.
        if (Dm.truthy(user._listen_lookup?[COMSIG_LIVING_TRY_PUT_IN_HAND])
            || Dm.truthy(user._listen_lookup?[COMSIG_LIVING_PICKED_UP_ITEM])
            || !SafeExchangeObservers(user, slot, COMSIG_MOB_EQUIPPED_ITEM)
            || !SafeExchangeObservers(user, slot, COMSIG_MOB_UNEQUIPPED_ITEM)
            || !SafeExchangeObservers(user, slot, COMSIG_MOB_DROPPED_ITEM))
            return false;
        if (!Dm.truthy(user.put_in_hand_check(worn)) || !Dm.truthy(user.canUnEquip(held)) || !Dm.truthy(user.canUnEquip(worn))
            || !PlainClothing(held) || !PlainClothing(worn) || !Dm.truthy(worn.can_mob_unequip(user)))
            return false;
        if (slot != ITEM_SLOT_OCLOTHING || user.s_store == null)
            return true;
        // _species.dm:643 checks against the suit already on the wearer. Ask the same question of its replacement.
        obj_item stored = user.s_store;
        return held is obj_item_clothing_suit suit && !QDELETED(stored) && stored.loc == user && !HAS_TRAIT(stored, TRAIT_NODROP)
            && (Dm.truthy(is_type_in_typecache(stored, GLOB.any_suit_storage)) || stored.w_class == WEIGHT_CLASS_TINY
                || stored.w_class <= WEIGHT_CLASS_BULKY && Dm.truthy(is_type_in_list(stored, suit.allowed)));
    }

    // RegisterSignal stores one observer directly or several in a list. Check every callback, including
    // those alongside the normal foot overlay. Never suppress signals or trust other methods on the same type.
    private static bool SafeExchangeObservers(mob_living_carbon_human user, int slot, string signal)
    {
        object listeners = user._listen_lookup?[signal];
        if (listeners is not DmList list)
            return listeners == null || Safe(listeners);
        foreach (object listener in Dm.each(list))
            if (!Safe(listener))
                return false;
        return list.len > 0;

        bool Safe(object entry)
        {
            if (entry is not datum observer || QDELETED(observer)
                || observer._signal_procs?[user] is not DmList procs || procs[signal] is not string proc)
                return false;
            Type type = observer.GetType();
            if (type == typeof(datum_component_bloodysoles_feet))
                return signal is (COMSIG_MOB_EQUIPPED_ITEM or COMSIG_MOB_UNEQUIPPED_ITEM)
                    && proc == nameof(datum_component_bloodysoles_feet.shoecover);
            // Leave headgear to the Bald quirk's mood handlers and leg coverage to item_squishes_limb.
            if (type == typeof(datum_quirk_item_quirk_bald) && slot != ITEM_SLOT_HEAD)
                return signal == COMSIG_MOB_EQUIPPED_ITEM && proc == nameof(datum_quirk_item_quirk_bald.equip_hat)
                    || signal == COMSIG_MOB_UNEQUIPPED_ITEM && proc == nameof(datum_quirk_item_quirk_bald.unequip_hat);
            if (type == typeof(datum_component_digitigrade_limb) && slot is not (ITEM_SLOT_FEET or ITEM_SLOT_ICLOTHING or ITEM_SLOT_OCLOTHING))
                return signal == COMSIG_MOB_EQUIPPED_ITEM && proc == nameof(datum_component_digitigrade_limb.equipped_item)
                    || signal == COMSIG_MOB_DROPPED_ITEM && proc == nameof(datum_component_digitigrade_limb.unequipped_item);
            return false;
        }
    }

    // A custom pickup, drop or equip can consume the item, displace other gear or take an action instead of
    // coming off. Limit the exchange to the standard clothing, uniform and shoe paths, with no attached gear.
    private static bool PlainClothing(obj_item_clothing item)
    {
        if (item.atom_storage != null || item.contents.len != 0 || Dm.truthy(item.anchored) || Dm.truthy(item.breakouttime)
            || HAS_TRAIT(item, TRAIT_DANGEROUS_EQUIP) || HAS_TRAIT(item, TRAIT_DANGEROUS_UNEQUIP)
            || item.pulledby != null || item.throwing != null
            || Dm.truthy(Dm.bitand(item.item_flags, ABSTRACT | HAND_ITEM | DROPDEL)) || Dm.truthy(Dm.bitand(item.interaction_flags_atom, INTERACT_ATOM_ATTACK_HAND))
            || !Dm.truthy(Dm.bitand(item.interaction_flags_item, INTERACT_ITEM_ATTACK_HAND_PICKUP))
            || Dm.truthy(LAZYLEN(item.actions)) || Dm.truthy(LAZYLEN(item.user_vars_to_edit)) || Dm.truthy(LAZYLEN(item.user_vars_remembered)))
            return false;
        if (Dm.truthy(item._listen_lookup?[COMSIG_ATOM_ATTACK_HAND]) || Dm.truthy(item._listen_lookup?[COMSIG_ITEM_PRE_UNEQUIP])
            || Dm.truthy(item._listen_lookup?[COMSIG_ITEM_POST_UNEQUIP]) || Dm.truthy(item._listen_lookup?[COMSIG_ITEM_POST_EQUIPPED])
            || Dm.truthy(item._listen_lookup?[COMSIG_ITEM_PICKUP]) || Dm.truthy(item._listen_lookup?[COMSIG_ITEM_ENTERED_HANDS])
            || item._listen_lookup?[COMSIG_ITEM_EQUIPPED] is not (null or datum_component_bloodysoles)
            || item._listen_lookup?[COMSIG_ITEM_DROPPED] is not (null or datum_component_bloodysoles))
            return false;
        foreach (object trait in Dm.each(item.clothing_traits))
            if (!Dm.eq(trait, TRAIT_BASIC_HEALTH_HUD_VISIBLE))
                return false;
        bool shoes = item is obj_item_clothing_shoes;
        Type clothing = item switch
        {
            obj_item_clothing_under => typeof(obj_item_clothing_under),
            obj_item_clothing_shoes => typeof(obj_item_clothing_shoes),
            _ => typeof(obj_item_clothing),
        };
        return item is not obj_item_clothing_shoes { tied: not SHOES_TIED }
            && InertSeam.TgDefiningClass(item, "attack_hand") == (shoes ? typeof(obj_item_clothing_shoes) : typeof(obj_item))
            && InertSeam.TgDefiningClass(item, "mob_can_equip") == typeof(obj_item)
            && InertSeam.TgDefiningClass(item, "pickup") == typeof(obj_item)
            && InertSeam.TgDefiningClass(item, "equipped") == clothing && InertSeam.TgDefiningClass(item, "dropped") == clothing
            && InertSeam.TgDefiningClass(item, "visual_equipped") == (clothing == typeof(obj_item_clothing) ? typeof(obj_item) : clothing);
    }

    private static async DmTask ExchangeClothing(mob_living_carbon_human user, int hand, obj_item_clothing held, int slot, obj_item_clothing worn)
    {
        // tg's immediate replacement mode keeps pockets, ID, belt and suit storage in place. The checked equip
        // takes the new item directly from its hand. Only that hand may receive the previous garment.
        try
        {
            if (!Dm.truthy(await user.temporarilyRemoveItemFromInventory(worn, idrop: FALSE)))
                return;
            await user.equip_to_slot(held, slot);
            if (user.get_item_by_slot(slot) != held)
                return;
            await worn.pickup(user);
            if (Dm.truthy(await user.put_in_hand(worn, hand)))
                worn.add_fingerprint(user);
        }
        finally
        {
            // Also restore on an exception between placements. Never use put_in_hands (drops on failure) or
            // forced hand placement (evicts an occupant). Both items remain in the wearer throughout.
            if (user.get_item_by_slot(slot) != worn && user.get_item_for_held_index(hand) != worn)
            {
                if (user.get_item_by_slot(slot) == held && !Dm.truthy(await user.temporarilyRemoveItemFromInventory(held, idrop: FALSE)))
                    throw new InvalidOperationException("The replacement garment could not be removed during rollback.");
                if (user.get_item_by_slot(slot) == null && !QDELETED(worn) && worn.loc == user)
                    await user.equip_to_slot(worn, slot);
                if (user.get_item_for_held_index(hand) == null && !QDELETED(held) && held.loc == user)
                    await user.put_in_hand(held, hand);
                if (user.get_item_by_slot(slot) != worn || user.get_item_for_held_index(hand) != held)
                    throw new InvalidOperationException("The clothing exchange could not restore the original slot and hand.");
            }
        }
    }
}
