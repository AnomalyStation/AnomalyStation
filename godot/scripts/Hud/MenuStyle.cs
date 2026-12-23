using System.Linq;
using Godot;
using Anomaly.Client.Hud.Maptext;
using Anomaly.Client.Hud.Tgui;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Maptext;

namespace Anomaly.Client.Hud;

/// <summary>
/// The Esc menu's look (D282), which Settings, the bug report and the changelog share, and the fonts of the game's own text: each
/// <see cref="FontRole"/> draws in the font the player picked for it (<see cref="FontRoles.DefaultOf"/> by default). Each font falls back to the
/// default one, so icons (Font Awesome is its fallback) and symbols such as the close button's still draw.
/// </summary>
internal static class MenuStyle
{
    public static readonly Color Text = new(0.85f, 0.85f, 0.85f);
    public static readonly Color Accent = new(1f, 0.85f, 0.4f);
    public static readonly Color Dim = new(0.65f, 0.65f, 0.65f);
    public static readonly Color Disabled = new(0.4f, 0.4f, 0.4f);
    public static readonly Color TitleBar = new(0.11f, 0.13f, 0.18f);
    public static readonly Color Heading = new(0.75f, 0.9f, 1f);
    public static readonly Color FrameFill = new(1, 1, 1, 0.04f);
    public static readonly Color FrameBorder = new(1, 1, 1, 0.18f);

    /// <summary>The faint frame around a group of rows in Settings.</summary>
    public static StyleBoxFlat Frame()
    {
        var box = new StyleBoxFlat { BgColor = FrameFill, BorderColor = FrameBorder, ContentMarginLeft = 8, ContentMarginTop = 6, ContentMarginRight = 8, ContentMarginBottom = 8 };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        return box;
    }

    // DV1112: existing labels, menu themes and formatted log runs hold these resources.
    // Changing the base in place keeps focus, selection, scroll and the existing control tree.
    private static FontVariation Face() => new()
    {
        BaseFont = ThemeDB.FallbackFont,
        Fallbacks = new Godot.Collections.Array<Font> { ThemeDB.FallbackFont },
    };

    // a role's four faces; their bases swap in place when the player picks another font
    private sealed class RoleFaces
    {
        public readonly FontVariation Body = Face(), Bold = Face(), Italic = Face(), BoldItalic = Face();

        public void SetBase(Font font)
        {
            foreach (FontVariation face in new[] { Body, Bold, Italic, BoldItalic })
            {
                face.BaseFont = font;
                face.Fallbacks = FallbacksOf(font);
            }
        }
    }

    // A variation's own fallbacks are asked before its base font's: the base's come first here, so a letter a pixel face lacks (Cyrillic) is
    // drawn by its pixel fallback, not by the engine's smooth font.
    private static Godot.Collections.Array<Font> FallbacksOf(Font font)
    {
        var fallbacks = new Godot.Collections.Array<Font>();
        if (font != ThemeDB.FallbackFont)
            foreach (Font fallback in font.Fallbacks)
                fallbacks.Add(fallback);
        fallbacks.Add(ThemeDB.FallbackFont);
        return fallbacks;
    }

    private static readonly RoleFaces[] Roles = FontRoles.All.Select(_ => new RoleFaces()).ToArray();
    private static readonly string[] RoleFonts = new string[FontRoles.All.Length];
    // the default of the HUD layers' controls that set no font of their own (the Stat Panel, the say bar, a HUD window's buttons, the server's
    // html popups): the HUD windows' text
    private static readonly RoleFaces Controls = Roles[(int)FontRole.HudWindowText];
    private static readonly Theme GameTheme = new() { DefaultFont = Controls.Body };
    private static readonly Theme TguiWindowTheme = new() { DefaultFont = Roles[(int)FontRole.TguiText].Body };
    private static readonly Theme LobbyWindowTheme = new() { DefaultFont = Roles[(int)FontRole.LobbyText].Body };
    private static readonly Theme ChatTabsTheme = new() { DefaultFont = Roles[(int)FontRole.ChatTabs].Body };
    private static readonly System.Collections.Generic.Dictionary<string, Font> SystemFonts = new();

    /// <summary>Counts the font changes: what caches text laid out in the role fonts keys on it.</summary>
    public static int FontsVersion { get; private set; }

