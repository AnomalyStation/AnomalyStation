using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Theme;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    private Control _titleBar;
    private int _menuText;
    private int _fonts;
    private float _raster;

    // DV740: the interface theme, under Theme; Classic is the game's own look
    partial void AddThemeRows(VBoxContainer ui, PlayOptions options)
    {
        (string, int)[] themes = Enum.GetValues<UiTheme>().Select(t => (InterfaceColors.TitleOf(t), (int)t)).ToArray();
        Control row = Choice(Tx.interface_theme.Text, themes, (int)options.Theme, v => options.Theme = (UiTheme)v);
        var pick = row.GetChild<OptionButton>(1);
        _refreshHandSettings += () => pick.Selected = Array.FindIndex(themes, theme => theme.Item2 == (int)options.Theme);
        ui.AddChild(Tip(row,
            Tx.the_colours_of_the_interface_settings_th.Text));
    }

    // DV740: Settings' own panel, title bar, tabs, buttons and switches in the theme, at once when it changes
    private void ApplyInterfaceTheme()
    {
        if (_titleBar == null)
            return;
        AddThemeStyleboxOverride("panel", PanelStyle.Dark(1f, InterfaceThemes.Current));
        MenuStyle.Restyle(_titleBar, InterfaceThemes.Current);
        HudSizes sizes = _options.Sizes;
        _menuText = sizes.MenuText;
        _fonts = MenuStyle.FontsVersion;
        _raster = MenuStyle.RasterScale;
        Theme = (Theme)MenuStyle.ThemeFor(InterfaceThemes.Current, sizes).Duplicate(false);
        MenuStyle.ApplyText(_titleBar, sizes);
        MenuStyle.ApplyText(_categoryStrip, sizes);
        MenuStyle.ApplyText(_settingsColumn, sizes);
        MenuStyle.ApplyText(_previewHeading, sizes);
        MenuStyle.ApplyText(_samplesHeading, sizes);
        StyleNavigation();
    }

    internal void RefreshMenuText()
    {
        if (_menuText == _options.Sizes.MenuText && _fonts == MenuStyle.FontsVersion && Mathf.IsEqualApprox(_raster, MenuStyle.RasterScale))
            return;
        ApplyInterfaceTheme();
        FitSettingRows();
        // Reflow in place, keeping the active slider or reset button in view when rows wrap.
        Callable.From(() =>
        {
            if (!IsVisibleInTree())
                return;
            PlaceSettings();
            Control focus = GetViewport().GuiGetFocusOwner();
            if (focus != null && _settingsPages[_settingsPage] is ScrollContainer scroll && scroll.IsAncestorOf(focus))
                scroll.EnsureControlVisible(focus);
        }).CallDeferred();
    }

    public override void _EnterTree()
    {
        InterfaceThemes.Changed += ApplyInterfaceTheme;
        ApplyInterfaceTheme();
    }

    public override void _ExitTree() => InterfaceThemes.Changed -= ApplyInterfaceTheme;
}
