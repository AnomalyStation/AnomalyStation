using Godot;
using Anomaly.Client.Hud.Maptext;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Maptext;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Hud_EscMenu;

namespace Anomaly.Client.Hud;

/// <summary>
/// D282: the menu Esc opens and closes in game (not in the lobby, D283): tg's escape menu (<c>modules/escape_menu/escape_menu.dm</c>, the
/// tgui-escape-menu page) in the port's own look with tg's fonts (Pixellari, Grand9K Pixel) and sounds (<c>sound/misc/escape_menu</c>,
/// audio.ts). Its data is the server's escape menu window (<see cref="Limits.EscapeMenuUiWindow"/>: tg's "init" and "state"); its
/// buttons send that page's actions. It dims the screen and holds the pointer while open; the game behind it gets no keys or clicks.
/// Settings is the client's own window (D282); Quit asks first, as tg's Quit page does, and quits the client. Bug Report (D282,
/// DV206, protocol 53) is the port's own: a title, what happened and the steps, with the frame captured when the menu opened or an
/// image from disk, sent as WebP; the server keeps one report per key every 2 minutes.
/// </summary>
public partial class EscMenu : Control
{
    /// <summary>An action of tg's page (<c>sendAction</c>) to the server's escape menu window.</summary>
    public Action<string, UiValue> Act;
    public Action Settings;
    /// <summary>The guidebook window (docs/ai/specs/guidebook.md): the port's own row, after Settings; tg's escape menu has none.</summary>
    public Action Guidebook;
    public Action Quit;
    /// <summary>What the Quit row and its page say in place of "Quit" (the map editor's Play: the row goes back to the editor); null: "Quit".</summary>
    public string QuitText;
    /// <summary>DV364: tg's Vote verb (the OOC verb tab the port has no panel for): opens the vote window.</summary>
    public Action Vote;
    /// <summary>The windows' scale (the Settings' windows scale and the screen's height), read while open so a change shows at once.</summary>
    public Func<float> WindowScale;
    /// <summary>Sends a bug report (<c>PlaySession.BugReport</c>); false when nothing was sent.</summary>
    public Func<BugReportMessage, bool> SendBugReport;
    /// <summary>The client's lines of a bug report: its version, the machine, the preset, the window and the view.</summary>
    public Func<string> ClientInfo;

    private Func<string, bool, AudioStream> _streams;
    private AudioStreamPlayer _oneShot;
    private Font _titleFont;
    private Font _textFont;
    private HudSizes _sizes;
    private int _menuText;
    private float _raster = 1f;
    private HBoxContainer _corner;
    private (float Scale, int MenuText, int Fonts) _cornerFor;
    private PanelContainer _panel;
    private Label _station;
    private VBoxContainer _page;
    private Label _details;
    private UiValue _data = UiValue.ObjectOf();
    private string _pageName = "home";
    private VBoxContainer _bugForm;
    private LineEdit _bugTitle;
    private TextEdit _bugWhat;
    private TextEdit _bugSteps;
    private CheckBox _bugAttach;
    private TextureRect _bugThumb;
    private Label _bugStatus;
    private Image _screenshot;
    private ulong _nextReportMsec;
    private bool _formOnly;
    private UiTheme _theme; // DV740: the interface theme read when the menu opened
    private MenuStyle.Look _look = MenuStyle.ColorsOf(UiTheme.Classic);

    public bool IsOpen => Visible;

