using System.Linq;
using Anomaly.Client.Shared.Tgui;
using Tx = Anomaly.Client.Texts.client_Shared_Play_SettingsPreviewLayout;

namespace Anomaly.Client.Shared;

/// <summary>
/// Settings preview in pixels of the chosen resolution. Samples retain their pre-fit dimensions.
/// Only the scene scales to fit the monitor. Map content is supplied separately at draw time.
/// </summary>
internal sealed class SettingsPreviewLayout
{
    private readonly PlayOptions _options;
    private readonly bool _compare;
    private readonly List<PreviewCell> _cells = new();
    public IReadOnlyList<PreviewCell> Cells => _cells;
    public HudSizeReadout Sizes { get; }
    public PreviewCell Wave { get; }
    public PreviewCell Gauze { get; }
    public HudRect World { get; }
    public HudRect Map { get; private set; }
    public HudRect Rail { get; }
    public HudRect Status { get; private set; }
    public HudRect Chat { get; private set; }
    public bool DockChat { get; }
    public bool WindowChat { get; }
    public HudRect ChatHeader { get; private set; }
    public HudRect ChatTabs { get; private set; }
    public float ChatFrameScale { get; private set; }
    // The resting header and tabs fade together. Only their fills and borders also follow background opacity.
    public float ChatChromeAlpha => ChatPlace.BackingAlpha(false, false, false);
    public float ChatBackingAlpha => ChatChromeAlpha * _options.ChatOpacity;
    public float SelectedChatTabAlpha => 0.12f * ChatBackingAlpha;
    public int ChatFont { get; private set; }
    public float HeaderHeight => 32 * Unit;
    private float EntryHeight => 36 * Unit;
    private float ChatInset => 9 * Unit;
    private const float LineSpacing = 1.4f;
    private const int LineCount = 3;
    public HudRect ChatEntry => DockChat && Chat.Height > 0
        ? new HudRect(Chat.Left, Chat.Bottom - EntryHeight, Chat.Width, EntryHeight) : default;
    public float Unit { get; }
    public float MapUnit { get; }
    public bool FittedInventory { get; private set; }
    public bool FittedActions { get; private set; }
    public bool Docked => Rail.Width > 0;
    public bool West => Docked && Rail.Left == 0;

    // DEVIATION(DV1102): apply the label control once to the fitted cell or the actual-size sample.
    public int LabelPixels(float basis) => SettingsPreview.Round(_compare ? basis : basis * _options.Sizes.HudLabels / 100);

    public (string Label, int Pixels) KeyCap(PreviewCell cell, float side, Func<string, int, float> width, Func<int, float> height)
    {
        if (cell.KeyLabel(_options.Hud.ShowKeyLabels) is not string label)
            return default;
        int pixels = LabelPixels(side * (cell.Half ? 0.17f : 0.22f));
        float inner = side * 0.83f;
        float limit = side * (cell.Half ? 0.35f : 0.42f);
        while (pixels > 1 && height(pixels) > limit)
            --pixels;
        if (height(pixels) > limit)
            return default;
        if (!char.IsAsciiDigit(label[^1]))
            return LiveHud.CapLabel(label, inner, pixels, width);
        // Keep both modifier and digit. The full binding is also available on hover.
        while (pixels > 1 && width(label, pixels) > inner)
            --pixels;
        return width(label, pixels) <= inner ? (label, pixels) : default;
    }

    public HudRect ChatLine(int index)
    {
        if (Chat.Height <= 0 || index is < 0 or >= LineCount)
            return default;
        float bottom = DockChat ? ChatEntry.Top - ChatInset : Chat.Bottom - (WindowChat ? ChatInset : 8 * Unit);
        float height = LineSpacing * ChatFont;
        float top = bottom - (LineCount - index) * height;
        // A large window font leaves fewer recent lines in view. Keep the actual text size.
        if (WindowChat && top < ChatTabs.Bottom + ChatInset)
            return default;
        return new HudRect(Chat.Left + ChatInset, top, Chat.Width - 2 * ChatInset, height);
    }

