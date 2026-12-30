using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.Infrastructure_ClientSeam_Weapons;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2049): while a player's pointer is free it reaches anything on the screen, whichever way they face, so no weapon of theirs acts: no gun fires, nothing in the hand and
// no fist hits. Everything else that a click does (open, press, pick up, a tool's work) goes on. The client tells when its pointer is free.
public static partial class ClientSeam
{
    /// <summary>The player's pointer was freed, or caught by the view again.</summary>
    public static void SetCursorFree(client player, bool free)
    {
        ArgumentNullException.ThrowIfNull(player);
        player.dm_cursor_free = free;
    }

    /// <summary>Whether <paramref name="user"/> may not attack because their pointer is free; they are told so, unless <paramref name="quiet"/>.</summary>
    public static bool HoldsFire(mob user, bool quiet = false)
    {
        if (user?.client is not { dm_cursor_free: true } player)
            return false;
        if (!quiet && player.dm_cursor_told != World.Current.Tick)
        {
            player.dm_cursor_told = World.Current.Tick;
            user.balloon_alert(user, I18n.T(Tx.leave_cursor_mode_to_attack));
        }
        return true;
    }

    /// <summary>As <see cref="HoldsFire"/>, for what <paramref name="user"/> has in the hand and uses on somebody: a bandage, a pen or food is no weapon out of combat mode.</summary>
    internal static bool HoldsBlow(mob user, mob_living target, obj_item weapon)
        => user != target && (weapon.force > 0 || weapon is obj_item_assembly_flash || user is mob_living living && Dm.truthy(living.combat_mode)) && HoldsFire(user);

    /// <summary>As <see cref="HoldsFire"/>, for a click with an empty hand: a punch, a shove, or what a creature does to whom it clicks.</summary>
    internal static bool HoldsFist(mob user, atom target, DmList modifiers)
    {
        if (user is not mob_living living || target == user || user.get_active_held_item() != null)
            return false;
        bool fights = Dm.truthy(living.combat_mode), beast = user is mob_living_basic or mob_living_simple_animal;
        bool strikes = isliving(target) ? fights || beast || iscarbon(target) && Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)) : fights && beast;
        return strikes && HoldsFire(user);
    }
}
