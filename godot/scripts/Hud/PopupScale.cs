using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Play;

namespace Anomaly.Client.Hud;

/// <summary>
/// Godot's own popups are windows of their own, so the scale of the panel they open from does not reach them, and they kept the theme's
/// 16 px on every screen: this autoload sizes them for the screen. The built-in tooltip (any control's TooltipText: the settings, the tgui
/// windows, the editor) is one Label that never wraps; Godot sets its text before it adds it to the tree, so its size and line breaks are
/// set here, before the tooltip's panel takes its size. A PopupMenu (every dropdown and right-click menu) takes its size each time it opens.
/// </summary>
public partial class PopupScale : Node
{
    /// <summary>The widest a tooltip's line gets, in pixels at a scale of 1.</summary>
    private const float MaxWidth = 420f;

    public override void _Ready() => GetTree().NodeAdded += OnNodeAdded;

    /// <summary>The popups' scale on a screen <paramref name="height"/> pixels high: the windows' default scale, never below 1 (1.7 at 2160).</summary>
    public static float For(float height) => Math.Max(1f, Defaults.WindowScaleFor(height));

    private static readonly PlayOptions Defaults = new();

    /// <summary>The meta a theme carries when its sizes are already in screen pixels (the map editor's): menus under it are not scaled again.</summary>
    public const string SizedForScreen = "sized_for_screen";

    private static float Current(Node node) => For(node.GetTree().Root.GetVisibleRect().Size.Y);

    private static bool UnderSizedTheme(Node node)
    {
        for (; node != null; node = node.GetParent())
        {
            Theme theme = node switch { Control c => c.Theme, Window w => w.Theme, _ => null };
            if (theme != null && theme.HasMeta(SizedForScreen))
                return true;
        }
        return false;
    }

    private static void OnNodeAdded(Node node)
    {
        if (node is Label label && label.ThemeTypeVariation == "TooltipLabel" && !string.IsNullOrEmpty(label.Text))
        {
            float scale = Current(label);
            int size = Mathf.RoundToInt(label.GetThemeFontSize("font_size") * scale);
            label.AddThemeFontSizeOverride("font_size", size);
            Font font = label.GetThemeFont("font");
            if (font != null)
                label.Text = TextWrap.Wrap(label.Text, MaxWidth * scale, s => font.GetStringSize(s, HorizontalAlignment.Left, -1, size).X);
        }
        else if (node is PopupMenu menu)
        {
            int baseSize = 0; // the theme's own size, read at the first opening (a menu's theme may come after it is made)
            menu.AboutToPopup += () =>
            {
                if (UnderSizedTheme(menu))
                    return;
                if (baseSize == 0)
                    baseSize = menu.GetThemeFontSize("font_size");
                // Godot scales a popup by the scale of the control it opens from (Settings' and the tgui windows' own, after this signal):
                // only what that scale leaves of the screen's is added here
                float owner = menu.GetParent() is CanvasItem item ? item.GetGlobalTransformWithCanvas().Scale.Y : 1f;
                menu.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(baseSize * Math.Max(1f, Current(menu) / Math.Max(0.01f, owner))));
            };
        }
    }
}