    public SettingsPreviewLayout(PlayOptions options, SettingsPreview sample)
    {
        _options = options;
        _compare = sample.Compare125;
        Sizes = sample.Measurements(options);
        HudOptions hud = options.Hud;
        float w = sample.Width, h = sample.Height;
        var metrics = options.HudMetricsAt(w, h);
        float u = Unit = _compare ? 1.13f * Math.Min(1, h / 1080) : Math.Min(h / 720, UiTokens.HudUnit(metrics));
        MapUnit = _compare ? u : UiTokens.MinimapUnit(metrics);
        bool dock = hud.Layout == HudLayoutKind.Docked;
        DockChat = dock && hud.DockChatShown;
        // The 1.25 Upstream comparison starts with the old fading feed.
        WindowChat = hud.ShowChat && ChatPlacement.UsesWindow(hud) && (dock || !_compare);
        float map = options.Minimap ? Math.Min(Sizes.Minimap, h * 0.52f) : 0;
        float width = dock ? Math.Max(292 * u, map + 18 * u + 2) : 0;
        Rail = new HudRect(hud.BarSide == DockSide.Left ? 0 : w - width, 0, width, h);
        World = new HudRect(West ? width : 0, 0, w - width, h);
        if (map > 0)
            Map = new HudRect(dock ? Rail.Left + (width - map) / 2 : w - map - 20 * u, (dock ? 42 : 20) * u, map, map);

        Wave = Action(1);
        Gauze = Equipment(4);
        float top = Actions();
        float bag = sample.BagShown(hud) ? Math.Min(Pixels("wear", Sizes.Inventory), h / 7) : 0;
        if (bag > 0)
            _cells.Add(new PreviewCell("wear", sample.WornOpen ? Tx.close_wearables.Text : Tx.open_wearables.Text,
                new HudRect(World.Left + 18 * u, h - 20 * u - bag, bag, bag), new[] { sample.WornOpen ? "toggle_active" : "toggle" }));
        StatusAndTools(bag);
        Inventory(bag, top, sample.WornOpen);
    }

    public PreviewCell? At(float x, float y)
    {
        for (int i = _cells.Count - 1; i >= 0; --i)
        {
            HudRect r = _cells[i].Box;
            if (r.Left <= x && x < r.Right && r.Top <= y && y < r.Bottom)
                return _cells[i];
        }
        return null;
    }

    private int Pixels(string id, float basis) => SettingsPreview.Round(basis * (_compare ? 100 : _options.Sizes.IconPercent(id)) / 100);
    private string Key(PlayAction? action) => action.HasValue ? KeyChips.KeyOf(_options.Bindings, action.Value) ?? "Unbound" : null;

    private PreviewCell Cell(string id, string name, float basis, string frame, PlayAction? action = null,
        string item = null, string text = null, bool inspect = false, bool half = false)
    {
        int size = Pixels(id, basis);
        return new PreviewCell(id, name, new HudRect(0, 0, size, half ? size / 2f : size),
            item == null ? new[] { frame } : new[] { frame, item }, Key(action), text, inspect);
    }

    private static readonly string[] Abilities = { Tx.scream.Text, Tx.wave.Text, Tx.blink.Text, Tx.repulse.Text, Tx.jet_boots.Text };
    private static readonly string[] Gear = { Tx.suit_storage.Text, Tx.id.Text, Tx.worn_belt.Text, Tx.backpack.Text, Tx.left_pocket_gauze.Text, Tx.right_pocket.Text };
    private static readonly string[] GearArt = { "suit_storage", "id", "belt", "back", "pocket", "pocket" };