    static MenuStyle()
    {
        foreach (RoleFaces faces in Roles)
        {
            faces.Bold.VariationEmbolden = faces.BoldItalic.VariationEmbolden = 0.6f;
            faces.Italic.VariationTransform = faces.BoldItalic.VariationTransform = new Transform2D(new Vector2(1, 0), new Vector2(0.2f, 1), Vector2.Zero);
        }
        SetFonts(null); // the defaults, for the screens drawn before a round loads the options
        foreach ((Theme theme, RoleFaces faces) in new[] { (GameTheme, Controls), (TguiWindowTheme, Roles[(int)FontRole.TguiText]), (LobbyWindowTheme, Roles[(int)FontRole.LobbyText]) })
        {
            theme.SetFont("normal_font", "RichTextLabel", faces.Body);
            theme.SetFont("bold_font", "RichTextLabel", faces.Bold);
            theme.SetFont("italics_font", "RichTextLabel", faces.Italic);
            theme.SetFont("bold_italics_font", "RichTextLabel", faces.BoldItalic);
        }
    }

    private static readonly System.Collections.Generic.Dictionary<FontRole, float> DrawScales = new();

    /// <summary>
    /// The scale a window draws a role's text at, when the window samples whole pixels (the guidebook, for the wiki's pictures): its system
    /// font then rasterizes at that scale, so a glyph's pixel is a screen pixel, not one dropped or doubled by the sampling.
    /// </summary>
    public static void SetDrawScale(FontRole role, float scale)
    {
        SetPixelScale(role, scale);
        if (DrawScales.TryGetValue(role, out float old) && Mathf.IsEqualApprox(old, scale))
            return;
        DrawScales[role] = scale;
        if (Roles[(int)role].Body.BaseFont is SystemFont own && SystemFonts.TryGetValue(RoleFonts[(int)role] + "|" + role, out Font mine) && mine == own)
        {
            own.Oversampling = scale;
            return;
        }
        SetBase(role);
    }

    private static void SetBase(FontRole role)
    {
        RoleFaces faces = Roles[(int)role];
        faces.SetBase(BaseOf(role, RoleFonts[(int)role]));
    }

    /// <summary>Takes the player's fonts (null: every role's default); open menus and windows redraw in them.</summary>
    public static void SetFonts(PlayOptions options)
    {
        bool changed = false;
        foreach (FontRole role in FontRoles.All)
        {
            string name = FontRoles.Resolve(role, options?.FontOf(role));
            if (RoleFonts[(int)role] == name)
                continue;
            RoleFonts[(int)role] = name;
            SetBase(role);
            changed = true;
        }
        if (!changed)
            return;
        FontsVersion++;
        Themes.Clear();
        GameTheme.EmitChanged();
        TguiWindowTheme.EmitChanged();
        LobbyWindowTheme.EmitChanged();
        ChatTabsTheme.EmitChanged();
    }

    /// <summary>
    /// How a scaled window samples its text: whole pixels (Nearest) when all its text is in a pixel face, which smoothing blurs between screen
    /// pixels; smoothed otherwise, as nearest sampling at a fractional scale drops and doubles a system font's thin strokes.
    /// </summary>
    public static CanvasItem.TextureFilterEnum FilterFor(params FontRole[] roles) =>
        roles.All(role => PixelOf(RoleFonts[(int)role]) != null) ? CanvasItem.TextureFilterEnum.Nearest : CanvasItem.TextureFilterEnum.ParentNode;

    /// <summary>Whether the role draws in one of tg's pixel faces (Grand9K, Pixellari).</summary>
    public static bool IsPixel(FontRole role) => PixelOf(RoleFonts[(int)role]) != null;

    // the HUD's roles draw their text 1:1, in HudFace's pixel copies (HUD text: in controls that sample whole pixels)
    private static bool IsDrawn(FontRole role) => role <= FontRole.HudText;

    /// <summary>A HUD control's font size in a role: a pixel face's at whole font pixels, no smaller than 16 (a size between draws uneven strokes).</summary>
    public static int HudPixels(FontRole role, int pixels)
    {
        if (PixelOf(RoleFonts[(int)role]) is not MaptextFont pixel)
            return pixels;
        int grid = GridSize(pixel);
        return Math.Max(16, Mathf.RoundToInt(pixels / (float)grid) * grid);
    }

