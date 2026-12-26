using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    private readonly Dictionary<string, Control> _settingsPages = new();
    private readonly Dictionary<string, Button> _pageButtons = new();
    private readonly List<BoxContainer> _adaptiveRows = new();
    private HBoxContainer _settingsBody;
    private Control _settingsPane;
    private VBoxContainer _settingsColumn, _previewColumn;
    private TabContainer _settingsTabs;
    private WheelScrollContainer _categoryStrip;
    private CheckButton _widePreview;
    private Control _divider;
    private float? _grabOffset;
    private float _pageShare = 0.5f;
    private bool _hideWidePreview;
    private Button _showPreview, _backToSettings;
    private HBoxContainer _hudFooter;
    private string _settingsPage = "HUD";
    private bool _previewOnly;
    private float _settingsScale = 1;

    // Keep WindowChrome's drag and grip persistence. Settings needs the entire frame on screen,
    // including the close button and grip. Scale follows the screen's height as the Esc menu's and tgui's windows do (2x at 2160 lines).
    private void PlaceSettings()
    {
        if (!IsInsideTree())
            return;
        Vector2 screen = GetViewportRect().Size;
        if (screen.X <= 0 || screen.Y <= 0)
            return;
        _settingsScale = _options.WindowScaleFor(screen.Y);
        Vector2 minimum = GetCombinedMinimumSize();
        var frame = SettingsLayout.Window(_options, screen.X, screen.Y, _settingsScale,
            Math.Max(SettingsLayout.MinimumWidth, minimum.X), Math.Max(SettingsLayout.MinimumHeight, minimum.Y));
        float scale = PixelFontGrid.Snap(frame.Scale, frame.Scale); // (the frame fits the screen at its own)
        Scale = Vector2.One * scale;
        if (MenuStyle.SetRasterScale(scale))
            Callable.From(RefreshMenuText).CallDeferred(); // the pixel text re-snaps to the new scale
        TextureFilter = MenuStyle.FilterFor(FontRole.SettingsHeadings, FontRole.SettingsButtons, FontRole.SettingsText);
        Size = new Vector2(frame.Width, frame.Height);
        Position = new Vector2(frame.X, frame.Y);
        FitSettings();
    }

    private TabContainer SettingsNavigation(VBoxContainer column, PlayOptions options)
    {
        _categoryStrip = new WheelScrollContainer
        {
            FollowFocus = true, VerticalScrollMode = ScrollContainer.ScrollMode.MaximizeFirst,
            CustomMinimumSize = new Vector2(0, SettingsLayout.TabHeight),
            CustomMaximumSize = new Vector2(-1, SettingsLayout.NavigationLimit(SettingsLayout.MinimumHeight)),
        };
        column.AddChild(_categoryStrip);
        Resized += () => _categoryStrip.CustomMaximumSize = new Vector2(-1, SettingsLayout.NavigationLimit((int)Size.Y));
        _settingsBody = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _settingsBody.AddThemeConstantOverride("separation", 0);
        column.AddChild(_settingsBody);
        // Insets live inside the allocated pane so they never become a minimum width for the grip.
        _settingsPane = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        _settingsBody.AddChild(_settingsPane);
        _settingsColumn = new VBoxContainer();
        _settingsPane.AddChild(_settingsColumn);
        _settingsColumn.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _settingsPane.Resized += () =>
        {
            var insets = SettingsLayout.PageInsets((int)_settingsPane.Size.X);
            _settingsColumn.OffsetLeft = insets.Left;
            _settingsColumn.OffsetRight = -insets.Right;
        };

        _showPreview = new Button { Text = I18n.T("Live preview →") };
        _showPreview.Pressed += () => SetPreviewOnly(true);
        _settingsColumn.AddChild(_showPreview);
        _settingsTabs = new TabContainer { TabsVisible = false, SizeFlagsVertical = SizeFlags.ExpandFill };
        _settingsColumn.AddChild(_settingsTabs);

        _hudFooter = new HBoxContainer();
        var reset = new Button
        {
            Text = I18n.T("Reset HUD"), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TooltipText = I18n.T("Restore layout, theme, action and inventory rows, shortcuts, key labels and chat visibility for both layouts. Keep map and version visibility, menus, hints, opacity and sizes."),
        };
        reset.Pressed += () => Apply(() => SettingsLayout.ResetHud(options));
        _hudFooter.AddChild(reset);
        var sizes = new Button { Text = I18n.T("Adjust sizes →"), SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        sizes.Pressed += () => ShowSettingsPage("Sizes");
        _hudFooter.AddChild(sizes);
        _settingsColumn.AddChild(_hudFooter);
        return _settingsTabs;
    }

    private void BuildCategoryTabs()
    {
        var nav = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        nav.AddThemeConstantOverride("h_separation", SettingsLayout.TabGap);
        nav.AddThemeConstantOverride("v_separation", SettingsLayout.TabGap);
        _categoryStrip.AddChild(nav);
        // Use the registered pages in guidebook order, even when a translated title is longer.
        foreach (string title in _settingsPages.Keys.OrderBy(name => _settingsTabs.GetTabIdxFromControl(_settingsPages[name])))
        {
            var button = new Button
            {
                Text = I18n.T(title), ToggleMode = true, CustomMinimumSize = new Vector2(0, SettingsLayout.TabHeight),
                MouseDefaultCursorShape = CursorShape.PointingHand,
            };
            button.AddThemeFontOverride("font", MenuStyle.TitleFont); // a tab: the headings' face, not the buttons' Pixellari
            button.AddThemeFontSizeOverride("font_size", 17);
            button.Pressed += () => ShowSettingsPage(title);
            nav.AddChild(button);
            _pageButtons.Add(title, button);
        }
        _widePreview = new CheckButton { Text = I18n.T("Live preview") };
        _widePreview.Toggled += shown =>
        {
            CancelKeyCapture();
            _hideWidePreview = !shown;
            FitSettings();
        };
        nav.AddChild(_widePreview);
    }

    private void AttachSettingsPreview(PlayOptions options)
    {
        BuildCategoryTabs();
        AddDivider();
        _previewColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _settingsBody.AddChild(_previewColumn);
        _backToSettings = new Button { Text = I18n.T("← Back to settings") };
        _backToSettings.Pressed += () => SetPreviewOnly(false);
        _previewColumn.AddChild(_backToSettings);
        // The preview fits its monitor to this space and scrolls its own samples separately.
        Control preview = BuildSettingsPreview(options);
        preview.SizeFlagsHorizontal = preview.SizeFlagsVertical = SizeFlags.ExpandFill;
        _previewColumn.AddChild(preview);

        _settingsBody.Resized += FitSettings;
        _settingsTabs.Resized += FitSettingRows;
        VisibilityChanged += () =>
        {
            if (!Visible)
            {
                CancelKeyCapture();
                _previewOnly = false;
                _grabOffset = null;
            }
            else
            {
                PlaceSettings();
                RefreshHandSettings();
                RefreshDockOptions();
                RefreshBaseSizes();
            }
            FitSettings();
        };
        Changed += RefreshHandSettings;
        Changed += RefreshMenuText;
        SizesEdited += RefreshBaseSizes;
        RefreshHandSettings();
        ShowSettingsPage("HUD");
    }

    private static Button LinkButton(string text) => new()
    {
        Text = text, Flat = true, AutowrapMode = TextServer.AutowrapMode.WordSmart,
    };

    private Button PageLink(string title, string text)
    {
        var link = LinkButton(text);
        link.Pressed += () =>
        {
            ShowSettingsPage(title);
            if (_settingsPages[title] is ScrollContainer scroll)
                scroll.ScrollVertical = 0;
        };
        return link;
    }

    private Button SizeLink(string text, Action expand, Control row)
    {
        var link = LinkButton(text);
        link.Pressed += async () =>
        {
            ShowSettingsPage("Sizes");
            expand();
            // Both the preview split and the expanded rows need a layout pass. Respect a
            // newer focus choice if the player has already moved on.
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!GodotObject.IsInstanceValid(row) || !row.IsVisibleInTree()
                || GetViewport().GuiGetFocusOwner() != _pageButtons["Sizes"])
                return;
            var scroll = (ScrollContainer)_settingsPages["Sizes"];
            row.GetChild<HSlider>(1).GrabFocus();
            var group = (Control)row.GetParent();
            scroll.EnsureControlVisible(group.Size.Y <= scroll.Size.Y ? group : row);
        };
        return link;
    }

    private void ShowSettingsPage(string title)
    {
        if (!_settingsPages.TryGetValue(title, out Control page))
            return;
        CancelKeyCapture();
        _settingsPage = title;
        _settingsTabs.CurrentTab = _settingsTabs.GetTabIdxFromControl(page);
        foreach ((string name, Button button) in _pageButtons)
            button.SetPressedNoSignal(name == title);
        _hudFooter.Visible = title == "HUD";
        _previewOnly = false;
        FitSettings();
        if (IsVisibleInTree())
            _pageButtons[title].GrabFocus();
    }

    private void SetPreviewOnly(bool preview)
    {
        CancelKeyCapture();
        _previewOnly = preview;
        FitSettings();
        if (_backToSettings.Visible)
            _backToSettings.GrabFocus();
        else if (_showPreview.Visible)
            _showPreview.GrabFocus();
    }

    private void AddDivider()
    {
        _divider = new Control
        {
            CustomMinimumSize = new Vector2(SettingsLayout.GripWidth, 0),
            MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Hsize,
            FocusMode = FocusModeEnum.All, AccessibilityName = I18n.T("Resize live preview"),
            TooltipText = I18n.T("Drag or use the arrow keys to resize. Double-click for equal widths."),
        };
        _settingsBody.AddChild(_divider);
        _divider.GuiInput += DividerInput;
        _divider.FocusEntered += _divider.QueueRedraw;
        _divider.FocusExited += () => { _grabOffset = null; _divider.QueueRedraw(); };
        _divider.Resized += _divider.QueueRedraw;
        _divider.Draw += () =>
        {
            MenuStyle.Look look = MenuStyle.ColorsOf(InterfaceThemes.Current);
            Vector2 center = _divider.Size / 2;
            _divider.DrawRect(new Rect2(Vector2.Zero, _divider.Size), _divider.HasFocus() ? look.Accent : look.Bar);
            _divider.DrawLine(new Vector2(center.X, 0), new Vector2(center.X, _divider.Size.Y), look.Rim);
            for (int i = -1; i <= 1; i++)
                _divider.DrawCircle(center + Vector2.Down * (i * 8), 2.5f, _divider.HasFocus() ? look.Bar : look.Accent);
        };
    }

    private void DividerInput(InputEvent input)
    {
        int width = (int)_settingsBody.Size.X;
        if (width < SettingsLayout.SplitThreshold)
            return;
        float requested;
        switch (input)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse:
                _divider.AcceptEvent();
                _grabOffset = null;
                if (!mouse.Pressed)
                    return;
                CancelKeyCapture();
                _divider.GrabFocus();
                if (!mouse.DoubleClick)
                {
                    _grabOffset = mouse.Position.X;
                    return;
                }
                requested = (width - SettingsLayout.GripWidth) / 2f;
                break;
            case InputEventMouseMotion motion when _grabOffset is float offset:
                if ((motion.ButtonMask & MouseButtonMask.Left) == 0)
                {
                    _grabOffset = null;
                    return;
                }
                // GUI positions are already local to the scaled grip. Keep the original contact point.
                requested = _divider.Position.X + motion.Position.X - offset;
                break;
            case InputEventKey { Pressed: true, Keycode: Key.Left or Key.Right } key:
                requested = _divider.Position.X + (key.Keycode == Key.Left ? -16 : 16);
                break;
            default:
                return;
        }
        _divider.AcceptEvent();
        if (_settingsBody.IsLayoutRtl())
            requested = width - SettingsLayout.GripWidth - requested;
        _pageShare = SettingsLayout.ShareAfterDrag(width, requested);
        FitSettings();
    }

    private void FitSettings()
    {
        bool primary = SettingsLayout.HasPreview(_settingsPage);
        // Container children can still have their previous width until the next layout pass.
        int width = (int)Math.Min(Size.X, _settingsBody.Size.X);
        SettingsLayout layout = SettingsLayout.For(width, primary, _previewOnly, _pageShare, _hideWidePreview);
        if (layout.Split)
        {
            // Stretch weights can shrink past the split threshold. Fixed pane minima would trap a wide window.
            float share = (float)layout.PageWidth / (width - SettingsLayout.GripWidth);
            _settingsPane.SizeFlagsStretchRatio = share;
            _previewColumn.SizeFlagsStretchRatio = 1 - share;
            _hideWidePreview = false;
            _previewOnly = false;
        }
        else
            _grabOffset = null;
        _divider.Visible = layout.Split;
        _settingsPane.Visible = layout.ShowPage;
        _previewColumn.Visible = layout.ShowPreview;
        _widePreview.Visible = width >= SettingsLayout.SplitThreshold;
        _widePreview.Disabled = !primary;
        _widePreview.SetPressedNoSignal(layout.Split);
        _showPreview.Visible = primary && !_widePreview.Visible && layout.ShowPage;
        _backToSettings.Visible = !layout.ShowPage;
    }

    private void StyleNavigation()
    {
        MenuStyle.Look look = MenuStyle.ColorsOf(InterfaceThemes.Current);
        // The shared Esc menu hides button focus. Keep keyboard focus visible within Settings only.
        var focus = new StyleBoxFlat { DrawCenter = false, BorderColor = look.Accent };
        focus.SetBorderWidthAll(1);
        Theme.SetStylebox("focus", "Button", focus);
        _divider?.QueueRedraw();
        // Every state reserves identical space, including when hovering over the active tab.
        StyleBoxFlat TabStyle(Color background, int underline) => new()
        {
            BgColor = background, BorderColor = look.Accent, BorderWidthBottom = underline,
            ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 5, ContentMarginBottom = 5,
        };
        var normal = TabStyle(Colors.Transparent, 0);
        var hover = TabStyle(look.Bar, 0);
        var selected = TabStyle(look.Accent.Darkened(0.68f), 3);
        foreach (Button button in _pageButtons.Values)
        {
            button.AddThemeStyleboxOverride("normal", normal);
            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeStyleboxOverride("pressed", selected);
            button.AddThemeStyleboxOverride("hover_pressed", selected);
            button.AddThemeColorOverride("font_pressed_color", Colors.White);
            button.AddThemeColorOverride("font_hover_pressed_color", Colors.White);
        }
    }

    // The label and slider both reserve 240 pixels, even at smaller text sizes.
    private bool StackSettingRows => _settingsTabs.Size.X < Math.Max(620, _options.Sizes.MenuPixels(620));

    private void FitSettingRows()
    {
        bool stack = StackSettingRows;
        foreach (BoxContainer row in _adaptiveRows)
            row.Vertical = stack;
    }

    private BoxContainer AdaptiveRow()
    {
        var row = new BoxContainer { Vertical = StackSettingRows };
        _adaptiveRows.Add(row);
        return row;
    }
}