    private PreviewCell Action(int i) => Cell($"a{i}", Loc.T(Tx.action, i + 1, Abilities.ElementAtOrDefault(i) ?? Tx.empty.Text),
        Sizes.Actions, "template", PlayAction.ActionButton1 + (byte)i, i switch { 2 => "blink", 3 => "repulse", 4 => "jetboot", _ => null },
        i < 2 ? Abilities[i] : null);

    private PreviewCell Equipment(int i) => Cell($"g{i}", Gear[i], Sizes.Inventory, GearArt[i],
        SlotKeys.ActionOf(i + 1), i == 4 ? "gauze_3" : null, inspect: true);

    private static float Span(List<PreviewCell> row, float gap) => row.Sum(c => c.Box.Width) + Math.Max(0, row.Count - 1) * gap;
    private static float Tallest(List<PreviewCell> row) => row.Count == 0 ? 0 : row.Max(c => c.Box.Height);

    private void Place(PreviewCell c, float x, float y, float scale = 1) =>
        _cells.Add(c with { Box = new HudRect(x, y, c.Box.Width * scale, c.Box.Height * scale) });

    private void Row(List<PreviewCell> row, float x, float bottom, float gap, float fit)
    {
        foreach (PreviewCell c in row)
        {
            Place(c, x, bottom - c.Box.Height * fit, fit);
            x += (c.Box.Width + gap) * fit;
        }
    }

    private float Actions()
    {
        HudOptions hud = _options.Hud;
        if (!hud.ActionBar)
            return 0;
        var row = Enumerable.Range(0, hud.ActionRow ? ActionSlots.Count : Abilities.Length).Select(Action).ToList();
        float gap = 3 * Unit, x = World.Left + 24 * Unit;
        float edge = !Docked && Map.Width > 0 ? Map.Left : World.Right;
        float fit = Math.Min(1, (edge - x - 18 * Unit) / (Span(row, gap) + gap + Sizes.Actions * 0.4f));
        FittedActions = fit < 0.99f;
        float bottom = 20 * Unit + Math.Max(Tallest(row), Sizes.Actions) * fit;
        Row(row, x, bottom, gap, fit);
        x += (Span(row, gap) + gap) * fit;
        float side = Sizes.Actions * fit / 3;
        Place(Cell("prev", Tx.previous_page.Text, side, "scroll_up", PlayAction.PreviousAbilityPage), x, bottom - 3 * side);
        Place(Cell("next", Tx.next_page.Text, side, "scroll_down", PlayAction.NextAbilityPage), x, bottom - side);
        return bottom;
    }

