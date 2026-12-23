using Anomaly.Client.Hud.Tgui;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Godot;
using Tx = Anomaly.Client.Texts.client_Hud_SettingsPreviewDrawing;

namespace Anomaly.Client.Hud;

/// <summary>One small texture cache for the fitted scene, full view, context menu and actual-size samples.</summary>
internal sealed class SettingsPreviewDrawing
{
    private readonly PlayOptions _options;
    private readonly Dictionary<PreviewSprite, (Texture2D Texture, Rect2 Ink)> _textures = new();
    private IconLibrary _icons;
    private Texture2D _corridor;
    private static Font Font => MenuStyle.FontOf(FontRole.Hotbar);
    private static Color Ink(string html) => Color.FromHtml(html);
    private static Rect2 Rect(HudRect r) => new(r.Left, r.Top, r.Width, r.Height);
    private static readonly Color Medical = Ink("#8edac9");
    private static readonly List<string> ChatTabs = ChatLog.DefaultPages().ConvertAll(page => page.Name);

    public SettingsPreviewDrawing(PlayOptions options) => _options = options;

    public Texture2D Texture(string state) => Image(state).Texture;

    private (Texture2D Texture, Rect2 Ink) Image(string state)
    {
        var sprite = PreviewSprite.For(state, _options.Theme);
        if (_textures.TryGetValue(sprite, out var cached))
            return cached;
        _icons ??= new IconLibrary(AssetPreload.IconFiles(IconPaths.Root));
        if (!_icons.TryGetIcon(sprite.Sheet, out IIcon icon) || !icon.TryGetState(state, out IIconState frames))
            return _textures[sprite] = default;
        Raster frame = frames.Get(sprite.Direction, 0);
        using var image = AppearanceTextures.ToImage(frame);
        return _textures[sprite] = (ImageTexture.CreateFromImage(image), Rect(HudArt.OpaqueBounds(frame)));
    }

    private static void Word(Control canvas, string text, Rect2 box, int size, Color color, bool center = false, int outline = 0, float opacity = 1f, Font face = null)
    {
        face ??= Font;
        Vector2 at = box.Position + new Vector2(0, (box.Size.Y - face.GetHeight(size)) / 2 + face.GetAscent(size));
        var align = center ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        if (outline > 0)
            MenuStyle.DrawOutline(canvas, face, at, text, align, box.Size.X, size, outline, Colors.Black with { A = opacity });
        canvas.DrawString(face, at, text, align, box.Size.X, size, color with { A = color.A * opacity });
    }

    private static float Width(string text, int size) => Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
    private static float Height(int size) => Font.GetHeight(size);

    private static void Label(Control canvas, SettingsPreviewLayout layout, string text, Rect2 box, float basis, Color color,
        bool center = false, int outline = 0)
    {
        int size = layout.LabelPixels(basis);
        bool Fits() => Height(size) + 2 * outline <= box.Size.Y && Width(text, size) + 2 * outline <= box.Size.X;
        while (size > 1 && !Fits())
            --size;
        if (Fits())
            Word(canvas, text, box, size, color, center, outline);
    }

    public void DrawCell(Control canvas, SettingsPreviewLayout layout, PreviewCell cell, Rect2 box)
    {
        bool drawn = false;
        foreach (string state in cell.Layers)
        {
            var (texture, ink) = Image(state);
            if (texture == null)
                continue;
            if (cell.Half && ink.HasArea())
                canvas.DrawTextureRectRegion(texture, box, ink);
            else
            {
                float inset = state == "flashlight" ? 0.11f : state != cell.Layers[0] && cell.Id is not ("doll" or "left") ? 0.05f : 0;
                canvas.DrawTextureRect(texture, box.Grow(-inset * box.Size.X), false);
            }
            drawn = true;
        }
        if (!drawn)
        {
            canvas.DrawRect(box, Ink("#252832"));
            canvas.DrawRect(box, Ink("#99724f"), false);
        }
        float side = box.Size.X;
        var (label, pixels) = layout.KeyCap(cell, side, Width, Height);
        Rect2 title = box.Grow(-0.04f * side);
        if (!string.IsNullOrEmpty(label))
        {
            var chip = new Rect2(title.Position, new Vector2(Width(label, pixels) + 0.08f * side, Height(pixels)));
            canvas.DrawRect(chip, Ink("#07090de6"));
            Word(canvas, label, chip, pixels, Colors.White, true);
            title = new Rect2(title.Position.X, chip.End.Y, title.Size.X, title.End.Y - chip.End.Y);
        }
        if (cell.Text != null || !drawn)
            Label(canvas, layout, cell.Text ?? cell.Name, title, box.Size.Y * 0.22f, Colors.White, true, 2);
    }

