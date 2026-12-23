using System.Linq;
using Tx = Anomaly.Client.Texts.client_Shared_Play_ClientActions;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The action bar's client-made entries: combat mode and the emote wheel's emotes. tg has neither as an action (combat mode is a HUD button), so
/// the client lists them next to the server's actions in the actions menu; a slot holding one fires the input the key or the wheel sends, never a
/// click on a button. An entry's id is below <see cref="Base"/>, apart from every server button id (those are positive).
/// </summary>
public static class ClientActions
{
    private const long Base = -(1L << 40);

    /// <summary>The combat mode toggle (<see cref="PlaySession.ToggleCombatMode"/>).</summary>
    public const long Combat = Base - 1;

    /// <summary>The emote on the bar from the start.</summary>
    public const string DefaultEmote = "scream";

    private static readonly IReadOnlyList<string> Emotes = EmoteWheel.DefaultKeys;

    /// <summary>Every entry, in the menu's order: combat mode, then the wheel's emotes.</summary>
    public static IReadOnlyList<long> All { get; } = Enumerable.Range(0, Emotes.Count + 1).Select(i => Base - 1 - i).ToArray();

    public static bool Is(long id) => id <= Combat && id >= Combat - Emotes.Count;

    public static long EmoteId(string key)
    {
        int at = Emotes.ToList().IndexOf(key);
        return at < 0 ? 0 : Combat - 1 - at;
    }

    /// <summary>The emote key of an emote entry, null for combat mode and any other id.</summary>
    public static string EmoteKeyOf(long id) => Is(id) && id != Combat ? Emotes[(int)(Combat - 1 - id)] : null;

    public static string NameOf(long id) => id == Combat ? Tx.combat_mode.Text : EmoteKeyOf(id) is string key ? char.ToUpperInvariant(key[0]) + key[1..] : null;

    /// <summary>What an entry fires, as the bar and the keys send it: tg's combat toggle or the emote keybinding. False for a session that took nothing.</summary>
    public static bool Use(long id, PlaySession session)
    {
        if (session == null || !Is(id))
            return false;
        if (id == Combat)
        {
            session.ToggleCombatMode();
            return true;
        }
        return session.Emote(EmoteKeyOf(id));
    }

    /// <summary>The name an entry is saved by.</summary>
    public static string TokenOf(long id) => id == Combat ? "combat" : "emote:" + EmoteKeyOf(id);

    /// <summary>The entry a saved name stands for, 0 for none.</summary>
    public static long FromToken(string token) => token == "combat" ? Combat : token.StartsWith("emote:", StringComparison.Ordinal) ? EmoteId(token[6..]) : 0;
}