    private static MaptextFont? PixelOf(string name) => name == FontRoles.Grand9K ? MaptextFont.Grand9K : name == FontRoles.Pixellari ? MaptextFont.Pixellari : null;

    private static Font BaseOf(FontRole role, string name)
    {
        if (PixelOf(name) is MaptextFont pixel)
            return CopiesOf(role) is { } copies ? copies.Face(pixel) : MaptextRenderer.Shared.Fonts.Get(pixel, false, false);
        // tg's fonts besides its pixel ones are the player's system fonts; Verdana's nearest free match where it is missing, as on Linux, is
        // DejaVu Sans (Bitstream Vera's design); a font the system lacks altogether draws in the faces' fallback. Text the HUD draws 1:1 takes
        // its own instance rasterized at its size, not at the viewport's oversampling (which follows the chat's scale): its views sample whole
        // pixels for tg's pixel art and pixel faces, and a glyph raster shrunk by whole-pixel sampling loses strokes. A window that samples
        // whole pixels at its own scale (the guidebook) takes an instance rasterized at that scale (SetDrawScale)
        bool oneToOne = IsDrawn(role) || role is FontRole.ChatOverlay or FontRole.HudWindowTitles or FontRole.HudWindowText;
        bool scaled = DrawScales.TryGetValue(role, out float drawScale);
        string key = scaled ? name + "|" + role : oneToOne ? name + "|1:1" : name;
        if (!SystemFonts.TryGetValue(key, out Font font))
            SystemFonts[key] = font = new SystemFont
            {
                FontNames = name == FontRoles.Verdana ? new[] { name, "DejaVu Sans", "Bitstream Vera Sans" } : new[] { name, FontRoles.Verdana, "DejaVu Sans" },
                Oversampling = scaled ? drawScale : oneToOne ? 1f : 0f,
            };
        return font;
    }

    /// <summary>The font a kind of interface text draws in; the HUD's pixel text in its whole-pixel copies (<see cref="DrawText"/> bolds them).</summary>
    public static Font FontOf(FontRole role, bool bold = false, bool italic = false)
    {
        if (IsDrawn(role) && !italic && PixelOf(RoleFonts[(int)role]) is MaptextFont pixel && HudFace(pixel, bold) is { } hud)
            return hud;
        RoleFaces faces = Roles[(int)role];
        return bold && italic ? faces.BoldItalic : bold ? faces.Bold : italic ? faces.Italic : faces.Body;
    }

    // A window's own copies of the pixel faces, drawn at its scale rather than the viewport's oversampling (which follows the chat), so a font
    // pixel is a whole number of screen pixels in it. Each kind of window keeps its own: they can be open at different scales
    private sealed class MenuCopies
    {
        public FontFile Grand9K, Pixellari;
        public float Scale = 1f;

        public Font Face(MaptextFont font)
        {
            ref FontFile copy = ref font == MaptextFont.Pixellari ? ref Pixellari : ref Grand9K;
            if (copy == null && (copy = MaptextRenderer.Shared.Fonts.Copy(font, file => PixelFontGrid.Fit(file, Scale))) != null)
            {
                copy.Oversampling = MathF.Round(Scale * 64f) / 64f; // (the engine cuts it to 64ths, and its raster size to whole pixels)
                copy.SubpixelPositioning = TextServer.SubpixelPositioning.OneHalf; // (Fit made the file for it)
                foreach (Font fallback in copy.Fallbacks) // the letters the face lacks (Cyrillic) are drawn the same way
                    if (fallback is FontFile letters)
                        (letters.Oversampling, letters.SubpixelPositioning) = (copy.Oversampling, copy.SubpixelPositioning);
            }
            return (Font)copy ?? MaptextRenderer.Shared.Fonts.Get(font, false, false);
        }

        public bool SetScale(float scale)
        {
            if (Mathf.IsEqualApprox(Scale, scale))
                return false;
            Scale = scale;
            Grand9K = Pixellari = null; // made again for the scale: a font file keeps what it read of its first data
            foreach (FontRole role in FontRoles.All)
                if (CopiesOf(role) == this && IsPixel(role))
                    SetBase(role);
            return true;
        }
    }

    private static readonly MenuCopies EscCopies = new(), SettingsCopies = new(), ChatCopies = new(), LogCopies = new(), TguiCopies = new(), FrameCopies = new(), GuideCopies = new();
    private static readonly MenuCopies[] AllCopies = { EscCopies, SettingsCopies, ChatCopies, LogCopies, TguiCopies, FrameCopies, GuideCopies };

