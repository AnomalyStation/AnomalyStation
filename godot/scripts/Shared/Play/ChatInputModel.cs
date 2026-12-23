using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Play_ChatInputModel;

namespace Anomaly.Client.Shared;

// Owner: M9 slice C (D259, chat.md 3). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// The big chat window's input row: tg's say window's keys and messages (SayModel: the radio prefixes, the history, the typing indicator,
// the force-say) on the window's channels, which add tg's whisper and the shout (D253) to the say window's: a whispered line goes out as
// tg's "#" mode key, a shouted one with tg's "!!" yell ending. The text stays while the input is not focused (the player walks and reads).
// As in SS14's chat box, the first typed character picks the channel: ";" the radio, "#" the whisper and "*" the emote (tg's mode keys); the
// channel button shows the pick and the key is not part of the text, which goes out in the entry tg's server reads.

public sealed class ChatInputModel
{
    public const string Whisper = "Whisper";
    public const string Shout = "Shout";

    /// <summary>tg's command bar (CommandBar.tsx, "Command" mode): the line is a verb's name (dashes for spaces) the server runs, never speech.</summary>
    public const string Command = "Command";

    /// <summary>tg's say mode key of a whisper (<c>#</c>, say.dm's get_message_mods).</summary>
    public const string WhisperKey = "#";

    /// <summary>tg's emote key (<c>*</c>, check_emote): the line goes out on the say channel with it first, so a known emote runs and the server makes an unknown word a custom emote (DV1089).</summary>
    public const string EmoteKey = "*";

    /// <summary>The chat window's main channels in cycling order.</summary>
    public static readonly IReadOnlyList<string> Channels = new[] { SayChannels.Say, Whisper, Shout, SayChannels.Radio, SayChannels.Me, SayChannels.Ooc, SayChannels.Pray, Command };

    /// <summary>
    /// tg's communication keybindings: the channel a speech key opens the say window on, or selects in this input when the chat window is open
    /// (ui-overhaul.md section 5: the radio, OOC and me keys as well as say); null for any other action.
    /// </summary>
    public static string ChannelOfKey(PlayAction? action) => action switch
    {
        PlayAction.Say => SayChannels.Say,
        PlayAction.Radio => SayChannels.Radio,
        PlayAction.Me => SayChannels.Me,
        PlayAction.Ooc => SayChannels.Ooc,
        PlayAction.Pray => SayChannels.Pray,
        PlayAction.Whisper => Whisper, // slice 4E: SS14's FocusWhisperChatWindow
        _ => null,
    };

    // tg's ChannelIterator quiet channels: no typing indicator
    private static bool IsQuiet(string channel) => channel is SayChannels.Ooc or SayChannels.Pray or Command;

    /// <summary>DV871: keep SS14 faithful slash commands out of speech in both chat inputs. Forced speech and draft saves never submit a command.</summary>
    public static bool HandleChatCommand(ControlPreset preset, in SayOut message, Action<string> run)
    {
        if (preset != ControlPreset.Ss14 || message.Channel is not (null or SayChannels.Say) || message.Entry is not ['/', ..])
            return false;
        if (message.Type == SayTypes.Entry && message.Entry[1..].Trim() is { Length: > 0 } command)
            run(command);
        return true;
    }

    private readonly Action<SayOut> _send;
    private readonly SayChatHistory _history = new();
    private readonly SayModel.Throttle _typingMsg = new(4.0);
    private int _index;
    private int? _keyFrom; // the channel before a first-character key picked another: it comes back when the key is deleted or the line is sent

    public ChatInputModel(Action<SayOut> send, ChatDepartments departments = null)
    {
        _send = send ?? throw new ArgumentNullException(nameof(send));
        Departments = departments ?? new ChatDepartments();
    }

    public ChatDepartments Departments { get; }
    public IReadOnlyList<string> RadioPrefixes { get; private set; } = Array.Empty<string>();
    // DEVIATION(DV1106): the pick is provisional until Enter submits a line. Keep the last destination in this session only.
    private (string Channel, string Prefix)? _lastPick;
    private enum Pick { None, Manual, Recalled, TypedDepartment }
    private Pick _pick;
    private bool _slashCommands;

    // The lobby clears Prefix and a replacement headset can restore the department. Neither chooses a destination for a pending draft.
    private bool HasDepartmentPick => _pick != Pick.None && Prefix is not (null or EmoteKey);
    public bool DepartmentUnavailable { get; private set; }

