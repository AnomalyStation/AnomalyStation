namespace Anomaly.Client.Shared;

/// <summary>The Settings pages share space with their preview only when both can be read.</summary>
public readonly record struct SettingsLayout(int PageWidth, bool ShowPage, bool ShowPreview)
{
    public const int MinimumWidth = 340, MinimumHeight = 300;
    private const int DefaultMaxWidth = 1500, DefaultMaxHeight = 950, ContentLimit = 960;

    // Bound the text and switches inside a pane, independently of the window and preview divider.
    public static (int Left, int Right) PageInsets(int paneWidth)
    {
        int space = Math.Max(0, paneWidth - ContentLimit);
        return (space / 2, space - space / 2);
    }

    // WindowChrome saves moves and resizes separately. A legacy position can belong to the old
    // 600 x 620 window, so constrain the displayed rectangle after resolving both halves.
    public static (float X, float Y, float Width, float Height, float Scale) Window(
        PlayOptions options, float screenWidth, float screenHeight, float scale = 1,
        float minWidth = MinimumWidth, float minHeight = MinimumHeight)
    {
        scale = Math.Min(scale, Math.Min(screenWidth / minWidth, screenHeight / minHeight));
        float availableWidth = screenWidth / scale, availableHeight = screenHeight / scale;
        float width = Math.Min(DefaultMaxWidth, availableWidth * 0.94f);
        float height = Math.Min(DefaultMaxHeight, availableHeight * 0.94f);
        if (options.WindowSizes.TryGetValue("settings", out var size))
        {
            // the saved size is the one seen on the screen (WindowChrome's grip): the window's own is that over its scale
            var saved = options.WindowOnScreen(size.Width, size.Height, screenWidth, screenHeight);
            width = (float)saved.X / scale;
            height = (float)saved.Y / scale;
        }
        width = Math.Clamp(width, minWidth, Math.Max(minWidth, availableWidth));
        height = Math.Clamp(height, minHeight, Math.Max(minHeight, availableHeight));
        float right = Math.Max(0, screenWidth - width * scale);
        float bottom = Math.Max(0, screenHeight - height * scale);
        if (!options.WindowPositions.TryGetValue("settings", out var position))
            return (right / 2, bottom / 2, width, height, scale);
        var at = options.WindowOnScreen(position.X, position.Y, screenWidth, screenHeight);
        return (Math.Clamp((float)at.X, 0, right), Math.Clamp((float)at.Y, 0, bottom), width, height, scale);
    }

    public const int SplitThreshold = 1000, GripWidth = 16, MinimumPane = 400;
    public const int TabHeight = 34, TabGap = 4;
    public bool Split => ShowPage && ShowPreview;

    public static bool HasPreview(string page) => page is "HUD" or "Sizes" or "Controls";

    public static (bool HandBox, bool Docked, bool ChatHeight) SizeControls(PlayOptions options)
    {
        bool docked = options.Hud.Layout == HudLayoutKind.Docked;
        return (!docked, docked, docked && options.Hud.DockChatShown);
    }

    // Each highlight flag has its own label and binding, shared by the rule editor and its guidebook entry.
    public readonly record struct HighlightSwitch(string Label, string Tip, Func<HighlightSetting, bool> Read, Action<HighlightSetting, bool> Write);

    public static IReadOnlyList<HighlightSwitch> HighlightSwitches { get; } = new HighlightSwitch[]
    {
        new("Enabled", "Use this highlight rule.", s => s.Enabled, (s, v) => s.Enabled = v),
        new("Whole message", "Highlight the whole message on a match.", s => s.WholeMessage, (s, v) => s.WholeMessage = v),
        new("Exact", "Match whole words only. Punctuation is unsupported. Regular expressions override this option.", s => s.MatchWord, (s, v) => s.MatchWord = v),
        new("Case", "Match upper and lower case exactly.", s => s.MatchCase, (s, v) => s.MatchCase = v),
        new("Sound", "Play a sound on a match.", s => s.PlaySound, (s, v) => s.PlaySound = v),
    };

    // Let the flow container wrap measured, translated labels. Beyond this height only the tabs scroll.
    public static int NavigationLimit(int windowHeight)
    {
        int rows = Math.Clamp((windowHeight / 3 + TabGap) / (TabHeight + TabGap), 2, 4);
        return rows * (TabHeight + TabGap) - TabGap;
    }

    public static float ShareAfterDrag(int width, float requestedPageWidth)
    {
        int available = width - GripWidth;
        return width < SplitThreshold ? 0.5f : Math.Clamp(requestedPageWidth, MinimumPane, available - MinimumPane) / available;
    }

    public static SettingsLayout For(int width, bool hasPreview, bool previewOnly, float pageShare = 0.5f, bool hideWidePreview = false)
    {
        if (!hasPreview)
            return new(0, true, false);
        if (width < SplitThreshold)
            return new(0, !previewOnly, previewOnly);
        if (hideWidePreview && !previewOnly)
            return new(0, true, false);
        // Clamp the displayed width only. A narrower window must not rewrite the player's preferred share.
        int available = width - GripWidth;
        return new(Math.Clamp((int)MathF.Round(available * pageShare), MinimumPane, available - MinimumPane), true, true);
    }

    // Older profiles use one choice for both placement and hand size. Keep the size when moving hands.
    public static void PlaceHands(HudOptions hud, HandsArrangement placement)
    {
        if (hud.Hands == placement)
            return;
        hud.SlotHandSize ??= hud.Hands;
        hud.Hands = placement;
    }

    // DEVIATION(DV1098): keep the original HUD reset scope when moving advanced controls onto HUD.
    public static void ResetHud(PlayOptions options)
    {
        HudOptions hud = options.Hud;
        options.Theme = UiTheme.GraphiteEmber;
        hud.Layout = HudLayoutKind.Upstream;
        hud.BarSide = DockSide.Right;
        hud.ActionBar = hud.ActionRow = true;
        hud.UpstreamEquipment = true;
        hud.DockEquipment = true;
        PlaceHands(hud, HandsArrangement.Together);
        hud.DockHands = HandsArrangement.Together;
        hud.WornOpen = hud.WornTab = false;
        hud.DockWornTab = true;
        hud.KeyButtons = hud.ShowStatusShortcuts = true;
        hud.KeyButtonsHidden.Clear();
        hud.ShowChat = hud.ShowKeyLabels = true;
    }
}