    /// <param name="streams">tg's sound path to its stream (a looping copy when asked), or null.</param>
    /// <param name="sizes">The client's menu font preference, applied before the normal window fit.</param>
    public void Build(Func<string, bool, AudioStream> streams, HudSizes sizes)
    {
        Name = "EscMenu";
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop; // the clicks around the panel are the menu's, not the world's
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _streams = streams;
        _sizes = sizes;
        _titleFont = MenuStyle.FontOf(FontRole.EscHeadings);
        _textFont = MenuStyle.FontOf(FontRole.EscText);
        // audio.ts: the one-shots at 0.6 (DEVIATION(DV208): tg's esc_middle ambient loop is not played, the dim is darker than tg's)
        _oneShot = new AudioStreamPlayer { Bus = Audio.SoundPlayer.UiBus, VolumeDb = Mathf.LinearToDb(0.6f) };
        AddChild(_oneShot);

        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.85f), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        // not in a CenterContainer: a container resets its children's scale (_Process centres it)
        _panel = new PanelContainer { CustomMinimumSize = new Vector2(460, 0) };
        _panel.AddThemeStyleboxOverride("panel", PanelStyle.Dark(2f));
        AddChild(_panel);
        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(stack);
        stack.AddChild(Text(Tx.another_day_on.Text, _textFont, 17, new Color(0.7f, 0.7f, 0.7f)));
        _station = Text("", _titleFont, 48, Colors.White); // a Pixellari step (16 px) above the buttons' 32, which a snapped 38 is not
        _station.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        stack.AddChild(_station);
        _page = new VBoxContainer { CustomMinimumSize = new Vector2(0, 380) }; // the home page's height: the panel keeps its place between pages
        _page.AddThemeConstantOverride("separation", 4);
        stack.AddChild(_page);
        _details = Text("", _textFont, 15, new Color(0.65f, 0.65f, 0.65f));
        stack.AddChild(_details);
        BuildBugForm();
        RefreshMenuText();
        ShowPage("home");
    }

    internal void RefreshMenuText()
    {
        if (_menuText == _sizes.MenuText && Mathf.IsEqualApprox(_raster, MenuStyle.EscRasterScale))
            return;
        _menuText = _sizes.MenuText;
        _raster = MenuStyle.EscRasterScale;
        MenuStyle.ApplyText(_panel, _sizes);
        if (_bugForm.IsInsideTree())
            RefreshReportMenus();
    }

    private void RefreshReportMenus()
    {
        foreach (PopupMenu menu in new[] { _bugTitle.GetMenu(), _bugWhat.GetMenu(), _bugSteps.GetMenu() })
            menu.AddThemeFontSizeOverride("font_size", _sizes.MenuPixels(16));
    }

    /// <summary>The server's escape menu data changed (the window's merged state).</summary>
    public void Show(UiValue data)
    {
        _data = data ?? UiValue.ObjectOf();
        if (Visible && _pageName != "bug_report") // the form keeps its focus and caret
            ShowPage(_pageName);
    }

    public override void _Notification(int what)
    {
        // the bug form waits off the tree between visits (ShowPage keeps its draft): nothing else frees it with the menu
        if (what == NotificationPredelete && _bugForm != null && _bugForm.GetParent() == null)
            _bugForm.Free();
    }

    private (float Want, Vector2 Screen, string Page) _fitFor;
    private float _fitCap = float.MaxValue;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _panel.Size = _panel.GetCombinedMinimumSize(); // hug the page (a page that was taller leaves its size behind)
        // the windows scale, but never past the screen (a long station name, the bug report form). A fit once needed stays until the page, the
        // screen or the scale changes: the pixel fonts snap to the scale, so the menu is taller at a larger one and would flip between the two
        float want = WindowScale?.Invoke() ?? 1f;
        if (want != _fitFor.Want || Size != _fitFor.Screen || _pageName != _fitFor.Page)
            (_fitFor, _fitCap) = ((want, Size, _pageName), float.MaxValue);
        _fitCap = Mathf.Min(_fitCap, Mathf.Min(Size.X / Mathf.Max(_panel.Size.X, 1f), Size.Y / Mathf.Max(_panel.Size.Y, 1f)) * 0.96f);
        _panel.Scale = Vector2.One * PixelFontGrid.Snap(Mathf.Min(want, _fitCap), _fitCap);
        if (MenuStyle.SetRasterScale(_panel.Scale.X, escMenu: true))
            Callable.From(RefreshMenuText).CallDeferred(); // the pixel text re-snaps to the new scale
        _panel.TextureFilter = MenuStyle.FilterFor(FontRole.EscHeadings, FontRole.EscText);
        _panel.Position = ((Size - _panel.Size * _panel.Scale) / 2f).Floor();
    }

    /// <summary>Opens the menu; with <paramref name="bugReportOnly"/> only its bug report form (the lobby's corner button, D283), which closes the menu when done.</summary>
    public void Open(bool bugReportOnly = false)
    {
        // DV740: the panel, the buttons, the headings and the report's status line in the interface theme (Classic: the menu's own gold)
        _theme = InterfaceThemes.Current;
        _look = MenuStyle.ColorsOf(_theme);
        _panel.AddThemeStyleboxOverride("panel", PanelStyle.Dark(2f, _theme));
        _bugStatus.AddThemeColorOverride("font_color", _look.Accent);
        foreach (Node node in _bugForm.FindChildren("*", "Button", true, false))
        {
            if (node.GetType() == typeof(Button)) // Back and Send, not the attach check box
                ColorMenuButton((Button)node);
        }
        _screenshot = GetViewport().GetTexture().GetImage(); // the frame before the menu, for a bug report
        _formOnly = bugReportOnly;
        ShowPage(bugReportOnly ? "bug_report" : "home");
        Visible = true;
        Play(_oneShot, "sound/misc/escape_menu/esc_open.ogg", false);
        Act?.Invoke("opened", null);
    }

    /// <summary>The menu's "Create Admin Ticket" by key: the same act, only while the server says the player may (the entry is greyed out otherwise). Returns whether it was sent.</summary>
    public bool CreateTicket()
    {
        if (!(_data.Get("canAdminHelp")?.Truthy ?? false))
            return false;
        Act?.Invoke("create_ticket", null);
        return true;
    }

    /// <summary>The menu's "Character" entry by key: the same act, once the server's init has come (the entry is greyed out before). Returns whether it was sent.</summary>
    public bool OpenCharacter()
    {
        if (Field("stationName") == null)
            return false;
        Act?.Invoke("character", null);
        return true;
    }

    public void Close()
    {
        if (!Visible)
            return;
        Visible = false;
        Play(_oneShot, "sound/misc/escape_menu/esc_close.ogg", false);
        Act?.Invoke("closed", null);
    }

    private void Play(AudioStreamPlayer player, string path, bool loop)
    {
        AudioStream stream = _streams?.Invoke(path, loop);
        if (stream == null)
            return;
        player.Stream = stream;
        player.Play();
    }

    private string Field(string key) => _data.Get(key) is { Kind: UiValueKind.String or UiValueKind.Number } v ? Value(v) : null;

    private static string Value(UiValue v) => v.Kind == UiValueKind.Number ? v.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) : v.Text;

    private void ShowPage(string name)
    {
        _pageName = name;
        foreach (Node child in _page.GetChildren())
        {
            _page.RemoveChild(child);
            if (child != _bugForm) // a draft survives going back
                child.QueueFree();
        }
        bool server = Field("stationName") != null; // the server's init has come (tg: 3 s after the connection)
        _station.Text = Field("stationName") ?? "";
        _details.Text = server
            ? Loc.T(Tx.round_id_server_time_shift_time_map, Field("roundId") ?? Tx.unset.Text, Field("serverTime"), Field("shiftTime"), Field("mapName"), Field("timeDilation"))
            : "";
        switch (name)
        {
            case "players":
                PlayersPage();
                break;
            case "leave_body":
                _page.AddChild(MenuButton(Tx.back.Text, () => ShowPage("home")));
                // tg's leave-body page (tgui-escape-menu/pages/LeaveBodyPage.tsx): Suicide, then Ghost
                _page.AddChild(MenuButton(Tx.suicide.Text, () => ActAndClose("suicide")));
                _page.AddChild(MenuButton(Tx.ghost.Text, () => ActAndClose("ghost")));
                break;
            case "bug_report":
                _page.AddChild(_bugForm);
                RefreshReportMenus();
                _bugStatus.Text = "";
                ShowThumb();
                break;
            case "admin":
                // tg's AdminPage (M10x slice G6): See Admin Notices, Pray and See Notes are not ported (their acts are not translated)
                _page.AddChild(MenuButton(Tx.back.Text, () => ShowPage("home")));
                _page.AddChild(MenuButton(Tx.create_admin_ticket.Text, () => ActAndClose("create_ticket"), !(_data.Get("canAdminHelp")?.Truthy ?? false)));
                _page.AddChild(Blinking(MenuButton(Tx.view_latest_ticket.Text, () => Act?.Invoke("view_ticket", null))));
                break;
            case "quit":
                _page.AddChild(Text(QuitText == null ? Tx.quit_the_game.Text : QuitText + "?", _titleFont, 26, Colors.White));
                _page.AddChild(MenuButton(QuitText ?? Tx.quit.Text, () => Quit?.Invoke()));
                _page.AddChild(MenuButton(Tx.back.Text, () => ShowPage("home")));
                break;
            default:
                _page.AddChild(MenuButton(Tx.resume.Text, Close));
                _page.AddChild(MenuButton(Tx.character.Text, () => ActAndClose("character"), !server));
                _page.AddChild(MenuButton(Tx.settings.Text, () =>
                {
                    Close();
                    Settings?.Invoke();
                }));
                _page.AddChild(MenuButton(Tx.guidebook.Text, () =>
                {
                    Close();
                    Guidebook?.Invoke();
                }));
                _page.AddChild(MenuButton(Tx.players.Text, () => ShowPage("players"), !server));
                _page.AddChild(MenuButton(Tx.vote.Text, () =>
                {
                    Close();
                    Vote?.Invoke();
                }, !server));
                _page.AddChild(Blinking(MenuButton(Tx.admin_help.Text, () => ShowPage("admin"), !server)));
                _page.AddChild(MenuButton(Tx.bug_report.Text, () => ShowPage("bug_report")));
                _page.AddChild(MenuButton(Tx.leave_body.Text, () => ShowPage("leave_body"), !(_data.Get("canLeaveBody")?.Truthy ?? false)));
                _page.AddChild(MenuButton(QuitText ?? Tx.quit.Text, () => ShowPage("quit")));
                var resources = new HBoxContainer();
                foreach (UiValue resource in _data.Get("resources")?.Items ?? Array.Empty<UiValue>())
                {
                    string id = resource.Get("id")?.Text;
                    Button button = SmallButton(resource.Get("label")?.Text ?? id, () => Act?.Invoke("resource_" + id, null));
                    button.TooltipText = resource.Get("tooltip")?.Text ?? "";
                    resources.AddChild(button);
                }
                _page.AddChild(resources);
                break;
        }
        // Server refreshes rebuild the page. The report form is detached between visits.
        if (_sizes.MenuText != 100 || name == "bug_report")
            MenuStyle.ApplyText(_page, _sizes);
        _panel.ResetSize();
    }

    private void ActAndClose(string action)
    {
        Act?.Invoke(action, null);
        Close();
    }

    // tg's PlayersPage without the ignore toggle (the port's OOC ignores nobody, DV161)
    private void PlayersPage()
    {
        _page.AddChild(MenuButton(Tx.back.Text, () => ShowPage("home")));
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 320), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer();
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(list);
        _page.AddChild(scroll);
        IReadOnlyList<UiValue> admins = _data.Get("admins")?.Items ?? Array.Empty<UiValue>();
        list.AddChild(Text(admins.Count > 0 ? Tx.admins.Text : Tx.no_admins_online.Text, _titleFont, 25, _look.Accent));
        foreach (UiValue admin in admins)
            list.AddChild(PlayerLine(admin));
        list.AddChild(Text(Tx.players.Text, _titleFont, 25, _look.Accent));
        foreach (UiValue player in _data.Get("players")?.Items ?? Array.Empty<UiValue>())
            list.AddChild(PlayerLine(player));
    }

    private Label PlayerLine(UiValue player)
    {
        string text = player.Get("displayName")?.Text ?? "";
        if (player.Get("ping") is { Kind: UiValueKind.Number } ping)
            text += $" ({Value(ping)}ms)";
        if (player.Get("rank")?.Text is { Length: > 0 } rank)
            text += " - " + rank;
        return Text(text, _textFont, 17, player.Get("isSelf")?.Truthy == true ? new Color(0.6f, 0.85f, 1f) : Colors.White);
    }

    private void BuildBugForm()
    {
        _bugForm = new VBoxContainer { CustomMinimumSize = new Vector2(560, 0) };
        _bugForm.AddThemeConstantOverride("separation", 4);
        _bugForm.AddChild(MenuButton(Tx.back.Text, BackFromForm));
        _bugForm.AddChild(Text(Tx.title.Text, _textFont, 17, Colors.White));
        _bugTitle = new LineEdit { MaxLength = 100, PlaceholderText = Tx.a_short_summary.Text };
        _bugForm.AddChild(Field(_bugTitle));
        _bugForm.AddChild(Text(Tx.what_happened.Text, _textFont, 17, Colors.White));
        _bugWhat = new TextEdit { CustomMinimumSize = new Vector2(0, 100), WrapMode = TextEdit.LineWrappingMode.Boundary, PlaceholderText = Tx.what_you_saw_and_what_you_expected.Text };
        _bugForm.AddChild(Field(_bugWhat));
        _bugForm.AddChild(Text(Tx.steps_to_reproduce_optional.Text, _textFont, 17, Colors.White));
        _bugSteps = new TextEdit { CustomMinimumSize = new Vector2(0, 80), WrapMode = TextEdit.LineWrappingMode.Boundary, PlaceholderText = "1. ...\n2. ..." };
        _bugForm.AddChild(Field(_bugSteps));
        var image = new HBoxContainer();
        image.AddThemeConstantOverride("separation", 10);
        _bugAttach = new CheckBox { Text = Tx.attach_the_screenshot.Text, ButtonPressed = true, FocusMode = FocusModeEnum.None };
        _bugAttach.AddThemeFontOverride("font", _textFont);
        _bugAttach.AddThemeFontSizeOverride("font_size", 15);
        _bugAttach.Toggled += _ => ShowThumb();
        image.AddChild(_bugAttach);
        _bugThumb = new TextureRect { CustomMinimumSize = new Vector2(176, 99), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        image.AddChild(_bugThumb);
        _bugForm.AddChild(image);
        _bugStatus = Text("", _textFont, 15, new Color(1f, 0.85f, 0.4f));
        _bugStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _bugForm.AddChild(_bugStatus);
        _bugForm.AddChild(MenuButton(Tx.send.Text, SendReport));
    }

    /// <summary>D283: the lobby's Vote (DV364), Change Log, Bug Report and Exit buttons, for its bottom right corner (the lobby has no Esc menu).</summary>
    public Control LobbyCorner()
    {
        var corner = new HBoxContainer { GrowHorizontal = GrowDirection.Begin, GrowVertical = GrowDirection.Begin };
        foreach ((string text, Action pressed) in new (string, Action)[] { (Tx.vote.Text, () => Vote?.Invoke()), (Tx.change_log.Text, () => Act?.Invoke("resource_changelog", null)), (Tx.bug_report.Text, () => Open(true)), (Tx.exit.Text, () => Quit?.Invoke()) })
        {
            Button button = SmallButton(text, pressed);
            corner.AddChild(button);
        }
        _corner = corner;
        ScaleLobbyCorner(1f);
        return corner;
    }

    /// <summary>Sizes the lobby's corner buttons for the screen: laid out at the scale, not stretched by it, so their pixel font stays whole.</summary>
    internal void ScaleLobbyCorner(float scale)
    {
        if (_cornerFor == (scale, _sizes.MenuText, MenuStyle.FontsVersion))
            return;
        _cornerFor = (scale, _sizes.MenuText, MenuStyle.FontsVersion);
        Font font = MenuStyle.UnscaledFontOf(FontRole.EscText);
        foreach (Node child in _corner.GetChildren())
        {
            var button = (Button)child;
            button.AddThemeFontOverride("font", font);
            MenuStyle.SetFontPixels(button, Mathf.RoundToInt(_sizes.MenuPixels(19) * scale), font);
            button.CustomMinimumSize = new Vector2(0, Mathf.Round(34 * scale));
        }
        _corner.AddThemeConstantOverride("separation", Mathf.RoundToInt(8 * scale));
        _corner.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, Mathf.RoundToInt(16 * scale));
    }

    private void BackFromForm()
    {
        if (_formOnly)
            Close();
        else
            ShowPage("home");
    }

    private Control Field(Control input)
    {
        input.AddThemeFontOverride("font", _textFont);
        input.AddThemeFontSizeOverride("font_size", 16);
        return input;
    }

    private void ShowThumb()
    {
        Image image = _screenshot;
        _bugThumb.Texture = _bugAttach.ButtonPressed && image != null ? ImageTexture.CreateFromImage(image) : null;
    }

    private void SendReport()
    {
        string title = _bugTitle.Text.Trim(), what = _bugWhat.Text.Trim(), steps = _bugSteps.Text.Trim();
        if (title.Length == 0 || what.Length == 0)
        {
            _bugStatus.Text = Tx.write_a_title_and_what_happened.Text;
            return;
        }
        ulong now = Time.GetTicksMsec();
        if (now < _nextReportMsec)
        {
            _bugStatus.Text = Loc.T(Tx.you_can_send_another_report_in_seconds, (_nextReportMsec - now + 999) / 1000);
            return;
        }
        Image image = _bugAttach.ButtonPressed ? _screenshot : null;
        var report = new BugReportMessage(title, what, steps.Length == 0 ? null : steps, ClientInfo?.Invoke(), image == null ? null : WebP(image));
        if (SendBugReport?.Invoke(report) != true)
        {
            _bugStatus.Text = Tx.the_report_could_not_be_sent_a.Text;
            return;
        }
        _nextReportMsec = now + Limits.BugReportCooldownTicks * 50UL; // the server's limit, so a report in the wait is not typed for nothing
        _bugTitle.Text = _bugWhat.Text = _bugSteps.Text = "";
        BackFromForm();
    }

    // Lossy WebP at 80%, halved until it fits the protocol's cap.
    private static byte[] WebP(Image source)
    {
        var image = (Image)source.Duplicate();
        if (image.IsCompressed())
            image.Decompress();
        for (int i = 0; i < 4; i++)
        {
            byte[] bytes = image.SaveWebpToBuffer(true, 0.8f);
            if (bytes.Length > 0 && bytes.Length <= Limits.MaxBugReportImageBytes)
                return bytes;
            image.Resize(Math.Max(1, image.GetWidth() / 2), Math.Max(1, image.GetHeight() / 2));
        }
        return null;
    }

    private static Label Text(string text, Font font, int size, Color color)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", font);
        MenuStyle.SetFontPixels(label, size, font);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button MenuButton(string text, Action pressed, bool disabled = false)
    {
        var button = new Button { Text = text, Disabled = disabled, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 46), FocusMode = FocusModeEnum.None };
        button.AddThemeFontOverride("font", MenuStyle.FontOf(FontRole.EscHeadings));
        button.AddThemeFontSizeOverride("font_size", 32);
        ColorMenuButton(button);
        button.Pressed += pressed;
        return button;
    }

    private void ColorMenuButton(Button button)
    {
        MenuStyle.StyleButton(button, _theme);
        button.AddThemeColorOverride("font_color", _look.Text);
        button.AddThemeColorOverride("font_hover_color", _look.Accent);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
        button.AddThemeColorOverride("font_disabled_color", _look.Disabled);
    }

    // tg's escape-menu__menu-button--blinking while an admin's reply waits (hasTicketNotification): its text white to red and back in
    // 0.8 s (blink-red), with tg's tooltip
    private Button Blinking(Button button)
    {
        if (!(_data.Get("hasTicketNotification")?.Truthy ?? false))
            return button;
        button.TooltipText = Tx.an_admin_is_trying_to_talk_to.Text;
        Tween tween = button.CreateTween().SetLoops();
        tween.TweenMethod(Callable.From<Color>(c => button.AddThemeColorOverride("font_color", c)), Colors.White, Colors.Red, 0.4f);
        tween.TweenMethod(Callable.From<Color>(c => button.AddThemeColorOverride("font_color", c)), Colors.Red, Colors.White, 0.4f);
        return button;
    }

    private Button SmallButton(string text, Action pressed)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None };
        MenuStyle.StyleButton(button, _theme);
        button.AddThemeFontOverride("font", _textFont);
        button.AddThemeFontSizeOverride("font_size", 15);
        button.Pressed += pressed;
        return button;
    }
}