    public void SetRadioPrefixes(IReadOnlyList<string> prefixes)
    {
        RadioPrefixes = prefixes ?? Array.Empty<string>();
        if (_lastPick?.Prefix is string remembered && !RadioPrefixes.Contains(remembered))
            _lastPick = null;
        if (!HasDepartmentPick || RadioPrefixes.Contains(Prefix))
            return;
        // Losing a recalled channel while waiting for the first keystroke must not silently target Common.
        if (Value.Length == 0 && !(_pick == Pick.Recalled && Focused))
            Select(SayChannels.Radio, null, Pick.None);
        else
            DepartmentUnavailable = true;
    }

    public string Channel => Channels[_index];

    /// <summary>
    /// M10x slice A (D281): the player is in tg's lobby, where only OOC and Pray reach anyone (a new player's speech has no hearers): the
    /// other channels are skipped and the input moves to OOC.
    /// </summary>
    public bool Lobby
    {
        get => _lobby;
        set
        {
            if (_lobby == value) // SyncLobbyChat runs every frame. Keep a temporary mode key until the line ends.
                return;
            _lobby = value;
            _keyFrom = null;
            _lastPick = null;
            if (!Allowed(Channel))
            {
                if (HasDepartmentPick && Value.Length > 0)
                    DepartmentUnavailable = true;
                _index = IndexOf(SayChannels.Ooc);
                Prefix = null;
            }
            _pick = Pick.None;
            if (!_lobby && Value.Length == 0)
                Select(TabChannel ?? SayChannels.Say, null, Pick.None); // the lobby's OOC does not follow the player into the round
        }
    }

    private bool _lobby;

    /// <summary>Whether <paramref name="channel"/> (an action button's) can be picked now.</summary>
    public bool Allowed(string channel) => !_lobby || channel is SayChannels.Ooc or SayChannels.Pray; // the command bar needs a mob: not in the lobby

    /// <summary>The text typed (without a radio prefix, which <see cref="Prefix"/> holds).</summary>
    public string Value { get; private set; } = "";

    /// <summary>The radio prefix (":e ") or <see cref="EmoteKey"/> typed first, or null.</summary>
    public string Prefix { get; private set; }

    /// <summary>The channel button's text: the history's place while it is walked, the prefix's channel, or the channel.</summary>
    public string ButtonContent => DepartmentUnavailable || _history.IsAtLatest ? Destination
        : _history.Index.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public string Destination => DepartmentUnavailable ? Tx.offline.Text : Prefix == EmoteKey ? Tx.emote.Text
        : Prefix != null ? SayModel.RadioPrefixes[Prefix] : Channel;

    /// <summary>The channel's colour theme (<see cref="SayColours"/>): whisper and shout are said, so Say's.</summary>
    public string Theme => Prefix == EmoteKey ? SayChannels.Me : Prefix != null ? SayModel.RadioPrefixes[Prefix] : Channel is Whisper or Shout ? SayChannels.Say : Channel == Command ? "Cmd" : Channel;

    /// <summary>
    /// The channel picker's lines, in the order Tab cycles, with all the worn headset's departments
    /// under Radio: what each is called, the key that picks it by typing, its colour theme, and whether it can be picked and is the current pick now.
    /// </summary>
    public IReadOnlyList<ChannelChoice> Choices()
    {
        var choices = new List<ChannelChoice>();
        foreach (string channel in Channels)
        {
            string hint = channel switch { Whisper => WhisperKey, SayChannels.Radio => ";", _ => "" };
            choices.Add(new ChannelChoice(channel, hint, channel, null, channel is Whisper or Shout ? SayChannels.Say : channel == Command ? Tx.cmd.Text : channel, Allowed(channel), !DepartmentUnavailable && Prefix == null && Channel == channel));
            if (channel != SayChannels.Radio)
                continue;
            foreach (string prefix in RadioPrefixes)
            {
                if (SayModel.RadioPrefixes.TryGetValue(prefix, out string name))
                    choices.Add(new ChannelChoice(name, prefix.Trim(), SayChannels.Say, prefix, name, Allowed(SayChannels.Say), !DepartmentUnavailable && Prefix == prefix));
            }
        }
        return choices;
    }