    private void Inventory(float bag, float top, bool open)
    {
        HudOptions hud = _options.Hud;
        InventoryRow row = hud.RowFor(false);
        float u = Unit, h = World.Height, gap = 3 * u;
        bool split = row.Placement == HandsArrangement.Split;
        var left = Cell("left", Tx.left_hand_flashlight.Text, Sizes.Inventory * 1.5f, "hand_l", inspect: true)
            with { Layers = new[] { "hand_l", "lhandactive", "flashlight" } };
        var right = Cell("right", Tx.right_hand.Text, Sizes.Inventory * (row.Size == HandsArrangement.Together ? 1.32f : 1), "hand_r", inspect: true);
        var main = new List<PreviewCell>();
        if (split)
            main.Add(left);
        if (row.Equipment)
            main.AddRange(Enumerable.Range(0, 4).Select(Equipment));
        if (!split)
            main.AddRange(new[] { left, right });
        if (row.Equipment)
            main.AddRange(new[] { Gauze, Equipment(5) });
        if (split)
            main.Add(right);

        float start = World.Left + (bag > 0 ? bag + 33 * u : 15 * u), end = World.Right - 15 * u;
        if (West)
            start = _toolEdge + 15 * u;
        else
            end = _toolEdge - 15 * u;
        float room = end - start;
        float span = Span(main, gap), height = Tallest(main);
        float fit = Math.Min(1, Math.Min(room / span, h * 0.34f / height));
        FittedInventory = fit < 0.99f;
        float anchor = split ? span / 2 : Span(main.TakeWhile(c => c.Id != "right").ToList(), gap) + gap / 2;
        float x = Math.Clamp(World.Left + World.Width / 2 - anchor * fit, start, Math.Max(start, end - span * fit));
        float bottom = h - 20 * u;
        Row(main, x, bottom, gap, fit);

        float chatLeft = World.Left + 24 * u;
        if (open && bag > 0)
        {
            float floor = Math.Max(bag, Math.Max(West ? _toolHeight : 0, x < chatLeft + 3 * (bag + gap) ? height * fit : 0));
            float y = bottom - floor - 10 * u;
            float step = Math.Min(bag + gap, (y - top - 10 * u) / 4);
            string[] names = { "glasses", "head", "neck", "mask", "ears", "uniform", "suit", "gloves", "shoes" };
            for (int i = 0; i < WornBlock.Cells.Length; i++)
            {
                var (_, column, line) = WornBlock.Cells[i];
                string id = names[i];
                bool radio = id == "ears";
                var box = new HudRect(World.Left + 18 * u + step * column, y - (4 - line) * step, step - gap, step - gap);
                _cells.Add(new PreviewCell(id, radio ? Tx.captain_s_headset.Text : char.ToUpperInvariant(id[0]) + id[1..], box,
                    radio ? new[] { "template_small", "com_headset" } : new[] { id }, Inspect: true));
            }
            chatLeft += 3 * step + 8 * u;
        }
        if (WindowChat)
        {
            // Show the resting window in the world area. Neither its saved position nor the live log is read.
            float screenWidth = World.Width + Rail.Width;
            float chatWidth = Math.Min(ChatPlace.RoundWidth * screenWidth, World.Right - 24 * u - chatLeft);
            float clear = Math.Max(height * fit, bag);
            if (West || chatLeft + chatWidth > _toolEdge)
                clear = Math.Max(clear, _toolHeight);
            float chatBottom = bottom - clear - 14 * u;
            float scale = Sizes.Chat / (float)ChatChrome.LogFontSize;
            float chatHeight = Math.Min(Math.Max(ChatPlace.RoundHeight * h, ChatPlace.MinHeight * scale), chatBottom - top - 10 * u);
            if (chatHeight > 2 * ChatInset && chatWidth > 2 * ChatInset)
            {
                Chat = new HudRect(chatLeft, chatBottom - chatHeight, chatWidth, chatHeight);
                ChatFont = Sizes.Chat;
                ChatFrameScale = ChatChrome.Fit(scale, _options.CompactChat, null, chatWidth, chatHeight).Frame;
                float inset = ChatChrome.Inset * ChatFrameScale;
                float header = _options.CompactChat ? ChatChrome.HeaderHeight : (float)TguiWindows.TitleBarHeight;
                ChatHeader = new HudRect(Chat.Left + inset, Chat.Top + inset, chatWidth - 2 * inset, header * ChatFrameScale);
                ChatTabs = new HudRect(ChatHeader.Left, ChatHeader.Bottom + ChatChrome.Gap * ChatFrameScale,
                    ChatHeader.Width, ChatChrome.TabsHeight * ChatFrameScale);
            }
        }
        else if (!Docked && hud.ShowChat)
        {
            float chatBottom = Math.Min(0.8f * h, bottom - height * fit - 14 * u);
            float chatHeight = Math.Min(h * 0.23f, 5 * Sizes.Chat + 10 * u);
            Chat = new HudRect(chatLeft, chatBottom - chatHeight, Math.Min(World.Width / 2, 16 * Sizes.Chat), chatHeight);
            ChatFont = Math.Min(Sizes.Chat, SettingsPreview.Round(chatHeight / 4.5f));
        }
    }

    private float _toolHeight, _toolEdge;

