using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_FirstSetupWindow;

namespace Anomaly.Client.Hud;

/// <summary>
/// D467: the first-run setup over the lobby: a dimmed screen that takes every click, and in its middle one page at a time (<see cref="FirstSetup"/>):
/// a title, what the setting does, the setting with a way to try it (made by <see cref="OptionsPanel.BuildFirstSetup"/>), then Skip, Back and
/// Next (or Enter), or Finish on the last page. It is hidden, never freed, once finished: Settings keeps its rows in step through the same refreshes.
/// </summary>
public partial class FirstSetupWindow : Control
{
    private const int Width = 680;
    private readonly FirstSetup _setup = new();
    private readonly Dictionary<FirstSetupPage, Control> _pages = new();
    private readonly Func<KeyBindings> _bindings;
    private readonly HudSizes _sizes;
    private readonly PanelContainer _panel;
    private readonly Label _title, _number, _text;
    private readonly Button _skip, _back, _next;

    /// <summary>Each frame while shown: the pages' download states.</summary>
    public Action Tick { get; set; }

    /// <summary>The last page's Finish.</summary>
    public Action Finished { get; set; }

    /// <summary>The window's scale for a screen height, as Settings' (<see cref="PlayOptions.WindowScaleFor"/>): larger on a screen above 1080p.</summary>
    public Func<float, float> ScaleFor { get; set; }

    /// <summary>A window over this one (Settings, the Esc menu): Enter is its, not Next.</summary>
    public Func<bool> Covered { get; set; }

    public FirstSetupWindow(Func<KeyBindings> bindings, HudSizes sizes)
    {
        (_bindings, _sizes) = (bindings, sizes);
        Name = "FirstSetup";
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop; // D467: blocking, the lobby under it takes nothing
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);
        _panel = new PanelContainer();
        center.AddChild(_panel);
        var margin = new MarginContainer();
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 16);
        _panel.AddChild(margin);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        margin.AddChild(column);
        var header = new HBoxContainer();
        _title = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _title.AddThemeFontSizeOverride("font_size", 22);
        _number = new Label();
        header.AddChild(_title);
        header.AddChild(_number);
        column.AddChild(header);
        _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_text);
        foreach (FirstSetupPage page in Enum.GetValues<FirstSetupPage>())
        {
            var content = new VBoxContainer { Visible = false };
            content.AddThemeConstantOverride("separation", 8);
            _pages[page] = content;
            column.AddChild(content);
        }
        column.AddChild(new HSeparator());
        var footer = new HBoxContainer();
        _skip = new Button { Text = Tx.skip_setup.Text, FocusMode = FocusModeEnum.None, TooltipText = Tx.straight_to_the_last_page.Text };
        _skip.Pressed += () => Go(_setup.Skip);
        _back = new Button { Text = Tx.back.Text, FocusMode = FocusModeEnum.None };
        _back.Pressed += () => Go(_setup.Back);
        _next = new Button { Text = Tx.next.Text, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(110, 0) };
        _next.Pressed += () =>
        {
            if (!_setup.Last)
            {
                Go(_setup.Next);
                return;
            }
            Visible = false;
            Finished?.Invoke();
        };
        footer.AddChild(_skip);
        footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        footer.AddChild(_back);
        footer.AddChild(_next);
        column.AddChild(footer);
        Restyle();
        ShowPage();
    }

    /// <summary>The content a page shows under its text.</summary>
    public VBoxContainer PageOf(FirstSetupPage page) => (VBoxContainer)_pages[page];

    private void Go(Action move)
    {
        move();
        ShowPage();
    }

    private void ShowPage()
    {
        FirstSetupPage page = _setup.Page;
        _title.Text = FirstSetup.TitleOf(page);
        _number.Text = $"{_setup.Number} / {FirstSetup.Count}";
        _text.Text = FirstSetup.TextOf(page, _bindings());
        foreach ((FirstSetupPage key, Control content) in _pages)
            content.Visible = key == page;
        _skip.Visible = !_setup.Last;
        _back.Disabled = !_setup.CanGoBack;
        _next.Text = _setup.Last ? Tx.finish.Text : Tx.next.Text;
    }

    // Enter presses Next (Finish on the last page)
    public override void _Input(InputEvent e)
    {
        if (!Visible || Covered?.Invoke() == true || e is not InputEventKey { Pressed: true, Echo: false } key || key.Keycode is not (Key.Enter or Key.KpEnter))
            return;
        GetViewport().SetInputAsHandled();
        _next.EmitSignal(BaseButton.SignalName.Pressed);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        _text.Text = FirstSetup.TextOf(_setup.Page, _bindings()); // the keys it names follow a preset picked on the Controls page
        if (ScaleFor != null && !OptionsPanel.SliderInUse(GetViewport()))
        {
            Vector2 screen = GetViewportRect().Size;
            float fit = Mathf.Min(screen.X / Mathf.Max(_panel.Size.X, 1f), screen.Y / Mathf.Max(_panel.Size.Y, 1f)) * 0.96f; // a tall page on a small screen
            _panel.Scale = Vector2.One * PixelFontGrid.Snap(Mathf.Min(ScaleFor(screen.Y), fit), fit);
            _panel.PivotOffset = _panel.Size / 2; // scaled about its middle, where the CenterContainer puts it
        }
        Tick?.Invoke();
    }

    // the Settings window's look in the current interface theme and menu text size
    internal void Restyle()
    {
        _panel.AddThemeStyleboxOverride("panel", PanelStyle.Dark(1f, InterfaceThemes.Current));
        Theme = (Theme)MenuStyle.ThemeFor(InterfaceThemes.Current, _sizes).Duplicate(false);
        _title.AddThemeColorOverride("font_color", MenuStyle.ColorsOf(InterfaceThemes.Current).Accent);
        _panel.CustomMinimumSize = new Vector2(_sizes.MenuPixels(Width), 0);
        _text.CustomMinimumSize = new Vector2(_sizes.MenuPixels(Width) - 32, 0);
        MenuStyle.ApplyText(_panel, _sizes);
        TextureFilter = MenuStyle.FilterFor(FontRole.SettingsHeadings, FontRole.SettingsButtons, FontRole.SettingsText); // Settings' text filter at a scale
    }

    public override void _EnterTree() => InterfaceThemes.Changed += Restyle;

    public override void _ExitTree() => InterfaceThemes.Changed -= Restyle;
}