    public int MaxLength { get; private set; } = Limits.MaxSayEntryChars;

    /// <summary>The input has the keyboard: the server's say window counts as open (tg's thinking indicator on a loud channel).</summary>
    public bool Focused { get; private set; }

    // The say window's channel a window channel goes out on.
    private string Outgoing => Channel is Whisper or Shout ? SayChannels.Say : Channel;

    /// <summary>The input took the keyboard (tg's window open).</summary>
    public void Focus()
    {
        if (Focused)
            return;
        Focused = true;
    }

    // The owner (2026-10-26): the chat window shows no indicator over the speaker until something is typed in it (tg opens its say
    // window with the thinking indicator); the server's window is opened by the first keystroke.
    private bool _serverOpen;

    private void OpenOnServer()
    {
        if (_serverOpen || Channel == Command) // a command is no speech: the server has no window for it
            return;
        _serverOpen = true;
        _send(new SayOut(SayTypes.Open, Channel: Outgoing));
    }

    /// <summary>The input let the keyboard go (tg's window close); the text stays.</summary>
    public void Blur()
    {
        if (!Focused)
            return;
        Focused = false;
        if (_serverOpen)
            _send(new SayOut(SayTypes.Close));
        _serverOpen = false;
        _history.Reset();
    }

    // A closed log keeps the small say box and its history where possible. Only the full input can resume
    // its draft, guard a department against headset changes, or show Whisper and Shout as named destinations.
    public string SayBoxChannel(string requested)
    {
        if (requested != SayChannels.Say)
            return requested;
        if (DepartmentUnavailable || Value.Length != 0 || _lastPick?.Prefix != null || _lastPick?.Channel is Whisper or Shout)
            return null;
        return _lastPick?.Channel ?? requested;
    }

    internal void RememberMainChannel(string channel)
    {
        if (!Lobby && IndexOf(channel) >= 0)
            _lastPick = channel == SayChannels.Say ? null : (channel, null);
    }

    /// <summary>The open tab's own channel (<see cref="ChannelOf"/>), or null: the plain say key writes there.</summary>
    public string TabChannel { get; private set; }

    /// <summary>The channel a tab stands for: Say, Radio or OOC when that is the one kind of message it shows, null for any other tab.</summary>
    public static string ChannelOf(ChatPage page)
    {
        string only = null;
        foreach (ChatMessageType type in ChatLog.MessageTypes)
        {
            if (type.Important || !page.AcceptedTypes.GetValueOrDefault(type.Type))
                continue;
            if (only != null)
                return null;
            only = type.Type;
        }
        return only switch { ChatLog.TypeLocalChat => SayChannels.Say, ChatLog.TypeRadio => SayChannels.Radio, ChatLog.TypeOoc => SayChannels.Ooc, _ => null };
    }

    /// <summary>
    /// A tab was opened: the line goes to its channel, or to Say from a tab with none, so a line in character does not stay on OOC. A line being
    /// typed keeps a channel that already fits the tab (a whisper under Local, a department under Radio) or that no tab chose.
    /// </summary>
    public void OpenTab(string channel)
    {
        string before = TabChannel;
        TabChannel = channel;
        if (DepartmentUnavailable)
            return;
        bool fits = channel switch
        {
            null => Channel != before,
            SayChannels.Say => Prefix == null && Channel is Whisper or Shout or SayChannels.Me,
            SayChannels.Radio => Prefix is not (null or EmoteKey),
            _ => false,
        };
        if (Value.Length == 0 || !fits)
            Select(channel ?? SayChannels.Say, null, Pick.None);
    }

    // the radio labels of tg's messages (__DEFINES/radio.dm) and the keys that answer on them
    private static readonly Dictionary<string, string> LabelPrefixes = new()
    {
        ["Command"] = ":c ", ["Engineering"] = ":e ", ["Medical"] = ":m ", ["Science"] = ":n ", ["AI Private"] = ":o ", ["Entertainment"] = ":p ",
        ["Security"] = ":s ", ["Syndicate"] = ":t ", ["Supply"] = ":u ", ["Service"] = ":v ", ["CentCom"] = ":y ",
    };

