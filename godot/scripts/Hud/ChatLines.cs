using Godot;
using Anomaly.Client.Shared;

namespace Anomaly.Client.Hud;

/// <summary>
/// M4a P7 (D128, interaction.md 9): the feedback overlay (the chat is the chat window's): a balloon alert under the crosshair
/// (<see cref="BalloonModel"/>), tg's progress bars at the top middle, labelled, or an item's under its action button (over its target or under the crosshair it covered the mobs and items in the middle of the view; <see cref="ProgressBarLayout"/>), and the hovered thing's
/// name with its prompts (a key chip and the server's hint each, <see cref="KeyChips.Prompts"/>) at the crosshair's lower right (ui-overhaul.md section 6; the top right
/// before). The scene fills the fields each frame.
/// </summary>
public partial class ChatLines : Control
{
    public string Balloon { get; set; }

    public float BalloonAlpha { get; set; }

    /// <summary>The hovered thing's name over its prompts, or null when nothing is hovered.</summary>
    public string PromptName { get; set; }

    /// <summary>The hovered thing's prompt lines (<see cref="KeyChips.Prompts"/>).</summary>
    public List<PromptLine> Prompts { get; set; } = new();

    /// <summary>DV760: the options' hint opacity (a factor over the HUD text's) and text-only look, set by the scene every frame.</summary>
    public float PromptAlpha { get; set; } = 1f;

    public bool PromptTextOnly { get; set; }

    /// <summary>The screen the HUD is drawn on, with the options' HUD scale (the prompts' and the balloon's sizes, <see cref="UiTokens.Unit"/>), set by the scene every frame.</summary>
    public HudMetrics Metrics { get; set; } = new(1920, 1080, 1f);

    /// <summary>What the prompts stand beside, screen pixels: the screen's middle (the crosshair), or the free pointer in cursor mode.</summary>
    public Vector2 PromptAnchor { get; set; }

    /// <summary>How far right of <see cref="PromptAnchor"/> what is drawn there reaches (<see cref="Crosshair.Extent"/>, <see cref="KeyChips.PointerReach"/>): the prompts start past it.</summary>
    public float PromptReach { get; set; }

    /// <summary>The prompts end before this, screen pixels from the left (left of the vitals at the right edge and their chips, in the captured view; infinity: no limit), their text cut with an ellipsis.</summary>
    public float PromptRightEdge { get; set; } = float.PositiveInfinity;

    /// <summary>The progress bars placed this frame (<see cref="PlaceBars"/>).</summary>
    public List<PlacedBar> Bars { get; } = new();

    /// <summary>
    /// The size of the screentip, the balloon and the progress bars: twice P7's sizes times the options'
    /// HUD scale (the owner, 2026-10-09), set by the scene every frame.
    /// </summary>
    public float TextScale { get; set; } = 2f;

    private int Px(float px) => Math.Max(1, (int)Math.Round(px * TextScale));

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest; // HUD text is drawn 1:1 (MenuStyle): its pixel faces' whole-step scaling stays sharp
        Name = "Feedback";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private bool _drewSomething;

    // Redraws while there is something to show (and once more when it is gone).
    public override void _Process(double delta)
    {
        bool something = !string.IsNullOrEmpty(Balloon) || PromptName != null || Bars.Count > 0;
        if (something || _drewSomething)
            QueueRedraw();
        _drewSomething = something;
    }

