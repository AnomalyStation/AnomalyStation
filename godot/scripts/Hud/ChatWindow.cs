using System.Linq;
using Godot;
using Anomaly.Client.Hud.Tgui;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Hud_ChatWindow;

namespace Anomaly.Client.Hud;

/// <summary>
/// M9 slice C (D247, D259, chat.md 3): the big chat window, tg's chat panel (tgui-panel: its tabs with their unread counts, the log in tg's
/// dark chat colours with the "xN" badge of a repeated line, "Scroll to bottom" while scrolled up) drawn by the client over
/// <see cref="ChatLog"/>. The original title and action row or the compact header and channel list share one log and input
/// (<see cref="ChatInputModel"/>). In either layout the first character can pick the channel. The header moves
/// the window, any edge or corner resizes it; it follows the windows' scale. The log's text can be selected and copied; tg's links in it are
/// clicked as in the feed.
/// In the round (ui-overhaul.md section 13, <see cref="Round"/>) it is see-through while the player is not typing (<see cref="ChatPlace.BackingAlpha"/>;
/// the log's text outlined, its old lines faded out, <see cref="ChatFade"/>; of the tabs, the open one and those with unread lines) and shows its input
/// row only while the player types (<see cref="ChatInputRows"/>).
/// </summary>
public sealed partial class ChatWindow : Control
{
    public static readonly Vector2 MinSize = new(ChatPlace.MinWidth, ChatPlace.MinHeight);
    private const float Edge = 6f;
    /// <summary>tg's chat font size (settings/atoms.ts), before the window's scale.</summary>
    public const int LogFontSize = ChatChrome.LogFontSize;

    private static readonly string[] ActionChannels = { SayChannels.Say, ChatInputModel.Whisper, ChatInputModel.Shout, SayChannels.Radio, SayChannels.Me, EmotesButton, SayChannels.Ooc, MessageButton };
    private const string EmotesButton = ChatChrome.Emotes;
    private const string MessageButton = ChatChrome.Message; // M9 slice E (D251): the PDA's messenger

    private IReadOnlyList<string> _radioMenuPrefixes;

    private ChatLog _log;
    private ChatInputModel _input;
    private Panel _frame;
    private Control _header, _logBox, _actionRow, _inputRow;
    private VBoxContainer _column;
    private Label _title;
    private bool _compact;
    private readonly Dictionary<string, Button> _actionButtons = new(StringComparer.Ordinal);
    private PopupMenu _radioMenu;
    private readonly ChatInputRows _rows = new();
    private bool _outlined;
    private Vector2? _pressAt; // where a left press in the window went down, for a click in it under Tab
    private string _hoveredLink, _pressedLink; // the tg link under the pointer, and the one a left press went down on

    /// <summary>The window is the round's (section 13): see-through at rest, its rows shown only while typing. False: the lobby's, unchanged.</summary>
    public bool Round
    {
        get => _rows.Round;
        set
        {
            _rows.Round = value;
            ApplyRows();
        }
    }

    /// <summary>Whether the pointer is free (cursor mode, Tab): a click in the window types, the pointer over it shows it whole. Set by the scene each frame.</summary>
    public bool CursorMode { get; set; }

    private bool _actionListOpen;
    private bool _hovered; // the round's window has the free pointer over it this frame

    // DV1096: opening a list can interrupt a press already in the log. Its release
    // must not focus the input or activate a link, even after the list closes.
    public void SetActionListOpen(bool open)
    {
        _actionListOpen = open;
        _pressAt = null;
        _pressedLink = null;
    }

    /// <summary>chat.md 7.1: how opaque the window's backgrounds are (PlayOptions.ChatOpacity, 0: none); the text stays solid.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>How long a line stays whole while the round's window is see-through, seconds (PlayOptions.ChatFadeDelay).</summary>
    public int FadeDelay { get; set; } = 60;

    /// <summary>The player set <see cref="FadeDelay"/> in the chat's settings.</summary>
    public event Action<int> FadeDelayChanged;

    private bool _rest; // the round's window is see-through: neither typed in nor pointed at
    private HFlowContainer _tabs;
    private RichTextLabel _text;
    private Button _scrollButton;
    private Button _cycleButton, _channel, _mic, _send;
    private Label _destination;

    /// <summary>The keys the input's placeholder and the mic button's tooltip name, from the player's bindings (<see cref="SettingsHints"/>).</summary>
    public void SetKeyHints(KeyBindings bindings)
    {
        _bindings = bindings;
        _mic.TooltipText = SettingsHints.Mic(bindings);
        SyncPlaceholder();
    }

    private KeyBindings _bindings = KeyBindings.Defaults();

    // the placeholder names the channel when the chip is off
    private void SyncPlaceholder()
        => _edit.PlaceholderText = SettingsHints.ChatPlaceholder(_bindings, _channelButton || _input == null ? null : _input.ButtonContent);

    private bool _channelButton = true;
    private InputTextEdit _edit;
    private float _scale = 1f;
    private Vector2? _position; // the top left's share of the screen: it keeps it when the game's window is resized
    private Vector2? _size; // at scale 1; null: DefaultShare's
    private int _generation = -1;
    private readonly List<int> _paragraphs = new(); // the paragraph each drawn visible line starts at
    private int _drawnParagraphs;
    private string _tabsKey;
    private bool _syncing;
    private bool _moving;
    private int _resizing; // the edges held: 1 left, 2 right, 4 top, 8 bottom

    /// <summary>The clock (seconds).</summary>
    public Func<double> Now { get; set; } = () => Time.GetTicksMsec() / 1000.0;

    /// <summary>The window was moved or resized: its top left as its share of the screen and its size at scale 1 (the scene keeps them in the options).</summary>
    public event Action<Vector2, Vector2> GeometryChanged;

    /// <summary>The Emotes button: tg's emote panel.</summary>
    public event Action EmotesRequested;

    /// <summary>M9 slice E (D251): the Message button: the carried PDA's messenger.</summary>
    public event Action MessengerRequested;

    /// <summary>M9 slice E: the radio prefixes of the worn headset's channels (the server's RadioChannels), listed under Radio in the channel list.</summary>
    public void SetRadioPrefixes(IReadOnlyList<string> prefixes)
    {
        _input.SetRadioPrefixes(prefixes);
        _radioMenu.Hide();
        _picker.Hide();
        SyncInput();
    }

    /// <summary>A tg link in the log was clicked: its href.</summary>
    public event Action<string> LinkClicked;

    /// <summary>D309: the microphone button went down (true) or up (false): push to talk.</summary>
    public event Action<bool> MicHeld;

    public bool IsOpen => Visible;

    /// <summary>The input row has the keyboard: the game gets no keys.</summary>
    public bool Typing => Visible && _edit.HasFocus();
    public bool ChoosingChannel => _picker.Visible || _radioMenu.Visible;

    // DV740: the chat's chrome, retinted when the interface theme changes; message colours keep their meaning
    private StyleBoxFlat _frameBg, _logBg, _headerRule, _field, _fieldFocus, _chipBg, _chipHover, _pickerBg;
    private readonly Dictionary<ChatChrome.HeaderOption, Button> _headerButtons = new();
    private PopupPanel _picker;
    private VBoxContainer _pickerList;
    private string _chipKey;

    // Keep the same text field, scroll position and log selection when changing layouts.
    public void SetLayout(bool compact, bool channelButton)
    {
        _channelButton = channelButton;
        _compact = compact;
        _column.AddThemeConstantOverride("separation", compact ? (int)ChatChrome.Gap : 4);
        _title.Text = compact ? "" : Tx.chat.Text;
        _header.CustomMinimumSize = new Vector2(0, compact ? ChatChrome.HeaderHeight : (float)TguiWindows.TitleBarHeight);
        foreach (Button button in _headerButtons.Values)
            button.Visible = compact;
        _tabs.CustomMinimumSize = new Vector2(0, compact ? ChatChrome.TabsHeight : 0);
        FitLog(_text.Scale.X);
        _inputRow.CustomMinimumSize = new Vector2(0, compact ? ChatChrome.InputHeight : 0);
        _cycleButton.Visible = channelButton && !compact;
        _channel.Visible = channelButton && compact;
        ApplyRows();
        ApplyTheme();
    }

    // DV740: the compact layout folds the log's shade into the window backing.
    private void ApplyTheme()
    {
        TguiTheme.Palette p = UiPresentationPalette.For(InterfaceThemes.Current) is { } theme ? TguiTheme.OfPresentation(theme) : TguiTheme.Nanotrasen;
        _frameBg.BgColor = _compact ? p.WindowBg.Darkened(0.33f) : p.WindowBg;
        _frameBg.ShadowSize = _compact ? 0 : 6;
        _logBg.BgColor = _compact ? Colors.Transparent : TguiTheme.SectionBg;
        _headerRule.BgColor = _compact ? Colors.Transparent : p.TitleBarBg;
        _headerRule.BorderWidthBottom = _compact ? 1 : 0;
        _headerRule.BorderColor = p.Divider;
        _title.AddThemeColorOverride("font_color", p.TitleText);
        foreach (Button button in _headerButtons.Values)
            button.AddThemeColorOverride("font_color", p.TitleText);
        _field.BgColor = _fieldFocus.BgColor = p.InputBg;
        _field.BorderColor = p.InputBorder.Darkened(0.35f);
        _fieldFocus.BorderColor = p.InputBorder;
        _field.SetBorderWidthAll(1);
        _fieldFocus.SetBorderWidthAll(1);
        _chipKey = null; // the chip and the input's channel colour are drawn again
        _edit.AddThemeColorOverride("font_color", p.Text);
        _pickerBg.BgColor = p.WindowBg with { A = 1f };
        _pickerBg.BorderColor = p.InputBorder;
    }

