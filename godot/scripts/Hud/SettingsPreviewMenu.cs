using System.Linq;
using Anomaly.Client.Shared;
using Godot;
using I18n = Anomaly.Core.DmShim.I18n;
using Tx = Anomaly.Client.Texts.client_Hud_SettingsPreviewMenu;

namespace Anomaly.Client.Hud;

/// <summary>The inventory example uses ordinary menu controls. Only the private preview receives commands.</summary>
internal sealed class SettingsPreviewMenu
{
    private enum Page { Root, Use, Cycle, Examine }

    private readonly Control _monitor;
    private readonly SettingsPreview _sample;
    private readonly PlayOptions _options;
    private readonly SettingsPreviewDrawing _drawing;
    private readonly PopupPanel _popup = new();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
    private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private PreviewCell _item;
    private Vector2 _anchor;

    public SettingsPreviewMenu(Control monitor, SettingsPreview sample, PlayOptions options, SettingsPreviewDrawing drawing)
    {
        _monitor = monitor;
        _sample = sample;
        _options = options;
        _drawing = drawing;
        _monitor.AddChild(_popup);
        _popup.AddChild(_scroll);
        _scroll.AddChild(_rows);
        _monitor.VisibilityChanged += () =>
        {
            if (!_monitor.IsVisibleInTree())
                _popup.Hide();
        };
    }

    public void Show(PreviewCell item, Vector2 at)
    {
        _item = item;
        _anchor = at;
        _popup.Theme = _monitor.Theme ?? MenuStyle.ThemeFor(_options.Theme);
        _popup.AddThemeStyleboxOverride("panel", PanelStyle.Dark(1, _options.Theme));
        Build(Page.Root);
    }

    private static Button Entry(string label, Action action)
    {
        var button = new Button { Text = I18n.T(label), Alignment = HorizontalAlignment.Left, Flat = true };
        button.Pressed += action;
        return button;
    }

    private void Note(string text) => _rows.AddChild(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart });

    private string Binding(PlayAction action) => KeyChips.KeyOf(_options.Bindings, action) ?? Tx.unbound.Text;

    private void Build(Page page)
    {
        Vector2 viewport = _monitor.GetViewportRect().Size;
        int height = page is Page.Use or Page.Cycle ? 490 : _item.Headset ? 238 : 154;
        var size = new Vector2(Math.Min(338, viewport.X - 12), Math.Min(height, viewport.Y - 12));
        float right = _anchor.X + 8;
        float x = right + size.X < viewport.X ? right : _anchor.X - size.X - 46;
        Vector2 start = new Vector2(x, _anchor.Y - 8).Clamp(Vector2.One * 5, viewport - size - Vector2.One * 5);
        if (_popup.Visible)
        {
            _popup.Size = (Vector2I)size;
            _popup.Position = (Vector2I)start;
        }
        else
            _popup.Popup(new Rect2I((Vector2I)start, (Vector2I)size));
        foreach (Node old in _rows.GetChildren())
        {
            _rows.RemoveChild(old);
            old.QueueFree();
        }
        _scroll.ScrollVertical = 0;
        var header = new HBoxContainer();
        _rows.AddChild(header);
        if (page != Page.Root)
            header.AddChild(Entry("‹", () => Build(Page.Root)));
        header.AddChild(new TextureRect
        {
            Texture = _drawing.Texture(_item.Layers[^1]), TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            CustomMinimumSize = new Vector2(26, 26),
        });
        string title = page switch
        {
            Page.Use => Tx.radio_channels.Text,
            Page.Cycle => Tx.chat_cycle_departments.Text,
            Page.Examine => Tx.examine.Text,
            _ => _item.Name,
        };
        header.AddChild(new Label
        {
            Text = I18n.T(title), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        header.AddChild(Entry("×", _popup.Hide));
        _rows.AddChild(new HSeparator());
        Note(Tx.local_example_only.Text);
        if (page == Page.Root)
        {
            if (_item.Headset)
            {
                _rows.AddChild(Entry(Tx.use_radio.Text, () => Build(Page.Use)));
                var loud = Entry(_sample.Loud ? Tx.loud_mode_off.Text : Tx.loud_mode_on.Text, () => _sample.Loud = !_sample.Loud);
                loud.Pressed += () => loud.Text = I18n.T(_sample.Loud ? Tx.loud_mode_off.Text : Tx.loud_mode_on.Text);
                _rows.AddChild(loud);
                _rows.AddChild(Entry(Tx.chat_cycle_departments_2.Text, () => Build(Page.Cycle)));
            }
            _rows.AddChild(Entry(Loc.T(Tx.examine_2, Binding(PlayAction.Examine)), () => Build(Page.Examine)));
            return;
        }
        if (page == Page.Examine)
        {
            Note(_item.Hint);
            if (_item.Headset)
            {
                Note(Loc.T(Tx.installed_key, string.Join(", ", SettingsPreview.Captain.Select(c => c.Name))));
                var on = SettingsPreview.Captain.Where(c => _sample.RadioOn(c.Prefix)).Select(c => c.Name);
                Note(Loc.T(Tx.radio_on, string.Join(", ", on.DefaultIfEmpty(Tx.none.Text))));
            }
            return;
        }

        bool cycle = page == Page.Cycle;
        string key = Binding(PlayAction.CycleChannel);
        Note(cycle ? Loc.T(Tx.pick_which_departments_visits_radio_must, key)
            : Tx.turn_a_department_off_to_stop_sending.Text);
        var current = cycle ? new Label() : null;
        void UpdateChannel() => current.Text = Tx.current_channel.Text + " · " + _sample.Channel;
        foreach (var (prefix, name) in SettingsPreview.Captain)
        {
            var line = new HBoxContainer();
            _rows.AddChild(line);
            var check = new CheckBox
            {
                Text = name + "   " + prefix.Trim(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                ButtonPressed = cycle ? _sample.InCycle(prefix) : _sample.RadioOn(prefix),
            };
            line.AddChild(check);
            var badge = new Label();
            line.AddChild(badge);
            void UpdateBadge()
            {
                bool enabled = _sample.RadioOn(prefix);
                badge.Text = I18n.T(enabled ? Tx.on.Text : Tx.radio_off.Text);
                badge.AddThemeColorOverride("font_color", enabled ? Color.FromHtml("#8edac9") : MenuStyle.ColorsOf(_options.Theme).Dim);
            }
            UpdateBadge();
            check.Toggled += on =>
            {
                if (cycle)
                {
                    _sample.SetCycle(prefix, on);
                    UpdateChannel();
                }
                else
                {
                    _sample.SetRadio(prefix, on);
                    UpdateBadge();
                }
            };
        }
        _rows.AddChild(new HSeparator());
        if (cycle)
        {
            _rows.AddChild(current);
            UpdateChannel();
            _rows.AddChild(Entry(Loc.T(Tx.try_next_channel, key), () =>
            {
                _sample.NextChannel();
                UpdateChannel();
            }));
            _rows.AddChild(Entry(Tx.radio_channels_2.Text, () => Build(Page.Use)));
        }
        else
            _rows.AddChild(Entry(Tx.chat_cycle_departments_2.Text, () => Build(Page.Cycle)));
    }
}