    // null: text drawn 1:1, in the shared faces (the guidebook's headings: Settings' copies, as the window shares Settings' scale)
    private static MenuCopies CopiesOf(FontRole role) => role switch
    {
        FontRole.EscHeadings or FontRole.EscText => EscCopies,
        FontRole.SettingsHeadings or FontRole.SettingsButtons or FontRole.SettingsText or FontRole.GuidebookHeadings => SettingsCopies,
        FontRole.ChatTabs => ChatCopies,
        FontRole.ChatLog => LogCopies,
        FontRole.TguiTitles or FontRole.TguiText or FontRole.LobbyTitles or FontRole.LobbyText => TguiCopies,
        FontRole.HudWindowTitles => FrameCopies,
        FontRole.Guidebook => GuideCopies,
        _ => null,
    };

    /// <summary>The scale the window of <paramref name="role"/>'s text is drawn at; the window re-snaps its text after a change (<see cref="ApplyText"/>).</summary>
    public static void SetPixelScale(FontRole role, float scale) => CopiesOf(role)?.SetScale(scale);

    /// <summary>A role's font for text drawn 1:1 outside its scaled window (the chat's channel list, a window that does not scale).</summary>
    public static Font UnscaledFontOf(FontRole role) => PixelOf(RoleFonts[(int)role]) is MaptextFont pixel ? MaptextRenderer.Shared.Fonts.Get(pixel, false, false) : FontOf(role);

    /// <summary>What the chat's input types in: the log's font, a pixel face at the chat frame's scale (the log can have a scale of its own inside it).</summary>
    public static Font ChatInputFont => PixelOf(RoleFonts[(int)FontRole.ChatLog]) is MaptextFont pixel ? ChatCopies.Face(pixel) : FontOf(FontRole.ChatLog);

    /// <summary>The scale Settings (and the windows in its look) is drawn at; its pixel faces' sizes snap to it.</summary>
    public static float RasterScale => SettingsCopies.Scale;

    /// <summary>The scale the Esc menu is drawn at; its pixel faces' sizes snap to it.</summary>
    public static float EscRasterScale => EscCopies.Scale;

    /// <summary>True when it changed: the menu then re-snaps its text (its RefreshMenuText).</summary>
    public static bool SetRasterScale(float scale, bool escMenu = false)
    {
        if (escMenu)
            return EscCopies.SetScale(scale);
        if (!SettingsCopies.SetScale(scale))
            return false;
        Themes.Clear(); // their sizes were snapped for the old scale
        return true;
    }

    /// <summary>
    /// A font size for <paramref name="font"/>: a pixel face (Grand9K's 8 px grid, Pixellari's 16) at the nearest size whose glyphs land on whole
    /// screen pixels at its menu's scale, so every font pixel is the same number of screen pixels, and at least 16 of them; any other font as asked.
    /// </summary>
    public static int FontPixels(int pixels, Font font)
    {
        (int grid, float scale) = GridOf(font);
        if (grid == 0)
            return pixels;
        return PixelFontGrid.Size(pixels, grid, scale);
    }

    // a pixel face's em in font pixels
    private static int GridSize(MaptextFont font) => font == MaptextFont.Pixellari ? 16 : 8;

    // a pixel face's grid and the scale it is drawn at: a window's copy at its window's, the shared face 1:1
    private static (int Grid, float Scale) GridOf(Font font)
    {
        while (font is FontVariation variation && variation.BaseFont != null)
            font = variation.BaseFont;
        MaptextFonts fonts = MaptextRenderer.Shared.Fonts;
        if (font == null)
            return (0, 1f);
        foreach (MenuCopies copies in AllCopies)
            if (font == copies.Grand9K || font == copies.Pixellari)
                return (font == copies.Pixellari ? 16 : 8, copies.Scale);
        return font == fonts.Get(MaptextFont.Grand9K, false, false) ? (8, 1f)
            : font == fonts.Get(MaptextFont.Pixellari, false, false) ? (16, 1f) : (0, 1f);
    }

    // CanvasLayer breaks theme inheritance. Include future top-level controls and leave custom themes intact.
    public static void StyleLayer(CanvasLayer layer) => layer.ChildEnteredTree += child =>
    {
        if (child is Control control)
            control.Theme ??= GameTheme;
    };