    public static Rect2 Fit(Vector2 space, SettingsPreview sample) => Rect(sample.Fit(space.X, space.Y));

    public void Scene(Control canvas, SettingsPreview sample, SettingsPreviewLayout layout, MinimapPanel.Preview level)
    {
        Rect2 screen = Fit(canvas.Size, sample);
        if (!screen.HasArea())
            return;
        canvas.DrawRect(new Rect2(Vector2.Zero, canvas.Size), Ink("#080a0e"));
        canvas.DrawSetTransform(screen.Position, 0, Vector2.One * (screen.Size.X / sample.Width));
        _corridor ??= GD.Load<Texture2D>(LoadingCover.GamePicture);
        if (_corridor != null)
        {
            var crop = SettingsPreviewDeck.Cover(_corridor.GetWidth(), _corridor.GetHeight(), layout.World);
            canvas.DrawTextureRectRegion(_corridor, Rect(layout.World), Rect(crop));
        }
        var palette = InterfaceColors.Of(_options.Theme) ?? InterfaceColors.Of(UiTheme.Ss14Neutral).Value;
        float u = layout.Unit;
        void Header(string title, HudRect r)
        {
            var bar = new Rect2(r.Left, r.Top, r.Width, layout.HeaderHeight);
            canvas.DrawRect(bar, Ink(palette.Control));
            Label(canvas, layout, title, new Rect2(r.Left + 8 * u, r.Top, r.Width - layout.HeaderHeight - 8 * u, layout.HeaderHeight),
                16 * u, Ink(palette.Text));
            Label(canvas, layout, "−", new Rect2(r.Right - layout.HeaderHeight, r.Top, layout.HeaderHeight, layout.HeaderHeight),
                17 * u, Ink(palette.Accent), true);
        }
        if (layout.Docked)
        {
            canvas.DrawRect(Rect(layout.Rail), Ink(palette.PanelBackground));
            if (layout.Map.Width > 0)
                Header(Tx.map.Text, layout.Rail);
            Header(Tx.status.Text, layout.Status);
        }
        if (layout.Map.Width > 0)
            Map(canvas, layout, level, sample.Zoom, palette);
        if (layout.Chat.Height > 0)
        {
            Rect2 chat = Rect(layout.Chat);
            int text = layout.ChatFont;
            if (layout.DockChat)
            {
                Header(Tx.chat.Text, layout.Chat);
                Rect2 entry = Rect(layout.ChatEntry);
                canvas.DrawRect(entry, Ink(palette.Control));
                Word(canvas, Tx.say_type_here.Text, entry.Grow(-7 * u), SettingsPreview.Round(16 * u), Ink(palette.DimText));
            }
            else if (layout.WindowChat)
                DrawChatWindow(canvas, layout, chat);
            else
            {
                canvas.DrawRect(chat, Ink("#04090fb8"));
                canvas.DrawLine(chat.Position, new Vector2(chat.Position.X, chat.End.Y), Medical, 2 * u);
            }
            int outline = layout.WindowChat ? SettingsPreview.Round(UiTokens.ChatLogOutline * layout.ChatFrameScale) : 0;
            ChatLine(canvas, Rect(layout.ChatLine(0)), text, Tx.medical.Text, Tx.supplies_are_ready.Text, Medical, outline);
            ChatLine(canvas, Rect(layout.ChatLine(1)), text, Tx.engineering.Text, Tx.power_is_stable.Text, Ink("#edbe75"), outline);
            if (layout.ChatLine(2) is { Height: > 0 } wave)
                Word(canvas, Tx.you_wave.Text, Rect(wave), text, Colors.White, outline: outline);
        }
        foreach (var c in layout.Cells)
        {
            DrawCell(canvas, layout, c, Rect(c.Box));
            if (c.Id == "prev")
                Label(canvas, layout, "1", new Rect2(c.Box.Left, c.Box.Bottom, c.Box.Width, c.Box.Height),
                    c.Box.Height * 0.8f, Colors.White, true, 2);
        }
        canvas.DrawSetTransform(Vector2.Zero);
    }

