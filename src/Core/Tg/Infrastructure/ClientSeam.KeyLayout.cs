using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Protocol version 119: tg reads the keys a player has bound from the client's key_bindings preference; the port's client keeps its own layout
// (the Controls page) and sends it, so the server names the keys the player really presses (a tutorial's "Press 'Q' to drop").

public static partial class ClientSeam
{
    /// <summary>
    /// The player's keys, by tg's keybinding names (<c>GLOB.keybindings_by_name</c>): a datum the client lists with no keys is unbound, one it
    /// does not list is unknown here. A name no datum has is dropped, and so are keys past tg's three per datum.
    /// </summary>
    public static void KeyLayout(client player, IEnumerable<(string Name, string[] Keys)> entries)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        DmList layout = Dm.list();
        foreach ((string name, string[] keys) in entries)
        {
            if (GLOB.keybindings_by_name?[name] is not datum_keybinding)
                continue;
            DmList bound = Dm.list();
            foreach (string key in keys.Take(3))
                bound.Add(key);
            layout[name] = bound;
        }
        player.dm_key_layout = layout;
    }

    /// <summary>
    /// The keys bound to the keybinding <paramref name="name"/>: the layout the client sent when it has sent one (a datum it does not list is
    /// unbound), else tg's <c>key_bindings</c> preference.
    /// </summary>
    public static DmList KeysOf(client player, string name)
    {
        if (player?.dm_key_layout is DmList layout)
            return layout[name] as DmList;
        return player?.prefs?.key_bindings?[name] as DmList;
    }
}