    public override void _EnterTree() => InterfaceThemes.Changed += ApplyTheme;

    public override void _ExitTree() => InterfaceThemes.Changed -= ApplyTheme;

    public override void _Ready()
    {
        Name = "ChatWindow";
        Theme = MenuStyle.ChatWindowTheme;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _frame = new Panel { MouseFilter = MouseFilterEnum.Stop };
        StyleBoxFlat bg = _frameBg = TguiRender.Flat(TguiTheme.WindowBg, 0);
        bg.SetBorderWidthAll(1);
        bg.BorderColor = new Color(0, 0, 0, 0.6f);
        bg.ShadowColor = new Color(0, 0, 0, 0.45f);
        _frame.AddThemeStyleboxOverride("panel", bg);
        _frame.GuiInput += OnFrameInput;
        AddChild(_frame);

        var column = _column = new VBoxContainer();
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        column.OffsetLeft = column.OffsetTop = ChatChrome.Inset;
        column.OffsetRight = column.OffsetBottom = -ChatChrome.Inset;
        _frame.AddChild(column);

        var header = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Move };
        header.AddThemeStyleboxOverride("panel", _headerRule = TguiRender.Flat(TguiTheme.TitleBarBg, 0));
        header.GuiInput += OnHeaderInput;
        _header = header;
        var options = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        options.AddThemeConstantOverride("separation", 2);
        _title = TguiRender.Text(Tx.chat_2.Text, null, false, 14, null);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.MouseFilter = MouseFilterEnum.Ignore;
        // tg's ChatPanel settings button: the current page's settings (ChatPageSettings) under the tabs; at the header's left, before the title
        var gear = new Button { Text = "⚙", FocusMode = FocusModeEnum.None, Flat = true, CustomMinimumSize = new Vector2(32, 0), TooltipText = Tx.chat_settings.Text };
        gear.AddThemeColorOverride("font_color", TguiTheme.TitleText);
        gear.Pressed += () =>
        {
            _settingsOpen = !_settingsOpen;
            _settingsKey = null;
        };
        options.AddChild(gear);
        options.AddChild(_title);
        foreach (ChatChrome.HeaderOption option in Enum.GetValues<ChatChrome.HeaderOption>())
        {
            Button button = option == ChatChrome.HeaderOption.Emotes
                ? OptionButton(EmotesButton, Tx.emote_panel.Text, () => OnAction(EmotesButton))
                : OptionButton(MessageButton, Tx.pda_messenger.Text, () => OnAction(MessageButton));
            _headerButtons.Add(option, button);
            options.AddChild(button);
        }
        header.AddChild(options);
        column.AddChild(header);

        // tg's ChatTabs. Every row of the window wraps or scrolls: one wider than the window would push all of them past its frame.
        _tabs = new HFlowContainer();
        _tabs.AddThemeConstantOverride("h_separation", 2);
        _tabs.AddThemeConstantOverride("v_separation", 0);
        column.AddChild(_tabs);
        _settingsBox = new ScrollContainer { Visible = false, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _settings = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _settings.AddThemeConstantOverride("separation", 0); // compact: the panel sits over the log
        _settingsBox.AddChild(_settings);
        column.AddChild(_settingsBox);

        // tg's ChatPanel: the log, and "Scroll to bottom" while it is scrolled up
        var logBox = new Panel { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        logBox.AddThemeStyleboxOverride("panel", _logBg = TguiRender.Flat(TguiTheme.SectionBg, 0));
        column.AddChild(logBox);
        _logBox = logBox;
        _text = new RichTextLabel
        {
            ScrollFollowing = true,
            SelectionEnabled = true,
            ContextMenuEnabled = true,
            // a click in the log never takes the keyboard from the input: the round's rows stay and nothing moves under the pointer mid-click
            FocusMode = FocusModeEnum.None,
            BbcodeEnabled = false,
        };
        _text.GetVScrollBar().FocusMode = FocusModeEnum.None;
        _text.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _text.OffsetRight = _text.OffsetBottom = -2;
        ChatText.Style(_text, LogFontSize);
        _text.Material = _fade = new ShaderMaterial { Shader = new Shader { Code = FadeShader } };
        _text.AddThemeColorOverride("font_outline_color", ChatLines.Rgba(UiTokens.TextOutline));
        // a little room at the sides, so a boxed message's frame is never cut by the log's edge or its scroll bar
        _text.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = 2, ContentMarginRight = 6 });
        _text.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _text.MetaHoverStarted += meta => _hoveredLink = meta.AsString();
        _text.MetaHoverEnded += _ => _hoveredLink = null;
        _text.GuiInput += OnLogInput;
        logBox.AddChild(_text);
        _scrollButton = MakeButton(Tx.scroll_to_bottom.Text, false);
        _scrollButton.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        _scrollButton.GrowHorizontal = GrowDirection.Begin;
        _scrollButton.GrowVertical = GrowDirection.Begin;
        _scrollButton.OffsetRight = -24;
        _scrollButton.OffsetBottom = -12;
        _scrollButton.Pressed += ScrollToBottom;
        _scrollButton.Visible = false;
        logBox.AddChild(_scrollButton);

        // The action row: a click picks the channel and puts the caret in the input (chat.md 3).
        var actions = new HFlowContainer();
        actions.AddThemeConstantOverride("h_separation", 2);
        actions.AddThemeConstantOverride("v_separation", 2);
        foreach (string channel in ActionChannels)
        {
            Button button = MakeButton(channel == SayChannels.Radio ? channel + " ▾" : channel, false);
            string picked = channel;
            if (channel == SayChannels.Radio)
                button.Pressed += () => OpenRadioMenu(button);
            else
                button.Pressed += () => OnAction(picked);
            actions.AddChild(button);
            _actionButtons[channel] = button;
        }
        _radioMenu = new PopupMenu();
        _radioMenu.IdPressed += id =>
        {
            if (!ReferenceEquals(_radioMenuPrefixes, _input.RadioPrefixes))
                return;
            if (id == 0)
                OnAction(SayChannels.Radio); // Common: tg's ";" radio channel
            else if (id > 0 && id <= _radioMenuPrefixes.Count)
            {
                _input.SetRadioPrefix(_radioMenuPrefixes[(int)id - 1]);
                StartTyping();
                SyncInput();
            }
        };
        AddChild(_radioMenu);
        column.AddChild(actions);
        _actionRow = actions;

        // The channel list: the chip opens it, a click picks the channel and puts the caret in the input (chat.md 3).
        _pickerBg = TguiRender.Flat(TguiTheme.WindowBg, 2);
        _pickerBg.SetBorderWidthAll(1);
        _pickerBg.SetContentMarginAll(3);
        _picker = new PopupPanel();
        _picker.AddThemeStyleboxOverride("panel", _pickerBg);
        _picker.PopupHide += OnChannelMenuClosed;
        _radioMenu.PopupHide += OnChannelMenuClosed;
        _pickerList = new VBoxContainer();
        _pickerList.AddThemeConstantOverride("separation", 1);
        _picker.AddChild(_pickerList);
        AddChild(_picker);