    /// <summary>
    /// A speaker's name was clicked: "@Name" goes in at <paramref name="caret"/>, and the place after it is returned. A line begun by it answers
    /// where the clicked one was said (its department, OOC, or aloud); a line being typed keeps its channel.
    /// </summary>
    public int Mention(in MentionTarget who, int caret, double now)
    {
        caret = Math.Clamp(caret, 0, Value.Length);
        string before = Value.Substring(0, caret), after = Value.Substring(caret);
        string added = (before.Length > 0 && !char.IsWhiteSpace(before[^1]) ? " " : "") + "@" + who.Name + (before.Trim().Length == 0 ? ", " : " ");
        if (Value.Length + added.Length > MaxLength)
            return caret;
        if (Value.Length == 0 && !DepartmentUnavailable)
        {
            // the line shows the channel's name in the client's language
            string shown = who.Radio;
            string radio = LabelPrefixes.Keys.Append("Common").FirstOrDefault(name => Loc.Word(name) == shown) ?? shown;
            if (who.Type == ChatLog.TypeOoc)
                Select(SayChannels.Ooc, null, Pick.None);
            else if (radio != null && LabelPrefixes.TryGetValue(radio, out string prefix))
                Select(SayChannels.Say, prefix, Pick.Manual);
            else if (radio == "Common")
                Select(SayChannels.Radio, null, Pick.None);
            else if (who.Radio == null && (Prefix != null || Channel is not (Whisper or Shout)))
                Select(SayChannels.Say, null, Pick.None);
        }
        Input(before + added + after.TrimStart(), now);
        return caret + added.Length;
    }

    /// <summary>A line of the channel list was picked (<see cref="Choices"/>).</summary>
    public void Choose(in ChannelChoice choice)
    {
        if (choice.Prefix != null)
            SetRadioPrefix(choice.Prefix);
        else
            SetChannel(choice.Channel);
    }

    /// <summary>Normal Say resumes a draft first, then writes to the open tab's channel. Dedicated keys select their own channel for this line.</summary>
    public void SelectForSpeech(string channel, ControlPreset preset = ControlPreset.Default)
    {
        _slashCommands = preset == ControlPreset.Ss14;
        if (DepartmentUnavailable || channel == SayChannels.Say && Value.Length != 0)
            return;
        if (channel == SayChannels.Say && TabChannel != null)
            Select(TabChannel, null, Pick.None);
        else if (channel == SayChannels.Say && _lastPick is { } last)
            Select(last.Channel, last.Prefix, Pick.Recalled);
        else
            Select(channel, null, Pick.None);
    }

    /// <summary>An action button or a main channel picked by cycling.</summary>
    public void SetChannel(string channel) => Select(channel, null, Pick.Manual);

    private void Select(string channel, string prefix, Pick pick)
    {
        int index = IndexOf(channel);
        if (index < 0 || !Allowed(channel))
            return;
        if (prefix != null && (!RadioPrefixes.Contains(prefix) || !SayModel.RadioPrefixes.ContainsKey(prefix)))
            return;
        _index = index;
        Prefix = prefix;
        _pick = pick;
        DepartmentUnavailable = false;
        _keyFrom = null;
        Reopen();
    }

    /// <summary>
    /// M9 slice E: a department picked from the Radio list (chat.md 3): the radio prefix (":e ") goes to the button on the say channel, as
    /// tg's handleInput moves a typed prefix there.
    /// </summary>
    public void SetRadioPrefix(string prefix)
    {
        if (prefix != null)
            Select(SayChannels.Say, prefix, Pick.Manual);
    }

    /// <summary>
    /// Tab and Ctrl+T follow the full menu order. Only the cycle skips unchecked departments.
    /// </summary>
    public void IncrementChannel()
    {
        IReadOnlyList<ChannelChoice> choices = Choices();
        int at = -1;
        for (int i = 0; i < choices.Count && at < 0; i++)
        {
            if (choices[i].Selected)
                at = i;
        }
        if (at < 0) // Cycle from Radio if the previous headset lost a department, or from Say for an emote.
            at = IndexOfChoice(choices, DepartmentUnavailable ? SayChannels.Radio : Channel);
        for (int step = 1; step <= choices.Count; step++)
        {
            ChannelChoice next = choices[(at + step) % choices.Count];
            if (!next.Enabled || next.Prefix != null && !Departments.Includes(next.Prefix))
                continue;
            Choose(next);
            return;
        }
    }

    private static int IndexOfChoice(IReadOnlyList<ChannelChoice> choices, string channel)
    {
        for (int i = 0; i < choices.Count; i++)
        {
            if (choices[i].Prefix == null && choices[i].Channel == channel)
                return i;
        }
        return 0;
    }

