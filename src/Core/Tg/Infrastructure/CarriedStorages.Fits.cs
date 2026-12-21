using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// Where an item fits (<see cref="CarriedStorages.FitsOf"/>): the own empty worn slots (tg's slot bits) and empty hands (bit held index - 1), the own
/// storages by world id, and the strip window open to the player (its pool index, 0 for none) with its empty slots' keys.
/// </summary>
public readonly record struct ItemFits(int Slots, int Hands, IReadOnlyList<long> Storages, int StripWindow, IReadOnlyList<string> StripKeys)
{
    public static readonly ItemFits None = new(0, 0, Array.Empty<long>(), 0, Array.Empty<string>());
}

public sealed partial class CarriedStorages
{
    // DEVIATION(DV1726): tg lights one inventory slot at a time, the one the pointer is over, green or red by mob_can_equip
    // (screen_objects.dm:240-258, add_overlays). The Tab inventory lights every place a dragged item fits at once, asked when the drag begins.
    // Each place is asked tg's own check without its warnings: a slot add_overlays' mob_can_equip, a hand can_put_in_hand, a storage can_insert
    // without messages, a strip slot what its try_equip asks (the strip signals left out: their listeners may speak).

    /// <summary>
    /// Where the user's item of world id <paramref name="itemId"/> fits now (<see cref="ItemFits"/>): only an item of the user's own inventory that a
    /// move may name; a dead or incapacitated user's item fits nowhere, as its moves are refused.
    /// </summary>
    public static ItemFits FitsOf(mob_living_carbon_human user, long itemId)
    {
        if (user == null || QDELETED(user) || !World.Current.Objects.TryGet(itemId, out object found) || found is not obj_item item || QDELETED(item)
            || !FindSource(user, item, out _, out _, out _) || Dm.truthy(Dm.bitand(item.item_flags, ABSTRACT | HAND_ITEM))
            || user.stat == DEAD || Dm.truthy(INCAPACITATED_IGNORING(user, SlotClick)))
            return ItemFits.None;
        int slots = 0;
        foreach (int slot in WornSlots)
        {
            if (user.get_item_by_slot(slot) == null
                && Dm.truthy(Waiting.NoSleep(item.mob_can_equip(user, slot, disable_warning: TRUE, bypass_equip_delay_self: TRUE))))
                slots |= slot;
        }
        int hands = 0;
        for (int hand = 1; hand <= Math.Min((int)Dm.length(user.held_items), MaxHands); hand++)
        {
            if (user.get_item_for_held_index(hand) == null && Dm.truthy(user.can_put_in_hand(item, hand)))
                hands |= 1 << (hand - 1);
        }
        var storages = new List<long>();
        foreach (Carried carried in List(user))
            AddIfFits(storages, user, item, carried.Item, carried.Storage);
        if (Other(user) is datum_storage other && other.parent is atom otherParent)
            AddIfFits(storages, user, item, otherParent, other);
        (int window, List<string> keys) = StripFits(user, item);
        return new ItemFits(slots, hands, storages, window, keys);
    }

    // A storage takes the item: one it is in already (a move there only reorders it), or one whose can_insert says yes; never the item itself or
    // one inside it.
    private static void AddIfFits(List<long> storages, mob_living_carbon_human user, obj_item item, atom parent, datum_storage storage)
    {
        if (parent == item || Inside(storage, item, user))
            return;
        if (item.loc == storage.real_location || Dm.truthy(storage.can_insert(item, user, messages: FALSE)))
            storages.Add(parent.dm_id);
    }

    // The strip window open to the user (the last opened, the one the Tab inventory shows) and its empty slots that take the item, as ui_act's
    // "use" asks them (strippable.dm:400-440): shown, not obscured, empty, and the slot's try_equip (the base's TRAIT_NODROP and ABSTRACT, a hand's
    // can_put_in_hand, a worn slot's mob_can_equip; handcuffs and legcuffs take nothing). Other strippable kinds (a pet's) are not asked.
    private static (int Window, List<string> Keys) StripFits(mob_living_carbon_human user, obj_item item)
    {
        datum_strip_menu menu = null;
        int window = 0;
        foreach (datum_tgui ui in Dm.each<datum_tgui>(user.tgui_open_uis))
        {
            if (ui.src_object is datum_strip_menu m && m.owner is atom owner && !QDELETED(owner) && m.strippable?.items != null)
            {
                menu = m;
                window = (int)Dm.num(ui.window?.pool_index);
            }
        }
        var keys = new List<string>();
        if (menu == null || window <= 0)
            return (0, keys);
        if (HAS_TRAIT(item, TRAIT_NODROP))
            return (window, keys);
        atom target = menu.owner;
        foreach (object key in Dm.each(menu.strippable.items))
        {
            if (key is not string name || menu.strippable.items[key] is not datum_strippable_item slot || !Dm.truthy(slot.should_show(target, user)))
                continue;
            object obscured = slot.get_obscuring(target);
            if (Dm.eq(obscured, STRIPPABLE_OBSCURING_COMPLETELY) || Dm.eq(obscured, STRIPPABLE_OBSCURING_INACCESSIBLE) || slot.get_item(target) != null)
                continue;
            bool fits = slot switch
            {
                datum_strippable_item_hand hand => target is mob m && Dm.truthy(m.can_put_in_hand(item, hand.hand_index)),
                datum_strippable_item_mob_item_slot_handcuffs or datum_strippable_item_mob_item_slot_legcuffs => false,
                datum_strippable_item_mob_item_slot worn => target is mob_living living
                    && Dm.truthy(Waiting.NoSleep(item.mob_can_equip(living, worn.item_slot, disable_warning: TRUE, bypass_equip_delay_self: TRUE))),
                _ => false,
            };
            if (fits)
                keys.Add(name);
        }
        return (window, keys);
    }
}