    // The HUD's draw calls take a pixel face's own copy, not a variation of it: a font file snaps to whole multiples of its pixel grid
    // (FixedSizeScaleMode), drawn 1:1 whatever the viewport's oversampling, so every font pixel is the same number of screen pixels. A bold copy
    // is the same glyphs (so DrawText can tell it apart), struck twice a font pixel apart, as BYOND bolds tg's pixel maptext; embolden smears them
    private static readonly System.Collections.Generic.Dictionary<(MaptextFont, bool), FontFile> HudFaces = new();
    private static readonly System.Collections.Generic.HashSet<Font> HudBolds = new();

    private static FontFile HudFace(MaptextFont pixel, bool bold)
    {
        if (HudFaces.TryGetValue((pixel, bold), out FontFile face))
            return face;
        face = MaptextRenderer.Shared.Fonts.Copy(pixel);
        if (face != null)
        {
            face.FixedSize = GridSize(pixel);
            face.FixedSizeScaleMode = TextServer.FixedSizeScaleMode.IntegerOnly;
            face.Oversampling = 1f;
            face.Fallbacks = FallbacksOf(face);
            if (bold)
                HudBolds.Add(face);
        }
        return HudFaces[(pixel, bold)] = face;
    }

    /// <summary>The stats corner's and the version line's font, which the player does not pick: Grand9K Pixel, drawn whole-pixel.</summary>
    public static Font PixelHudFont => (Font)HudFace(MaptextFont.Grand9K, false) ?? ThemeDB.FallbackFont;

    /// <summary>
    /// Draws an outline as <see cref="CanvasItem.DrawStringOutline"/> does. A HUD pixel copy's outline is the text itself in the outline's colour one
    /// font pixel away in the eight directions, as BYOND outlines tg's maptext: the engine's own outline, drawn at the copy's 8 px raster and scaled
    /// by whole steps, rounds away to nothing.
    /// </summary>
    public static void DrawOutline(CanvasItem canvas, Font font, Vector2 at, string text, HorizontalAlignment align, float width, int size, int outline, Color colour)
    {
        if (font is not FontFile file || !HudFaces.ContainsValue(file))
        {
            canvas.DrawStringOutline(font, at, text, align, width, size, outline, colour);
            return;
        }
        float step = Mathf.Max(1, size / file.FixedSize);
        float reach = HudBolds.Contains(file) ? step : 0f; // the bold's second strike, one font pixel to the right
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                {
                    canvas.DrawString(font, at + new Vector2(dx * step, dy * step), text, align, width, size, colour);
                    if (reach > 0f && dx == 1)
                        canvas.DrawString(font, at + new Vector2(step + reach, dy * step), text, align, width, size, colour);
                }
    }

    /// <summary>Draws text as <see cref="CanvasItem.DrawString"/> does; a HUD pixel copy's bold struck a second time one font pixel to the right.</summary>
    public static void DrawText(CanvasItem canvas, Font font, Vector2 at, string text, HorizontalAlignment align, float width, int size, Color colour)
    {
        canvas.DrawString(font, at, text, align, width, size, colour);
        if (font is FontFile file && HudBolds.Contains(file))
            canvas.DrawString(font, at + new Vector2(Mathf.Max(1, size / file.FixedSize), 0f), text, align, width, size, colour);
    }

    /// <summary>The chat window's theme: its tabs, header buttons and input in the chat tabs' font (the log sets its own).</summary>
    public static Theme ChatWindowTheme => ChatTabsTheme;

    /// <summary>The theme of a tgui window (its fonts; the colours are the window's own).</summary>
    public static Theme WindowTheme => TguiWindowTheme;

    /// <summary>The theme of the character preferences and late join windows, whose fonts are picked apart from the other game windows'.</summary>
    public static Theme LobbyTheme => LobbyWindowTheme;

    private static readonly System.Collections.Generic.Dictionary<(UiTheme, int, int, float), Theme> Themes = new();

    /// <summary>Settings' headings and tabs (and the windows in its look: the guidebook's titles, the changelog's).</summary>
    public static Font TitleFont => FontOf(FontRole.SettingsHeadings);

    public static Font TextFont => FontOf(FontRole.SettingsText);

    public static Font ButtonFont => FontOf(FontRole.SettingsButtons);

