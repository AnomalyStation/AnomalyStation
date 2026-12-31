using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Hud;

namespace Anomaly.Client.Hud;

// The HUD page and layout-specific controls on Sizes.
public partial class OptionsPanel
{
    private Action _refreshHandSettings;
    internal void RefreshHandSettings() => _refreshHandSettings?.Invoke();

    private event Action RefreshDockControls;
    private Label _dockFallback;

    /// <summary>DV787: the height (percent of the bar) the player typed for the map: the layout shares it with a sized chat.</summary>
    public event Action<int> DockMapHeightChanged;

    /// <summary>DV790: the bar's heights or lock changed outside this window (a dragged divider): the rows follow.</summary>
    public void RefreshDockOptions() => RefreshDockControls?.Invoke();

    /// <summary>DV787: the Docked arrangement did not fit this screen and the Upstream one is drawn: say so under the layout choice.</summary>
    public void SetDockFallback(bool visible)
    {
        if (_dockFallback != null)
            _dockFallback.Visible = visible;
    }

    // DEVIATION(DV1098): the three primary pages share live options. Refresh in place on edits.
    partial void AddHudRows(VBoxContainer ui, PlayOptions options)
    {
        HudOptions hud = options.Hud;
        bool Docked() => hud.Layout == HudLayoutKind.Docked;

        Section(ui, Tx.hud_layout.Text, () =>
        {
            ui.AddChild(Tip(HudPair(Tx.hud_layout.Text, Tx.upstream.Text, Tx.docked.Text, Docked,
                dock => hud.Layout = dock ? HudLayoutKind.Docked : HudLayoutKind.Upstream),
                Tx.docked_puts_the_map_info_and_status.Text));
            _dockFallback = HudNote(Tx.docked_needs_more_room_at_this_hud.Text);
            _dockFallback.Visible = false;
            ui.AddChild(_dockFallback);
            var side = HudPair(Tx.dock_side.Text, Tx.left.Text, Tx.right.Text,
                () => hud.BarSide == DockSide.Right, right => hud.BarSide = right ? DockSide.Right : DockSide.Left, true);
            ui.AddChild(side);
            _refreshHandSettings += () =>
            {
                side.Visible = Docked();
                if (!Docked())
                    SetDockFallback(false);
            };
            AddThemeRows(ui, options);
        });

        var abilities = Group(ui, "hud.abilities", Tx.abilities.Text, true);
        abilities.AddChild(Tip(HudSwitch(Tx.top_action_bar.Text, () => hud.ActionBar, v => hud.ActionBar = v),
            Tx.the_keys_and_actions_menu_still_work.Text));
        abilities.AddChild(HudNote(Tx.emotes_spells_and_item_abilities.Text));
        var empty = HudSwitch(Tx.show_empty_action_slots.Text, () => hud.ActionRow, v => hud.ActionRow = v);
        var indent = new MarginContainer();
        indent.AddThemeConstantOverride("margin_left", 16);
        indent.AddChild(_keyTipRows.ActionRow = Tip(empty, ActionRowTip(options.Bindings)));
        abilities.AddChild(indent);
        _refreshHandSettings += () => empty.Disabled = !hud.ActionBar;

        var bottom = Group(ui, "hud.bottom", Tx.bottom_row.Text, true);
        bottom.AddChild(Tip(HudSwitch(Tx.equipment_slots.Text, () => hud.RowFor(false).Equipment, shown =>
        {
            if (Docked())
                hud.DockEquipment = shown;
            else
                hud.UpstreamEquipment = shown;
        }), Tx.hiding_slots_keeps_their_shortcuts.Text));
        bottom.AddChild(HudNote(Tx.suit_storage_id_worn_belt_back_and.Text));
        bottom.AddChild(Tip(HudPair(Tx.hand_placement.Text, Tx.together.Text, Tx.split.Text,
            () => (Docked() ? hud.DockHands : hud.Hands) == HandsArrangement.Split, split =>
            {
                var placement = split ? HandsArrangement.Split : HandsArrangement.Together;
                if (Docked())
                    hud.DockHands = placement;
                else
                    SettingsLayout.PlaceHands(hud, placement);
            }, true), Tx.put_both_hands_in_the_middle_or.Text));
        bottom.AddChild(HudSwitch(Tx.wearables_button.Text, () => hud.WornTabShown, shown =>
        {
            if (Docked())
                hud.DockWornTab = shown;
            else
                hud.WornTab = shown;
        }));
        Label wear = HudNote("");
        bottom.AddChild(wear);
        var headset = new Button { Text = Tx.try_the_headset_menu.Text, Flat = true };
        headset.Pressed += () =>
        {
            SetPreviewOnly(true);
            OpenHeadsetPreview();
        };
        bottom.AddChild(headset);
        _refreshHandSettings += () =>
        {
            wear.Text = !hud.WornTabShown ? Tx.show_the_bag_at_the_bottom_left.Text
                : hud.WornOpen ? Tx.click_the_bottom_left_bag_again_to.Text
                : Tx.click_the_bottom_left_bag_in_cursor.Text;
        };

        var details = Group(ui, "hud.details", Tx.details.Text, true);
        details.AddChild(HudSwitch(Tx.show_status_shortcuts.Text, () => Docked() ? hud.KeyButtons : hud.ShowStatusShortcuts, shown =>
        {
            if (Docked())
                hud.KeyButtons = shown;
            else
                hud.ShowStatusShortcuts = shown;
        }));
        var dockOptions = new VBoxContainer();
        details.AddChild(dockOptions);
        var ticks = Group(dockOptions, "hud.shortcuts", Tx.choose_docked_shortcuts.Text, false);
        (TgKeyButton Key, string Text)[] shortcuts =
        {
            (TgKeyButton.Run, Tx.run_walk.Text), (TgKeyButton.Pull, Tx.pull.Text), (TgKeyButton.Throw, Tx.@throw.Text),
            (TgKeyButton.Rest, Tx.rest.Text), (TgKeyButton.Resist, Tx.resist.Text), (TgKeyButton.Drop, Tx.drop.Text),
            (TgKeyButton.Swap, Tx.swap_hands.Text),
        };
        foreach ((TgKeyButton key, string text) in shortcuts)
        {
            var tick = ShortcutTick(hud, key, text);
            ticks.AddChild(tick);
            _refreshHandSettings += () => tick.Disabled = !hud.KeyButtons;
        }
        _describeGroup = Tx.details.Text;
        dockOptions.AddChild(Tip(ShortcutTick(hud, TgKeyButton.FloorChanger, Tx.show_floor_changer.Text),
            Tx.the_floor_button_appears_above_body_targ.Text));
        _refreshHandSettings += () => dockOptions.Visible = Docked();
        details.AddChild(HudSwitch(Tx.show_key_labels.Text, () => hud.ShowKeyLabels, shown => hud.ShowKeyLabels = shown));
        details.AddChild(HudSwitch(Tx.show_chat.Text, () => hud.ShowChat, shown => hud.ShowChat = shown));
        details.AddChild(Tip(Check(Tx.show_minimap.Text, options.Minimap, v => options.Minimap = v),
            Tx.drag_the_map_to_look_around_drag.Text));
        details.AddChild(Tip(Check(Tx.show_compass.Text, options.Compass, v => options.Compass = v), Tx.space_helmets_have_a_compass.Text));
        details.AddChild(PageLink(Tx.chat.Text, Tx.chat_placement_and_highlights.Text));
        AddInteractionRows(Group(ui, "hud.interaction", Tx.menus_and_interaction.Text, true), options);
        var dock = new VBoxContainer();
        ui.AddChild(dock);
        // Keep the saved fold choice from the former docked group.
        AddDockedRows(Group(dock, "interface.docked", Tx.docked_layout.Text, false), hud);
        _refreshHandSettings += () => dock.Visible = Docked();
        AddHintRows(Group(ui, "hud.hints", Tx.hints.Text, false), options);
        AddOpacityRows(Group(ui, "hud.opacity", Tx.opacity.Text, false), options);
    }

