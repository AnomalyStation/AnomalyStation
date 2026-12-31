using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Interface;

namespace Anomaly.Client.Hud;

// Shared row builders for the HUD and Sizes pages. Keep the old group IDs for saved fold choices.
public partial class OptionsPanel
{
    partial void AddThemeRows(VBoxContainer ui, PlayOptions options);
    partial void AddHudRows(VBoxContainer ui, PlayOptions options);

    // a heading and the rows under it; the heading hides when there are none
    private void Section(VBoxContainer ui, string title, Action rows)
    {
        _describeGroup = title; // the guidebook's Settings page (OptionsPanel.Guidebook.cs)
        Label heading = Heading(title);
        ui.AddChild(heading);
        int before = ui.GetChildCount();
        rows();
        heading.Visible = ui.GetChildCount() > before;
    }

    private event Action BaseSizesChanged;

    private void RefreshBaseSizes()
    {
        bool was = _building;
        _building = true;
        try
        {
            BaseSizesChanged?.Invoke();
        }
        finally
        {
            _building = was;
        }
    }

    // Slider still updates its displayed value on reset. Suppress writing it back during the refresh.
    private Control BaseSlider(string title, int min, int max, int step, Func<int> read, Action<int> set, string unit)
    {
        Control row = Slider(title, min, max, step, read(), value => ChangeSize(() => set((int)value)), unit);
        HSlider slider = row.GetChild<HSlider>(1);
        BaseSizesChanged += () => slider.Value = read();
        return row;
    }

    private void AddBaseSizes(VBoxContainer parts, PlayOptions options)
    {
        Label note = HudNote("");
        void Explain() => note.Text = !options.Sizes.Calibrated
            ? Tx.your_earlier_settings_supply_the_base_si.Text
            : Tx.sizes_applies_percentages_on_top_of_thes.Text;
        Explain();
        BaseSizesChanged += Explain;
        parts.AddChild(note);
        parts.AddChild(BaseSlider(Tx.hud_scale.Text, PlayOptions.MinUiScale, PlayOptions.MaxUiScale, 5,
            () => options.UiScalePercent, v => options.UiScalePercent = v, "%"));
        parts.AddChild(BaseSlider(Tx.hands_and_equipment_bottom.Text, PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.BarScalePercent, v => options.BarScalePercent = v, "%"));
        parts.AddChild(BaseSlider(Tx.action_buttons_top_left.Text, PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.ActionsScalePercent, v => options.ActionsScalePercent = v, "%"));
        parts.AddChild(Tip(BaseSlider(Tx.minimap_size.Text, 50, 300, 10, () => options.MinimapSizePercent, v => options.MinimapSizePercent = v, "%"),
            Tx.sizes_the_floating_map_the_docked_map.Text));
    }

    private void AddDetailSizes(VBoxContainer page, PlayOptions options)
    {
        var details = Group(page, "sizes.details", Tx.crosshair_tooltips_minimap_text_and_dev.Text, false, out var expand);
        details.AddChild(BaseSlider(Tx.crosshair_size.Text, 50, 400, 10, () => options.CrosshairScalePercent, v => options.CrosshairScalePercent = v, "%"));
        details.AddChild(BaseSlider(Tx.tooltip_beside_the_cursor.Text, PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.TipScalePercent, v => options.TipScalePercent = v, "%"));
        details.AddChild(BaseSlider(Tx.minimap_text_size.Text, 50, 400, 10, () => options.MinimapTextPercent, v => options.MinimapTextPercent = v, "%"));
        details.AddChild(BaseSlider(Tx.compass_size.Text, 50, 300, 10, () => options.CompassSizePercent, v => options.CompassSizePercent = v, "%"));
        var developer = BaseSlider(Tx.dev_windows_scale.Text, 50, 400, 10, () => options.DevUiScalePercent, v => options.DevUiScalePercent = v, "%");
        details.AddChild(developer);
        _developerSizeLink = SizeLink(Tx.developer_window_size.Text, expand, developer);

        var status = Group(page, "sizes.status", Tx.status_and_indicators.Text, false);
        (string Text, Func<int> Read, Action<int> Set)[] partScales =
        {
            (Tx.character_status_bottom_right.Text, () => options.VitalsScalePercent, v => options.VitalsScalePercent = v),
            (Tx.buttons_bottom_right.Text, () => options.CornerScalePercent, v => options.CornerScalePercent = v),
            (Tx.status_effects_right.Text, () => options.AlertsScalePercent, v => options.AlertsScalePercent = v),
            (Tx.ping_and_fps_top_right.Text, () => options.StatsScalePercent, v => options.StatsScalePercent = v),
        };
        foreach ((string text, Func<int> read, Action<int> set) in partScales)
            status.AddChild(BaseSlider(text, PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5, read, set, "%"));
        AddBaseSizes(Group(page, "interface.base", Tx.advanced_hud_base_sizes.Text, false), options);
    }

    private void AddInteractionRows(VBoxContainer ui, PlayOptions options)
    {
        ui.AddChild(Tip(Check(Tx.show_right_click_actions_as_a_list.Text, options.InventoryList, v => options.InventoryList = v),
            Tx.hold_right_click_in_the_world_or.Text));
        HudOptions hud = options.Hud;
        bool Docked() => hud.Layout == HudLayoutKind.Docked;
        Control containers = Choice(Tx.open_containers.Text,
            new[] { (Tx.in_the_inventory.Text, (int)ContainerView.Inventory), (Tx.compact_panel.Text, (int)ContainerView.Compact) },
            (int)hud.ContainersShown, v =>
            {
                if (Docked())
                    hud.DockContainers = (ContainerView)v;
                else
                    hud.Containers = (ContainerView)v;
            });
        ui.AddChild(Tip(containers, Tx.show_contents_in_the_inventory_or_in.Text));
        _refreshHandSettings += () =>
            containers.GetChild<OptionButton>(1).Selected = hud.ContainersShown == ContainerView.Inventory ? 0 : 1;
    }

    private void AddOpacityRows(VBoxContainer ui, PlayOptions options)
    {
        ui.AddChild(Slider(Tx.windows_opacity.Text, 10, 100, 5, options.WindowOpacityPercent, v => options.WindowOpacityPercent = (int)v, "%"));
        ui.AddChild(Slider(Tx.hud_text_opacity_top_right_corner_camera.Text, 10, 100, 5, options.HudTextOpacityPercent, v => options.HudTextOpacityPercent = (int)v, "%"));
        ui.AddChild(Slider(Tx.wheel_opacity.Text, 10, 100, 5, options.RadialOpacityPercent, v => options.RadialOpacityPercent = (int)v, "%"));
    }
}