    public override void _Draw()
    {
        Vector2 centre = GetViewportRect().Size / 2f;
        float k = TextScale;
        float u = UiTokens.Unit(Metrics);
        if (PromptName != null)
            DrawPrompts(MenuStyle.FontOf(FontRole.Screentips), UiTokens.TipUnit(Metrics));
        if (!string.IsNullOrEmpty(Balloon))
        {
            HudRect row = KeyChips.BalloonRow(Metrics);
            float bu = u * Metrics.TextGrowth;
            Text(MenuStyle.FontOf(FontRole.Balloons), new Vector2(row.Left, centre.Y + UiTokens.BalloonBaseline * bu), Balloon, MenuStyle.HudPixels(FontRole.Balloons, FontPx(UiTokens.BalloonFont, bu)), new Color(1f, 1f, 1f, BalloonAlpha), row.Width, BalloonAlpha, center: true);
        }
        // The bars (ProgressBarLayout, the owner, 2026-10-18): an item's under its action button at the top left, the others in a column at
        // the top edge's middle with a label and the percent above each, out of the view's middle.
        Font font = MenuStyle.FontOf(FontRole.ProgressBars);
        int barText = Px(ProgressBarLayout.FontSize);
        float barAscent = font.GetAscent(barText);
        var outlineColour = new Color(0, 0, 0, 0.85f);
        foreach (PlacedBar bar in Bars)
        {
            var back = new Rect2(bar.Bar.Left, bar.Bar.Top, bar.Bar.Width, bar.Bar.Height);
            float inset = Math.Max(1f, Mathf.Round(Math.Min(2 * k, back.Size.Y / 4)));
            DrawRect(back, new Color(0, 0, 0, 0.75f));
            var inner = back.Grow(-inset);
            DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * (float)Math.Clamp(bar.Fraction, 0, 1), inner.Size.Y)), new Color(0.35f, 0.9f, 0.4f));
            DrawRect(back, Colors.White, false, Math.Max(1f, Math.Min(1.5f * k, inset)));
            if (!string.IsNullOrEmpty(bar.Label))
            {
                var at = new Vector2(bar.LabelBox.Left, bar.LabelBox.Top + barAscent);
                MenuStyle.DrawOutline(this, font, at, bar.Label, HorizontalAlignment.Left, -1, barText, Px(4), outlineColour);
                DrawString(font, at, bar.Label, HorizontalAlignment.Left, -1, barText, Colors.White);
            }
            if (!string.IsNullOrEmpty(bar.Percent))
            {
                var at = new Vector2(bar.PercentBox.Left, bar.PercentBox.Top + barAscent);
                MenuStyle.DrawOutline(this, font, at, bar.Percent, HorizontalAlignment.Left, -1, barText, Px(4), outlineColour);
                DrawString(font, at, bar.Percent, HorizontalAlignment.Left, -1, barText, new Color(0.75f, 1f, 0.8f));
            }
        }
    }

    private static int FontPx(float referencePixels, float u) => Math.Max(1, (int)Math.Round(referencePixels * u));

    // The hovered thing's name, then a key chip and the server's hint per line, at the crosshair's lower right (KeyChips.PromptBlock), with the
    // HUD text's opacity (the options' HudTextOpacity, as the screentip had in the corner).
    private void DrawPrompts(Font font, float u)
    {
        float alpha = StatsCorner.TextAlpha * PromptAlpha;
        int nameSize = FontPx(UiTokens.PromptNameFont, u), textSize = FontPx(UiTokens.PromptFont, u), chipSize = FontPx(UiTokens.ChipFont, u);
        // DV760: a line without a key starts at the block's left; text only draws the key as plain text, without its chip
        float KeyWidth(string key) => key == null ? 0f : (PromptTextOnly ? font.GetStringSize(key, HorizontalAlignment.Left, -1, chipSize).X : ChipWidth(font, key, chipSize, u)) + UiTokens.PromptChipGap * u;
        float width = font.GetStringSize(PromptName, HorizontalAlignment.Left, -1, nameSize).X;
        foreach (PromptLine line in Prompts)
            width = Math.Max(width, KeyWidth(line.Key) + font.GetStringSize(line.Text, HorizontalAlignment.Left, -1, textSize).X);
        HudRect block = KeyChips.PromptBlock(Metrics, Prompts.Count, width, PromptAnchor.X, PromptAnchor.Y, PromptReach, PromptRightEdge);
        float nameLine = UiTokens.PromptNameLine * u;
        string name = KeyChips.Ellipsize(PromptName, block.Width, s => font.GetStringSize(s, HorizontalAlignment.Left, -1, nameSize).X);
        Outlined(font, new Vector2(block.Left, block.Top + (nameLine + font.GetAscent(nameSize) - font.GetDescent(nameSize)) / 2f), name, nameSize, block.Width, alpha, u);
        float y = block.Top + nameLine;
        foreach (PromptLine line in Prompts)
        {
            if (line.Key != null && PromptTextOnly)
                Outlined(font, new Vector2(block.Left, y + (UiTokens.ChipHeight * u + font.GetAscent(chipSize) - font.GetDescent(chipSize)) / 2f), line.Key, chipSize, block.Width, alpha, u);
            else if (line.Key != null)
                DrawChip(this, font, new Rect2(block.Left, y, ChipWidth(font, line.Key, chipSize, u), UiTokens.ChipHeight * u), line.Key, chipSize, u, alpha);
            float textLeft = block.Left + KeyWidth(line.Key);
            float baseline = y + (UiTokens.ChipHeight * u + font.GetAscent(textSize) - font.GetDescent(textSize)) / 2f;
            float room = Math.Max(1f, block.Right - textLeft);
            string text = KeyChips.Ellipsize(line.Text, room, s => font.GetStringSize(s, HorizontalAlignment.Left, -1, textSize).X);
            Outlined(font, new Vector2(textLeft, baseline), text, textSize, room, alpha, u);
            y += UiTokens.PromptLine * u;
        }
    }

    // The prompts' text: white at the HUD text's opacity over a dark outline (UiTokens) that keeps it readable over bright scenery; the outline
    // fades only below half that opacity, so the text stays dark-edged at the default 60 per cent.
    private void Outlined(Font font, Vector2 at, string text, int fontSize, float width, float alpha, float u)
    {
        int outline = Math.Max(1, (int)Math.Round(UiTokens.TextOutlineWidth * u));
        MenuStyle.DrawOutline(this, font, at, text, HorizontalAlignment.Left, width, fontSize, outline, Rgba(UiTokens.TextOutline, Math.Min(1f, 2f * alpha)));
        DrawString(font, at, text, HorizontalAlignment.Left, width, fontSize, Rgba(UiTokens.LocalText, alpha));
    }

    private static float ChipWidth(Font font, string text, int fontSize, float u) =>
        font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X + 2 * UiTokens.ChipPadX * u;

    private static StyleBoxFlat _chipStyle;

    /// <summary>A chip (UiTokens): a small rounded box, the local pill's slate with a white rim, and its text centred in it, at <paramref name="alpha"/>.</summary>
    public static void DrawChip(CanvasItem canvas, Font font, Rect2 rect, string text, int fontSize, float u, float alpha)
    {
        _chipStyle ??= new StyleBoxFlat();
        _chipStyle.BgColor = Rgba(UiTokens.ChipBack, alpha);
        _chipStyle.BorderColor = Rgba(UiTokens.ChipRim, alpha);
        _chipStyle.SetBorderWidthAll(Math.Max(1, (int)Math.Round(UiTokens.ChipRimWidth * u)));
        _chipStyle.SetCornerRadiusAll(Math.Max(1, (int)Math.Round(UiTokens.ChipRadius * u)));
        canvas.DrawStyleBox(_chipStyle, rect);
        float baseline = rect.Position.Y + (rect.Size.Y + font.GetAscent(fontSize) - font.GetDescent(fontSize)) / 2f;
        canvas.DrawString(font, new Vector2(rect.Position.X, baseline), text, HorizontalAlignment.Center, rect.Size.X, fontSize, Rgba(UiTokens.LocalText, alpha));
    }

    /// <summary>A token's colour (0xRRGGBBAA) with its alpha times <paramref name="alpha"/>.</summary>
    public static Color Rgba(uint rgba, float alpha = 1f) => ToColor(rgba, alpha);

    /// <summary>Places this frame's bars (<see cref="ProgressBarLayout.Place"/>) with this overlay's font at its text scale.</summary>
    public void PlaceBars(IReadOnlyList<ProgressBarInfo> bars, long ownEntity, Func<long, (bool Found, HudRect Rect)> buttonOf)
    {
        Bars.Clear();
        if (bars.Count == 0)
            return;
        Font font = MenuStyle.FontOf(FontRole.ProgressBars);
        int size = Px(ProgressBarLayout.FontSize);
        Bars.AddRange(ProgressBarLayout.Place(bars, ownEntity, TextScale, GetViewportRect().Size.X, font.GetHeight(size), buttonOf,
            text => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X));
    }

    private static Color ToColor(uint rgba, float alpha) =>
        new(((rgba >> 24) & 0xFF) / 255f, ((rgba >> 16) & 0xFF) / 255f, ((rgba >> 8) & 0xFF) / 255f, (rgba & 0xFF) / 255f * alpha);

    private void Text(Font font, Vector2 position, string text, int fontSize, Color colour, float width, float alpha, bool center = false, HorizontalAlignment? align = null)
    {
        HorizontalAlignment alignment = align ?? (center ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        MenuStyle.DrawOutline(this, font, position, text, alignment, width, fontSize, Px(5), new Color(0, 0, 0, 0.85f * alpha));
        DrawString(font, position, text, alignment, width, fontSize, colour);
    }
}