        // The original button cycles on click. The compact one opens the full list.
        var inputRow = new HBoxContainer();
        inputRow.AddThemeConstantOverride("separation", 4);
        _cycleButton = MakeButton(SayChannels.Say, false);
        _cycleButton.CustomMinimumSize = new Vector2(64, 0);
        _cycleButton.ClipText = true;
        _cycleButton.Pressed += CycleChannel;
        inputRow.AddChild(_cycleButton);
        _chipBg = new StyleBoxFlat();
        _chipBg.SetBorderWidthAll(1);
        _chipBg.SetCornerRadiusAll(2);
        _chipBg.ContentMarginLeft = _chipBg.ContentMarginRight = 6;
        _chipHover = (StyleBoxFlat)_chipBg.Duplicate();
        _channel = new Button { Text = SayChannels.Say, FocusMode = FocusModeEnum.None, ClipText = true, TooltipText = Tx.channel_where_this_line_goes_click_for.Text, CustomMinimumSize = new Vector2(ChatChrome.ChipWidth, 0) };
        _channel.SetMeta(KeepSolid, true);
        _channel.AddThemeStyleboxOverride("normal", _chipBg);
        _channel.AddThemeStyleboxOverride("pressed", _chipBg);
        _channel.AddThemeStyleboxOverride("hover", _chipHover);
        _channel.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        MenuStyle.SetFontPixels(_channel, LogFontSize, MenuStyle.FontOf(FontRole.ChatTabs));
        _channel.Pressed += OpenPicker;
        inputRow.AddChild(_channel);
        // With the chip disabled the placeholder disappears while typing. Keep a read-only destination beside the draft.
        _destination = new Label { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _destination.AddThemeFontSizeOverride("font_size", LogFontSize);
        inputRow.AddChild(_destination);
        _edit = new InputTextEdit
        {
            Owner_ = this,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            ScrollFitContentHeight = false, // grow up to the available rows, then scroll inside the field
            ContextMenuEnabled = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 24),
            PlaceholderText = SettingsHints.ChatPlaceholder(KeyBindings.Defaults()),
        };
        StyleBoxFlat field = _field = TguiRender.Flat(TguiTheme.InputBg, 2);
        field.SetBorderWidthAll(1);
        field.BorderColor = TguiTheme.InputBorder.Darkened(0.35f);
        field.ContentMarginLeft = field.ContentMarginRight = 4;
        StyleBoxFlat focus = _fieldFocus = (StyleBoxFlat)field.Duplicate();
        focus.BorderColor = TguiTheme.InputBorder;
        _edit.AddThemeStyleboxOverride("normal", field);
        _edit.AddThemeStyleboxOverride("focus", focus);
        _edit.AddThemeColorOverride("font_color", TguiTheme.Text);
        _edit.AddThemeFontSizeOverride("font_size", LogFontSize);
        _edit.TextChanged += OnTextChanged;
        _edit.FocusEntered += () =>
        {
            _input?.Focus();
            _rows.Type(); // however the input got the keyboard (a click into it too), its rows show
            ApplyRows();
        };
        _edit.FocusExited += () =>
        {
            _input?.Blur();
            if (!_edit.IsVisibleInTree())
            {
                // the interface was hidden under it (a cinematic, the round starting): the line being typed may take the keyboard back (Update)
                _rows.LostWhileHidden();
                return;
            }
            if (_picker.Visible || _radioMenu.Visible)
                return; // the channel list took the keyboard: the input row stays for the pick
            _rows.Leave(); // sent, cancelled or a click elsewhere: the round's rows hide
            ApplyRows();
        };
        inputRow.AddChild(_edit);
        // Keep the full list available even with the button hidden, alongside the native copy and paste commands.
        const int channelsId = 1000;
        PopupMenu editMenu = _edit.GetMenu();
        editMenu.AboutToPopup += () =>
        {
            if (editMenu.GetItemIndex(channelsId) < 0)
                editMenu.AddItem(Tx.choose_chat_channel.Text, channelsId);
        };
        editMenu.IdPressed += id =>
        {
            if (id == channelsId)
            {
                StartTyping();
                OpenPicker();
            }
        };
        Button mic = _mic = MakeButton(Tx.mic.Text, false);
        mic.TooltipText = SettingsHints.Mic(KeyBindings.Defaults());
        mic.ButtonDown += () => MicHeld?.Invoke(true);
        mic.ButtonUp += () => MicHeld?.Invoke(false);
        inputRow.AddChild(mic);
        Button send = _send = MakeButton(Tx.send.Text, false);
        send.Pressed += Send;
        inputRow.AddChild(send);
        column.AddChild(inputRow);
        _inputRow = inputRow;

