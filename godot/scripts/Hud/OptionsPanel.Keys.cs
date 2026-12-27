using System;
using System.Collections.Generic;
using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Keys;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    private ControlsEditor _keyEditor;
    private LineEdit _keySearch;
    private Label _abilityKeys, _inventoryTitle, _inventoryKeys, _keyMode, _noBindings;
    private readonly List<(BindingGroup Group, Button Header, VBoxContainer Rows)> _keyGroups = new();
    private readonly Dictionary<PlayAction, (Control Row, Button Bind, Label Message, Button Tab)> _bindingRows = new();

    private static Label KeyNote(string text) => new()
    {
        Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private Action<ControlPreset> _choosePreset;

    // The control preset's picker: Settings' and the first-run setup's (D467), each following the other.
    private OptionButton PresetPick(PlayOptions options)
    {
        var preset = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        preset.AddItem(Tx.defaults.Text);
        preset.AddItem(Tx.classic_tg.Text);
        preset.AddItem(Tx.ss14_faithful.Text);
        preset.Selected = (int)options.ControlPreset;
        preset.ItemSelected += index => Apply(() => _choosePreset((ControlPreset)index));
        _refreshHandSettings += () => preset.Selected = (int)options.ControlPreset;
        return preset;
    }

    private void BuildControlsTab(VBoxContainer controls, PlayOptions options)
    {
        _keyEditor = new ControlsEditor(options, _modifierCapture);
        controls.VisibilityChanged += () =>
        {
            if (!controls.IsVisibleInTree())
                CancelKeyCapture();
        };
        controls.AddChild(Heading(Tx.control_preset.Text));
        OptionButton preset = PresetPick(options);
        controls.AddChild(_keyTipRows.Preset = Tip(preset, SettingsHints.Presets()));
        Describe(preset, Tx.control_preset.Text, Choices(preset));
        VBoxContainer summary = Framed(controls);
        summary.AddChild(KeyNote(Tx.current_bindings.Text));
        Label NumberKeys(Label title)
        {
            var row = new HBoxContainer();
            row.AddChild(title);
            var numbers = new Label();
            numbers.AddThemeColorOverride("font_color", MenuStyle.Accent);
            row.AddChild(numbers);
            summary.AddChild(row);
            return numbers;
        }
        _abilityKeys = NumberKeys(KeyNote(Tx.ability_slots.Text));
        _inventoryTitle = KeyNote("");
        _inventoryKeys = NumberKeys(_inventoryTitle);
        summary.AddChild(_keyMode = KeyNote(""));
        _keyMode.AddThemeColorOverride("font_color", MenuStyle.Dim);

        controls.AddChild(Heading(Tx.find_a_binding.Text));
        _keySearch = new LineEdit { PlaceholderText = Tx.search_actions_or_keys.Text, ClearButtonEnabled = true };
        _keySearch.FocusEntered += CancelKeyCapture;
        _keySearch.TextChanged += text =>
        {
            _keyEditor.Search(text);
            RefreshBindings();
        };
        controls.AddChild(_keySearch);
        controls.AddChild(KeyNote(Tx.select_a_binding_to_replace_its_keys.Text));
        foreach (BindingGroup group in ControlsEditor.Groups)
            BuildKeyGroup(controls, group);
        controls.AddChild(_noBindings = KeyNote(Tx.no_matching_bindings_try_a_different_act.Text));

        VBoxContainer input = Group(controls, "controls.input", Tx.mouse_and_interaction.Text, false);
        var sensitivity = new HSlider { MinValue = 1, MaxValue = 60, Step = 1, Value = options.MouseSensitivity * 10000 };
        var sensitivityLabel = KeyNote("");
        void ShowSensitivity() => sensitivityLabel.Text = Loc.T(Tx.mouse_sensitivity, $"{sensitivity.Value:0}");
        sensitivity.ValueChanged += value => Apply(() =>
        {
            options.MouseSensitivity = (float)(value / 10000.0);
            ShowSensitivity();
        });
        ShowSensitivity();
        input.AddChild(sensitivityLabel);
        input.AddChild(sensitivity);
        Describe(sensitivity, Tx.mouse_sensitivity_2.Text, SliderRange(1, 60, 1, ""));
        CheckButton walk = Check(Tx.hold_to_switch_walk_and_run.Text, options.WalkHold, v => options.WalkHold = v);
        CheckButton eat = Check(Tx.use_in_hand_eat_drink_open.Text, options.UseInHandOnSelf, v => options.UseInHandOnSelf = v);
        CheckButton sit = Check(Tx.interact_to_sit.Text, options.InteractToSit, v => options.InteractToSit = v);
        CheckButton climb = Check(Tx.up_a_level_key_climbs.Text, options.UpKeyClimbs, v => options.UpKeyClimbs = v); // DV1755
        input.AddChild(_keyTipRows.Walk = walk);
        input.AddChild(_keyTipRows.Eat = eat);
        input.AddChild(_keyTipRows.Sit = sit);
        input.AddChild(_keyTipRows.Climb = climb);
        input.AddChild(_keyTipRows.Cursor = Check(Tx.hold_for_free_cursor.Text, options.FreeCursorHold, v => options.FreeCursorHold = v));
        _choosePreset = chosen =>
        {
            _keyEditor.SelectPreset(chosen);
            walk.SetPressedNoSignal(options.WalkHold);
            eat.SetPressedNoSignal(options.UseInHandOnSelf);
            sit.SetPressedNoSignal(options.InteractToSit);
            climb.SetPressedNoSignal(options.UpKeyClimbs);
            RefreshBindings();
        };

        var footer = new HBoxContainer();
        var reset = new Button { Text = Tx.reset_preset.Text, TooltipText = Tx.restore_all_bindings_of_this_preset_only.Text };
        reset.Pressed += () => Apply(() =>
        {
            _keyEditor.ResetPreset();
            _keySearch.Text = "";
            RefreshBindings();
        });
        footer.AddChild(reset);
        footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var layout = new Button { Text = Tx.hud_layout.Text, Flat = true };
        layout.AddThemeColorOverride("font_color", MenuStyle.Accent);
        layout.Pressed += () => ShowSettingsPage("HUD");
        footer.AddChild(layout);
        controls.AddChild(footer);
        RefreshBindings();
    }

    private void BuildKeyGroup(VBoxContainer page, BindingGroup group)
    {
        var header = new Button { Flat = true, Alignment = HorizontalAlignment.Left };
        header.AddThemeColorOverride("font_disabled_color", MenuStyle.Heading); // filtered groups are always open
        var rows = new VBoxContainer();
        page.AddChild(header);
        page.AddChild(rows);
        _keyGroups.Add((group, header, rows));
        if (group.Id == "controls.blob")
            header.TooltipText = Tx.overmind_shortcuts_can_share_keys_with_b.Text;
        header.Pressed += () =>
        {
            CancelKeyCapture();
            bool startsOpen = group.Id == "controls.actions";
            if (rows.Visible == startsOpen)
                _options.GroupsOpen[group.Id] = !startsOpen;
            else
                _options.GroupsOpen.Remove(group.Id);
            RefreshBindings();
            Changed?.Invoke();
        };

        foreach (PlayAction action in group.Actions)
        {
            var box = new VBoxContainer();
            var row = new HBoxContainer();
            var title = KeyNote(ControlsEditor.Title(action));
            title.TooltipText = KeyBindings.TitleOf(action);
            row.AddChild(title);
            var bind = new Button { CustomMinimumSize = new Vector2(108, 30), ClipText = true,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.7f };
            bind.SetMeta(KeyRowMeta, true);
            bind.Pressed += () =>
            {
                _keySearch.ReleaseFocus();
                _keyEditor.Begin(action);
                RefreshBindings();
            };
            row.AddChild(bind);
            row.AddChild(SmallButton("↺", Tx.restore_this_actions_preset_keys.Text, () => FinishKeyEdit(action, _keyEditor.Restore(action))));
            row.AddChild(SmallButton("✕", Tx.clear_this_binding.Text, () => FinishKeyEdit(action, _keyEditor.Clear(action))));
            box.AddChild(row);
            Label message = KeyNote("");
            message.AddThemeColorOverride("font_color", MenuStyle.Accent);
            box.AddChild(message);
            var tab = SmallButton(Tx.bind_tab.Text, Tx.assign_tab_instead_of_moving_focus.Text, () => FinishKeyEdit(action, _keyEditor.BindTab(action)));
            tab.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            box.AddChild(tab);
            rows.AddChild(box);
            _bindingRows.Add(action, (box, bind, message, tab));
        }
    }

    private void RefreshBindings()
    {
        KeyBindings keys = _options.Bindings;
        _abilityKeys.Text = _keyEditor.NumberRow(PlayAction.ActionButton1);
        (_inventoryTitle.Text, _inventoryKeys.Text, _keyMode.Text) = _keyEditor.InventorySummary();
        string Bound(PlayAction action) => ControlsEditor.KeysText(keys, action);
        bool search = _keyEditor.Query.Length != 0;
        int total = 0;
        foreach (var (group, header, rows) in _keyGroups)
        {
            int count = 0;
            foreach (PlayAction action in group.Actions)
            {
                var row = _bindingRows[action];
                row.Row.Visible = _keyEditor.Matches(group, action);
                if (!row.Row.Visible)
                    continue;
                count++;
                bool capture = _keyEditor.Capturing == action;
                row.Bind.Text = capture ? Tx.press_a_key.Text : Bound(action);
                row.Bind.TooltipText = KeyBindings.TitleOf(action) + " · " + Bound(action);
                row.Tab.Visible = capture && !ControlsEditor.MouseOnly(action);
                row.Message.Visible = false;
            }
            total += count;
            header.Visible = count != 0;
            rows.Visible = count != 0 && (search || _options.GroupsOpen.GetValueOrDefault(group.Id, group.Id == "controls.actions"));
            header.Disabled = search;
            header.Text = SettingsGroups.Title(group.Title, rows.Visible) + (rows.Visible ? "" : $"  ·  {count}");
        }
        _noBindings.Visible = total == 0;
        if (_keyEditor.Capturing is PlayAction active)
        {
            if (_bindingRows[active].Row.Visible)
                ShowKeyMessage(active);
            else
                _keyEditor.Cancel();
        }
        RefreshKeyTips();
    }

    private void CancelKeyCapture()
    {
        if (_keyEditor == null || (_keyEditor.Capturing == null && _keyEditor.Message.Length == 0))
            return;
        _keyEditor.Cancel();
        RefreshBindings();
    }

    private void ShowKeyMessage(PlayAction action)
    {
        if (_keyEditor.Message.Length == 0)
            return;
        var row = _bindingRows[action];
        row.Message.Text = _keyEditor.Message;
        row.Message.Visible = true;
        for (Node parent = row.Row.GetParent(); parent != null; parent = parent.GetParent())
        {
            if (parent is ScrollContainer scroll)
            {
                Callable.From(() =>
                {
                    if (row.Message.IsVisibleInTree())
                        scroll.EnsureControlVisible(row.Row);
                }).CallDeferred();
                break;
            }
        }
    }

    private void FinishKeyEdit(PlayAction action, BindingInput result)
    {
        RefreshBindings();
        if (_keyEditor.Capturing == null)
            ShowKeyMessage(action);
        if (result == BindingInput.Changed)
            Changed?.Invoke();
    }

    public override void _Input(InputEvent @event)
    {
        if (_keyEditor?.Capturing is not PlayAction action)
            return;
        var row = _bindingRows[action];
        if (_keySearch.HasFocus() || !row.Bind.IsVisibleInTree())
        {
            CancelKeyCapture();
            return;
        }
        BindingInput result;
        if (@event is InputEventMouseButton { Pressed: true } mouse)
        {
            // _Input runs before GUI focus changes. Never capture the click meant for search, the tab bar or another row.
            bool Over(Button target) => GetViewport().GuiGetHoveredControl() == target
                && new Rect2(Vector2.Zero, target.Size).HasPoint(target.GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position);
            if (mouse.ButtonIndex == MouseButton.Left && Over(row.Tab))
            {
                _modifierCapture.AnyPress("MouseLeft");
                return;
            }
            string button = mouse.ButtonIndex switch
            {
                MouseButton.Left => "MouseLeft",
                MouseButton.Right => "MouseRight",
                MouseButton.Middle => "MouseMiddle",
                _ => Tx.wheel.Text,
            };
            result = _keyEditor.Mouse(button, Over(row.Bind), mouse.ShiftPressed, mouse.CtrlPressed, mouse.AltPressed, mouse.MetaPressed);
        }
        else if (@event is InputEventKey key)
        {
            if (key.Echo)
            {
                GetViewport().SetInputAsHandled();
                return;
            }
            result = _keyEditor.Keyboard(key.PhysicalKeycode.ToString(), key.Pressed,
                key.ShiftPressed, key.CtrlPressed, key.AltPressed, key.MetaPressed);
        }
        else
            return;
        if (result != BindingInput.Pass)
            GetViewport().SetInputAsHandled();
        if (result == BindingInput.Changed || _keyEditor.Capturing == null)
            FinishKeyEdit(action, result);
        else if (result == BindingInput.Handled)
            ShowKeyMessage(action);
    }
}
