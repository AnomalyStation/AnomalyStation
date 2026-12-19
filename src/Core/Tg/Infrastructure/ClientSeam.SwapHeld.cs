using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public static partial class ClientSeam
{
    /// <summary>
    /// DEVIATION(DV1722): the verb path of the swap-held-items key, sent over <c>ActionKind.Verb</c>. A port verb with no tg metadata and no
    /// category, as <see cref="UseHeldVerb"/>: the stat panel never lists it.
    /// </summary>
    public const string SwapHeldVerb = "/mob/proc/swap_held";

    /// <summary>
    /// DV1722: puts the active hand's item in the opposite hand and that hand's item in the active one (tg has no such key; its swap key only
    /// changes the active hand). Built from tg's <c>putItemFromInventoryInHandIfPossible</c>: <c>put_in_hand_check</c> and
    /// <c>has_hand_for_held_index</c> first, then <c>temporarilyRemoveItemFromInventory</c> and <c>put_in_hand</c>, so an item that cannot be let
    /// go (NODROP), an abstract one (a wielded item's offhand), a missing hand or blocked hands leave both items where they were.
    /// </summary>
    public static void SwapHeld(client player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null || player.mob is not mob user || HAS_TRAIT(user, TRAIT_HANDS_BLOCKED))
            return;
        World world = World.Current;
        object caller_usr = world.usr;
        try
        {
            world.usr = user;
            Waiting.Detach(SwapHeldOf(user));
        }
        finally
        {
            world.usr = caller_usr;
        }
    }

    private static async DmTask SwapHeldOf(mob user)
    {
        object active = user.active_hand_index, other = user.get_inactive_hand_index();
        if (!Dm.gt(other, 0))
            return;
        obj_item a = user.get_item_for_held_index(active) as obj_item, b = user.get_item_for_held_index(other) as obj_item;
        if (a == null && b == null || !CanSwapInto(user, a, other) || !CanSwapInto(user, b, active))
            return;
        // both hands empty first: tg's put_in_hand wants the hand free
        if (a != null && !Dm.truthy(await user.temporarilyRemoveItemFromInventory(a)))
            return;
        if (b != null && !Dm.truthy(await user.temporarilyRemoveItemFromInventory(b)))
        {
            await PutBack(user, a, active);
            return;
        }
        await PutBack(user, a, other);
        await PutBack(user, b, active);
    }

    private static bool CanSwapInto(mob user, obj_item item, object hand)
        => item == null || !Dm.truthy(Dm.bitand(item.item_flags, ABSTRACT)) && Dm.truthy(user.put_in_hand_check(item)) && Dm.truthy(user.has_hand_for_held_index(hand));

    // tg's put_in_hand, and its put_in_hands (another hand, else the floor) should that hand refuse it after all
    private static async DmTask PutBack(mob user, obj_item item, object hand)
    {
        if (item != null && !Dm.truthy(await user.put_in_hand(item, hand)))
            await user.put_in_hands(item);
    }
}