    private static Label HudNote(string text)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    private CheckButton HudSwitch(string title, Func<bool> read, Action<bool> set)
    {
        CheckButton button = Check(title, read(), set);
        _refreshHandSettings += () => button.SetPressedNoSignal(read());
        return button;
    }

    private Control HudPair(string title, string first, string second, Func<bool> read, Action<bool> set, bool label = false)
    {
        var row = new HBoxContainer();
        if (label)
            row.AddChild(new Label { Text = title, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (bool choice in new[] { false, true })
        {
            var button = new Button { Text = choice ? second : first, ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.AddThemeFontSizeOverride("font_size", 16);
            button.Pressed += () => Apply(() => set(choice));
            _refreshHandSettings += () => button.SetPressedNoSignal(read() == choice);
            row.AddChild(button);
        }
        Describe(row, title, () => Loc.T(first) + " / " + Loc.T(second));
        return row;
    }

    private void AddDockedRows(VBoxContainer ui, HudOptions hud)
    {
        ui.AddChild(Tip(Choice(Tx.centre_the_view_in.Text, new[] { (Tx.free_space.Text, (int)ViewCentring.Free), (Tx.screen_middle.Text, (int)ViewCentring.Screen) },
            (int)hud.ViewCentre, v => hud.ViewCentre = (ViewCentring)v),
            Tx.free_space_centres_the_view_the_crosshai.Text));
        ui.AddChild(Tip(Choice(Tx.equipment_inspection_strip_menu.Text, new[]
        {
            (Tx.layout_default.Text, 0), (Tx.in_the_inventory.Text, 1), (Tx.separate_window.Text, 2)
        }, hud.StripMenu switch { null => 0, StripMenuView.Inventory => 1, _ => 2 },
            v => hud.StripMenu = v switch { 1 => StripMenuView.Inventory, 2 => StripMenuView.Tg, _ => null }),
            Tx.where_another_characters_worn_equipment.Text));

        var locked = Check(Tx.lock_resize_grips.Text, hud.PanesLocked, v => hud.PanesLocked = v);
        ui.AddChild(locked);
        RefreshDockControls += () => locked.SetPressedNoSignal(hud.PanesLocked);
        var reset = new Button { Text = Tx.reset_pane_positions_and_order.Text };
        reset.Pressed += () => Apply(() => hud.Arrangement.Reset());
        ui.AddChild(reset);
    }

    private void AddLayoutSizes(VBoxContainer page, PlayOptions options, VBoxContainer details)
    {
        HudOptions hud = options.Hud;
        var size = Tip(Choice(Tx.hand_box_size.Text, new[]
        {
            (Tx.active_larger.Text, (int)HandsArrangement.Split), (Tx.nearly_even.Text, (int)HandsArrangement.Together)
        }, (int)hud.HandBoxSize(false), value => ChangeSize(() => hud.SlotHandSize = (HandsArrangement)value)),
            Tx.choose_how_much_larger_the_active_hand.Text);
        details.AddChild(size);

        var dock = new VBoxContainer();
        page.AddChild(dock);
        var ui = Group(dock, "sizes.docked", Tx.docked_icons_and_pane_heights.Text, false);
        ui.AddChild(Choice(Tx.status_icon_size.Text, new[]
        {
            (Tx.compact.Text, (int)VitalsSize.Compact), (Tx.normal.Text, (int)VitalsSize.Normal), (Tx.large.Text, (int)VitalsSize.Large)
        }, (int)hud.VitalsSize, v => ChangeSize(() => hud.VitalsSize = (VitalsSize)v)));
        AddHeight(ui, Tx.map_pane_height.Text, () => hud.MapHeightPercent, value =>
        {
            if (DockMapHeightChanged is { } resize)
                resize(value);
            else
                hud.MapHeightPercent = value;
        });
        AddHeight(ui, Tx.status_pane_height.Text, () => hud.StatusHeightPercent, v => hud.StatusHeightPercent = v);
        var chatHeight = new VBoxContainer();
        ui.AddChild(chatHeight);
        AddHeight(chatHeight, Tx.chat_pane_height.Text, () => hud.ChatHeightPercent, v => hud.ChatHeightPercent = v);
        _refreshHandSettings += () =>
        {
            var visible = SettingsLayout.SizeControls(options);
            size.Visible = visible.HandBox;
            size.GetChild<OptionButton>(1).Selected = hud.HandBoxSize(false) == HandsArrangement.Split ? 0 : 1;
            dock.Visible = visible.Docked;
            chatHeight.Visible = visible.ChatHeight;
        };
    }

    private CheckButton ShortcutTick(HudOptions hud, TgKeyButton key, string text)
        => HudSwitch(text, () => !hud.KeyButtonsHidden.Contains(key), on =>
        {
            if (on)
                hud.KeyButtonsHidden.Remove(key);
            else
                hud.KeyButtonsHidden.Add(key);
        });

    // a pane's share of the bar, percent (0 is automatic), and a button for automatic; a divider dragged elsewhere moves the slider (RefreshDockOptions)
    private void AddHeight(VBoxContainer ui, string label, Func<int> read, Action<int> set)
    {
        void Resize(int value) => ChangeSize(() => { set(value); RefreshDockOptions(); });
        Control row = Slider(label, 0, 100, 1, read(), value => Resize((int)value), "%");
        HSlider slider = row.GetChild<HSlider>(1);
        var automatic = new Button { Text = Tx.automatic.Text, TooltipText = Tx.fit_this_pane_automatically.Text };
        automatic.Pressed += () => Apply(() => Resize(0));
        row.AddChild(automatic);
        row.TooltipText = Tx.manual_height_requests_a_share_of_the.Text;
        RefreshDockControls += () =>
        {
            bool was = _building;
            _building = true;
            slider.Value = read();
            _building = was;
        };
        ui.AddChild(row);
    }
}