    private static int IndexOf(string channel)
    {
        for (int i = 0; i < Channels.Count; i++)
        {
            if (Channels[i] == channel)
                return i;
        }
        return -1;
    }

    // tg's thinking indicator follows the channel: the server's window is reopened on it.
    private void Reopen()
    {
        if (!Focused || !_serverOpen)
            return;
        _send(new SayOut(SayTypes.Close));
        if (Channel == Command)
            _serverOpen = false;
        else
            _send(new SayOut(SayTypes.Open, Channel: Outgoing));
    }

    /// <summary>
    /// tg's handleInput: a radio prefix typed first moves to the button (on a said channel), as does a mode key (<c>;</c> <c>#</c> <c>*</c>) typed first, and
    /// the typing indicator goes out on its throttle.
    /// </summary>
    public void Input(string newValue, double now)
    {
        newValue ??= "";
        if (newValue.Length > MaxLength)
            newValue = newValue.Substring(0, MaxLength);
        if (DepartmentUnavailable)
        {
            Value = newValue;
            if (Value.Length == 0)
            {
                _history.Reset(); // a discarded draft must not come back on a default channel via Down
                Select(Lobby ? SayChannels.Ooc : SayChannels.Radio, null, Pick.None);
            }
            return;
        }
        // A one-line mode key overrides a recalled department, even though its prefix is already on the chip.
        if (Value.Length == 0 && _pick == Pick.Recalled && Prefix != null && newValue is [';' or '#' or '*', ..])
        {
            Prefix = null;
            _pick = Pick.None;
        }
        string newPrefix = SayModel.GetPrefix(newValue);
        if (newPrefix != null && (newPrefix != Prefix || _pick == Pick.Recalled) && Prefix != EmoteKey
            && Channel is not (SayChannels.Me or SayChannels.Ooc or SayChannels.Pray or Command))
        {
            Prefix = newPrefix;
            _pick = RadioPrefixes.Contains(newPrefix) ? Pick.TypedDepartment : Pick.None; // tg also has prefixes outside the headset
            newValue = newValue.Substring(3);
            if (Channel == SayChannels.Radio)
                _index = 0; // tg: a prefix sets the say channel
        }
        else
            newValue = TakeModeKey(newValue);
        if (Focused && newValue.Length > 0)
            OpenOnServer();
        if (Focused && !IsQuiet(Channel) && Prefix != ":b ")
            _typingMsg.Call(now, () => _send(new SayOut(SayTypes.Typing)));
        Value = newValue;
    }

    // The first character picks the channel: ";" the radio, "#" the whisper (both the channel itself) and "*" the emote (the say channel with the
    // key kept as the line's first character, so tg's check_emote reads it as before). The key leaves the text; the channel before it comes back
    // when the key is deleted or the line is sent. A channel chosen for quiet talk (Me, OOC, Pray) reads its text as typed, as with a radio prefix.
    private string TakeModeKey(string text)
    {
        if (text.Length == 0 || Prefix != null || Channel is SayChannels.Me or SayChannels.Ooc or SayChannels.Pray or Command)
            return text;
        string to = text[0] switch { ';' => SayChannels.Radio, '#' => Whisper, '*' => SayChannels.Say, _ => null };
        if (to == null || !Allowed(to))
            return text;
        _pick = Pick.None;
        if (to != Channel)
        {
            _keyFrom ??= _index;
            _index = IndexOf(to);
            Reopen();
        }
        if (text[0] == EmoteKey[0])
            Prefix = EmoteKey;
        return text.Substring(1);
    }

    // The channel a first-character key replaced comes back (Allowed: the lobby may have closed it meanwhile).
    private void RestoreKeyChannel()
    {
        if (_keyFrom is int from && Allowed(Channels[from]))
            _index = from;
        _keyFrom = null;
    }

    /// <summary>tg's handleBackspaceDelete: leaves the history, or drops the prefix or the channel a first-character key chose from an empty text.</summary>
    public void BackspaceDelete()
    {
        if (!_history.IsAtLatest)
            _history.Reset();
        else if (Value.Length == 0 && (Prefix != null || _keyFrom != null))
        {
            Prefix = null;
            _pick = Pick.None;
            RestoreKeyChannel();
            Reopen();
        }
    }