        SetLayout(compact: false, channelButton: true);
        Visible = false;
    }

    // A small header button (no backing of its own: it sits on the window's)
    private Button OptionButton(string text, string tooltip, Action pressed)
    {
        Button button = MakeButton(text, false, transparent: true);
        button.TooltipText = tooltip;
        button.CustomMinimumSize = new Vector2(0, ChatChrome.HeaderHeight - 2);
        button.Pressed += pressed;
        return button;
    }

    /// <summary>
    /// Slice 4A: the place the window is docked at as the Tab inventory's left column, screen pixels, at its normal opacity (null: at its own place).
    /// Docking never moves the player's own place, never opens a closed window, and the title bar and edges neither move nor resize it meanwhile.
    /// </summary>
    public HudRect? Docked { get; set; }

    private bool _openedForBar;

    private bool _inBar;

    /// <summary>DV782: the window is the docked bar's Chat section: always open.</summary>
    public bool InBar
    {
        get => _inBar;
        set
        {
            if (_inBar == value)
                return;
            _inBar = value;
            if (value)
            {
                _openedForBar = !Visible;
                if (_openedForBar)
                    Open();
            }
            else if (_openedForBar)
            {
                _openedForBar = false;
                if (!Typing && !ChoosingChannel)
                    Close();
            }
        }
    }

    /// <summary>The place and size, as shares of the screen, of a window with no saved place or size.</summary>
    public Rect2 DefaultShare { get; set; } = new(0.01f, 0.4f, 0.3f, 0.35f);

    /// <summary>The place and size, screen pixels, of a window with no saved place or size, from the screen's size and the window's scale (the round's, <see cref="ChatPlace.RoundDefault"/>); null: <see cref="DefaultShare"/>'s.</summary>
    public Func<Vector2, float, Rect2> DefaultPlace { get; set; }

    /// <summary>False: the lines of earlier sessions are neither loaded nor saved over (<c>--no-chat-history</c>). Set before <see cref="Bind"/>.</summary>
    public bool KeepsHistory { get; init; } = true;

    /// <summary>Binds the log and the input.</summary>
    public void Bind(ChatLog log, ChatInputModel input)
    {
        _log = log;
        _input = input;
        // tg's loadChatFromStorage: the pages and lines of the last session
        if (KeepsHistory && FileAccess.FileExists(SavedChatPath))
            _log.Load(FileAccess.GetFileAsString(SavedChatPath), Time.GetTicksMsec() / 1000.0);
        FollowTab();
    }

    private (ChatPage Page, string Channel) _followed;

    // The input moves to the open tab's channel when another tab opens or the open one's types change.
    private void FollowTab()
    {
        (ChatPage, string) tab = (_log.Current, ChatInputModel.ChannelOf(_log.Current));
        if (tab == _followed)
            return;
        _followed = tab;
        _input.OpenTab(tab.Item2);
        SyncInput();
    }

    private const string SavedChatPath = "user://chat.json";
    private double _savedAt;

    // tg's saveChatToStorage, every MESSAGE_SAVE_INTERVAL
    private void SaveChat()
    {
        double now = Time.GetTicksMsec() / 1000.0;
        if (!KeepsHistory || now < _savedAt + ChatLog.SaveInterval)
            return;
        _savedAt = now;
        using FileAccess file = FileAccess.Open(SavedChatPath, FileAccess.ModeFlags.Write);
        file?.StoreString(_log.Save());
    }

    // tg's saveToDisk: the current page's lines as an HTML file in the user folder, named as tg names it
    private void SaveChatLog()
    {
        string name = "ss13-chatlog-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".html";
        using (FileAccess file = FileAccess.Open("user://" + name, FileAccess.ModeFlags.Write))
            file?.StoreString(_log.SaveHtml());
        _log.Add(ChatLog.TypeInternal, "<span class='notice'>" + Loc.T(Tx.chat_log_saved, System.Net.WebUtility.HtmlEncode(ProjectSettings.GlobalizePath("user://" + name))) + "</span>", Time.GetTicksMsec() / 1000.0);
    }

    /// <summary>Puts the window at its saved place (the top left's share of the screen) and size (at scale 1); null: <see cref="DefaultShare"/>'s.</summary>
    public void SetGeometry(Vector2? position, Vector2? size)
    {
        _position = position;
        _size = size is Vector2 s ? new Vector2(Math.Max(MinSize.X, s.X), Math.Max(MinSize.Y, s.Y)) : null;
    }

    /// <summary>The floating window's open state for the lobby or round. While docked, restore that state on leaving the bar.</summary>
    public void SetPlaceOpen(bool open)
    {
        _returnToFeed = false;
        if (InBar)
            _openedForBar = !open;
        else if (open)
            Open();
        else
            Close();
    }

    // SyncLog consumes changes accumulated while closed. Keep the existing label and its scroll position.
    public void Open() => Visible = true;

    public void Close()
    {
        _returnToFeed = false;
        if (_edit.HasFocus())
            _edit.ReleaseFocus();
        _rows.Leave();
        ApplyRows();
        Visible = false;
    }

    private bool _returnToFeed;

    /// <summary>DV1106: borrow the full input for a closed log's draft or remembered destination.</summary>
    public void FocusSpeech(string channel, ControlPreset preset)
    {
        OpenForLine();
        _input.SelectForSpeech(channel, preset);
        StartTyping();
        SyncInput();
    }

    /// <summary>The input takes the keyboard on a channel picked from the channel list or the channel wheel.</summary>
    public void FocusChannel(in ChannelChoice choice)
    {
        OpenForLine();
        _input.Choose(choice);
        StartTyping();
        SyncInput();
    }

    // a closed window opens for one line
    private void OpenForLine()
    {
        if (Visible)
            return;
        _returnToFeed = true;
        Open();
    }

    /// <summary>Focus an existing draft or explicitly open a channel for a command.</summary>
    public void FocusInput(string channel = null)
    {
        if (channel != null)
            _input?.SetChannel(channel);
        StartTyping();
        if (channel != null)
            SyncInput();
    }

    // The player goes to type: the rows show first, as a hidden input cannot take the keyboard.
    private void StartTyping()
    {
        _rows.Type();
        ApplyRows();
        _edit.GrabFocus();
        if (!_edit.HasFocus()) // refused (the window hidden): the rows do not stay shown under an input without the keyboard
        {
            _rows.Leave();
            ApplyRows();
        }
    }

    /// <summary>The cycle key: the line's channel goes on to the next one in the channel list's order, and the input takes the keyboard, showing the pick (the chip, or the input's own naming).</summary>
    public void CycleChannel()
    {
        _input?.IncrementChannel();
        StartTyping();
        SyncInput();
    }

    private void ApplyRows()
    {
        if (_inputRow != null)
        {
            // the round's rows also show while the free pointer is over the window, so the input is there to click
            _actionRow.Visible = !_compact && (_rows.Shown || _hovered);
            _inputRow.Visible = _rows.Shown || _hovered;
        }
    }

    // Enter or Send: the line goes; in the round the input then lets the keyboard go and the rows hide, in the lobby it keeps it for the next line
    private void Send()
    {
        if (_input?.DepartmentUnavailable == true)
        {
            OpenPicker();
            return;
        }
        _input?.Enter();
        SyncInput();
        if (_rows.Sent() && _edit.HasFocus())
            _edit.ReleaseFocus();
        ApplyRows();
    }

    // Section 13: a click in the round's window under Tab (a press and release on its own body, moving at most UiTokens.ChatClickSlop) types.
    // _Input sees every click, so the control under the pointer decides: nothing drawn over the window, a modal or a menu takes it.
    public override void _Input(InputEvent e)
    {
        // the log's selection is copied with the pointer over the window, as the log takes no keyboard of its own
        if (Visible && e is InputEventKey { Pressed: true, Echo: false, Keycode: Godot.Key.C } copy && copy.IsCommandOrControlPressed() && !_edit.HasFocus()
            && GetViewport().GuiGetHoveredControl() is Control over && (over == _frame || _frame.IsAncestorOf(over)) && CopyLogSelection())
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_actionListOpen || !Visible || !Round || e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
            return;
        if (button.Pressed)
        {
            _pressAt = CursorMode && !_rows.Shown && OnBody() && _hoveredLink == null ? button.Position : null; // a link's click is the link's
            return;
        }
        if (_pressAt is Vector2 at && at.DistanceTo(button.Position) <= UiTokens.ChatClickSlop && OnBody())
            Callable.From(ClickIn).CallDeferred(); // after the window's own controls took the release
        _pressAt = null;
    }

    // The pointer is on the window itself (the frame or one of its controls), not on a button (a tab, the X, an action), a scroll bar, or anything
    // drawn over the window (another window, a menu, a modal).
    private bool OnBody()
    {
        Control hovered = GetViewport().GuiGetHoveredControl();
        return hovered != null && (hovered == _frame || _frame.IsAncestorOf(hovered)) && hovered is not BaseButton and not ScrollBar;
    }

    // tg's links are clicked here rather than by the label's meta_clicked, which a press that starts a selection or a new line scrolling the log
    // between the press and the release drops: a press on a link starts no selection, its release on the same link clicks it
    private void OnLogInput(InputEvent e)
    {
        if (_actionListOpen || e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
            return;
        if (button.Pressed)
            _pressedLink = _hoveredLink;
        else if (_pressedLink != null && _pressedLink == _hoveredLink)
        {
            if (ChatMentions.TryTarget(_pressedLink, out MentionTarget who))
                Mention(who);
            else
                LinkClicked?.Invoke(_pressedLink);
        }
        if (_pressedLink != null)
            _text.AcceptEvent();
        if (!button.Pressed)
            _pressedLink = null;
    }

    private bool CopyLogSelection()
    {
        string selected = _text.GetSelectedText();
        if (string.IsNullOrEmpty(selected))
            return false;
        DisplayServer.ClipboardSet(selected);
        return true;
    }

    private void ClickIn()
    {
        if (!_actionListOpen && Visible && _rows.Click(CursorMode, OnBody()))
            StartTyping();
    }

    // a speaker's name was clicked: "@Name" goes in where the caret is, and the line goes on from there
    private void Mention(in MentionTarget who)
    {
        if (_input == null)
            return;
        int caret = _input.Mention(who, _edit.GetCaretColumn(), Now());
        SyncInput();
        StartTyping();
        _edit.SetCaretColumn(caret);
    }

    /// <summary>D307: speech to text's words after what is typed, for the player to send or fix.</summary>
    public void AppendInput(string text)
    {
        if (_input == null || string.IsNullOrWhiteSpace(text))
            return;
        _input.Input(_input.Value.Length == 0 ? text : _input.Value.TrimEnd() + " " + text, Now());
        SyncInput();
        StartTyping();
        _edit.SetCaretLine(_edit.GetLineCount() - 1);
        _edit.SetCaretColumn(_edit.GetLine(_edit.GetLineCount() - 1).Length);
    }

    /// <summary>Esc: the input lets the keyboard go (true), or nothing had it (false: the scene closes the window).</summary>
    public bool LeaveInput()
    {
        if (!_edit.HasFocus())
            return false;
        _edit.ReleaseFocus();
        return true;
    }

    /// <summary>Per frame: the place and scale, the tabs, the log's new lines and its scroll state.</summary>
    public void Update(float scale)
    {
        if (_log == null)
            return;
        _input?.Advance(Now());
        _log.Advance(Now());
        if (!Visible)
            return;
        // a line typed when the interface was hidden takes the keyboard back when it shows, unless the player typed somewhere else meanwhile
        Control owner = GetViewport().GuiGetFocusOwner();
        switch (_rows.Resume(_edit.IsVisibleInTree(), owner != null && owner != _edit))
        {
            case ChatResume.TakeBack:
                StartTyping();
                break;
            case ChatResume.Dropped:
                ApplyRows();
                break;
        }
        if (_returnToFeed)
        {
            if (!Round || InBar)
                _returnToFeed = false;
            else if (!_rows.Shown && !ChoosingChannel)
            {
                Close();
                return;
            }
        }
        Vector2 screen = GetViewportRect().Size;
        (_scale, float logScale) = ChatChrome.Fit(scale, _compact, Docked, screen.X, screen.Y);
        float logTotal = _scale * logScale; // the log keeps its size, but in a pixel face
        _scale = PixelFontGrid.Snap(_scale, _scale < scale ? _scale : float.MaxValue);
        logScale = (MenuStyle.IsPixel(FontRole.ChatLog) ? PixelFontGrid.Snap(logTotal) : logTotal) / _scale;
        // section 13: the round's backing (the panel, the header, the tabs) at its rest share unless typed in or hovered under Tab; the log's text whole
        bool pointerOver = CursorMode && _frame.GetGlobalRect().HasPoint(GetViewport().GetMousePosition());
        _hovered = Round && Docked == null && pointerOver;
        bool naming = GetViewport().GuiGetFocusOwner() is Control field && _settingsBox.IsAncestorOf(field); // a tab's name being typed
        float backing = Round && Docked == null ? ChatPlace.BackingAlpha(_edit.HasFocus() || naming, CursorMode, pointerOver) : 1f;
        _rest = backing < 1f;
        _text.MouseFilter = _rest && !CursorMode ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop; // back in the game no name stays under the pointer
        // the scroll bar and "Scroll to bottom" fade with the backing: at rest only the text shows
        _text.GetVScrollBar().Modulate = _scrollButton.Modulate = new Color(1, 1, 1, backing);
        _frame.SelfModulate = _logBox.SelfModulate = new Color(1, 1, 1, Opacity * backing);
        _header.SelfModulate = new Color(1, 1, 1, Opacity);
        _header.Modulate = new Color(1, 1, 1, backing);
        if (_outlined != ChatPlace.TextOutlined(Opacity, backing))
        {
            _outlined = ChatPlace.TextOutlined(Opacity, backing);
            _text.AddThemeConstantOverride("outline_size", _outlined ? UiTokens.ChatLogOutline : 0);
        }
        ApplyRows();
        if (s_buttonOpacity != Opacity)
        {
            s_buttonOpacity = Opacity;
            FadeButtons(_frame);
        }
        // On a switch between the bar, floating window and inventory the same paragraph can move by many lines.
        bool changedPlace = _lastPlace != (InBar, Docked.HasValue);
        _lastPlace = (InBar, Docked.HasValue);
        ChatScrollAnchor? anchor = changedPlace && !_log.ScrollTracking && _generation == _log.Generation && _paragraphs.Count > 0
            ? ChatScrollAnchor.Capture(_text.GetVScrollBar().Value, _paragraphs.Count, EntryTop) : null;
        Place();
        if (_text.Scale.X != logScale)
            FitLog(logScale);
        SnapText(logScale);
        if (_inputRow.Visible)
        {
            int rows = 1 + _edit.GetLineWrapCount(0);
            float height = Math.Min(_frame.Size.Y * 0.25f, rows * _edit.GetLineHeight() + 6f);
            _edit.CustomMinimumSize = new Vector2(0f, Math.Max(24f, height));
        }
        bool narrow = _compact && ChatChrome.Compact(_frame.Size.X);
        _send.Visible = !narrow;
        _channel.CustomMinimumSize = new Vector2(narrow ? ChatChrome.ChipCompactWidth : ChatChrome.ChipWidth, 0);
        SyncTabs();
        SyncSettings();
        // typed text as the log shows it; the empty field's hint ("Type here…") in the tabs' and buttons' font
        Font inputFont = _edit.Text.Length > 0 ? MenuStyle.ChatInputFont : MenuStyle.FontOf(FontRole.ChatTabs);
        if (_edit.GetThemeFont("font") != inputFont)
        {
            _edit.AddThemeFontOverride("font", inputFont);
            SizeInput(logScale);
        }
        SaveChat();
        SyncLog();
        if (anchor is ChatScrollAnchor saved)
            RestoreAfterLayout(saved, _generation);
        // back in the game the newest lines show, wherever the player had scrolled to
        if (_rest && !CursorMode && !IsAtBottom())
            ScrollToBottom();
        SyncFade();
        bool tracking = anchor == null && IsAtBottom();
        _log.SetScrollTracking(tracking);
        _scrollButton.Visible = !tracking;
        SyncInput();
    }

    private (bool Bar, bool Fixed) _lastPlace;

    private float EntryTop(int index) => index < _paragraphs.Count ? _text.GetParagraphOffset(_paragraphs[index]) : _text.GetContentHeight();

    private void RestoreAfterLayout(ChatScrollAnchor anchor, int generation)
    {
        Callable.From(() =>
        {
            if (IsInsideTree() && Visible && generation == _generation && anchor.Paragraph < _paragraphs.Count)
                _text.GetVScrollBar().Value = anchor.Position(EntryTop);
        }).CallDeferred();
    }

    // Scale the existing label, preserving its selection, links and scroll state. Inverse anchors
    // keep its drawn edges and pointer coordinates inside the log after the VBox has finished layout.
    private void FitLog(float scale)
    {
        _text.Scale = Vector2.One * scale;
        _text.AnchorRight = _text.AnchorBottom = 1f / scale;
        float inset = _compact ? 2f : 4f;
        _text.OffsetLeft = _text.OffsetTop = inset;
        _text.OffsetRight = _text.OffsetBottom = inset - (inset + 2f) / scale;
        SizeInput(scale);
    }

    private void SizeInput(float logScale) => MenuStyle.SetFontPixels(_edit, (int)MathF.Round(LogFontSize * logScale), _edit.GetThemeFont("font"));

    private (float Frame, float Log, int Fonts) _snapped;

    // After a change of scale or fonts the pixel faces are drawn at the new scale, their sizes at whole font pixels of it.
    private void SnapText(float logScale)
    {
        if (_snapped == (_scale, logScale, MenuStyle.FontsVersion))
            return;
        _snapped = (_scale, logScale, MenuStyle.FontsVersion);
        MenuStyle.SetPixelScale(FontRole.ChatTabs, _scale);
        MenuStyle.SetPixelScale(FontRole.ChatLog, _scale * logScale);
        MenuStyle.ApplyText(_frame);
        bool pixelLog = MenuStyle.IsPixel(FontRole.ChatLog);
        if (!pixelLog && !_pixelLog)
            return;
        _pixelLog = pixelLog;
        _text.TextureFilter = pixelLog ? TextureFilterEnum.Nearest : TextureFilterEnum.ParentNode;
        ChatText.Style(_text, LogFontSize);
        _generation = -1; // the drawn lines hold the sizes they were made with
    }

    private bool _pixelLog;

    // the place and size, screen pixels, of a window with no saved place or size
    private Rect2 DefaultRect
    {
        get
        {
            Vector2 screen = GetViewportRect().Size;
            if (DefaultPlace != null)
                return DefaultPlace(screen, _scale);
            return new Rect2(DefaultShare.Position * screen, new Vector2(Math.Max(MinSize.X * _scale, DefaultShare.Size.X * screen.X), Math.Max(MinSize.Y * _scale, DefaultShare.Size.Y * screen.Y)));
        }
    }

    private Vector2 Size1 => _size ?? DefaultRect.Size / _scale;

    private void Place()
    {
        Vector2 screen = GetViewportRect().Size;
        Rect2 fallback = DefaultRect;
        HudRect own = ChatPlace.Placed(new HudRect(fallback.Position.X, fallback.Position.Y, fallback.Size.X, fallback.Size.Y), screen.X, screen.Y, _scale,
            _position is Vector2 at ? (at.X, at.Y) : null, _size is Vector2 size ? (size.X, size.Y) : null);
        HudRect placed = ChatPlace.Docked(own, Docked);
        _frame.Scale = new Vector2(_scale, _scale);
        _frame.Position = new Vector2(placed.Left, placed.Top);
        _frame.Size = new Vector2(placed.Width, placed.Height) / _scale;
    }

    // tg's ChatTabs: a tab per page, its unread count (up to 99) unless it is muted.
    private void SyncTabs()
    {
        string key = _rest + "|" + string.Join("|", _log.Pages.Select(p => p.Name + ":" + (p == _log.Current) + ":" + (p.HideUnreadCount ? 0 : p.UnreadCount)))
            + "|" + ChatInputModel.ChannelOf(_log.Current);
        if (key == _tabsKey)
            return;
        _tabsKey = key;
        foreach (Node child in _tabs.GetChildren())
            child.QueueFree();
        foreach (ChatPage page in _log.Pages)
        {
            bool open = page == _log.Current, unread = !page.HideUnreadCount && page.UnreadCount > 0;
            string name = page.Name.Length > MaxTabName ? page.Name[..(MaxTabName - 1)] + "…" : page.Name;
            Button tab = MakeButton(name + (unread ? "  " + Math.Min(page.UnreadCount, 99) : ""), open && !_rest, transparent: true);
            if (open)
            {
                // the open tab is in the colour of the channel its lines are written to, strong enough to tell from the grey tabs (Say's is pale)
                (float r, float g, float b) = SayColours.Of(ChatInputModel.ChannelOf(page) ?? SayChannels.Say);
                var channel = new Color(r, g, b);
                channel = Color.FromHsv(channel.H, Math.Max(channel.S, 0.6f), Math.Max(channel.V, 0.95f));
                foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color" })
                    tab.AddThemeColorOverride(state, channel);
            }
            if (_rest)
            {
                // see-through, only the open tab and the tabs with unread lines show, each where it stands in the whole row
                tab.Modulate = new Color(1, 1, 1, open || unread ? 1 : 0);
                if (!open)
                    tab.AddThemeColorOverride("font_color", TguiTheme.Text);
                tab.AddThemeColorOverride("font_outline_color", ChatLines.Rgba(UiTokens.TextOutline));
                tab.AddThemeConstantOverride("outline_size", UiTokens.ChatLogOutline);
            }
            ChatPage picked = page;
            tab.Pressed += () =>
            {
                _log.ChangePage(picked);
                _tabsKey = null;
                _followed = default; // the open tab clicked again takes the input back to its channel
                FollowTab();
                if (ChatInputModel.ChannelOf(picked) is string writesTo && _input.Allowed(writesTo))
                    StartTyping();
            };
            _tabs.AddChild(tab);
        }
        // tg's ChatTabs: the button that adds a page (addChatPage), whose settings then open
        Button add = MakeButton("+", false, transparent: true);
        add.Modulate = new Color(1, 1, 1, _rest ? 0 : 1);
        add.TooltipText = Tx.new_tab.Text;
        add.Pressed += () =>
        {
            Changed(() => _log.AddPage());
            _settingsOpen = true;
        };
        _tabs.AddChild(add);
    }

    private const int MaxTabName = 24; // letters of a tab's name shown

    // ChatFade's bands: the text above each band's end (the label's own pixels) is drawn at its alpha.
    private const string FadeShader = """
        shader_type canvas_item;
        uniform int band_count = 0;
        uniform vec2 bands[48];
        varying float at_y;
        void vertex() { at_y = VERTEX.y; }
        void fragment() {
            for (int i = 0; i < band_count; i++) {
                if (at_y < bands[i].x) {
                    COLOR.a *= bands[i].y;
                    break;
                }
            }
        }
        """;

    private ShaderMaterial _fade;
    private readonly List<(int End, float Alpha)> _bands = new();
    private readonly Vector2[] _bandUniform = new Vector2[ChatFade.MaxBands];

    // At rest the lines older than the delay fade out where they stand; in use the whole log shows.
    private void SyncFade()
    {
        _bands.Clear();
        if (_rest)
            ChatFade.Bands(_log.Visible, Now(), FadeDelay, _bands);
        double scrolled = _text.GetVScrollBar().Value;
        for (int i = 0; i < _bands.Count; i++)
            _bandUniform[i] = new Vector2((float)(EntryTop(_bands[i].End) - scrolled), _bands[i].Alpha);
        _fade.SetShaderParameter("band_count", _bands.Count);
        if (_bands.Count > 0)
            _fade.SetShaderParameter("bands", _bandUniform);
    }

    private bool _settingsOpen;
    private ScrollContainer _settingsBox;
    private VBoxContainer _settings;
    private string _settingsKey;

    // tg's ChatPageSettings: the current page's place, name, mute and removal, and the message types it shows (the admin ones apart)
    private void SyncSettings()
    {
        // hidden at rest with the rest of the window, but not under a slider's drag that left it
        _settingsBox.Visible = _settingsOpen && (!_rest || _settingsBox.Visible && Input.IsMouseButtonPressed(MouseButton.Left));
        if (!_settingsBox.Visible)
            return;
        // as tall as its rows, or as the window has room for over a strip of the log; the rest scrolls
        float others = _column.GetCombinedMinimumSize().Y - _settingsBox.GetCombinedMinimumSize().Y;
        float room = _frame.Size.Y - 2 * ChatChrome.Inset - others - LogFontSize * 2;
        _settingsBox.CustomMinimumSize = new Vector2(0, Math.Max(0, Math.Min(room, _settings.GetCombinedMinimumSize().Y)));
        ChatPage page = _log.Current;
        string key = page.Id + ":" + _log.Pages.IndexOf(page) + ":" + page.HideUnreadCount + ":" + string.Join(",", page.AcceptedTypes.Where(t => t.Value).Select(t => t.Key));
        if (key == _settingsKey)
            return;
        _settingsKey = key;
        foreach (Node child in _settings.GetChildren())
            child.QueueFree();

        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 4);
        row.AddThemeConstantOverride("v_separation", 2);
        if (!page.IsMain)
            row.AddChild(SettingsButton("«", Tx.reorder_tab_to_the_left.Text, () => _log.MovePage(-1)));
        var name = new LineEdit { Text = Loc.T(page.Name), SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(100, 0) };
        name.AddThemeFontSizeOverride("font_size", LogFontSize);
        name.FocusExited += () => Rename(name.Text);
        name.TextSubmitted += Rename;
        row.AddChild(name);
        if (!page.IsMain)
            row.AddChild(SettingsButton("»", Tx.reorder_tab_to_the_right.Text, () => _log.MovePage(1)));
        var mute = new CheckBox { Text = Tx.mute.Text, ButtonPressed = page.HideUnreadCount, FocusMode = FocusModeEnum.None, TooltipText = Tx.disables_unread_counter.Text };
        Compact(mute);
        mute.Toggled += on => Changed(() => _log.SetHideUnreadCount(on));
        row.AddChild(mute);
        if (!page.IsMain)
            row.AddChild(SettingsButton(Tx.remove.Text, null, () => _log.RemovePage()));
        row.AddChild(SettingsButton(Tx.save_chat_log.Text, Tx.export_current_tab_history_into_html_fil.Text, SaveChatLog));
        _settings.AddChild(row);

        var fade = new HFlowContainer();
        fade.AddThemeConstantOverride("h_separation", 6);
        fade.AddChild(TguiRender.Text(Tx.text_fades_after.Text, null, true, LogFontSize, null));
        var delay = new HSlider
        {
            MinValue = PlayOptions.MinChatFadeDelay, MaxValue = PlayOptions.MaxChatFadeDelay, Step = 5, Value = FadeDelay, FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(110, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = Tx.how_long_a_line_stays_on_screen.Text,
        };
        StyleBoxFlat track = TguiRender.Flat(new Color(1, 1, 1, 0.3f), 2); // the theme's is lost on the see-through backing
        track.ContentMarginTop = track.ContentMarginBottom = 2;
        delay.AddThemeStyleboxOverride("slider", track);
        Label seconds = TguiRender.Text(FadeDelay + " s", null, false, LogFontSize, null);
        delay.ValueChanged += value =>
        {
            FadeDelay = (int)value;
            seconds.Text = FadeDelay + " s";
            FadeDelayChanged?.Invoke(FadeDelay);
        };
        fade.AddChild(delay);
        fade.AddChild(seconds);
        _settings.AddChild(fade);

        void Types(string heading, bool admin)
        {
            _settings.AddChild(TguiRender.Text(heading, null, true, LogFontSize, null));
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 2);
            flow.AddThemeConstantOverride("v_separation", 0);
            foreach (ChatMessageType type in ChatLog.MessageTypes.Where(t => !t.Important && t.Admin == admin))
            {
                var box = new CheckBox { Text = type.Name, ButtonPressed = page.AcceptedTypes.GetValueOrDefault(type.Type), FocusMode = FocusModeEnum.None, TooltipText = type.Description };
                Compact(box);
                string picked = type.Type;
                box.Toggled += _ => Changed(() => _log.ToggleAcceptedType(picked));
                flow.AddChild(box);
            }
            _settings.AddChild(flow);
        }
        Types(Tx.messages_to_display.Text, admin: false);
        Types(Tx.admin_stuff.Text, admin: true);
        MenuStyle.ApplyText(_settings);
    }

    // the settings' check boxes at the tabs' text size, without the theme's padding
    private static void Compact(CheckBox box)
    {
        box.AddThemeFontSizeOverride("font_size", LogFontSize);
        box.AddThemeConstantOverride("h_separation", 2);
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
            box.AddThemeStyleboxOverride(state, new StyleBoxEmpty { ContentMarginLeft = 1, ContentMarginRight = 4 });
    }

    private void Rename(string name)
    {
        if (name != Loc.T(_log.Current.Name)) // the field shows a name the game gave as its tab does
            Changed(() => _log.RenamePage(name));
    }

    // a settings change: the tabs and the panel are drawn again from the log
    private void Changed(Action change)
    {
        change();
        _tabsKey = _settingsKey = null;
        FollowTab();
    }

    private Button SettingsButton(string text, string tooltip, Action pressed)
    {
        Button button = MakeButton(text, false);
        button.TooltipText = tooltip;
        button.Pressed += () => Changed(pressed);
        return button;
    }

    // The log's new and re-counted lines (tg's processBatch), or all of it after a page change, a prune or a clear.
    private void SyncLog()
    {
        int from = _log.TakeChanges();
        if (_generation != _log.Generation)
        {
            _generation = _log.Generation;
            from = 0;
        }
        IReadOnlyList<ChatEntry> visible = _log.Visible;
        from = Math.Min(from, _paragraphs.Count);
        if (from >= visible.Count && from >= _paragraphs.Count)
            return;
        if (from == 0)
        {
            _text.Clear();
            _drawnParagraphs = 0;
        }
        else if (from < _paragraphs.Count)
        {
            // a re-counted line (tg's badge): it and the lines after it are drawn again
            for (int p = _text.GetParagraphCount() - 1; p >= _paragraphs[from]; p--)
                _text.RemoveParagraph(p);
            _drawnParagraphs = _paragraphs[from];
        }
        _paragraphs.RemoveRange(from, _paragraphs.Count - from);
        for (int i = from; i < visible.Count; i++)
            DrawEntry(visible[i]);
    }

    private void DrawEntry(ChatEntry entry)
    {
        if (_drawnParagraphs > 0)
            _text.Newline();
        _paragraphs.Add(_drawnParagraphs);
        AppendEntry(_text, entry);
        _drawnParagraphs = _text.GetParagraphCount(); // a boxed line's table counts as the paragraphs the label made of it
    }

    /// <summary>One line of the log into <paramref name="label"/> (the window's log, or the chat lines over the view while the say bar is open, chat.md
    /// 7.2): its text in its styles and links, then tg's badge when it was repeated; chat.md 7.3: its highlights over its styles, and a highlighted
    /// whole line in tg's ChatMessage--highlighted (a bar of the colour at its left on a faint background of it).</summary>
    internal static void AppendEntry(RichTextLabel label, ChatEntry entry)
    {
        string text = entry.Plain;
        IReadOnlyList<ChatSpan> spans = entry.Highlight != null ? ChatHighlighter.Apply(entry.Spans, text.Length, entry.Highlight) : entry.Spans;
        uint whole = entry.Highlight?.Whole ?? 0;
        if (whole != 0)
        {
            label.PushTable(2);
            label.SetTableColumnExpand(0, false);
            label.SetTableColumnExpand(1, true, 1, false);
            label.PushCell();
            label.SetCellRowBackgroundColor(ToColor(whole | 0xFF), ToColor(whole | 0xFF));
            label.SetCellPadding(new Rect2(1, 0, 1, 0));
            label.Pop();
            label.PushCell();
            label.SetCellRowBackgroundColor(ToColor(ChatHighlighter.WholeBack(whole)), ToColor(ChatHighlighter.WholeBack(whole)));
            label.SetCellPadding(new Rect2(LogFontSize * 0.5f, 0, 0, 0));
        }
        AppendBody(label, entry, text, spans);
        if (whole != 0)
        {
            label.Pop();
            label.Pop();
        }
    }

    // A line's text: its alignment, rules and tables as tgui's chat draws them (while its text is still the one they were read from).
    private static void Body(RichTextLabel label, ChatEntry entry, string text, IReadOnlyList<ChatSpan> spans)
    {
        if (entry.Blocks != null && text == entry.Plain)
            ChatText.AppendBlocks(label, text, spans ?? Array.Empty<ChatSpan>(), entry.Links ?? Array.Empty<ChatLink>(), entry.Blocks, LogFontSize, ChatText.ToColor(ChatStyles.Base.Rgba) with { A = 0.5f });
        else
            ChatText.Append(label, text, spans, entry.Links, LogFontSize);
    }

    private static void AppendBody(RichTextLabel label, ChatEntry entry, string text, IReadOnlyList<ChatSpan> spans)
    {
        if (entry.Box is ChatBox box)
        {
            // D184: a boxed message, a framed block of the log's width in its box's colours: a cell in the border's colour whose padding
            // is the border (thin with a thick left edge; an announcement's thick all round), around a cell in the box's colour
            const float Thin = 1, Thick = 3;
            float left = Thick, edge = box.Alert ? Thick : Thin;
            label.PushTable(1);
            label.SetTableColumnExpand(0, true, 1, false); // not shrunk to the text: tg's box is the log's width
            label.PushCell();
            label.SetCellRowBackgroundColor(ToColor(box.Border), ToColor(box.Border));
            label.SetCellPadding(new Rect2(left, edge, edge, edge));
            label.PushTable(1);
            label.SetTableColumnExpand(0, true, 1, false);
            label.PushCell();
            label.SetCellRowBackgroundColor(ToColor(box.Bg), ToColor(box.Bg));
            label.SetCellPadding(new Rect2(LogFontSize * 0.75f, LogFontSize * 0.5f, LogFontSize * 0.75f, LogFontSize * 0.5f));
            Body(label, entry, text, spans);
            label.Pop();
            label.Pop();
            label.Pop();
            label.Pop();
        }
        else
            Body(label, entry, text, spans);
        if (entry.Times > 1)
        {
            // tg's Chat__badge: "x" and the count, white on red
            label.AddText(" ");
            label.PushBgcolor(ToColor(ChatStyles.Hsl(348, 83, 47)));
            label.PushColor(Colors.White);
            label.PushFontSize((int)MathF.Round(LogFontSize * 0.7f));
            label.AddText(" x" + entry.Times + " ");
            label.Pop();
            label.Pop();
            label.Pop();
        }
    }

    // tg's SCROLL_TRACKING_TOLERANCE: within 24 px of the end counts as at the end.
    private bool IsAtBottom()
    {
        VScrollBar bar = _text.GetVScrollBar();
        return bar.MaxValue - bar.Page - bar.Value < 24;
    }

    private void ScrollToBottom()
    {
        VScrollBar bar = _text.GetVScrollBar();
        bar.Value = bar.MaxValue;
        _text.ScrollFollowing = true;
    }

    private void OnChannelMenuClosed()
    {
        if (!_edit.HasFocus())
        {
            _rows.Leave();
            ApplyRows();
        }
    }

    // The Radio list under its button: Common, then the headset's departments by tg's say window labels (SayModel.RadioPrefixes).
    private void OpenRadioMenu(Control under)
    {
        _radioMenu.Clear();
        _radioMenu.AddItem(Tx.common.Text, 0);
        _radioMenuPrefixes = _input.RadioPrefixes;
        for (int i = 0; i < _radioMenuPrefixes.Count; i++)
        {
            string prefix = _radioMenuPrefixes[i];
            if (SayModel.RadioPrefixes.TryGetValue(prefix, out string label))
                _radioMenu.AddItem(label + " (" + prefix.Trim() + ")", i + 1);
        }
        Rect2 rect = under.GetGlobalRect();
        _radioMenu.Popup(new Rect2I((int)rect.Position.X, (int)rect.End.Y, 0, 0));
    }

    private void OnAction(string channel)
    {
        if (_input == null || !_input.Allowed(channel))
            return;
        if (channel == EmotesButton)
        {
            EmotesRequested?.Invoke();
            return;
        }
        if (channel == MessageButton)
        {
            MessengerRequested?.Invoke();
            return;
        }
        _input?.SetChannel(channel);
        StartTyping();
        SyncInput();
    }

    // The channel list over the chip: each channel in its colour, the current one filled, the worn headset's departments under Radio.
    private void OpenPicker()
    {
        if (_input == null)
            return;
        foreach (Node old in _pickerList.GetChildren())
        {
            _pickerList.RemoveChild(old);
            old.QueueFree();
        }
        Font face = MenuStyle.UnscaledFontOf(FontRole.ChatTabs); // the list is a popup of its own, not scaled with the frame
        int font = (int)MathF.Round(LogFontSize * _scale);
        foreach (ChannelChoice choice in _input.Choices())
            _pickerList.AddChild(PickerButton(choice, face, font));
        Rect2 chip = _channel.Visible ? _channel.GetGlobalRect() : _edit.GetGlobalRect();
        Vector2 size = _pickerList.GetCombinedMinimumSize() + Vector2.One * 6;
        int width = (int)MathF.Max(size.X, ChatChrome.ChipWidth * _scale), top = (int)(chip.Position.Y - size.Y);
        _picker.Popup(new Rect2I((int)chip.Position.X, top >= 0 ? top : (int)chip.End.Y, width, (int)size.Y));
    }

    private Button PickerButton(ChannelChoice choice, Font face, int font)
    {
        (float r, float g, float b) = SayColours.Of(choice.Theme);
        var edge = new Color(r, g, b);
        (r, g, b) = SayColours.Of(choice.Theme, -20f);
        var fill = new Color(r, g, b);
        string indent = choice.Prefix != null ? "   " : "";
        var button = new Button
        {
            Text = indent + choice.Label + (choice.Key.Length > 0 ? "   " + choice.Key : ""),
            Alignment = HorizontalAlignment.Left,
            FocusMode = FocusModeEnum.None,
            Disabled = !choice.Enabled, // M10x slice A: in the lobby only OOC and Pray reach anyone
            CustomMinimumSize = new Vector2(0, 20 * _scale),
        };
        StyleBoxFlat normal = TguiRender.Flat(choice.Selected ? fill : new Color(0, 0, 0, 0), 2);
        normal.SetBorderWidthAll(choice.Selected ? 1 : 0);
        normal.BorderColor = edge;
        normal.ContentMarginLeft = normal.ContentMarginRight = 6;
        StyleBoxFlat hover = (StyleBoxFlat)normal.Duplicate();
        hover.BgColor = fill.Lightened(0.1f);
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("disabled", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", hover);
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        button.AddThemeFontOverride("font", face);
        MenuStyle.SetFontPixels(button, font, face);
        foreach (string name in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            button.AddThemeColorOverride(name, choice.Selected ? Colors.White : edge);
        button.AddThemeColorOverride("font_disabled_color", edge with { A = 0.4f });
        button.Pressed += () =>
        {
            _picker.Hide();
            FocusChannel(choice);
        };
        return button;
    }

    // The input model's state into the controls.
    private void SyncInput()
    {
        if (_input == null)
            return;
        foreach ((string channel, Button button) in _actionButtons)
            button.Disabled = !_input.Allowed(channel); // M10x slice A: in the lobby only OOC and Pray reach anyone
        foreach ((ChatChrome.HeaderOption option, Button button) in _headerButtons)
            button.Disabled = !ChatChrome.HeaderEnabled(option, _input);
        if (_edit.Text != _input.Value)
        {
            _syncing = true;
            _edit.Text = _input.Value;
            _edit.SetCaretLine(_edit.GetLineCount() - 1);
            _edit.SetCaretColumn(_edit.GetLine(_edit.GetLineCount() - 1).Length);
            _syncing = false;
        }
        _destination.Visible = !_channelButton && _input.Value.Length > 0;
        string chip = _input.ButtonContent + "|" + _input.Theme + "|" + _input.Destination;
        if (chip != _chipKey)
        {
            // the chip names the channel the line goes to, in its colour: a pick by key shows here as a pick by click does
            _chipKey = chip;
            _destination.Text = _input.Destination;
            _cycleButton.Text = _input.ButtonContent;
            _channel.Text = _input.ButtonContent + " ▾";
            (float r, float g, float b) = SayColours.Of(_input.Theme, -20f);
            var fill = new Color(r, g, b);
            (r, g, b) = SayColours.Of(_input.Theme);
            _chipBg.BgColor = fill;
            _chipHover.BgColor = fill.Lightened(0.12f);
            _chipBg.BorderColor = _chipHover.BorderColor = new Color(r, g, b);
            _destination.AddThemeColorOverride("font_color", _chipBg.BorderColor);
            foreach (string name in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            {
                _cycleButton.AddThemeColorOverride(name, _chipBg.BorderColor);
                _channel.AddThemeColorOverride(name, Colors.White);
            }
            if (!_channelButton)
            {
                _field.BorderColor = _fieldFocus.BorderColor = _chipBg.BorderColor;
                _field.SetBorderWidthAll(2);
                _fieldFocus.SetBorderWidthAll(2);
            }
            SyncPlaceholder();
        }
    }

    private void OnTextChanged()
    {
        if (_syncing || _input == null)
            return;
        // Enter sends: a pasted line break is a space, as in tg's say window
        _input.Input(_edit.Text.Replace("\r", "").Replace('\n', ' '), Now());
        SyncInput();
    }

    // tg's say window keys in the input, before the text field's own handling.
    private bool Key(InputEventKey key)
    {
        if (_input == null)
            return false;
        if (key.CtrlPressed && key.Keycode != Godot.Key.C &&
            _bindings.MatchPress(key.PhysicalKeycode.ToString(), key.ShiftPressed, true, key.AltPressed) is (PlayAction.CycleChannel, _, true))
        {
            CycleChannel(); // the cycle key is a chord with Ctrl: it is no text
            return true;
        }
        switch (key.Keycode)
        {
            case Godot.Key.Up:
            case Godot.Key.Down:
                _input.Arrow(key.Keycode == Godot.Key.Up);
                SyncInput();
                return true;
            case Godot.Key.Delete:
            case Godot.Key.Backspace:
                _input.BackspaceDelete();
                return false;
            case Godot.Key.Enter:
            case Godot.Key.KpEnter:
                // sent: in the lobby the input keeps the keys for the next message (Tab, Esc or a click outside goes back to the game, D292);
                // in the round it goes back to the game and the rows hide (ui-overhaul.md section 13)
                Send();
                return true;
            case Godot.Key.Tab: // Shift+Tab (D292, DV224): the game takes a plain Tab first (back to the game) unless cursor mode is bound elsewhere
                CycleChannel();
                return true;
            case Godot.Key.Escape:
                _edit.ReleaseFocus();
                return true;
            case Godot.Key.C when key.IsCommandOrControlPressed() && !_edit.HasSelection():
                return CopyLogSelection(); // nothing selected in the input: the log's selection
        }
        return false;
    }

    private HudRect _grabbed; // the window's place and size at scale 1 when the title bar or an edge was pressed

    private HudRect Geometry => new(_frame.Position.X, _frame.Position.Y, Size1.X, Size1.Y);

    // A press on the title bar or an edge notes the window's place and size; its release saves them as the player's only when a move or a resize
    // changed them (a plain click keeps the default place, which follows the screen and the UI scale).
    private void PressedOrReleased(bool pressed)
    {
        if (pressed)
            _grabbed = Geometry;
        else if (ChatPlace.GeometryChanged(_grabbed, Geometry))
            GeometryChanged?.Invoke(_frame.Position / GetViewportRect().Size, Size1);
    }

    private void OnHeaderInput(InputEvent e)
    {
        if (Docked != null) // slice 4A: docked, it keeps the Tab inventory's column
        {
            _moving = false;
            return;
        }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } press:
                _moving = press.Pressed;
                PressedOrReleased(press.Pressed);
                break;
            case InputEventMouseMotion motion when _moving:
                _position = (_frame.Position + motion.Relative * _scale) / GetViewportRect().Size;
                Place();
                break;
        }
    }

    // Any edge or corner resizes the window (the owner, 2026-10-20: the game's windows can be resized).
    private void OnFrameInput(InputEvent e)
    {
        if (Docked != null) // slice 4A: docked, it keeps the Tab inventory's column
        {
            _resizing = 0;
            _frame.MouseDefaultCursorShape = CursorShape.Arrow;
            return;
        }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } press:
                _resizing = press.Pressed ? EdgesAt(press.Position) : 0;
                PressedOrReleased(press.Pressed);
                break;
            case InputEventMouseMotion motion when _resizing != 0:
                Vector2 d = motion.Relative;
                Vector2 at = _frame.Position;
                Vector2 size = Size1;
                if ((_resizing & 2) != 0) size.X += d.X;
                if ((_resizing & 8) != 0) size.Y += d.Y;
                if ((_resizing & 1) != 0)
                {
                    float w = Math.Max(MinSize.X, size.X - d.X);
                    at.X += (size.X - w) * _scale;
                    size.X = w;
                }
                if ((_resizing & 4) != 0)
                {
                    float h = Math.Max(MinSize.Y, size.Y - d.Y);
                    at.Y += (size.Y - h) * _scale;
                    size.Y = h;
                }
                _size = new Vector2(Math.Max(MinSize.X, size.X), Math.Max(MinSize.Y, size.Y));
                _position = at / GetViewportRect().Size;
                Place();
                break;
            case InputEventMouseMotion hover:
                _frame.MouseDefaultCursorShape = EdgesAt(hover.Position) switch
                {
                    1 or 2 => CursorShape.Hsize,
                    4 or 8 => CursorShape.Vsize,
                    5 or 10 => CursorShape.Fdiagsize,
                    6 or 9 => CursorShape.Bdiagsize,
                    _ => CursorShape.Arrow,
                };
                break;
        }
    }

    private int EdgesAt(Vector2 local)
    {
        int edges = 0;
        if (local.X < Edge) edges |= 1;
        else if (local.X > Size1.X - Edge) edges |= 2;
        if (local.Y < Edge) edges |= 4;
        else if (local.Y > Size1.Y - Edge) edges |= 8;
        return edges;
    }

    private static float s_buttonOpacity = 1f; // what the buttons' backgrounds are faded to (Opacity), for the ones built later too
    private static readonly StringName BaseAlpha = "chat_base_alpha"; // a button background's own alpha, so a fade to 0 can be undone
    private static readonly StringName KeepSolid = "chat_keep_solid"; // the channel chip: it is drawn whole, whatever the chat opacity

    // the buttons' backgrounds at their own alpha times s_buttonOpacity
    private static void FadeButtons(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Button button && !button.HasMeta(KeepSolid))
            {
                foreach (string state in new[] { "normal", "hover", "pressed" })
                {
                    if (button.GetThemeStylebox(state) is StyleBoxFlat flat && button.HasThemeStyleboxOverride(state))
                        Fade(flat);
                }
            }
            FadeButtons(child);
        }
    }

    // a background never faded yet is at its own alpha (MakeButton notes it for the ones it fades as it builds them)
    private static void Fade(StyleBoxFlat flat)
    {
        if (!flat.HasMeta(BaseAlpha))
            flat.SetMeta(BaseAlpha, flat.BgColor.A);
        flat.BgColor = flat.BgColor with { A = (float)flat.GetMeta(BaseAlpha) * s_buttonOpacity };
    }

    // tgui's Button: blue, green when selected; a tab is transparent until selected.
    private static Button MakeButton(string text, bool selected, bool transparent = false)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        Color bg = transparent && !selected ? new Color(0, 0, 0, 0) : transparent ? new Color(1, 1, 1, 0.12f) : TguiTheme.ButtonColor(null, selected);
        StyleBoxFlat normal = TguiRender.Flat(bg, 2);
        normal.ContentMarginLeft = normal.ContentMarginRight = 6;
        normal.ContentMarginTop = normal.ContentMarginBottom = 1;
        StyleBoxFlat hover = (StyleBoxFlat)normal.Duplicate();
        hover.BgColor = transparent ? new Color(1, 1, 1, 0.18f) : bg.Lightened(0.15f);
        StyleBoxFlat pressed = (StyleBoxFlat)normal.Duplicate();
        pressed.BgColor = transparent ? new Color(1, 1, 1, 0.12f) : bg.Darkened(0.1f);
        foreach (StyleBoxFlat style in new[] { normal, hover, pressed })
            Fade(style);
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", pressed);
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        Color colour = transparent && !selected ? TguiTheme.TransparentText : TguiTheme.Text;
        button.AddThemeColorOverride("font_color", colour);
        button.AddThemeColorOverride("font_hover_color", TguiTheme.Text);
        button.AddThemeColorOverride("font_pressed_color", colour);
        MenuStyle.SetFontPixels(button, LogFontSize, MenuStyle.FontOf(FontRole.ChatTabs));
        button.CustomMinimumSize = new Vector2(0, 20);
        return button;
    }

    private static Color ToColor(uint rgba) => ChatText.ToColor(rgba);

    /// <summary>The input: tg's say keys go to the window before the field types them.</summary>
    private sealed partial class InputTextEdit : TextEdit
    {
        public ChatWindow Owner_;

        public override void _GuiInput(InputEvent @event)
        {
            if (@event is InputEventKey { Pressed: true } key && Owner_.Key(key))
                AcceptEvent();
        }
    }
}