    // Reserve both pieces of chrome and all three lines before placing Status. Keep the rail width fixed
    // so a smaller square map cannot invalidate the measured vitals and shortcut rows.
    private void FitDockedChat(float statusHeight, float gap)
    {
        float above = Map.Height > 0 ? Map.Top + 15 * Unit : 6 * Unit;
        float space = Rail.Height - above - statusHeight - gap - HeaderHeight - EntryHeight - 2 * ChatInset;
        // At extreme advanced text sizes retain a usable map. Sizes.Chat remains the actual pixel sample.
        float mapMinimum = Math.Min(Map.Height, 160 * Unit);
        int fontLimit = (int)MathF.Floor((space - mapMinimum) / (LineCount * LineSpacing));
        ChatFont = Math.Min(Sizes.Chat, Math.Max(11, fontLimit));
        float side = Math.Max(mapMinimum, MathF.Floor(space - LineCount * LineSpacing * ChatFont));
        if (Map.Height > side)
            Map = new HudRect(Rail.Left + (Rail.Width - side) / 2, Map.Top, side, side);
    }

    private void StatusAndTools(float bag)
    {
        HudOptions hud = _options.Hud;
        float u = Unit, gap = 3 * u;
        float v = Docked ? Math.Min(54 * u, (Rail.Width - 20 * u) / 6.25f) : 54 * u;
        var vital = new List<PreviewCell>
        {
            Cell("doll", Tx.health_doll.Text, v * 1.25f, "head0") with { Layers = new[] { "head0", "chest0", "l_arm0", "r_arm0", "l_leg0", "r_leg0" } },
            Cell("health", Tx.health.Text, v, "health0"), Cell("mood", Tx.mood.Text, v, "mood5"), Cell("stamina", Tx.stamina.Text, v, "stamina_full"),
        };
        PreviewCell Combat(float size) => Cell("combat", Tx.combat_mode.Text, size, "combat_off", PlayAction.ToggleCombatMode);
        float quick = Docked ? Math.Min(59 * u, (Rail.Width - 27 * u) / 5) : 60 * u;
        PreviewCell Shortcut(TgKeyButton key) => key switch
        {
            TgKeyButton.Run => Cell("move", Tx.run_walk.Text, quick, "running", PlayAction.ToggleMoveIntent),
            TgKeyButton.Pull => Cell("pull", Tx.pull.Text, quick, "pull", PlayAction.StopPulling, half: true),
            TgKeyButton.Throw => Cell("throw", Tx.@throw.Text, quick, "act_throw", PlayAction.ThrowMode, half: true),
            TgKeyButton.Rest => Cell("rest", Tx.rest.Text, quick, "act_rest", PlayAction.Rest, half: true),
            TgKeyButton.Resist => Cell("resist", Tx.resist.Text, quick, "act_resist", PlayAction.Resist, half: true),
            TgKeyButton.Drop => Cell("drop", Tx.drop.Text, quick, "act_drop", PlayAction.DropItem, half: true),
            _ => Cell("swap", Tx.swap_hands.Text, quick, "act_swap", PlayAction.SwapHand, half: true),
        };
        if (Docked)
        {
            vital.Add(Combat(v * 1.1f));
            float room = Rail.Width - 20 * u;
            float fit = Math.Min(1, room / Span(vital, gap));
            var order = new[] { TgKeyButton.Run, TgKeyButton.Pull, TgKeyButton.Throw, TgKeyButton.Rest, TgKeyButton.Resist, TgKeyButton.Drop, TgKeyButton.Swap };
            var columns = order.Skip(1).Chunk(2).Prepend(new[] { order[0] });
            var shown = columns.Select(pair => pair.Where(k => hud.KeyButtons && !hud.KeyButtonsHidden.Contains(k)).Select(Shortcut).ToList())
                .Where(p => p.Count > 0).ToList();
            float width = shown.Sum(p => p.Max(c => c.Box.Width) + gap);
            float scale = Math.Min(1, room / Math.Max(width, 1));
            float shortcuts = shown.Select(column => gap + column.Sum(c => c.Box.Height + gap) * scale).DefaultIfEmpty().Max();
            float vitals = HeaderHeight + 6 * u + Tallest(vital) * fit;
            float statusHeight = vitals + shortcuts + 8 * u;
            if (DockChat)
                FitDockedChat(statusHeight, gap);
            float y = Map.Height > 0 ? Map.Bottom + 15 * u : 6 * u;
            float bottom = y + vitals;
            Row(vital, Rail.Left + (Rail.Width - Span(vital, gap) * fit) / 2, bottom, gap, fit);
            float x = Rail.Left + (Rail.Width - width * scale) / 2;
            foreach (var column in shown)
            {
                float dy = gap;
                foreach (var c in column)
                {
                    Place(c, x, bottom + dy, scale);
                    dy += (c.Box.Height + gap) * scale;
                }
                x += (column.Max(c => c.Box.Width) + gap) * scale;
            }
            Status = new HudRect(Rail.Left, y, Rail.Width, statusHeight);
            if (DockChat)
                Chat = new HudRect(Rail.Left, Status.Bottom + gap, Rail.Width, Rail.Height - Status.Bottom - gap);
        }
        else
        {
            float y = Math.Max(Map.Bottom + gap, World.Height * 0.43f);
            float fit = Math.Min(1, (World.Height * 0.73f - y) / Span(vital, gap));
            foreach (var c in vital)
            {
                float halfWidth = c.Box.Width * fit / 2;
                Place(c, World.Right - Math.Max(36 * u, halfWidth + 3 * u) - halfWidth, y, fit);
                y += (c.Box.Height + gap) * fit;
            }
        }

        float zone = Pixels("zone", 64 * u), half = (zone - gap) / 2;
        float xEdge = West ? World.Left + 18 * u + (bag > 0 ? bag + 9 * u : 0) + zone : World.Right - 18 * u;
        float floor = World.Height - 20 * u;
        void Stack(params PreviewCell[] column)
        {
            float y = floor, width = column.Max(c => c.Box.Width);
            foreach (var c in column)
            {
                y -= c.Box.Height;
                Place(c, xEdge - width, y);
                y -= gap;
            }
            xEdge -= width + gap;
            _toolHeight = Math.Max(_toolHeight, floor - y);
        }
        if (!Docked)
        {
            if (hud.ShowStatusShortcuts)
            {
                Stack(Combat(quick), Shortcut(TgKeyButton.Resist), Shortcut(TgKeyButton.Pull));
                Stack(Shortcut(TgKeyButton.Run), Shortcut(TgKeyButton.Rest));
            }
            else
                Stack(Combat(quick));
        }
        float target = xEdge;
        var aim = Cell("zone", Tx.target_zone.Text, 64 * u, "zone_sel");
        if (Docked && !hud.KeyButtonsHidden.Contains(TgKeyButton.FloorChanger))
            Stack(aim, Cell("zone", Tx.floor_changer.Text, 64 * u, "floor_change", half: true));
        else
            Stack(aim);
        float x0 = Docked ? target - zone : xEdge - zone, y0 = floor - (Docked ? _toolHeight : 0) - zone;
        void Utility(string id, string name, int col, int line, PlayAction? action = null) =>
            _cells.Add(new PreviewCell(id, name, new HudRect(x0 + col * (half + gap), y0 + line * (half + gap), half, half), new[] { id }, Key(action)));
        Utility("talk_wheel", Tx.language.Text, 0, 0, PlayAction.LanguageMenu);
        Utility("area_edit", Tx.create_area.Text, 1, 0);
        Utility("memories", Tx.memories.Text, 0, 1);
        Utility("craft", Tx.crafting.Text, 1, 1, PlayAction.CraftingMenu);
        _toolEdge = West ? target : x0;
        _toolHeight = Math.Max(_toolHeight, floor - y0);
    }
}
