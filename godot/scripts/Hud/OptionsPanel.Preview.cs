using Anomaly.Client.Shared;
using Godot;
using I18n = Anomaly.Core.DmShim.I18n;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    internal Func<MinimapPanel.Preview> PreviewMap { get; set; }
    private readonly SettingsPreview _previewExample = new();
    private SettingsPreviewLayout _previewLayout;
    private SettingsPreviewDrawing _previewDrawing;
    private Control _previewScreen;
    private Label _previewHeading, _samplesHeading;
    private Action _repaintPreview;
    private Action<PreviewCell> _openExample;

    private static Label PreviewNote(string text) => new()
    {
        Text = text,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private static Button PreviewButton(string text, Action pressed)
    {
        var button = new Button { Text = I18n.T(text) };
        button.Pressed += pressed;
        return button;
    }

    // DEVIATION(DV1098): local controls bypass Apply and Changed. Only edits in the Settings pages are persisted.
    private Control BuildSettingsPreview(PlayOptions options)
    {
        var example = _previewExample;
        _previewDrawing = new SettingsPreviewDrawing(options);
        // Split width is independent of child minimum widths. Only the samples and details scroll.
        var page = new Control { ClipContents = true };
        var toolbar = new HBoxContainer();
        page.AddChild(toolbar);
        var viewTools = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        page.AddChild(viewTools);
        Label heading = _previewHeading = Heading(I18n.T("HUD preview"));
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        heading.ClipText = true;
        toolbar.AddChild(heading);
        var proposed = PreviewButton("Proposed sizes", () => Compare(false));
        var previous = PreviewButton("1.25 sizes", () => Compare(true));
        proposed.ToggleMode = previous.ToggleMode = true;
        toolbar.AddChild(proposed);
        toolbar.AddChild(previous);
        var comparison = new OptionButton
        {
            TooltipText = I18n.T("Compare sizes"), SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        comparison.AddItem(I18n.T("Proposed"));
        comparison.AddItem(I18n.T("1.25 sizes"));
        comparison.ItemSelected += index => Compare(index == 1);
        toolbar.AddChild(comparison);
        var resolution = new OptionButton { TooltipText = I18n.T("Preview resolution only") };
        foreach (int height in SettingsPreview.Heights)
            resolution.AddItem($"{height * 16 / 9} × {height}", height);
        resolution.Select(resolution.GetItemIndex(example.Height));
        resolution.ItemSelected += index =>
        {
            example.Height = resolution.GetItemId((int)index);
            SetSizesPreviewHeight(example.Height);
            _repaintPreview();
        };
        viewTools.AddChild(resolution);
        SetSizesPreviewHeight(example.Height);

        var caption = new Label { ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        var tip = new Label { ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2 };
        _previewScreen = Monitor(tip, out _openExample);
        page.AddChild(_previewScreen);
        var notes = new HBoxContainer();
        page.AddChild(notes);
        notes.AddChild(caption);
        notes.AddChild(tip);
        tip.HorizontalAlignment = HorizontalAlignment.Right;

        var full = new PopupPanel();
        page.AddChild(full);
        var expanded = new VBoxContainer();
        full.AddChild(expanded);
        var bar = new HBoxContainer();
        expanded.AddChild(bar);
        var fullExample = PreviewNote("");
        bar.AddChild(fullExample);
        var fullTip = PreviewNote("");
        bar.AddChild(fullTip);
        bar.AddChild(PreviewButton("Exit full view", full.Hide));
        Control large = Monitor(fullTip, out _);
        large.SizeFlagsVertical = SizeFlags.ExpandFill;
        expanded.AddChild(large);
        void FitFull()
        {
            if (full.Visible)
                full.Size = (Vector2I)GetViewportRect().Size;
        }
        page.TreeEntered += () => GetViewport().SizeChanged += FitFull;
        page.TreeExiting += () => GetViewport().SizeChanged -= FitFull;
        var expand = PreviewButton("Full view", () =>
        {
            CancelKeyCapture();
            full.Theme = Theme;
            full.Popup(new Rect2I(Vector2I.Zero, (Vector2I)GetViewportRect().Size));
            large.QueueRedraw();
            large.GrabFocus();
        });
        expand.TooltipText = I18n.T("Full view");
        viewTools.AddChild(expand);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        page.AddChild(scroll);
        var extras = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(extras);
        var framing = new PanelContainer();
        extras.AddChild(framing);
        var samples = new VBoxContainer();
        framing.AddChild(samples);
        var title = new HFlowContainer();
        samples.AddChild(title);
        title.AddChild(_samplesHeading = Heading(I18n.T("Actual size samples")));
        var adjust = PreviewButton("Adjust sizes →", () => ShowSettingsPage("Sizes"));
        adjust.Flat = true;
        title.AddChild(adjust);
        var basis = PreviewNote("");
        samples.AddChild(basis);
        Action refreshSamples = BuildPreviewSamples(samples);
        samples.AddChild(new HSeparator());
        samples.AddChild(PreviewNote(I18n.T("Six equipment keys select worn slots. The action bar has its own bindings.")));
        var details = PreviewNote(I18n.T("The background is the game’s lobby picture. The map uses your visible level and heading. " +
            "Zoom here leaves your minimap zoom unchanged. The inventory and captain’s headset are local examples using game art and your bindings. " +
            "Classic and SS14 Neutral use Midnight here. Right-click an inventory slot to examine it. " +
            "The headset menu can try radio access and chat cycling without changing either in play. " +
            "The 1.25 estimate keeps your layout and keys. Samples show sizes before fitting in the scene."));
        details.Visible = false;
        var explain = PreviewButton("What this comparison shows", () => details.Visible = !details.Visible);
        explain.ToggleMode = true;
        explain.Flat = true;
        explain.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        extras.AddChild(explain);
        extras.AddChild(details);

        bool? shortCaptions = null;
        void FitPage()
        {
            float width = page.Size.X, height = page.Size.Y;
            if (width <= 0 || height <= 0 || !page.IsVisibleInTree())
                return;
            bool compact = width < options.Sizes.MenuPixels(570), narrow = width < options.Sizes.MenuPixels(390);
            heading.Visible = width >= options.Sizes.MenuPixels(700);
            proposed.Visible = previous.Visible = !compact;
            comparison.Visible = compact;
            if (shortCaptions != narrow)
            {
                shortCaptions = narrow;
                comparison.SetItemText(0, I18n.T(narrow ? "New" : "Proposed"));
                comparison.SetItemText(1, I18n.T(narrow ? "1.25" : "1.25 sizes"));
                expand.Text = I18n.T(narrow ? "Full" : "Full view");
                for (int i = 0; i < SettingsPreview.Heights.Length; ++i)
                {
                    int h = SettingsPreview.Heights[i];
                    resolution.SetItemText(i, narrow ? $"{h}p" : $"{h * 16 / 9} × {h}");
                }
            }
            Vector2 choices = toolbar.GetCombinedMinimumSize(), view = viewTools.GetCombinedMinimumSize();
            var (left, right) = SettingsPreview.Toolbar(width, choices.X, choices.Y, view.X, view.Y);
            toolbar.Position = new Vector2(left.Left, left.Top);
            toolbar.Size = new Vector2(left.Width, left.Height);
            viewTools.Position = new Vector2(right.Left, right.Top);
            viewTools.Size = new Vector2(right.Width, right.Height);
            float top = right.Bottom;
            tip.Visible = width >= options.Sizes.MenuPixels(550);
            notes.Visible = height - top >= options.Sizes.MenuPixels(115);
            float gap = height < 300 ? 3 : 7;
            float noteHeight = notes.Visible ? notes.GetCombinedMinimumSize().Y + gap : 0;
            float monitorHeight = SettingsPreview.MonitorHeight(width, height - top - noteHeight - 2 * gap);
            _previewScreen.Position = new Vector2(0, top + gap);
            _previewScreen.Size = new Vector2(width, monitorHeight);
            notes.Position = new Vector2(0, top + 2 * gap + monitorHeight);
            notes.Size = new Vector2(width, Math.Max(0, noteHeight - gap));
            float below = notes.Position.Y + noteHeight;
            scroll.Position = new Vector2(0, below);
            scroll.Size = new Vector2(width, Math.Max(0, height - below));
        }
        page.Resized += FitPage;
        page.ThemeChanged += FitPage;
        toolbar.MinimumSizeChanged += FitPage;
        viewTools.MinimumSizeChanged += FitPage;
        notes.MinimumSizeChanged += FitPage;

        void Compare(bool old)
        {
            example.Compare125 = old;
            _repaintPreview();
        }
        void RefreshInventoryCaption()
        {
            string view = !_previewLayout.Docked ? "Upstream" : _previewLayout.West ? "Docked · left" : "Docked · right";
            fullExample.Text = view;
            caption.Text = caption.TooltipText = view + (example.Compare125 ? " / 1.25 estimate" : " / Proposed")
                + (_previewLayout.FittedInventory ? " · equipment fitted" : "") + (_previewLayout.FittedActions ? " · actions fitted" : "");
        }

        _repaintPreview = () =>
        {
            _previewLayout = new SettingsPreviewLayout(options, example);
            proposed.SetPressedNoSignal(!example.Compare125);
            previous.SetPressedNoSignal(example.Compare125);
            comparison.Select(example.Compare125 ? 1 : 0);
            RefreshInventoryCaption();
            tip.Text = fullTip.Text = DefaultPreviewTip();
            _previewScreen.TooltipText = large.TooltipText = "";
            basis.Text = (example.Compare125 ? I18n.T("Estimated 1.25 defaults. Edit a size to return to proposed sizes.")
                : !options.Sizes.Calibrated ? I18n.T("Your sizes use the earlier base and existing advanced settings.")
                : I18n.T("Your sizes include advanced settings.")) + " " + I18n.T("The scene fits this panel. Samples use actual pixels.");
            framing.AddThemeStyleboxOverride("panel", PanelStyle.Dark(1, options.Theme));
            FitPage();
            refreshSamples();
            large.QueueRedraw();
            _previewScreen.QueueRedraw();
        };
        Changed += () =>
        {
            example.OptionsChanged(options.Hud);
            _repaintPreview();
        };
        SizesEdited += () => Compare(false);
        page.VisibilityChanged += () =>
        {
            if (!page.IsVisibleInTree())
                full.Hide();
            else
                _repaintPreview();
        };
        _repaintPreview();
        return page;
    }

    private static string DefaultPreviewTip() => I18n.T("Hover for names and bindings. Scroll over a visible map to zoom.");

    private void OpenHeadsetPreview()
    {
        _previewExample.TryHeadset();
        _repaintPreview();
        // The narrow layout may just have switched from settings to preview.
        Callable.From(() =>
        {
            if (!_previewScreen.IsVisibleInTree())
                return;
            _previewScreen.GrabFocus();
            foreach (PreviewCell cell in _previewLayout.Cells)
                if (cell.Headset)
                    _openExample(cell);
        }).CallDeferred();
    }

    private Control Monitor(Label tip, out Action<PreviewCell> open)
    {
        var monitor = new SettingsPreviewMonitor
        {
            ClipContents = true, FocusMode = FocusModeEnum.All, MouseFilter = MouseFilterEnum.Pass,
            TextureFilter = TextureFilterEnum.Nearest,
            ReadMap = () => IsVisibleInTree() && _previewLayout?.Map.Width > 0 ? PreviewMap?.Invoke() ?? default : default,
        };
        var popup = new SettingsPreviewMenu(monitor, _previewExample, _options, _previewDrawing);
        var example = _previewExample;
        void Open(PreviewCell cell)
        {
            Rect2 fit = SettingsPreviewDrawing.Fit(monitor.Size, example);
            float scale = fit.Size.X / example.Width;
            Vector2 point = fit.Position + new Vector2(cell.Box.Right, cell.Box.Top) * scale;
            popup.Show(cell, monitor.GetGlobalTransformWithCanvas() * point);
        }
        open = Open;
        monitor.Draw += () => _previewDrawing.Scene(monitor, example, _previewLayout, monitor.ReadMap());
        monitor.Resized += monitor.QueueRedraw;
        monitor.MouseExited += () =>
        {
            tip.Text = DefaultPreviewTip();
            monitor.TooltipText = "";
        };
        monitor.GuiInput += e =>
        {
            if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.Space or Key.Menu })
            {
                foreach (var c in _previewLayout.Cells)
                    if (c.Headset)
                    {
                        Open(c);
                        monitor.AcceptEvent();
                    }
                return;
            }
            Rect2 fit = SettingsPreviewDrawing.Fit(monitor.Size, example);
            if (!fit.HasArea())
                return;
            Vector2 at = (monitor.GetLocalMousePosition() - fit.Position) * (example.Width / fit.Size.X);
            var map = _previewLayout.Map;
            bool overMap = at.X >= map.Left && at.X < map.Right && at.Y >= map.Top && at.Y < map.Bottom;
            var hit = _previewLayout.At(at.X, at.Y);
            if (e is InputEventMouseMotion)
            {
                tip.Text = overMap ? $"Preview map · {example.Zoom}% · Zoom when available" : hit?.Hint ?? DefaultPreviewTip();
                monitor.TooltipText = !tip.IsVisibleInTree() || monitor.Size.X < 450 ? tip.Text : "";
            }
            if (overMap)
            {
                if (monitor.ReadMap().Layout == null)
                    return;
                int step = e switch
                {
                    InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } => 1,
                    InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } => -1,
                    InputEventPanGesture pan => -Math.Sign(pan.Delta.Y),
                    _ => 0,
                };
                if (step != 0)
                {
                    example.StepZoom(step);
                    tip.Text = $"Preview map · {example.Zoom}%";
                    monitor.QueueRedraw();
                    _previewScreen.QueueRedraw();
                    monitor.AcceptEvent();
                }
                return;
            }
            if (e is not InputEventMouseButton { Pressed: true } button || hit is not PreviewCell target)
                return;
            if (button.ButtonIndex == MouseButton.Left && target.Id == "wear")
            {
                example.ToggleBag();
                _repaintPreview();
            }
            else if (target.Inspect && (button.ButtonIndex == MouseButton.Right || button.ButtonIndex == MouseButton.Left && target.Headset))
                Open(target);
            else
                return;
            monitor.AcceptEvent();
        };
        return monitor;
    }

    // Window chrome may scale the entire Settings tree. Cancel that transform for the sample contents alone.
    private Action BuildPreviewSamples(VBoxContainer parent)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 12);
        parent.AddChild(grid);
        var update = new List<Action>();
        float column = 0;
        void Sample(string title, Func<int> count, Func<PreviewCell> cell = null)
        {
            var card = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            grid.AddChild(card);
            var head = new HBoxContainer();
            card.AddChild(head);
            head.AddChild(PreviewNote(title));
            var pixels = new Label();
            head.AddChild(pixels);
            var scroll = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
            card.AddChild(scroll);
            var image = new Control { TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Ignore };
            scroll.AddChild(image);
            Vector2 SampleScale()
            {
                Vector2 scale = image.IsInsideTree() ? image.GetScreenTransform().Scale.Abs() : Vector2.One;
                return scale.X > 0 && scale.Y > 0 ? scale : Vector2.One;
            }
            image.Draw += () =>
            {
                Vector2 scale = SampleScale();
                image.DrawSetTransform(Vector2.Zero, 0, Vector2.One / scale);
                if (cell == null)
                    SettingsPreviewDrawing.ChatSample(image, new Rect2(Vector2.Zero, image.Size * scale), count());
                else
                    _previewDrawing.DrawCell(image, _previewLayout, cell(), new Rect2(Vector2.Zero, Vector2.One * count()));
                image.DrawSetTransform(Vector2.Zero);
            };
            update.Add(() =>
            {
                int n = count();
                pixels.Text = $"{n} px";
                pixels.AddThemeColorOverride("font_color", MenuStyle.ColorsOf(_options.Theme).Accent);
                Vector2 size = cell != null ? Vector2.One * n :
                    MenuStyle.FontOf(FontRole.ChatLog).GetStringSize("Medical · Supplies are ready.", HorizontalAlignment.Left, -1, n) + new Vector2(5, 4);
                image.CustomMinimumSize = (size / SampleScale()).Ceil();
                column = Math.Max(column, image.CustomMinimumSize.X + 8);
                image.QueueRedraw();
            });
        }
        Sample("Action 2 · Wave", () => (int)_previewLayout.Wave.Box.Width, () => _previewLayout.Wave);
        Sample("Left pocket · Gauze", () => (int)_previewLayout.Gauze.Box.Width, () => _previewLayout.Gauze);
        Sample("Chat text", () => _previewLayout.Sizes.Chat);
        void Refresh()
        {
            column = 172;
            foreach (var resize in update)
                resize();
            grid.Columns = Math.Clamp((int)((grid.Size.X + 12) / (column + 12)), 1, 3);
        }
        grid.Resized += Refresh;
        return Refresh;
    }
}

/// <summary>Invalidate the cached canvas only when the visible map changes. Retain no level or texture.</summary>
internal sealed partial class SettingsPreviewMonitor : Control
{
    public Func<MinimapPanel.Preview> ReadMap;
    private (ulong Texture, Vector2 Player, float Heading) _last;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || !GetWindow().Visible)
        {
            _last = default;
            return;
        }
        var map = ReadMap();
        var current = (map.Texture?.GetInstanceId() ?? 0, map.Player, map.Heading);
        if (current == _last)
            return;
        _last = current;
        QueueRedraw();
    }
}
