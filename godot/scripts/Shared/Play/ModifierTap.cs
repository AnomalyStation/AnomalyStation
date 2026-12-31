namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// ui-overhaul.md section 5, "a press does one thing": an action bound to Ctrl or Shift alone that acts on the press only (down a ladder on Ctrl,
/// walk and run on Shift) is sent when that key is let go, and only if the key was alone: no other modifier key was down as it went down, and no
/// key or mouse button went down while it was held (a second key of its name included; one already held before does not count). So Ctrl+Q throws
/// and Ctrl+left click pulls without going down first, Shift+left click examines without switching walk and run, and Alt+Shift switches
/// nothing. Nothing is sent while a text field has the keyboard or in the free camera (Shift flies faster there). Actions with a release of their own (held throw, the pet commands, ...) start on the press. The options panel uses the same rule
/// (<see cref="Arm"/>, <see cref="ReleaseAlone"/>) when it captures a modifier.
/// <para>
/// The keys that fly up and down are held, not pressed: on Ctrl or Shift alone they count as held after <see cref="HoldSeconds"/> (<see cref="HeldAlone"/>), so that a
/// Ctrl+click moves nobody, or at once where no such click can be meant. From then on the key belongs to the flight until it is let go: any other press goes with it and means
/// what it means without it. Before that only the movement keys do; any other press makes it a modifier of that press.
/// </para>
/// </summary>
public sealed class ModifierTap
{
    private string _key; // the modifier waiting for its release, or null
    private PlayAction _action;
    private bool _spoiled;
    private long _mouse; // the mouse buttons down when it went down, less those let go since
    private double _held; // seconds since it went down
    private bool _atOnce; // it flies its body from its press on

    /// <summary>How long Ctrl or Shift is held alone before it flies its body up or down, seconds, where a click may be meant with it.</summary>
    public const double HoldSeconds = 0.25;

    private bool Flying => _key != null && !_spoiled && Flies(_action) && (_atOnce || _held >= HoldSeconds);

    private static bool Flies(PlayAction action) => action is PlayAction.MoveUp or PlayAction.MoveDown;

    /// <summary>The actions the client also handles on the key's release: held, they start on the press.</summary>
    public static bool IsHeld(PlayAction action) => action is PlayAction.HoldThrow or PlayAction.Resist
        or PlayAction.ViewPetCommands or PlayAction.Scoreboard or PlayAction.EmoteWheel or PlayAction.ChannelWheel or PlayAction.PushToTalk or PlayAction.PushToTalkTyping
        || TgKeybindings.Of(action) != null; // D430: a tg datum's down is its key's press and its up the release, as tg's keyDown and keyUp

    /// <summary>Whether a modifier key other than <paramref name="key"/> itself is down (an event's own Shift, Ctrl, Alt and Meta flags).</summary>
    public static bool OtherModifiers(string key, bool shift, bool ctrl, bool alt, bool meta)
        => (shift && key != "Shift") || (ctrl && key != "Ctrl") || (alt && key != "Alt") || meta;

    /// <summary>
    /// Any key or mouse button went down (seen before the press's own action is resolved): it cancels the waiting modifier, even a second key of its name; but not one that
    /// flies its body, when it <paramref name="moves"/> that body too.
    /// </summary>
    public void AnyPress(string key, bool moves = false)
    {
        if (_key != null && !Flying && !(moves && Flies(_action)))
            _spoiled = true;
    }

    /// <summary>Whether <paramref name="key"/> flies its body up or down now: held alone, long enough. It is no modifier of another press then.</summary>
    public bool HeldAlone(string key) => key == _key && Flying;

    /// <summary>The modifier waiting for its release (its key name), or null.</summary>
    public string Waiting => _key;

    /// <summary>
    /// Each frame, the mouse buttons down (<paramref name="mouseButtons"/>, a bit each): one that went down during the hold cancels the wait, whoever
    /// took its press (the dev menu's window marks it handled before the game sees it); one held from before does not, until it is let go and
    /// pressed again. A wait whose key is no longer down (<paramref name="keyDown"/>: its release went to another part of the interface, or the
    /// window lost the focus) is dropped, so the next tap of that key is not taken for a second key of its name. <paramref name="seconds"/>: since the last frame.
    /// </summary>
    public void Frame(long mouseButtons, bool keyDown, double seconds = 0)
    {
        if (_key == null)
            return;
        _held += seconds;
        if (!keyDown)
        {
            _key = null;
            return;
        }
        if ((mouseButtons & ~_mouse) != 0 && !Flying)
            _spoiled = true;
        _mouse &= mouseButtons;
    }

    /// <summary>
    /// <paramref name="key"/> (Ctrl or Shift) went down, with <paramref name="otherModifiers"/> down or not and <paramref name="mouseButtons"/>
    /// held: it waits alone for its release unless another modifier is down; a second key of the name already waiting leaves the wait cancelled.
    /// </summary>
    public void Arm(string key, bool otherModifiers, long mouseButtons)
    {
        if (key == _key)
        {
            _spoiled = true;
            return;
        }
        if (otherModifiers)
        {
            _key = null;
            return;
        }
        (_key, _spoiled, _mouse, _held, _atOnce) = (key, false, mouseButtons, 0, false);
    }

    /// <summary><paramref name="key"/> was let go: true when it was waiting and nothing cancelled it (the panel binds the modifier itself then).</summary>
    public bool ReleaseAlone(string key)
    {
        if (_key == null || key != _key)
            return false;
        _key = null;
        return !_spoiled;
    }

    /// <summary>
    /// The press of <paramref name="key"/> resolved to <paramref name="action"/>: true when that action is held back, waiting for the key's release,
    /// or dropped (<paramref name="blocked"/>: a text field has the keyboard or the free camera flies, and a lone Shift or Ctrl does nothing in the
    /// game then; or another modifier
    /// is down, <paramref name="otherModifiers"/>: the key is not alone). <paramref name="atOnce"/>: a key that flies its body does so from now on, without
    /// <see cref="HoldSeconds"/>.
    /// </summary>
    public bool Wait(string key, PlayAction? action, bool blocked, bool otherModifiers, long mouseButtons, bool atOnce = false)
    {
        if (key is not ("Ctrl" or "Shift") || action is not PlayAction a || IsHeld(a))
            return false;
        if (blocked)
        {
            _key = null;
            return true;
        }
        if (Flying && key != _key)
            return true; // the other one goes on flying the body
        Arm(key, otherModifiers, mouseButtons);
        (_action, _atOnce) = (a, atOnce);
        return true;
    }

    /// <summary>The window lost the focus: the waiting action is dropped (its key's release may never come, and keys pressed elsewhere are not seen).</summary>
    public void Drop() => _key = null;

    /// <summary>
    /// <paramref name="key"/> was let go: the waiting action to send now, or null (none, the key was not alone, it flew its body for longer than a press lasts, or it is
    /// <paramref name="blocked"/> now: a text field has the keyboard or the free camera flies).
    /// </summary>
    public PlayAction? Release(string key, bool blocked)
    {
        bool flew = HeldAlone(key) && _held >= HoldSeconds;
        return ReleaseAlone(key) && !flew && !blocked ? _action : null;
    }
}
