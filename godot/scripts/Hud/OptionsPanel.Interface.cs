using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;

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
            ? I18n.T("Your earlier settings supply the base sizes. Sizes applies percentages on top. Reset sizes restores the new defaults.")
            : I18n.T("Sizes applies percentages on top of these base values. Reset sizes also restores the matching base values.");
        Explain();
        BaseSizesChanged += Explain;
        parts.AddChild(note);
        parts.AddChild(BaseSlider("HUD scale", PlayOptions.MinUiScale, PlayOptions.MaxUiScale, 5,
            () => options.UiScalePercent, v => options.UiScalePercent = v, "%"));
        parts.AddChild(BaseSlider("Hands and equipment (bottom)", PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.BarScalePercent, v => options.BarScalePercent = v, "%"));
        parts.AddChild(BaseSlider("Action buttons (top left)", PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.ActionsScalePercent, v => options.ActionsScalePercent = v, "%"));
        parts.AddChild(Tip(BaseSlider("Minimap size", 50, 300, 10, () => options.MinimapSizePercent, v => options.MinimapSizePercent = v, "%"),
            "Sizes the floating map. The docked map fills its pane. HUD scale applies to both."));
    }

    private void AddDetailSizes(VBoxContainer page, PlayOptions options)
    {
        var details = Group(page, "sizes.details", I18n.T("Crosshair, tooltips, minimap text and dev windows"), false, out var expand);
        details.AddChild(BaseSlider("Crosshair size", 50, 400, 10, () => options.CrosshairScalePercent, v => options.CrosshairScalePercent = v, "%"));
        details.AddChild(BaseSlider("Tooltip beside the cursor", PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5,
            () => options.TipScalePercent, v => options.TipScalePercent = v, "%"));
        details.AddChild(BaseSlider("Minimap text size", 50, 400, 10, () => options.MinimapTextPercent, v => options.MinimapTextPercent = v, "%"));
        var developer = BaseSlider("Dev windows scale", 50, 400, 10, () => options.DevUiScalePercent, v => options.DevUiScalePercent = v, "%");
        details.AddChild(developer);
        _developerSizeLink = SizeLink(I18n.T("Developer window size →"), expand, developer);

        var status = Group(page, "sizes.status", I18n.T("Status and indicators"), false);
        (string Text, Func<int> Read, Action<int> Set)[] partScales =
        {
            ("Character status (bottom right)", () => options.VitalsScalePercent, v => options.VitalsScalePercent = v),
            ("Buttons (bottom right)", () => options.CornerScalePercent, v => options.CornerScalePercent = v),
            ("Status effects (right)", () => options.AlertsScalePercent, v => options.AlertsScalePercent = v),
            ("Ping and FPS (top right)", () => options.StatsScalePercent, v => options.StatsScalePercent = v),
        };
        foreach ((string text, Func<int> read, Action<int> set) in partScales)
            status.AddChild(BaseSlider(text, PlayOptions.MinPartScale, PlayOptions.MaxPartScale, 5, read, set, "%"));
        AddBaseSizes(Group(page, "interface.base", I18n.T("Advanced HUD base sizes"), false), options);
    }

    private void AddInteractionRows(VBoxContainer ui, PlayOptions options)
    {
        ui.AddChild(Tip(Check(I18n.T("Show right-click actions as a list"), options.InventoryList, v => options.InventoryList = v),
            I18n.T("Hold right-click in the world or right-click an item in your inventory, Nearby or Things here. Click an action to choose it. Click outside or press Esc to cancel. Change the list size in Sizes.")));
        HudOptions hud = options.Hud;
        bool Docked() => hud.Layout == HudLayoutKind.Docked;
        Control containers = Choice(I18n.T("Open containers"),
            new[] { (I18n.T("In the inventory"), (int)ContainerView.Inventory), (I18n.T("Compact panel"), (int)ContainerView.Compact) },
            (int)hud.ContainersShown, v =>
            {
                if (Docked())
                    hud.DockContainers = (ContainerView)v;
                else
                    hud.Containers = (ContainerView)v;
            });
        ui.AddChild(Tip(containers, I18n.T("Show contents in the inventory or in a compact panel above the hands or in the dock. Esc closes the panel. Small screens use the inventory.")));
        _refreshHandSettings += () =>
            containers.GetChild<OptionButton>(1).Selected = hud.ContainersShown == ContainerView.Inventory ? 0 : 1;
    }

    private void AddOpacityRows(VBoxContainer ui, PlayOptions options)
    {
        ui.AddChild(Slider("Windows opacity", 10, 100, 5, options.WindowOpacityPercent, v => options.WindowOpacityPercent = (int)v, "%"));
        ui.AddChild(Slider("HUD text opacity (top right corner, camera mode)", 10, 100, 5, options.HudTextOpacityPercent, v => options.HudTextOpacityPercent = (int)v, "%"));
        ui.AddChild(Slider("Wheel opacity", 10, 100, 5, options.RadialOpacityPercent, v => options.RadialOpacityPercent = (int)v, "%"));
    }
}