    /// <summary>tg's handleArrowKeys: Up walks back through the sent lines, Down forward.</summary>
    public void Arrow(bool up)
    {
        if (up)
        {
            if (_history.IsAtLatest && Value.Length > 0)
                _history.SaveTemp(Value);
            string older = _history.GetOlderMessage();
            if (older != null)
                Value = older;
        }
        else
            Value = _history.GetNewerMessage() ?? _history.GetTemp() ?? "";
    }

    /// <summary>tg's handleEnter: a non-empty line under the cap goes out, shaped for its channel; the input is emptied and keeps the keyboard.</summary>
    public bool Enter()
    {
        if (Value.Length == 0 || Value.Length >= MaxLength || DepartmentUnavailable)
            return false;
        _history.Add(Value);
        Submit(SayTypes.Entry);
        if (_pick == Pick.Manual && !Lobby && !string.IsNullOrWhiteSpace(Value) && !Value.StartsWith('/'))
        {
            if (Prefix != null)
                _lastPick = (Channel, Prefix);
            else
                RememberMainChannel(Channel);
        }
        Value = "";
        Prefix = null;
        _pick = Pick.None;
        RestoreKeyChannel();
        _history.Reset();
        if (_serverOpen)
            _send(new SayOut(SayTypes.Close)); // sent: no indicator until the next line is typed
        _serverOpen = false;
        return true;
    }

    // DV871 must see the original slash before a recalled department, whisper or shout shapes the line.
    private void Submit(string type)
    {
        _send(_pick == Pick.Recalled && _slashCommands && Value.StartsWith('/')
            ? new SayOut(type, SayChannels.Say, Value)
            : new SayOut(type, Outgoing, Shape(Channel, Prefix, Value)));
    }

    /// <summary>The entry a line sends: said ones carry the radio prefix; a whisper tg's "#" mode key, a shout tg's "!!" yell ending.</summary>
    public static string Shape(string channel, string prefix, string value)
    {
        string said = (prefix ?? "") + value;
        return channel switch
        {
            Whisper => WhisperKey + said,
            Shout => said.EndsWith("!!", StringComparison.Ordinal) ? said : said.TrimEnd('!', '.', ' ') + "!!",
            SayChannels.Say => said,
            _ => value,
        };
    }

    /// <summary>tg's timers that are due.</summary>
    public void Advance(double now) => _typingMsg.Advance(now);

    /// <summary>The server's say window messages: its props, and tg's force-say of a focused, loud, non-empty line.</summary>
    public void OnServer(in SayModalMessage message)
    {
        switch (message.Command)
        {
            case SayModalCommand.Props:
                MaxLength = message.MaxLength;
                break;
            case SayModalCommand.Force:
                if (!Focused || Value.Length == 0 || IsQuiet(Channel) || DepartmentUnavailable)
                    return;
                Submit(SayTypes.Force);
                Value = "";
                Prefix = null;
                _pick = Pick.None;
                RestoreKeyChannel();
                break;
        }
    }
}

/// <summary>One line of the channel picker (<see cref="ChatInputModel.Choices"/>): the channel (and radio prefix, for a department) it picks.</summary>
public readonly record struct ChannelChoice(string Label, string Key, string Channel, string Prefix, string Theme, bool Enabled, bool Selected);

/// <summary>The player's exceptions to cycling every available department. Keys are stable across headsets and list order.</summary>
public sealed class ChatDepartments
{
    private readonly SortedSet<char> _skipped = new();
    public string SkippedKeys => new(_skipped.ToArray());

    public bool Includes(string prefix) => SayModel.RadioPrefixes.ContainsKey(prefix) && !_skipped.Contains(prefix[1]);

    public void SetIncluded(string prefix, bool included)
    {
        if (!SayModel.RadioPrefixes.ContainsKey(prefix))
            throw new ArgumentException("Expected a department radio prefix.", nameof(prefix));
        if (included)
            _skipped.Remove(prefix[1]);
        else
            _skipped.Add(prefix[1]);
    }

    public static bool TryParse(string keys, out ChatDepartments departments)
    {
        departments = new ChatDepartments();
        foreach (char key in keys)
            if (!SayModel.RadioPrefixes.ContainsKey($":{key} ") || !departments._skipped.Add(key))
                return false;
        return true;
    }
}