    /// <summary>The Godot theme of a window in this look: set it on the window's root.</summary>
    public static Theme Theme => ThemeFor(UiTheme.Classic);

    /// <summary>DV740: <see cref="Theme"/> in an interface theme's colours (its text, accent, dim text and control colour; Classic: this look's own).</summary>
    public static Theme ThemeFor(UiTheme theme, HudSizes sizes = null)
    {
        var key = (theme, sizes?.MenuText ?? 100, FontsVersion, RasterScale);
        if (!Themes.TryGetValue(key, out Theme made))
            Themes[key] = made = BuildTheme(ColorsOf(theme), sizes);
        return made;
    }

    // DEVIATION(DV1102): labels, headings and key buttons can override the inherited theme.
    // Remember their original pixels on the control so repeated edits and retints never compound.
    private const string BaseFontPixels = "_menu_base_font_pixels";

    /// <summary>Sets a menu control's font size, snapped (<see cref="FontPixels"/>), keeping the size asked for as its base for later re-snaps.</summary>
    public static void SetFontPixels(Control control, int pixels, Font font)
    {
        control.SetMeta(BaseFontPixels, pixels);
        control.AddThemeFontSizeOverride("font_size", FontPixels(pixels, font));
        SampleText(control, font);
    }

    // a pixel face is sampled in whole pixels, as its window can stand between two screen pixels; in a mixed window only its own controls are
    private static void SampleText(Control control, Font font) =>
        control.TextureFilter = GridOf(font).Grid != 0 ? CanvasItem.TextureFilterEnum.Nearest : CanvasItem.TextureFilterEnum.ParentNode;

    /// <summary>Re-snaps every text size set under <paramref name="root"/> to its font and scale (null <paramref name="sizes"/>: the sizes as asked, no menu text size).</summary>
    public static void ApplyText(Control root, HudSizes sizes = null)
    {
        if (root.HasThemeFontSizeOverride("font_size"))
        {
            int current = root.GetThemeFontSize("font_size");
            if (!root.HasMeta(BaseFontPixels))
                root.SetMeta(BaseFontPixels, current);
            Font font = root.GetThemeFont("font");
            int target = FontPixels(sizes?.MenuPixels(root.GetMeta(BaseFontPixels).AsInt32()) ?? root.GetMeta(BaseFontPixels).AsInt32(), font);
            SampleText(root, font);
            if (target != current)
                root.AddThemeFontSizeOverride("font_size", target);
        }
        if (root.GetChildCount() == 0)
            return;
        foreach (Node child in root.GetChildren())
            if (child is Control control)
                ApplyText(control, sizes);
    }

    /// <summary>DV740: the colours a window in this look is drawn in: this look's own, or an interface theme's.</summary>
    internal readonly record struct Look(Color Text, Color Accent, Color Dim, Color Disabled, Color Bar, Color Rim);

    internal static Look ColorsOf(UiTheme theme) => UiPresentationPalette.For(theme) is { } p
        ? new Look(p.Text, p.Accent, p.Disabled, p.Disabled.Darkened(0.35f), p.Control, p.Disabled with { A = 0.6f })
        : new Look(Text, Accent, Dim, Disabled, TitleBar, new Color(0.35f, 0.4f, 0.5f));

    /// <summary>The tgui window palette in this look (a window drawn by TguiHost, the changelog).</summary>
    public static readonly TguiTheme.Palette Palette = new(new Color(0.07f, 0.08f, 0.11f), new Color(0.07f, 0.08f, 0.11f), TitleBar, Accent,
        new Color(0, 0, 0, 0.25f), Accent, Text, Dim, new Color(0.04f, 0.04f, 0.05f), new Color(0.35f, 0.4f, 0.5f), new Color(1, 1, 1, 0.1f),
        new Color(0.16f, 0.19f, 0.26f), new Color(1, 1, 1, 0.5f));

    /// <summary>
    /// DV740: <see cref="Palette"/> in an interface theme's colours (its panel, title bar, accent, text and dim text over this look's inputs and
    /// rules); Classic: <see cref="Palette"/>.
    /// </summary>
    public static TguiTheme.Palette PaletteFor(UiTheme theme)
    {
        if (UiPresentationPalette.For(theme) is not { } p)
            return Palette;
        Look look = ColorsOf(theme);
        return Palette with
        {
            WindowBg = p.Surface, WindowBgEnd = p.Surface, TitleBarBg = look.Bar, TitleText = look.Accent, SectionRule = look.Accent,
            Text = look.Text, Label = look.Dim, InputBorder = look.Rim, ButtonDefault = look.Bar,
        };
    }

