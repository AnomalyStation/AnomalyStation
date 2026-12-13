namespace Anomaly.Client.Shared;

/// <summary>Base pixels at the preview resolution, before per-icon presets and layout constraints such as a manually resized dock pane.</summary>
internal readonly record struct HudSizeReadout(int Actions, int Inventory, int Minimap, int Chat)
{
    public static int ChatPixels(PlayOptions options, float height, bool docked, bool window = false)
    {
        float pixels = options.ChatTextPixels(height, docked, window);
        // Match ChatChrome.Fit's minimum window scale and ChatLines' integer drawing size.
        return docked || window
            ? (int)MathF.Round(Math.Max(ChatChrome.LogFontSize * 0.5f, pixels), MidpointRounding.AwayFromZero)
            : Math.Max(1, (int)MathF.Round(pixels));
    }

    public static HudSizeReadout For(PlayOptions options, int height)
    {
        HudMetrics metrics = options.HudMetricsAt(height * 16f / 9f, height);
        bool docked = options.Hud.Layout == HudLayoutKind.Docked;
        bool window = ChatPlacement.UsesWindow(options.Hud);
        float map = docked ? 360f : MinimapLayout.BaseSide * options.MinimapSizePercent / 100f;
        static int Pixels(float size) => Math.Max(1, (int)MathF.Round(size, MidpointRounding.AwayFromZero));
        return new HudSizeReadout(
            Pixels(UiTokens.HotbarSlot * UiTokens.ActionsUnit(metrics)),
            Pixels(UiTokens.HotbarSlot * UiTokens.BarUnit(metrics)),
            Pixels(map * UiTokens.MinimapUnit(metrics)),
            ChatPixels(options, height, docked: !window, window: window));
    }
}