    // The resting window has a title strip and page tabs. Its input appears only when typing.
    private void DrawChatWindow(Control canvas, SettingsPreviewLayout layout, Rect2 chat)
    {
        var theme = UiPresentationPalette.For(_options.Theme) is { } colors ? TguiTheme.OfPresentation(colors) : TguiTheme.Nanotrasen;
        bool compact = _options.CompactChat;
        Color background = compact ? theme.WindowBg.Darkened(0.33f) : theme.WindowBg;
        float scale = layout.ChatFrameScale;
        float chrome = layout.ChatChromeAlpha;
        Color Backing(Color color) => color with { A = color.A * layout.ChatBackingAlpha };
        canvas.DrawRect(chat, Backing(background));
        canvas.DrawRect(chat, Backing(new Color(0, 0, 0, 0.6f)), false, scale);
        Rect2 header = Rect(layout.ChatHeader), tabs = Rect(layout.ChatTabs);
        int font = SettingsPreview.Round(TguiRender.FontSize * scale);
        float padding = 6 * scale;
        if (compact)
        {
            canvas.DrawLine(new Vector2(header.Position.X, header.End.Y), header.End, Backing(theme.Divider), scale);
            string actions = ChatChrome.Emotes + "    " + ChatChrome.Message;
            float width = Width(actions, font);
            Word(canvas, actions, new Rect2(header.End.X - 32 * scale - width, header.Position.Y, width, header.Size.Y),
                font, theme.TitleText, outline: 1, opacity: chrome);
        }
        else
        {
            canvas.DrawRect(header, Backing(theme.TitleBarBg));
            float top = tabs.End.Y + 4 * scale;
            canvas.DrawRect(new Rect2(tabs.Position.X, top, tabs.Size.X, chat.End.Y - top - ChatChrome.Inset * scale),
                Backing(theme.SectionBg));
            Word(canvas, Tx.chat_2.Text, header, SettingsPreview.Round(14 * scale), theme.TitleText, outline: 1, opacity: chrome);
        }
        Word(canvas, "✕", new Rect2(header.End.X - 24 * scale, header.Position.Y, 24 * scale, header.Size.Y),
            font, theme.TitleText, true, 1, chrome);
        float x = tabs.Position.X;
        foreach (string title in ChatTabs)
        {
            float width = Width(title, font) + 2 * padding;
            if (x + width > tabs.End.X)
                break;
            var tab = new Rect2(x, tabs.Position.Y, width, tabs.Size.Y);
            bool selected = title == ChatTabs[0];
            if (selected)
                canvas.DrawRect(tab, new Color(1, 1, 1, layout.SelectedChatTabAlpha));
            Word(canvas, title, tab, font, selected ? theme.Text : theme.TransparentText, true, 1, chrome);
            x += width + 2 * scale;
        }
    }

    public static void ChatSample(Control canvas, Rect2 line, int pixels) =>
        ChatLine(canvas, line, pixels, Tx.medical.Text, Tx.supplies_are_ready.Text, Medical);

    private static void ChatLine(Control canvas, Rect2 box, int size, string name, string words, Color color, int outline = 0)
    {
        if (!box.HasArea())
            return;
        Word(canvas, name, box, size, color, outline: outline, face: MenuStyle.FontOf(FontRole.ChatLog));
        float width = MenuStyle.FontOf(FontRole.ChatLog).GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
        if (box.Size.X > width)
            Word(canvas, words, new Rect2(box.Position.X + width, box.Position.Y, box.Size.X - width, box.Size.Y), size, Colors.White, outline: outline, face: MenuStyle.FontOf(FontRole.ChatLog));
    }

    private void Map(Control canvas, SettingsPreviewLayout layout, MinimapPanel.Preview level, int zoom, InterfaceColors palette)
    {
        Rect2 panel = Rect(layout.Map);
        canvas.DrawRect(panel, Ink(palette.PanelBackground));
        float unit = layout.MapUnit;
        var deck = SettingsPreviewDeck.Project(level.Layout?.Map, level.Player.X, level.Player.Y, layout.Map, zoom * 0.01f * unit);
        if (deck.Destination.Width > 0)
        {
            canvas.DrawTextureRectRegion(level.Texture, Rect(deck.Destination), Rect(deck.Source));
            int size = SettingsPreview.Round(Math.Max(1, 9 * _options.MinimapTextPercent / 100) * unit);
            float height = Font.GetHeight(size);
            float Width(string code) => Font.GetStringSize(code, HorizontalAlignment.Left, -1, size).X;
            foreach (var label in level.Layout.Visible(deck.PixelsPerTile, Width, height))
            {
                (float x, float y) = deck.ToPanel(label.X, label.Y);
                float width = Width(label.Code);
                var box = new Rect2(x - width / 2, y - height / 2, width, height);
                if (panel.Encloses(box))
                    Word(canvas, label.Code, box, size, Colors.White, true, SettingsPreview.Round(3 * unit));
            }
            MinimapPanel.DrawHeading(canvas, panel.GetCenter(), level.Heading, unit);
        }
        else
        {
            int size = SettingsPreview.Round(Math.Min(15 * layout.Unit, panel.Size.X / 9));
            Word(canvas, Tx.map_unavailable.Text, panel, size, Ink(palette.Text), true);
        }
        canvas.DrawRect(panel, Ink(palette.PanelBorder) with { A = 0.65f }, false, layout.Docked ? unit : 7 * unit);
    }
}
