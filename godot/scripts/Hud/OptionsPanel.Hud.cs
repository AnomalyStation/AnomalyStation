using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;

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

        Section(ui, I18n.T("HUD layout"), () =>
        {
            ui.AddChild(Tip(HudPair(I18n.T("HUD layout"), I18n.T("Upstream"), I18n.T("Docked"), Docked,
                dock => hud.Layout = dock ? HudLayoutKind.Docked : HudLayoutKind.Upstream),
                I18n.T("Docked puts the map, Info and Status in a side bar. Chat can stay in the bar or float. In cursor mode, drag headers to move panes and dividers to resize them.")));
            _dockFallback = HudNote(I18n.T("Docked needs more room at this HUD scale. Using the Upstream arrangement until it fits."));
            _dockFallback.Visible = false;
            ui.AddChild(_dockFallback);
            var side = HudPair(I18n.T("Dock side"), I18n.T("Left"), I18n.T("Right"),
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

        var abilities = Group(ui, "hud.abilities", I18n.T("Abilities"), true);
        abilities.AddChild(Tip(HudSwitch(I18n.T("Top action bar"), () => hud.ActionBar, v => hud.ActionBar = v),
            I18n.T("The keys and actions menu still work with the bar hidden.")));
        abilities.AddChild(HudNote(I18n.T("Emotes, spells and item abilities.")));
        var empty = HudSwitch(I18n.T("Show empty action slots"), () => hud.ActionRow, v => hud.ActionRow = v);
        var indent = new MarginContainer();
        indent.AddThemeConstantOverride("margin_left", 16);
        indent.AddChild(_keyTipRows.ActionRow = Tip(empty, ActionRowTip(options.Bindings)));
        abilities.AddChild(indent);
        _refreshHandSettings += () => empty.Disabled = !hud.ActionBar;

        var bottom = Group(ui, "hud.bottom", I18n.T("Bottom row"), true);
        bottom.AddChild(Tip(HudSwitch(I18n.T("Equipment slots"), () => hud.RowFor(false).Equipment, shown =>
        {
            if (Docked())
                hud.DockEquipment = shown;
            else
                hud.UpstreamEquipment = shown;
        }), I18n.T("Hiding slots keeps their shortcuts.")));
        bottom.AddChild(HudNote(I18n.T("Suit storage, ID, worn belt, back and pockets.")));
        bottom.AddChild(Tip(HudPair(I18n.T("Hand placement"), I18n.T("Together"), I18n.T("Split"),
            () => (Docked() ? hud.DockHands : hud.Hands) == HandsArrangement.Split, split =>
            {
                var placement = split ? HandsArrangement.Split : HandsArrangement.Together;
                if (Docked())
                    hud.DockHands = placement;
                else
                    SettingsLayout.PlaceHands(hud, placement);
            }, true), I18n.T("Put both hands in the middle or one at each end. Docked keeps them together when there are no surrounding slots.")));
        bottom.AddChild(HudSwitch(I18n.T("Wearables button"), () => hud.WornTabShown, shown =>
        {
            if (Docked())
                hud.DockWornTab = shown;
            else
                hud.WornTab = shown;
        }));
        Label wear = HudNote("");
        bottom.AddChild(wear);
        var headset = new Button { Text = I18n.T("Try the headset menu →"), Flat = true };
        headset.Pressed += () =>
        {
            SetPreviewOnly(true);
            OpenHeadsetPreview();
        };
        bottom.AddChild(headset);
        _refreshHandSettings += () =>
        {
            wear.Text = !hud.WornTabShown ? I18n.T("Show the bag at the bottom left of this HUD.")
                : hud.WornOpen ? I18n.T("Click the bottom-left bag again to close worn slots.")
                : I18n.T("Click the bottom-left bag in cursor mode to show clothing.");
        };

        var details = Group(ui, "hud.details", I18n.T("Details"), true);
        details.AddChild(HudSwitch(I18n.T("Show status shortcuts"), () => Docked() ? hud.KeyButtons : hud.ShowStatusShortcuts, shown =>
        {
            if (Docked())
                hud.KeyButtons = shown;
            else
                hud.ShowStatusShortcuts = shown;
        }));
        var dockOptions = new VBoxContainer();
        details.AddChild(dockOptions);
        var ticks = Group(dockOptions, "hud.shortcuts", I18n.T("Choose Docked shortcuts"), false);
        (TgKeyButton Key, string Text)[] shortcuts =
        {
            (TgKeyButton.Run, I18n.T("Run / walk")), (TgKeyButton.Pull, I18n.T("Pull")), (TgKeyButton.Throw, I18n.T("Throw")),
            (TgKeyButton.Rest, I18n.T("Rest")), (TgKeyButton.Resist, I18n.T("Resist")), (TgKeyButton.Drop, I18n.T("Drop")),
            (TgKeyButton.Swap, I18n.T("Swap hands")),
        };
        foreach ((TgKeyButton key, string text) in shortcuts)
        {
            var tick = ShortcutTick(hud, key, text);
            ticks.AddChild(tick);
            _refreshHandSettings += () => tick.Disabled = !hud.KeyButtons;
        }
        _describeGroup = I18n.T("Details");
        dockOptions.AddChild(Tip(ShortcutTick(hud, TgKeyButton.FloorChanger, I18n.T("Show floor changer")),
            I18n.T("The floor button appears above body targeting where the server offers it, even with status shortcuts hidden.")));
        _refreshHandSettings += () => dockOptions.Visible = Docked();
        details.AddChild(HudSwitch(I18n.T("Show key labels"), () => hud.ShowKeyLabels, shown => hud.ShowKeyLabels = shown));
        details.AddChild(HudSwitch(I18n.T("Show chat"), () => hud.ShowChat, shown => hud.ShowChat = shown));
        details.AddChild(Tip(Check(I18n.T("Show minimap"), options.Minimap, v => options.Minimap = v),
            I18n.T("Drag the map to look around, drag the edge to move it and use the wheel to zoom.")));
        details.AddChild(Tip(Check(I18n.T("Show version line"), options.ShowVersionLine, v => options.ShowVersionLine = v),
            I18n.T("Show the build name and stamp in the corner. The window title and log always keep them.")));
        details.AddChild(PageLink("Chat", I18n.T("Chat placement and highlights →")));
        AddInteractionRows(Group(ui, "hud.interaction", I18n.T("Menus and interaction"), true), options);
        var dock = new VBoxContainer();
        ui.AddChild(dock);
        // Keep the saved fold choice from the former docked group.
        AddDockedRows(Group(dock, "interface.docked", I18n.T("Docked layout"), false), hud);
        _refreshHandSettings += () => dock.Visible = Docked();
        AddHintRows(Group(ui, "hud.hints", I18n.T("Hints"), false), options);
        AddOpacityRows(Group(ui, "hud.opacity", I18n.T("Opacity"), false), options);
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
        Describe(row, title, () => first + " / " + second);
        return row;
    }

    private void AddDockedRows(VBoxContainer ui, HudOptions hud)
    {
        ui.AddChild(Tip(Choice(I18n.T("Centre the view in"), new[] { (I18n.T("Free space"), (int)ViewCentring.Free), (I18n.T("Screen middle"), (int)ViewCentring.Screen) },
            (int)hud.ViewCentre, v => hud.ViewCentre = (ViewCentring)v),
            I18n.T("Free space centres the view, the crosshair and the wheels in what the bar leaves. Screen middle keeps them on the screen's middle, and the bar covers the view's edge.")));
        ui.AddChild(Tip(Choice(I18n.T("Equipment inspection (strip menu)"), new[]
        {
            (I18n.T("Layout default"), 0), (I18n.T("In the inventory"), 1), (I18n.T("Separate window"), 2)
        }, hud.StripMenu switch { null => 0, StripMenuView.Inventory => 1, _ => 2 },
            v => hud.StripMenu = v switch { 1 => StripMenuView.Inventory, 2 => StripMenuView.Tg, _ => null }),
            I18n.T("Where another character's worn equipment opens. The layout default is a separate window in Docked and the inventory in Upstream.")));

        var locked = Check(I18n.T("Lock resize grips"), hud.PanesLocked, v => hud.PanesLocked = v);
        ui.AddChild(locked);
        RefreshDockControls += () => locked.SetPressedNoSignal(hud.PanesLocked);
        var reset = new Button { Text = I18n.T("Reset pane positions and order") };
        reset.Pressed += () => Apply(() => hud.Arrangement.Reset());
        ui.AddChild(reset);
    }

    private void AddLayoutSizes(VBoxContainer page, PlayOptions options, VBoxContainer details)
    {
        HudOptions hud = options.Hud;
        var size = Tip(Choice(I18n.T("Hand box size"), new[]
        {
            (I18n.T("Active larger"), (int)HandsArrangement.Split), (I18n.T("Nearly even"), (int)HandsArrangement.Together)
        }, (int)hud.HandBoxSize(false), value => ChangeSize(() => hud.SlotHandSize = (HandsArrangement)value)),
            I18n.T("Choose how much larger the active hand looks when using equipment keys."));
        details.AddChild(size);

        var dock = new VBoxContainer();
        page.AddChild(dock);
        var ui = Group(dock, "sizes.docked", I18n.T("Docked icons and pane heights"), false);
        ui.AddChild(Choice(I18n.T("Status icon size"), new[]
        {
            (I18n.T("Compact"), (int)VitalsSize.Compact), (I18n.T("Normal"), (int)VitalsSize.Normal), (I18n.T("Large"), (int)VitalsSize.Large)
        }, (int)hud.VitalsSize, v => ChangeSize(() => hud.VitalsSize = (VitalsSize)v)));
        AddHeight(ui, I18n.T("Map pane height"), () => hud.MapHeightPercent, value =>
        {
            if (DockMapHeightChanged is { } resize)
                resize(value);
            else
                hud.MapHeightPercent = value;
        });
        AddHeight(ui, I18n.T("Status pane height"), () => hud.StatusHeightPercent, v => hud.StatusHeightPercent = v);
        var chatHeight = new VBoxContainer();
        ui.AddChild(chatHeight);
        AddHeight(chatHeight, I18n.T("Chat pane height"), () => hud.ChatHeightPercent, v => hud.ChatHeightPercent = v);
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
        var automatic = new Button { Text = I18n.T("Automatic"), TooltipText = I18n.T("Fit this pane automatically.") };
        automatic.Pressed += () => Apply(() => Resize(0));
        row.AddChild(automatic);
        row.TooltipText = I18n.T("Manual height requests a share of the bar. Available room can limit the result.");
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