    /// <summary>A <see cref="WindowChrome.TitleBar"/> in this look: the menu's title font and colours; DV740: its bar in an interface theme's control colour.</summary>
    public static Control Restyle(Control bar, UiTheme theme = UiTheme.Classic)
    {
        Look look = ColorsOf(theme);
        bar.AddThemeStyleboxOverride("panel", TguiRender.Flat(look.Bar, 0));
        foreach (Node node in bar.FindChildren("*", "Label", true, false))
        {
            var label = (Label)node;
            label.AddThemeFontOverride("font", TitleFont);
            SetFontPixels(label, 20, TitleFont);
            label.AddThemeColorOverride("font_color", look.Accent);
        }
        return bar;
    }

    /// <summary>
    /// The owner (2026-10-28): a button looks like one, apart from the text around it: a framed box, gold framed under the pointer,
    /// darker pressed, faint when off.
    /// </summary>
    public static void StyleButton(Button button, UiTheme theme = UiTheme.Classic)
    {
        foreach ((string state, StyleBox box) in ButtonBoxes(ColorsOf(theme)))
            button.AddThemeStyleboxOverride(state, box);
    }

    private static (string, StyleBox)[] ButtonBoxes(Look look)
    {
        StyleBoxFlat Box(Color bg, Color border)
        {
            var box = new StyleBoxFlat { BgColor = bg, BorderColor = border, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 3, ContentMarginBottom = 3 };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(3);
            return box;
        }
        return new (string, StyleBox)[]
        {
            ("normal", Box(new Color(1, 1, 1, 0.06f), look.Rim)),
            ("hover", Box(look.Accent with { A = 0.12f }, look.Accent)),
            ("pressed", Box(new Color(0, 0, 0, 0.3f), look.Accent)),
            ("disabled", Box(new Color(1, 1, 1, 0.02f), new Color(0.22f, 0.24f, 0.28f))),
            ("focus", new StyleBoxEmpty()),
        };
    }

    private static Theme BuildTheme(Look look, HudSizes sizes)
    {
        int Pixels(int original) => sizes?.MenuPixels(original) ?? original;
        var theme = new Theme { DefaultFont = TextFont, DefaultFontSize = FontPixels(Pixels(16), TextFont) };
        theme.SetColor("font_color", "Label", look.Text);
        if (sizes is { MenuText: not 100 })
        {
            foreach (string type in new[] { "Label", "LineEdit", "TextEdit", "PopupMenu", "TooltipLabel" })
                theme.SetFontSize("font_size", type, FontPixels(Pixels(16), TextFont));
            theme.SetFontSize("font_separator_size", "PopupMenu", FontPixels(Pixels(16), TextFont));
        }
        foreach (string type in new[] { "Button", "TabContainer", "TabBar" })
        {
            Font face = type == "Button" ? ButtonFont : TitleFont;
            theme.SetFont("font", type, face);
            theme.SetFontSize("font_size", type, FontPixels(Pixels(19), face));
        }
        theme.SetColor("font_color", "Button", look.Text);
        theme.SetColor("font_hover_color", "Button", look.Accent);
        theme.SetColor("font_pressed_color", "Button", Colors.White);
        theme.SetColor("font_disabled_color", "Button", look.Disabled);
        foreach ((string state, StyleBox box) in ButtonBoxes(look))
            theme.SetStylebox(state, "Button", box);
        foreach (string type in new[] { "TabContainer", "TabBar" })
        {
            theme.SetColor("font_selected_color", type, look.Accent);
            theme.SetColor("font_unselected_color", type, look.Dim);
            theme.SetColor("font_hovered_color", type, look.Text);
            var selected = new StyleBoxFlat { BgColor = look.Bar, BorderColor = look.Accent, BorderWidthBottom = 2, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 4 };
            var idle = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 4 };
            theme.SetStylebox("tab_selected", type, selected);
            theme.SetStylebox("tab_unselected", type, idle);
            theme.SetStylebox("tab_hovered", type, idle);
        }
        theme.SetStylebox("panel", "TabContainer", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.2f), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 6, ContentMarginBottom = 6 });
        return theme;
    }
}
