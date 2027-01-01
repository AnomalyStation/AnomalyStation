using System.Linq;
using Tx = Anomaly.Client.Texts.client_Shared_Play_HudFrame;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>DV784: a docked bar's section: its heading's text, its frame and its heading's place over the frame.</summary>
public readonly record struct DockSection(string Title, HudRect Frame, HudRect Heading);

/// <summary>
/// DV787: a module's place this frame: docked, its section's <paramref name="Body"/> under its <paramref name="Heading"/> in the bar; floating, the
/// piece itself and its name tab's strip above its top left (shown in cursor mode).
/// </summary>
public readonly record struct DockModule(HudModule Module, bool Docked, HudRect Body, HudRect Heading);

/// <summary>
/// DEVIATION(DV782): the docked HUD's places, screen pixels. One bar (<see cref="Bar"/>) at a screen edge holds the docked modules
/// (<see cref="Modules"/>, DV787, DV790: by default top to bottom the Map pane, the Status pane and Chat last): Info's
/// band (<see cref="Info"/>: the version line and the ping chip, inside the Status pane over its row), the Status pane or the
/// floating Status row (<see cref="Status"/>: the vitals in one row, <see cref="Vitals"/>, tg's combat toggle, <see cref="Combat"/>, and tg's key
/// buttons, <see cref="Keys"/>), the alert chips in a column over the view at the bar's inner edge from <see cref="ChipsAt"/>, and the chat window
/// (<see cref="Chat"/>, its own title bar the section's header). DV786: the 3D view is drawn in
/// <see cref="World"/>, everything beside the bar. The action slots
/// (<see cref="Actions"/>, rows filling its width), the minimap (<see cref="Minimap"/>) and an opened container (<see cref="Container"/>; empty:
/// the compact view's own place over the hands; no size: its place moved there) float in the view, or dock. DV783: tg's inventory
/// button (<see cref="WornTab"/>) at the view's bottom left opens the Worn block (<see cref="Worn"/>, tg's clothing slots in cells of
/// <see cref="WornCell"/>, <see cref="WornGap"/> apart; empty while closed) above it.
/// </summary>
public sealed record DockedLayout(HudRect Bar, HudRect World, HudRect Info, HudRect Status, HudRect Chat, LiveHudLayout Vitals, HudRect Combat,
    HudRect ChipsAt, float ChipCell, float ChipGap, HudRect Actions, HudRect Minimap, HudRect WornTab, HudRect Worn, float WornCell, float WornGap,
    IReadOnlyList<DockModule> Modules, HudRect Container = default, HudRect Keys = default, float KeyCell = 0f, HudRect Pager = default)
{
    /// <summary>
    /// DV786: where the view's middle stands across the screen: the middle of <see cref="World"/> in Free space, the screen's middle in Screen middle.
    /// The camera's forward, the crosshair and everything centred on the view stand there.
    /// </summary>
    public float ViewMiddleX { get; init; }

    /// <summary>DV786: the room the hands' row is centred in: <see cref="World"/>, or in Screen middle its widest span centred on the screen's middle.</summary>
    public HudRect HandsRoom { get; init; }

    public HudRect[] ActionCells { get; init; }

    /// <summary>DV793: tg's zone selector over the view, tight against the bar's inner edge (or the alert column beside it) at the bottom.</summary>
    public HudRect ZoneSelector { get; init; }

    // DEVIATION(DV793): tg's quarter-tile utilities use the zone selector's reserved layout tile even if its screen entry is absent.
    public HudRect UtilitySquare(LiveHudRole role)
    {
        float tile = ZoneSelector.Width, half = tile / 2f;
        float left = ZoneSelector.Left + (role is LiveHudRole.Crafting or LiveHudRole.AreaCreator ? half : 0f);
        float bottom = ZoneSelector.Top - FloorChanger.Height;
        float top = bottom - (role is LiveHudRole.Language or LiveHudRole.AreaCreator ? tile : half);
        return new HudRect(left - half, top - half, tile, tile);
    }

    /// <summary>
    /// DV793: tg's floor changer over the view: its wide piece (<c>floor_change</c>), as wide as the zone selector and half as tall, flush on the
    /// selector's top at its left; a theme without the wide piece gets a square one tile tall (<c>floor_change_v</c>). The utility squares stand above it.
    /// </summary>
    public HudRect FloorChanger { get; init; }

    public bool KeysFlat { get; init; }

    /// <summary>
    /// Each key column's square by index when Status wraps individual cells, docked or resized while floating.
    /// </summary>
    public IReadOnlyDictionary<int, HudRect> KeyCells { get; init; }

    /// <summary>Individually sized cells within their columns, before fitting the theme's opaque art.</summary>
    public IReadOnlyDictionary<TgKeyButton, HudRect> KeyTargets { get; init; }

    /// <summary>A resized floating Status: the largest width and height the pane can take (the drag stops growing there); zero while it is not resized.</summary>
    public (float Width, float Height) StatusMost { get; init; }
    public float KeyGap { get; init; }

    /// <summary>DV790: the tabbed pane's tabs on its strip, in order (none without the pane).</summary>
    public IReadOnlyList<(HudModule Tab, HudRect Rect)> PaneTabs { get; init; } = Array.Empty<(HudModule, HudRect)>();

    /// <summary>DV790: the tab the pane shows (<see cref="HudModule.Chat"/>: no pane).</summary>
    public HudModule PaneShowing { get; init; } = HudModule.Chat;

    /// <summary>DV790: how much height the map gives up to make room for Chat.</summary>
    public float MapCut { get; init; }

    /// <summary>The module's place this frame; none (<see cref="DockModule.Body"/> empty) when it is not laid out (a closed container, no minimap).</summary>
    public DockModule Of(HudModule module) => Modules.FirstOrDefault(m => m.Module == module);
}

/// <summary>DV782: the docked HUD's layout (<see cref="DockedLayout"/>) for a screen; the upstream layout is none (every widget at its own place).</summary>
public static class HudFrame
{
    /// <summary>The bar's backing (opaque: the view is pushed, not drawn under it) and its edge on the view's side.</summary>
    public const uint PanelBack = 0x15191EFFu, PanelEdge = 0x3A4452FFu;

    /// <summary>The view keeps at least this share of the screen's width, and at least <see cref="MinWorldPixels"/>.</summary>
    public const float MinWorldShare = 0.45f, MinWorldPixels = 320f;

    /// <summary>The width rule: the bar is this many reference pixels wide (seven bar cells), within <see cref="Least"/> and <see cref="Most"/>.</summary>
    public const float BarWidth = 336f;

    /// <summary>
    /// Info's band in the Status pane folded and open, reference pixels: folded, the version line and the ping chip as the App draws them (upstream's
    /// top room for them less its screen margin); open, room for the dev readout (and the message of the day, not yet sent to the round).
    /// </summary>
    public const float InfoFolded = UiTokens.CardTopRoom - UiTokens.ScreenMargin, InfoOpen = 212f;

    private const int WornColumns = 3, WornRows = 4, ActionColumns = 5;

    /// <summary>DV784: a section's heading height, the padding between its frame and its content and its content's inset, reference pixels.</summary>
    public const float SectionHeading = 16f, SectionPad = 4f, SectionInset = 8f, SectionGap = 12f;

    /// <summary>The strip on the bar's inner edge the player drags to resize it, screen pixels wide: centred on the edge, half over the view.</summary>
    public const float GripPixels = 16f;

    /// <summary>The resize grip of <paramref name="dock"/>'s bar on <paramref name="side"/>: <see cref="GripPixels"/> wide, centred on the inner edge, the bar's height.</summary>
    public static HudRect DockGrip(DockedLayout dock, DockSide side)
        => new(MathF.Round((side == DockSide.Right ? dock.Bar.Left : dock.Bar.Right) - GripPixels / 2f), dock.Bar.Top, GripPixels, dock.Bar.Height);

    /// <summary>
    /// DV790: the Status row's whole-pixel scale for the body, health and mood icons at <paramref name="size"/>: a third, two thirds or all of
    /// upstream's scale for the health indicator and mood face at this unit (3 at 1080 lines and 125 %), rounded, at least 1.
    /// </summary>
    public static int VitalsScale(float u, VitalsSize size)
    {
        int upstream = Math.Max(1, (int)Math.Round(UiTokens.DollPixels * u, MidpointRounding.AwayFromZero) - 1);
        return size switch
        {
            VitalsSize.Compact => Math.Max(1, (int)MathF.Round(upstream / 3f)),
            VitalsSize.Normal => Math.Max(1, (int)MathF.Round(upstream * 2f / 3f)),
            _ => upstream,
        };
    }

    /// <summary>DV790: tg's combat toggle in the Status row at <paramref name="size"/>: an icon at the vitals' scale, a slot cell, or upstream's 84 reference pixels at 125 %.</summary>
    private static float CombatSide(float u, VitalsSize size) => size switch
    {
        VitalsSize.Compact => HudMetrics.IconPixels * VitalsScale(u, size),
        VitalsSize.Normal => MathF.Round(UiTokens.HotbarSlot * u),
        _ => MathF.Round(UiTokens.HotbarSlot * u * 1.4f),
    };

    /// <summary>
    /// DV790: the key buttons' line under the vitals: run or walk in a cell as big as the combat toggle, then three columns of two half-height
    /// cells as wide (the cells' side <see cref="CombatSide"/>).
    /// </summary>
    private static (float Width, float Height) KeySize(float u, VitalsSize size)
    {
        float cell = CombatSide(u, size);
        return (KeyColumns.Length * cell + (KeyColumns.Length - 1) * MathF.Round(UiTokens.ActionCellGap * u), cell);
    }

    /// <summary>The Status pane's padding round its row, reference pixels (7 at 125 %: the pane 82 tall at Normal).</summary>
    public const float StatusPad = 5.6f;

    /// <summary>
    /// The Status pane's least width: the four icons, sharing up to an eighth of their side each (tg's pictures carry transparent margins), and the
    /// combat toggle; the key buttons' line under them.
    /// </summary>
    private static float RowWidth(float u, VitalsSize size)
    {
        float side = HudMetrics.IconPixels * VitalsScale(u, size), icons = 4 * (side - MathF.Floor(side / 8f)) + CombatSide(u, size);
        return Math.Max(icons, KeySize(u, size).Width + CombatSide(u, size) + MathF.Round(UiTokens.ActionCellGap * u));
    }

    /// <summary>The least bar width on <paramref name="metrics"/>: the Status row and a chat window of <paramref name="chatWidth"/>, with their margins.</summary>
    public static float Least(in HudMetrics metrics, float chatWidth, VitalsSize size = VitalsSize.Normal)
    {
        float u = UiTokens.Unit(metrics), margin = MathF.Round(UiTokens.ScreenMargin * u);
        // Individually sized rows can fit to a narrower bar. Keep room for the standard five controls.
        float width = metrics.Sizes is { Legacy: false } ? (5 * 59 + 4 * UiTokens.ActionCellGap) * UiTokens.HudUnit(metrics) : RowWidth(u, size);
        return MathF.Ceiling(Math.Max(width + 2 * (margin + MathF.Round(SectionInset * u)), chatWidth + 2 * margin));
    }

    /// <summary>The most bar width on a screen <paramref name="width"/> pixels wide: the view beside it keeps its least share.</summary>
    public static float Most(float width) => MathF.Floor(Math.Max(0f, width - Math.Max(MinWorldPixels, width * MinWorldShare)));

    /// <summary>
    /// DV790: where Info's band stands in the Status pane: over the row of vitals and buttons (false) or under it. The developer readout's extra height
    /// comes out of the map above, so the pane's top rises and its bottom stays; with the band over the row, the row at the pane's bottom stays where
    /// it is on screen when F3 opens and the band grows upward. Under the row (true) the row would rise with the pane's top. Used once, where the
    /// band's and the row's tops are computed.
    /// </summary>
    public const bool InfoBelowVitals = false;

    /// <summary>
    /// Whether the docked bar is on the screen: the docked layout chosen, the HUD shown and the inventory closed, on the human HUD or for a ghost
    /// (<paramref name="ownType"/>: the own mob's type, null while it is not known). A ghost has no vitals, hands or worn slots, so its bar holds the map and
    /// the chat.
    /// </summary>
    public static bool Docks(HudLayoutKind layout, bool humanHud, string ownType, bool inventoryOpen, bool hudShown)
        => layout == HudLayoutKind.Docked && (humanHud || IsType(ownType, PlaySession.GhostType)) && !inventoryOpen && hudShown;

    /// <summary>
    /// Whether the docked layout is chosen for a mob whose HUD never has the bar: a cyborg, the AI, an animal, the blob's overmind. Its chat stands in a window
    /// of its own. False while the own type is not known and for a human whose HUD is still on its way, so that window does not open for a moment.
    /// </summary>
    public static bool Barless(HudLayoutKind layout, bool humanHud, string ownType)
        => layout == HudLayoutKind.Docked && !humanHud && ownType != null && !IsType(ownType, "/mob/dead") && !IsType(ownType, "/mob/living/carbon/human");

    private static bool IsType(string type, string parent) => type?.StartsWith(parent, StringComparison.Ordinal) == true;

    /// <summary>DV787: a docked Container section's body, reference pixels high (one row of five cells and its header line).</summary>
    public const float ContainerBody = 113f;

    /// <summary>
    /// The docked layout on <paramref name="metrics"/>: a bar of <paramref name="preferred"/> pixels (0: the width rule's, <see cref="BarWidth"/> times
    /// the unit) kept from <see cref="Least"/> to <see cref="Most"/>, at <paramref name="side"/>; null where the least is more than the most (a
    /// narrow screen at a large HUD scale: the upstream layout then). The chat window is at least <paramref name="chatWidth"/> wide; the minimap at
    /// most <paramref name="minimapSide"/> floating (0: none). <paramref name="infoOpen"/>: the developer readout, which grows Info;
    /// <paramref name="wornOpen"/>: the Worn block shown. DV787: the modules as <paramref name="arrangement"/> has them (null: the defaults), the
    /// Container only while <paramref name="containerOpen"/>. DV790: the Status pane at <paramref name="vitals"/> with tg's key buttons in its row while
    /// <paramref name="keys"/>, with Info's band and the alert chips at the inner edge. DV1098: <paramref name="showChat"/> reserves space for Chat.
    /// Only an automatic bar grows to fit <paramref name="chatPreferredWidth"/> and the requested map side.
    /// </summary>
    public static DockedLayout Docked(in HudMetrics metrics, float preferred, float chatWidth, float minimapSide, DockSide side = DockSide.Right,
        ViewCentring centring = ViewCentring.Free, bool infoOpen = false, int chips = 0, bool wornOpen = false, HudArrangement arrangement = null,
        bool containerOpen = false, bool keys = false, VitalsSize vitals = VitalsSize.Normal, bool beltCells = false,
        int mapHeightPercent = 0, int statusHeightPercent = 0, int chatHeightPercent = 0,
        IReadOnlySet<TgKeyButton> visibleKeys = null, IReadOnlySet<LiveHudRole> visibleVitals = null,
        HandsArrangement handsArrangement = HandsArrangement.Together, bool storageSlots = true, bool wornTab = true, bool floorSquare = false,
        bool actionBar = true, bool showChat = true, float chatPreferredWidth = 0f)
    {
        float u = UiTokens.Unit(metrics), margin = MathF.Round(UiTokens.ScreenMargin * u), gap = MathF.Round(SectionGap * u);
        float head = MathF.Round(SectionHeading * u), inset = MathF.Round(SectionInset * u), pad = MathF.Round(SectionPad * u), statusPad = MathF.Round(StatusPad * u);
        float least = Least(metrics, showChat ? chatWidth : 0f, vitals), most = Most(metrics.Width);
        if (least > most)
            return null;
        arrangement ??= new HudArrangement();
        // DEVIATION(DV1098): a resized bar keeps its width. Otherwise size the bar for the
        // installed map and the chat controls, subject to the world's minimum width.
        bool hasMap = minimapSide > 0f && arrangement.IsDocked(HudModule.Map);
        float border = 2 * (margin + pad);
        float automatic = Math.Max(MathF.Round(BarWidth * u), least);
        bool fresh = metrics.Sizes is { Legacy: false };
        float mapTarget = fresh ? MathF.Round(360f * UiTokens.MinimapUnit(metrics))
            : MathF.Round((automatic - border) * (metrics.Sizes?.Minimap ?? 100) / 100f);
        if (fresh)
            automatic = Math.Max(MathF.Round(292f * UiTokens.HudUnit(metrics)), hasMap ? mapTarget + border : 0f);
        else if (hasMap)
            automatic = mapTarget + border;
        if (showChat)
            automatic = Math.Max(automatic, chatPreferredWidth + 2 * margin);
        float w = MathF.Round(Math.Clamp(preferred > 0f ? preferred : automatic, least, most));
        bool right = side == DockSide.Right;
        var bar = new HudRect(right ? metrics.Width - w : 0f, 0f, w, metrics.Height);
        var world = new HudRect(right ? 0f : w, 0f, metrics.Width - w, metrics.Height);
        // DV786: Free space centres the view in what the bar leaves; Screen middle keeps it on the screen's middle (no lens shift, more of the view
        // on the side away from the bar), the hands' row centred there in the widest span round it clear of the worn button at the view's left
        bool screenMiddle = centring == ViewCentring.Screen;
        float middleX = screenMiddle ? metrics.Width / 2f : world.Left + world.Width / 2f;
        float wearSide = !wornTab ? 0f : metrics.Sizes == null ? MathF.Round(UiTokens.HotbarSlot * u) : WornBlock.Side(metrics);
        float clearLeft = world.Left + margin + wearSide + gap, reach = Math.Min(middleX - clearLeft, world.Right - middleX);
        // The normalized row reserves the wearable tab itself. A very wide dock can leave the screen
        // center outside the view, in which case the row still needs the usable width of the view.
        if (metrics.Sizes != null)
        {
            reach = Math.Min(middleX - world.Left, world.Right - middleX);
            if (reach < wearSide + 2 * margin + 2 * HudMetrics.IconPixels)
                screenMiddle = false;
        }
        var handsRoom = screenMiddle ? new HudRect(middleX - reach, 0f, 2f * reach, metrics.Height) : world;

        float left = bar.Left + margin, inner = w - 2 * margin;
        float vGap = MathF.Round(UiTokens.VitalsMargin * u), cellGap = MathF.Round(UiTokens.ActionCellGap * u);
        float chipCell = MathF.Round(UiTokens.AlertChip * u), chipGap = MathF.Round(UiTokens.AlertChipGap * u);
        // the Status pane: the four icons at the size's scale and tg's combat toggle in a row, the key buttons' line under them while shown
        int scale = VitalsScale(u, vitals);
        float iconSide = HudMetrics.IconPixels * scale, combatSide = CombatSide(u, vitals);
        (float keyWidth, float keyHeight) = KeySize(u, vitals);
        float iconAdvance = iconSide - MathF.Floor(iconSide / 8f) + cellGap;
        bool floorShown = visibleKeys?.Contains(TgKeyButton.FloorChanger) == true;
        if (visibleKeys != null)
        {
            keyWidth = Math.Max(0f, KeyColumns.Count(column => column.Any(visibleKeys.Contains)) * (combatSide + cellGap) - cellGap);
            keys &= keyWidth > 0f;
        }
        int vitalCount = visibleVitals?.Count ?? 4;
        bool combatShown = visibleVitals == null || visibleVitals.Contains(LiveHudRole.CombatToggle);
        if (visibleVitals != null && combatShown)
            vitalCount--;
        float vitalWidth = vitalCount == 0 ? 0f : (vitalCount - 1) * iconAdvance + iconSide;
        float combatWidth = combatShown ? combatSide + (keys ? cellGap : 0f) : 0f;
        bool dockedStatus = arrangement.IsDocked(HudModule.Status);
        bool flat = keys && dockedStatus
            && inner - 2 * inset >= vitalWidth + (vitalCount > 0 ? cellGap : 0f) + combatWidth + keyWidth;
        float vitalBand = vitalCount > 0 ? iconSide : 0f;
        float actionBand = combatShown || keys ? combatSide : 0f;
        float band = Math.Max(vitalBand, actionBand);
        float actionOffset = vitalCount == 0 ? 0f : band + vGap;
        float rowHeight = keys && !flat ? actionOffset + keyHeight : band;
        float statusHeight = rowHeight > 0f ? rowHeight + 2 * statusPad : 0f; // the row's own block; a floating Status is this tall
        float metricsHeight = metrics.Height;
        float Requested(int percent) => MathF.Round(percent / 100f * metricsHeight);
        float rowWidth = Math.Max(RowWidth(u, vitals), keyWidth + combatWidth) + 2 * inset;
        // DEVIATION(DV793): the bar and a resized floating Status wrap individual icons and whole key columns.
        bool wrapDock = dockedStatus && metrics.Sizes != null;
        bool wrapped = statusHeight > 0f && (wrapDock || !dockedStatus && arrangement.FloatSizes.ContainsKey(HudModule.Status));
        HudRect[] flow = null;
        var squares = new List<(float Side, float Gap)>();
        var keyColumnsShown = new List<int>(); // each key column's index in KeyColumns, in the order their squares follow the toggle's
        StatusRow sized = null;
        if (wrapDock || StatusIcons.CustomRow(metrics.Sizes))
        {
            sized = new StatusRow(metrics, vitals, iconSide, combatSide, visibleVitals, keys, visibleKeys, cellGap, vGap);
            squares = sized.Squares;
            keyColumnsShown = sized.Columns;
            if (!wrapped)
            {
                // A floating pane starts with two automatic bands until its first resize.
                sized.FitBands(world.Width - 2 * (margin + inset));
                rowWidth = sized.Width + 2 * inset;
                statusHeight = sized.Height > 0f ? sized.Height + 2 * statusPad : 0f;
            }
        }
        else if (wrapped)
        {
            squares.AddRange(Enumerable.Repeat((iconSide, iconAdvance - iconSide), vitalCount));
            if (combatShown)
                squares.Add((combatSide, cellGap));
            for (int i = 0; keys && i < KeyColumns.Length; i++)
                if (visibleKeys == null || KeyColumns[i].Any(visibleKeys.Contains))
                {
                    keyColumnsShown.Add(i);
                    squares.Add((combatSide, cellGap));
                }
        }
        // DV1098: the nominal map size sets the automatic height. A wider bar reveals more tiles.
        float mapContentHeight = inner - 2 * pad;
        if (hasMap && metrics.Sizes != null && (preferred <= 0f || fresh && mapHeightPercent == 0 && chatHeightPercent == 0))
            mapContentHeight = Math.Min(mapContentHeight, mapTarget);
        float infoFloor = MathF.Ceiling(InfoFolded * u), infoHeight = MathF.Ceiling((infoOpen ? InfoOpen : InfoFolded) * u);
        float statusBand = statusHeight > 0f && dockedStatus ? infoHeight : 0f, paneStatus = statusHeight + statusBand;
        bool actionsDocked = arrangement.IsDocked(HudModule.Actions);
        ActionStrip strip = actionBar && actionsDocked ? ActionsMenu.Bar(metrics, inner - 2 * pad, ActionColumns) : default;
        List<HudModule> tabs = arrangement.PaneTabs;
        if (minimapSide <= 0f)
            tabs.Remove(HudModule.Map);
        HudModule showing = tabs.FirstOrDefault(HudModule.Chat);
        bool Present(HudModule m) => m switch
        {
            HudModule.Map => false, // a tab of the pane, or floating
            HudModule.Actions => actionBar,
            HudModule.Container => containerOpen,
            HudModule.Info => false, // never a module: its band is part of Status
            HudModule.Pane => tabs.Count > 0,
            HudModule.Status => statusHeight > 0f,
            _ => true,
        };
        // with the map floating the Pane is gone and Status takes a heading of its own, for the strip's buttons
        bool statusHeaded = !Present(HudModule.Pane);
        float BodyHeight(HudModule m) => m switch
        {
            HudModule.Status => paneStatus,
            HudModule.Pane => mapContentHeight + 2 * pad,
            HudModule.Actions => strip.Area.Height + 2 * pad,
            _ => MathF.Round(ContainerBody * u),
        };

        // the docked panes, full-width rows top to bottom a gap apart: Status with no header, the tabbed pane under its tab strip, the others under
        // their headers; Chat last, with what the others leave; the map's height cut to leave Chat half the bar between its margins
        float chatBottom = metrics.Height - margin, halfBar = (metrics.Height - 2 * margin) / 2f;
        if (!showChat)
            chatHeightPercent = 0; // leave the saved split intact while the HUD log is hidden
        float minChat = showChat ? Math.Min(halfBar, MathF.Round(ChatPlace.MinHeight * metrics.Height / 1080f)) : 0f;
        float chatReserve = !showChat ? 0f : chatHeightPercent == 0 ? halfBar : Math.Clamp(Requested(chatHeightPercent), minChat, 2 * halfBar);
        float fixedHeight = arrangement.Docked.Where(m => m != HudModule.Chat && Present(m))
            .Sum(m => (m == HudModule.Status && !statusHeaded ? 0f : head) + (m is HudModule.Pane or HudModule.Status ? 0f : BodyHeight(m)) + gap);
        float minMap = MinMapBody(u);
        float mapHeight = showing == HudModule.Map ? BodyHeight(HudModule.Pane) : 0f;
        if (mapHeight > 0f && mapHeightPercent != 0)
            mapHeight = Math.Max(minMap, Requested(mapHeightPercent));
        if (dockedStatus && wrapped)
        {
            // Measure against the actual inner width before allocating the Map and Chat split.
            // Let the map and expanded Info give up their usual space before shrinking the cells.
            float available = 2 * halfBar - fixedHeight - (mapHeight > 0f ? minMap : 0f);
            float reserve = chatHeightPercent == 0 && mapHeightPercent != 0 ? minChat : chatReserve;
            if (chatHeightPercent == 0 && statusHeightPercent != 0)
                reserve = Math.Clamp(available - Requested(statusHeightPercent), minChat, reserve);
            float width = inner - 2 * inset;
            var rows = Wrap(squares, left + inset, 0f, width, cellGap);
            float content = available - infoFloor - 2 * statusPad;
            float room = Math.Max(HudMetrics.IconPixels, content - reserve);
            if (rows.Height > room || squares.Any(s => s.Side > width))
            {
                // A manual Chat request can reach 100%. Leave room for readable controls first,
                // while retaining the chat minimum and the ordinary automatic split.
                float limit = chatHeightPercent == 0 ? room : Math.Max(room, content - minChat);
                sized.FitWrapped(width, room, cellGap, limit);
                rows = Wrap(squares, left + inset, 0f, width, cellGap);
            }
            flow = rows.Places;
            flat = keys && rows.Height == squares.Max(s => s.Side);
            statusHeight = rows.Height + 2 * statusPad;
            paneStatus = statusHeight + statusBand;
        }
        if (dockedStatus)
            fixedHeight += paneStatus;
        if (dockedStatus && statusHeightPercent != 0)
        {
            float extra = Math.Clamp(Requested(statusHeightPercent) - paneStatus, 0f,
                Math.Max(0f, 2 * halfBar - fixedHeight - (mapHeight > 0f ? minMap : 0f) - (chatHeightPercent == 0 ? minChat : chatReserve)));
            paneStatus += extra;
            fixedHeight += extra;
            if (extra > 0f && chatHeightPercent == 0)
                chatReserve = minChat;
        }
        if (mapHeightPercent != 0 && chatHeightPercent == 0)
            chatReserve = minChat;
        float needed = fixedHeight + mapHeight + chatReserve - 2 * halfBar;
        float mapCut = Math.Clamp(needed, 0f, Math.Max(0f, mapHeight - minMap));
        // the map already at its least and Chat still under half: Info's band gives up the room left, never going under its folded height
        float bandCut = statusBand > infoFloor ? Math.Clamp(needed - mapCut, 0f, statusBand - infoFloor) : 0f;
        (statusBand, paneStatus, fixedHeight) = (statusBand - bandCut, paneStatus - bandCut, fixedHeight - bandCut);
        // With a fixed chat height, the map takes the remaining space. Without it, anchor Chat to the bottom.
        float spare = chatHeightPercent == 0 ? 0f : Math.Max(0f, 2 * halfBar - fixedHeight - mapHeight + mapCut - chatReserve);
        var modules = new List<DockModule>(7);
        var paneTabs = new List<(HudModule Tab, HudRect Rect)>(2);
        float y = margin;
        HudRect chat = default, mapCanvas = default;
        foreach (HudModule m in arrangement.Docked)
        {
            if (m == HudModule.Chat)
            {
                // Keep the insertion line and the container's measuring width even with Chat off.
                if (!hasMap && chatHeightPercent != 0)
                    y = Math.Max(y, chatBottom - chatReserve);
                chat = new HudRect(left, y, inner, showChat ? Math.Max(0f, chatBottom - y) : 0f);
                modules.Add(new DockModule(m, true, chat, default));
                continue;
            }
            if (!Present(m))
                continue;
            bool headless = m == HudModule.Status && !statusHeaded;
            float top = headless ? y : y + head, height = m == HudModule.Pane && mapHeight > 0f ? mapHeight - mapCut : BodyHeight(m);
            if (m == HudModule.Pane)
                height += spare;
            var body = new HudRect(left, top, inner, height);
            var heading = headless ? default : new HudRect(left, y, inner, head);
            modules.Add(new DockModule(m, true, body, heading));
            if (m == HudModule.Pane)
            {
                float tabWidth = MathF.Round(PaneTabWidth * u);
                for (int i = 0; i < tabs.Count; i++)
                    paneTabs.Add((tabs[i], new HudRect(left + i * (tabWidth + pad), y, tabWidth, head)));
                if (showing == HudModule.Map)
                    mapCanvas = new HudRect(body.Left + pad, body.Top + pad, body.Width - 2 * pad, body.Height - 2 * pad);
            }
            y = body.Bottom + gap;
        }

        // the alert chips: a column over the view against the bar's inner edge, from the top down
        float chipLeft = right ? bar.Left - chipGap - chipCell : bar.Right + chipGap;
        var chipsAt = new HudRect(chipLeft, margin, chipCell, metrics.Height - 2 * margin);

        // the floating pieces at their saved places (kept on the screen and off the bar) or their defaults: the action slots in one row over the
        // view's top left; the map at the view's top right beside the alert column; the Status row at the view's bottom right over the hands and
        // their hint strip
        (HudRect tab, HudRect worn, float wornCell, float wornGap) = wornTab ? WornPlaces(metrics, world, wornOpen, wearSide) : default;
        HandsLayout hands = LiveHud.Hands(metrics, true, true, LiveHud.Layout(metrics, human: true), 1f, arrangement: handsArrangement,
            within: handsRoom, wornTab: tab);
        HudRect span = LiveHud.HintSpan(metrics, hands);
        float actionsLeft = !right && chips > 0 ? chipLeft + chipCell + chipGap : world.Left + margin;
        float actionsRight = right && chips > 0 ? chipLeft - chipGap : world.Right - margin;
        float mapRight = right ? chipLeft - MathF.Round(8f * u) : world.Right - margin;
        float mapRoom = Math.Min(mapRight - world.Left - margin, metrics.Height - 2 * margin);
        float mapSide = MathF.Floor(Math.Min(minimapSide, mapRoom));
        var mapAt = mapSide <= 0f ? default : new HudRect(mapRight - mapSide, margin, mapSide, mapSide);
        if (actionBar && !actionsDocked)
        {
            if (!tabs.Contains(HudModule.Map) && mapAt.Width > 0f && metrics.Sizes != null)
                actionsRight = Math.Min(actionsRight, Math.Max(actionsLeft + world.Width / 3f, mapAt.Left - gap));
            strip = ActionsMenu.Bar(metrics, actionsRight - actionsLeft);
        }
        var actionsAt = new HudRect(actionsLeft, margin, strip.Width, strip.Area.Height);

        if (wornTab && wornOpen && metrics.Sizes != null)
            (worn, wornCell) = WornBlock.Fit(tab, wornGap, gap, span, actionsDocked ? 0f : actionsAt.Bottom, world.Right - margin);
        else if (worn.Width > 0f && worn.Left < span.Right && span.Left < worn.Right && worn.Bottom > span.Top - gap) // above the hint strip's largest place too
            worn = worn with { Top = span.Top - gap - worn.Height };

        // DEVIATION(DV793): the zone selector stays beside the bar, clear of the hands, chips and worn slot panel. A floating Status does not push it: the
        // Status pane keeps off the selector's column instead, so the selector never hops across the hands and hotbar.
        float tile = MathF.Round(metrics.Tile);
        bool fitColumn = metrics.Sizes is { } selected && (!selected.Legacy || selected.IconPercent("zone") != 100);
        if (fitColumn)
        {
            tile = StatusIcons.Side(metrics.Sizes, "zone", metrics.Sizes.Legacy ? tile : 64f * StatusIcons.Buttons(metrics));
            tile = Math.Max(2f, Math.Min(tile, MathF.Floor(Math.Min(world.Width / 2f - chipGap, metrics.Height / 3.2f))));
        }
        // the floor changer stands flush on the selector and the utility squares on it, so the three move outward as one column
        List<HudRect> taken = ChipRow(chipsAt, chipCell, chipGap, bar.Left, chips);
        taken.Add(tab);
        int wornIndex = taken.Count;
        taken.AddRange(new[] { worn, hands.Left, hands.Right, hands.Hotbar, span });
        if (fitColumn && actionBar && !arrangement.IsDocked(HudModule.Actions) && !arrangement.Floating.ContainsKey(HudModule.Actions))
            taken.Add(actionsAt);
        float zoneBottom = metrics.Height - MathF.Round(5f * tile / HudMetrics.IconPixels);
        float zoneLeft, floorHeight, columnTop;
        float edge = right ? bar.Left : bar.Right;
        while (true)
        {
            floorHeight = !floorShown ? 0f : floorSquare ? tile : MathF.Round(tile / 2f);
            columnTop = zoneBottom - 2 * tile - floorHeight - cellGap;
            zoneLeft = right ? edge - chipGap - tile : edge + chipGap;
            HudRect over = taken.FirstOrDefault(r => r.Width > 0f && r.Bottom > columnTop && r.Top < zoneBottom
                && r.Left < zoneLeft + tile && zoneLeft < r.Right);
            if (over.Width <= 0f)
                break;
            float next = right ? over.Left : over.Right, nextLeft = right ? next - chipGap - tile : next + chipGap;
            float viewCentre = world.Left + world.Width / 2f;
            if (nextLeft >= world.Left && nextLeft + tile <= world.Right && (!fitColumn || (right ? nextLeft >= viewCentre : nextLeft + tile <= viewCentre)))
            {
                edge = next;
                continue;
            }
            if (!fitColumn)
                break;
            // DEVIATION(DV1098): a wide hand row can fill the remaining space on this side.
            // Try above the obstruction on the same side before reducing the column.
            edge = right ? bar.Left : bar.Right;
            float above = taken.Where(r => r.Width > 0f && r.Bottom > columnTop && r.Top < zoneBottom).Max(r => r.Top) - chipGap;
            if (above >= zoneBottom - columnTop)
                zoneBottom = above;
            else if (tile > 2f)
            {
                // Don't skip the native 32 px target. On a left dock the clothing block
                // shares this half of the view. Only refit it if the full column failed
                // at native size, keeping the tab, hand positions and panel alignment.
                float smaller = MathF.Floor(tile * 0.9f);
                if (tile > HudMetrics.IconPixels)
                    smaller = Math.Max(HudMetrics.IconPixels, smaller);
                else if (!right && tile == HudMetrics.IconPixels && worn.Right > viewCentre - chipGap - tile)
                {
                    var fit = WornBlock.Fit(tab, wornGap, gap, span, actionsDocked ? 0f : actionsAt.Bottom, viewCentre - chipGap - tile);
                    if (fit.Cell >= HudMetrics.IconPixels && fit.Cell < wornCell)
                    {
                        (worn, wornCell) = fit;
                        taken[wornIndex] = worn;
                        smaller = tile; // retry once with the corrected panel bounds
                    }
                }
                tile = smaller;
                zoneBottom = metrics.Height - MathF.Round(5f * tile / HudMetrics.IconPixels);
            }
            else
                break;
        }
        var zone = new HudRect(zoneLeft, zoneBottom - tile, tile, tile);
        var zoneColumn = new HudRect(zoneLeft, columnTop, tile, zoneBottom - columnTop);
        // DEVIATION(DV793): the floor changer is Docked's own piece over the view, flush on top of the zone selector
        var floorChanger = floorShown ? new HudRect(zoneLeft, zone.Top - floorHeight, tile, floorHeight) : default;

        // DV793: measure after the selector has its final place. A tall pane must fit beside the column.
        float statusW = rowWidth, statusH = statusHeight;
        float beside = Math.Min(world.Width - 2 * margin, right ? zoneColumn.Left - world.Left : world.Right - zoneColumn.Right);
        (float Width, float Height) statusMost = default;
        if (!dockedStatus && wrapped && squares.Count > 0)
        {
            (int requestedW, int requestedH) = arrangement.FloatSizes[HudModule.Status];
            float cellWidth = squares.Max(q => q.Side), leastW = cellWidth + 2 * inset;
            float mostH = metrics.Height - Math.Max(2 * margin, head);
            float wantedH = Math.Min(MathF.Round(requestedH * metrics.Height / HudArrangement.ReferenceHeight), mostH);
            float mostW = world.Width - 2 * margin;
            if (head + wantedH > columnTop)
                mostW = beside;
            if (sized != null)
                leastW = Math.Min(leastW, mostW);
            statusMost = (Math.Max(leastW, mostW), mostH);
            statusW = Math.Clamp(MathF.Round(requestedW * metrics.Width / HudArrangement.ReferenceWidth), leastW, statusMost.Width);
            float ContentHeight() => Wrap(squares, 0f, 0f, statusW - 2 * inset, cellGap).Height + 2 * statusPad;
            statusH = Math.Max(wantedH, ContentHeight());
            // At large icon sizes a single column can run off the screen. Add a square per row until the heading fits too.
            while (statusH > mostH && statusW < statusMost.Width)
            {
                statusW = Math.Min(statusW + cellWidth + cellGap, statusMost.Width);
                statusH = Math.Max(wantedH, ContentHeight());
            }
            // The wrapped rows can be taller than the requested body. A wide pane that no longer
            // fits above the selector has to use the width beside it, including on the left dock.
            if (sized != null && head + statusH > columnTop && statusW > beside)
            {
                statusMost = (beside, mostH);
                statusW = beside;
                statusH = Math.Max(wantedH, ContentHeight());
            }
            if (sized != null && (statusH > mostH || cellWidth > statusW - 2 * inset))
            {
                sized.FitWrapped(statusW - 2 * inset, mostH - 2 * statusPad, cellGap);
                statusH = Math.Max(wantedH, ContentHeight());
            }
        }
        else if (sized != null && !dockedStatus && statusH > 0f
            && (head + statusH > metrics.Height || (head + statusH > columnTop && statusW > beside)))
        {
            // Before the first resize the pane has two automatic bands. Keep them, fitting them
            // beside the final selector column only when the heading and body cannot clear it.
            sized.FitBands(beside - 2 * inset, metrics.Height - head - 2 * statusPad);
            statusW = sized.Width + 2 * inset;
            statusH = sized.Height + 2 * statusPad;
        }
        float statusBottom = (span.Right > world.Right - margin - statusW ? Math.Min(hands.Left.Top, span.Top) : hands.Left.Top) - margin;
        var statusAt = new HudRect((right ? chipLeft - chipGap : world.Right - margin) - statusW, statusBottom - statusH, statusW, statusH);

        // The floating Status can overlap the readout. Keep its drag handle on screen above the body.
        HudMetrics screenMetrics = metrics;
        HudRect Place(HudModule m, HudRect fallback)
        {
            bool isStatus = m == HudModule.Status;
            if (!arrangement.Floating.TryGetValue(m, out (int X, int Y) saved))
                return isStatus ? Clear(fallback, screenMetrics, bar, zoneColumn, head) : fallback;
            (float x, float top) = HudArrangement.FromReference(saved, fallback.Width, screenMetrics, side);
            return Clear(new HudRect(x, top, fallback.Width, fallback.Height), screenMetrics, bar, isStatus ? zoneColumn : default,
                isStatus || m == HudModule.Actions ? head : 0f);
        }
        foreach (HudModule m in new[] { HudModule.Status, HudModule.Map, HudModule.Actions, HudModule.Container })
        {
            bool docked = m == HudModule.Map ? tabs.Contains(HudModule.Map) : arrangement.IsDocked(m);
            if (docked || (m == HudModule.Map ? mapSide <= 0f : !Present(m)))
                continue;
            HudRect body = m switch
            {
                HudModule.Status => Place(m, statusAt),
                HudModule.Map => Place(m, mapAt),
                HudModule.Actions => Place(m, actionsAt),
                _ => arrangement.Floating.ContainsKey(m) ? Place(m, default) : default, // the compact view's own place unless moved
            };
            modules.Add(new DockModule(m, false, body, body.Height > 0f || m == HudModule.Container ? new HudRect(body.Left, body.Top - head, body.Width, head) : default));
        }
        var layout = new DockedLayout(bar, world, default, default, chat, default, default, chipsAt, chipCell, chipGap, default, default, default, default, 0f,
            cellGap, modules) { PaneTabs = paneTabs, PaneShowing = showing, MapCut = mapCut };
        DockModule status = layout.Of(HudModule.Status), actions = layout.Of(HudModule.Actions);
        DockModule container = layout.Of(HudModule.Container), floatingMap = layout.Of(HudModule.Map);

        // the Status row in its body: the icons and the toggle left to right, centred on the band, squeezed together where the row is short (tg's
        // pictures carry transparent margins); the key buttons' line under them from the left
        // DV790: Info's band across the docked Status pane's inner width, over the row (or under it), the row at the pane's bottom (or its top)
        HudRect row = status.Body;
        int nextSquare = 0;
        HudRect infoBody = statusBand > 0f ? new HudRect(row.Left, InfoBelowVitals ? row.Top + statusHeight : row.Top, row.Width, statusBand) : default;
        float rowTop = statusBand > 0f && !InfoBelowVitals ? row.Bottom - statusHeight : row.Top;
        float x0 = row.Left + inset, top0 = rowTop + statusPad, middle = top0 + band / 2f;
        if (flow != null)
        {
            // The final pane order, manual height and Info cut determine the rows' vertical origin.
            for (int i = 0; i < flow.Length; i++)
                flow[i] = flow[i] with { Top = top0 + flow[i].Top };
        }
        else if (wrapped)
            flow = Wrap(squares, x0, top0, row.Width - 2 * inset, cellGap).Places;
        else if (sized != null)
            flow = sized.Place(x0, top0);
        float iconGap = flat || visibleVitals != null ? iconAdvance - iconSide
            : Math.Clamp(MathF.Floor((row.Width - 2 * inset - combatSide - 4 * iconSide) / 4f), -MathF.Floor(iconSide / 8f), vGap);
        HudRect Square(float at, float s) => new(at, MathF.Round(middle - s / 2f), s, s);
        float nextIcon = x0;
        HudRect Vital(LiveHudRole kind)
        {
            if (visibleVitals != null && !visibleVitals.Contains(kind))
                return default;
            if (flow != null)
                return flow[nextSquare++];
            HudRect square = Square(nextIcon, iconSide);
            nextIcon = square.Right + iconGap;
            return square;
        }
        HudRect doll = Vital(LiveHudRole.Doll), health = Vital(LiveHudRole.Health), mood = Vital(LiveHudRole.Mood), stamina = Vital(LiveHudRole.Stamina);
        float actionX = keys && !flat || vitalCount == 0 ? x0 : nextIcon - iconGap + (flat ? cellGap : iconGap);
        float actionY = keys && !flat ? top0 + actionOffset : Square(actionX, combatSide).Top;
        var combat = !combatShown ? default : flow != null ? flow[nextSquare++] : new HudRect(actionX, actionY, combatSide, combatSide);
        float availableKeys = Math.Max(0f, row.Right - inset - actionX - combatWidth);
        var keyPlace = keys ? new HudRect(actionX + combatWidth, actionY, Math.Min(availableKeys, keyWidth), keyHeight) : default;
        Dictionary<int, HudRect> keyCells = null;
        Dictionary<TgKeyButton, HudRect> keyTargets = null;
        if (flow != null)
        {
            keyCells = keyColumnsShown.ToDictionary(column => column, _ => flow[nextSquare++]);
            keyPlace = keyCells.Count == 0 ? default : new HudRect(keyCells.Values.Min(c => c.Left), keyCells.Values.Min(c => c.Top),
                keyCells.Values.Max(c => c.Right) - keyCells.Values.Min(c => c.Left), keyCells.Values.Max(c => c.Bottom) - keyCells.Values.Min(c => c.Top));
            if (sized != null)
            {
                keyTargets = sized.Targets(keyCells);
                if (keyCells.Count > 0)
                    combatSide = keyCells.Values.Max(c => c.Width);
                scale = Math.Max(1, (int)MathF.Round(doll.Width / HudMetrics.IconPixels));
                if (!wrapped)
                    keyCells = null;
            }
        }
        float actionPad = actions.Docked ? pad : 0f;
        strip = strip.At(actions.Body.Left + actionPad, actions.Body.Top + actionPad);
        return layout with
        {
            KeyTargets = keyTargets,
            Info = infoBody, Status = status.Body, Vitals = new LiveHudLayout(doll, scale, true, health, mood, scale, stamina), Combat = combat,
            Actions = strip.Area, Minimap = mapCanvas.Width > 0f ? mapCanvas : floatingMap.Body, Container = container.Body, WornTab = tab, Worn = worn,
            ViewMiddleX = middleX, HandsRoom = handsRoom, WornCell = wornCell, WornGap = wornGap, Keys = keyPlace, KeyCell = keys ? combatSide : 0f, KeysFlat = flat,
            ZoneSelector = zone, FloorChanger = floorChanger, KeyGap = cellGap, KeyCells = keyCells, StatusMost = statusMost,
            ActionCells = strip.Slots ?? Array.Empty<HudRect>(), Pager = strip.Pager,
        };
    }

    /// <summary>
    /// DV782: the docked map's canvas in local pixels, drawn at the floating map's HUD and resolution <paramref name="scale"/> to fill
    /// <paramref name="place"/> exactly. The pane keeps its own height and the width of the bar.
    /// </summary>
    public static (float Width, float Height) DockedMapCanvas(HudRect place, float scale) => (place.Width / scale, place.Height / scale);

    private static float MinMapBody(float unit) => MathF.Round(48f * unit) + 2 * MathF.Round(SectionPad * unit);

    /// <summary>A Map grip drag adjusts its share of the space it shares with manually sized Chat.</summary>
    public static (int Map, int Chat) ResizeMapSplit(in HudMetrics metrics, float combinedHeight, float requestedMap)
    {
        float height = metrics.Height;
        float minMap = MinMapBody(UiTokens.Unit(metrics));
        float maxMap = Math.Max(minMap, combinedHeight - ChatPlace.MinHeight * height / HudArrangement.ReferenceHeight);
        float map = Math.Clamp(requestedMap, minMap, maxMap);
        return (Math.Clamp((int)MathF.Round(map * 100f / height), 1, 100),
            Math.Clamp((int)MathF.Round((combinedHeight - map) * 100f / height), 1, 100));
    }

    /// <summary>
    /// DV782: where the App's version line stands docked: Info's body while it shows, else the view's top right, so it never covers the bar's tab
    /// strip or panes.
    /// </summary>
    public static HudRect VersionRoom(DockedLayout dock) => dock.Info.Width > 0f ? dock.Info : dock.World with { Height = 0f };
    /// <summary>
    /// DV783, DV789: tg's inventory button (the worn tab) at its own place (tg's <c>ui_inventory</c>) on <paramref name="room"/> (the docked view; the
    /// screen in the upstream layout), a slot cell at its bottom left, and the Worn block above it, left-aligned with it, while
    /// <paramref name="open"/> (empty, with no cell, while closed): tg's clothing slots in cells of the bar's size a storage gap apart.
    /// </summary>
    private static (HudRect Tab, HudRect Block, float Cell, float Gap) WornPlaces(in HudMetrics metrics, HudRect room, bool open, float cell)
    {
        HudRect tab = WornBlock.DockedTab(metrics, room, cell);
        cell = tab.Width;
        float u = UiTokens.Unit(metrics), gap = MathF.Round(UiTokens.ActionCellGap * (metrics.Sizes == null ? u : cell / UiTokens.HotbarSlot));
        (float width, float height) = (WornColumns * cell + (WornColumns - 1) * gap, WornRows * cell + (WornRows - 1) * gap);
        var block = open ? new HudRect(tab.Left, tab.Top - MathF.Round(SectionGap * u) - height, width, height) : default;
        return (tab, block, open ? cell : 0f, gap);
    }

    // DEVIATION(DV1098): the floor changer has its own switch, independent of both shortcut switches.
    public static bool KeyShown(HudOptions hud, TgKeyButton key) => !hud.KeyButtonsHidden.Contains(key)
        && (key == TgKeyButton.FloorChanger || hud.KeyButtons);

    /// <summary>DV788: which of tg's key buttons an icon state is (screen_objects.dm's states, either of a button's two); null for any other.</summary>
    public static TgKeyButton? KeyButtonOf(string state) => state switch
    {
        "pull" or "pull0" => TgKeyButton.Pull,
        "act_resist" => TgKeyButton.Resist,
        "act_rest" or "act_rest_on" => TgKeyButton.Rest,
        "act_throw" or "act_throw_on" => TgKeyButton.Throw,
        "running" or "walking" => TgKeyButton.Run,
        "floor_change" or "floor_change_v" => TgKeyButton.FloorChanger,
        "act_drop" => TgKeyButton.Drop,
        "act_swap" => TgKeyButton.Swap,
        _ => null,
    };

    // DV790: run or walk in a whole cell, then pull over throw, rest over resist and drop over swap. The floor changer is not in the row: it stands over the view above the zone selector.
    private static readonly TgKeyButton[][] KeyColumns =
    {
        new[] { TgKeyButton.Run }, new[] { TgKeyButton.Pull, TgKeyButton.Throw }, new[] { TgKeyButton.Rest, TgKeyButton.Resist },
        new[] { TgKeyButton.Drop, TgKeyButton.Swap },
    };

    // DEVIATION(DV1098): measure before dividing up the bar. Keep each short button's own
    // size, including when its partner is hidden or requests a larger square.
    private sealed class StatusRow
    {
        public readonly List<(float Side, float Gap)> Squares = new(9);
        public readonly List<int> Columns = new(4);
        public float Width { get; private set; }
        public float Height { get; private set; }
        private readonly Dictionary<TgKeyButton, float> _buttons = new();
        private readonly int _break;
        private readonly float _gap, _rowGap;
        private float _firstHeight;

        public StatusRow(HudMetrics metrics, VitalsSize size, float oldVital, float oldButton, IReadOnlySet<LiveHudRole> vitals,
            bool keys, IReadOnlySet<TgKeyButton> visible, float gap, float rowGap)
        {
            HudSizes sizes = metrics.Sizes;
            float adjustment = size switch { VitalsSize.Compact => 0.75f, VitalsSize.Large => 1.25f, _ => 1f };
            float vital = sizes.Legacy ? oldVital : 54f * StatusIcons.Vitals(metrics) * adjustment;
            float button = sizes.Legacy ? oldButton : 59f * StatusIcons.Buttons(metrics) * adjustment;
            void Add(LiveHudRole role, string id, float basis)
            {
                if (vitals == null || vitals.Contains(role))
                    Squares.Add((StatusIcons.Side(sizes, id, basis), gap));
            }
            Add(LiveHudRole.Doll, "doll", sizes.Legacy ? oldVital : vital * 1.25f);
            Add(LiveHudRole.Health, "health", vital);
            Add(LiveHudRole.Mood, "mood", vital);
            Add(LiveHudRole.Stamina, "stamina", vital);
            int count = Squares.Count;
            Add(LiveHudRole.CombatToggle, "combat", button);
            for (int i = 0; keys && i < KeyColumns.Length; i++)
            {
                float width = 0f;
                foreach (TgKeyButton key in KeyColumns[i])
                {
                    if (visible != null && !visible.Contains(key))
                        continue;
                    float side = StatusIcons.Side(sizes, StatusIcons.KeyId(key), button);
                    _buttons[key] = side;
                    width = Math.Max(width, side);
                }
                if (width > 0f)
                {
                    Columns.Add(i);
                    Squares.Add((width, gap));
                }
            }
            _break = keys && count > 0 ? count : Squares.Count;
            _gap = gap;
            _rowGap = _break < Squares.Count ? rowGap : 0f;
        }

        public void FitBands(float room, float maxHeight = float.PositiveInfinity)
        {
            float vertical = Height > maxHeight ? (maxHeight - _rowGap) / (Height - _rowGap) : 1f;
            (float firstWidth, float firstHeight) = Fit(0, _break);
            (float secondWidth, float secondHeight) = Fit(_break, Squares.Count);
            _firstHeight = firstHeight;
            Width = Math.Max(firstWidth, secondWidth);
            Height = firstHeight + _rowGap + secondHeight;

            (float Width, float Height) Fit(int start, int end)
            {
                if (start == end)
                    return default;
                float need = 0f, height = 0f, width = (end - start - 1) * _gap;
                for (int i = start; i < end; i++)
                    need += Squares[i].Side;
                float fit = Math.Min(vertical, (room - width) / need);
                for (int i = start; i < end; i++)
                {
                    float side = Math.Max(1f, MathF.Floor(Squares[i].Side * fit));
                    Squares[i] = (side, _gap);
                    width += side;
                    height = Math.Max(height, side);
                }
                return (width, height);
            }
        }

        // Only after using the available width. A change of even one pixel can start a new
        // row, so measure the actual wrap at each trial. Targets uses the resulting column sizes.
        public void FitWrapped(float width, float height, float gap, float dockLimit = 0f)
        {
            var original = Squares.ToArray();
            float widest = original.Max(s => s.Side);
            int firstColumn = original.Length - Columns.Count;
            float floor = 0f;
            void Resize(int largest)
            {
                for (int i = 0; i < original.Length; i++)
                {
                    // Two rows of at least one pixel with the two-pixel gap used by Targets.
                    float minimum = i >= firstColumn && KeyColumns[Columns[i - firstColumn]].Length == 2 ? 4f : 1f;
                    minimum = Math.Max(minimum, Math.Min(original[i].Side, floor));
                    Squares[i] = (Math.Max(minimum, MathF.Floor(original[i].Side * largest / widest)), original[i].Gap);
                }
            }

            // Keep up to one native icon per cell, including small buttons next to oversized vitals.
            // Check the actual wrap so an extra row cannot push another pane off the dock.
            if (dockLimit > 0f)
            {
                floor = Math.Min(width, HudMetrics.IconPixels);
                Resize(1);
                float needed = Wrap(Squares, 0f, 0f, width, gap).Height;
                if (needed <= dockLimit)
                    height = Math.Max(height, needed);
                else
                    floor = 0f;
            }

            int low = 1, high = Math.Max(1, (int)Math.Min(width, widest));
            while (low < high)
            {
                int trial = (low + high + 1) / 2;
                Resize(trial);
                if (Wrap(Squares, 0f, 0f, width, gap).Height <= height)
                    low = trial;
                else
                    high = trial - 1;
            }
            Resize(low);
        }

        public HudRect[] Place(float left, float top)
        {
            var places = new HudRect[Squares.Count];
            float x = left, height = _firstHeight;
            for (int i = 0; i < places.Length; i++)
            {
                if (i == _break)
                {
                    x = left;
                    top += _firstHeight + _rowGap;
                    height = Height - _firstHeight - _rowGap;
                }
                (float side, float gap) = Squares[i];
                places[i] = new HudRect(x, top + MathF.Round((height - side) / 2f), side, side);
                x += side + gap;
            }
            return places;
        }

        public Dictionary<TgKeyButton, HudRect> Targets(Dictionary<int, HudRect> columns)
        {
            var targets = new Dictionary<TgKeyButton, HudRect>();
            foreach ((int index, HudRect box) in columns)
            {
                TgKeyButton[] pair = KeyColumns[index];
                float width = pair.Max(key => _buttons.GetValueOrDefault(key));
                for (int i = 0; i < pair.Length; i++)
                {
                    if (!_buttons.TryGetValue(pair[i], out float side))
                        continue;
                    float w = Math.Max(1f, MathF.Round(side * box.Width / width));
                    float h = pair.Length == 1 ? w : Math.Max(1f, MathF.Floor(w / 2f) - 1f);
                    float top = pair.Length == 1 ? box.Top : box.Top + MathF.Floor(box.Height / 2f) + (i == 0 ? -h - 1f : 1f);
                    targets[pair[i]] = new HudRect(box.Left + MathF.Floor((box.Width - w) / 2f), top, w, h);
                }
            }
            return targets;
        }
    }


    /// <summary>
    /// DV788, DV790: where each shown key button's drawn part stands in the key buttons' line (<see cref="DockedLayout.Keys"/>), screen pixels: each
    /// column <see cref="DockedLayout.KeyCell"/> wide, a lone button a whole square cell, a pair half-height cells 2 px apart; each drawn part
    /// (<paramref name="art"/>, tg pixels: the state's own bounds in the theme's sheet) fitted to its cell and centred in it. A button not in
    /// <paramref name="art"/> leaves its cell empty.
    /// </summary>
    public static Dictionary<TgKeyButton, HudRect> KeyRowPlaces(DockedLayout dock, IReadOnlyDictionary<TgKeyButton, (float Width, float Height)> art)
    {
        var places = new Dictionary<TgKeyButton, HudRect>();
        if (dock.FloorChanger.Width > 0f && art.TryGetValue(TgKeyButton.FloorChanger, out var floorArt))
            places[TgKeyButton.FloorChanger] = FitArt(dock.FloorChanger, floorArt);
        if (dock.KeyTargets != null)
        {
            foreach ((TgKeyButton key, HudRect box) in dock.KeyTargets)
                if (art.TryGetValue(key, out var drawn))
                    places[key] = FitArt(box, drawn);
            return places;
        }
        float cell = dock.KeyCell, half = MathF.Floor(cell / 2f) - 1f;
        if (cell <= 0f)
            return places;
        int shown = KeyColumns.Count(column => column.Any(art.ContainsKey));
        float total = shown * cell + (shown - 1) * dock.KeyGap;
        float scale = total > 0f ? Math.Min(1f, dock.Keys.Width / total) : 1f;
        float x = dock.Keys.Left, width = cell * scale;
        for (int c = 0; c < KeyColumns.Length; c++)
        {
            TgKeyButton[] column = KeyColumns[c];
            if (!column.Any(art.ContainsKey))
                continue;
            // a resized floating Status: the column's own square where the pane's squares wrapped to; else the next place along the one line
            HudRect at = dock.KeyCells != null ? dock.KeyCells.GetValueOrDefault(c) : new HudRect(x, dock.Keys.Top, width, cell);
            if (at.Width > 0f)
                for (int i = 0; i < column.Length; i++)
                    if (art.TryGetValue(column[i], out var drawn))
                        places[column[i]] = FitArt(column.Length == 1 ? at : at with { Top = i == 0 ? at.Top : at.Top + cell - half, Height = half }, drawn);
            x += width + dock.KeyGap * scale;
        }
        return places;
    }

    /// <summary>DV790: a drawn part of <paramref name="art"/> (tg pixels) at the largest scale that fits <paramref name="cell"/>, centred in it.</summary>
    public static HudRect FitArt(HudRect cell, (float Width, float Height) art)
    {
        float k = Math.Min(cell.Width / art.Width, cell.Height / art.Height), w = MathF.Round(art.Width * k), h = MathF.Round(art.Height * k);
        return new HudRect(cell.Left + MathF.Round((cell.Width - w) / 2f), cell.Top + MathF.Round((cell.Height - h) / 2f), w, h);
    }

    /// <summary>
    /// DV788: where a key button's whole picture (<paramref name="pixelWidth"/> x <paramref name="pixelHeight"/> tg pixels, its icon square's lower
    /// left corner at (<paramref name="originX"/>, <paramref name="originY"/>)) is drawn so that its drawn part <paramref name="art"/> (tg pixels from
    /// its icon square's top left) lands on <paramref name="place"/>, at the scale that fits it there.
    /// </summary>
    public static HudRect KeyPicture(HudRect place, HudRect art, int pixelWidth, int pixelHeight, int originX, int originY)
    {
        float sx = place.Width / art.Width, sy = place.Height / art.Height;
        return new(place.Left - (art.Left + originX) * sx, place.Top - (art.Top + pixelHeight - originY - HudMetrics.IconPixels) * sy, pixelWidth * sx, pixelHeight * sy);
    }

    /// <summary>
    /// DV787: a floating piece kept on the screen and off the bar: moved in from the screen's edges, and one over the bar slid clear of it to the
    /// bar's inner edge.
    /// </summary>
    public static HudRect Clear(HudRect piece, in HudMetrics metrics, HudRect bar, HudRect avoid = default, float top = 0f)
    {
        float maxX = Math.Max(0f, metrics.Width - piece.Width), maxY = Math.Max(0f, metrics.Height - piece.Height);
        float x = Math.Clamp(piece.Left, 0f, maxX), y = Math.Clamp(piece.Top, Math.Min(top, maxY), maxY);
        if (x < bar.Right && bar.Left < x + piece.Width)
            x = bar.Left > 0f ? bar.Left - piece.Width : bar.Right;
        // DV793: slide away from the bar. A wide, short pane can clear the selector above it.
        if (avoid.Width > 0f && x < avoid.Right && avoid.Left < x + piece.Width && y < avoid.Bottom && avoid.Top < y + piece.Height)
        {
            float beside = bar.Left > 0f ? avoid.Left - piece.Width : avoid.Right;
            if ((beside < 0f || beside > maxX) && avoid.Top - piece.Height >= top)
                y = avoid.Top - piece.Height;
            else
                x = Math.Clamp(beside, 0f, maxX);
        }
        return piece with { Left = x, Top = y };
    }

    /// <summary>
    /// DV793: <paramref name="squares"/> (a side, and the gap before it when it follows another in a row) wrapped one at a time into rows from
    /// (<paramref name="left"/>, <paramref name="top"/>) across <paramref name="width"/>, <paramref name="rowGap"/> between rows, each square centred on
    /// its row. A square wider than the room stands alone on its row. <c>Height</c> is the rows' total.
    /// </summary>
    public static (HudRect[] Places, float Height) Wrap(IReadOnlyList<(float Side, float Gap)> squares, float left, float top, float width, float rowGap)
    {
        var places = new HudRect[squares.Count];
        var rows = new List<(int First, int End, float Height)>();
        for (int first = 0; first < squares.Count;)
        {
            float x = left, height = 0f;
            int end = first;
            for (; end < squares.Count; end++)
            {
                float at = end == first ? left : x + squares[end].Gap;
                if (end > first && at + squares[end].Side > left + width)
                    break;
                places[end] = new HudRect(at, 0f, squares[end].Side, squares[end].Side);
                (x, height) = (at + squares[end].Side, Math.Max(height, squares[end].Side));
            }
            rows.Add((first, end, height));
            first = end;
        }
        float y = top;
        foreach ((int first, int end, float height) in rows)
        {
            for (int i = first; i < end; i++)
                places[i] = places[i] with { Top = y + MathF.Round((height - places[i].Height) / 2f) };
            y += height + rowGap;
        }
        return (places, rows.Count == 0 ? 0f : y - rowGap - top);
    }

    /// <summary>
    /// DV787: where a module dropped at screen height <paramref name="y"/> on the bar lands among the docked modules: before the first whose
    /// header's middle is under it, never after Chat.
    /// </summary>
    public static int DropIndex(DockedLayout dock, float y)
    {
        int index = 0;
        foreach (DockModule m in dock.Modules.Where(m => m.Docked && m.Module != HudModule.Chat))
        {
            // the middle of its header; DV790: the Status pane has none, its top edge
            if (y < (m.Heading.Height > 0f ? m.Heading.Top + m.Heading.Height / 2f : m.Body.Top))
                return index;
            index++;
        }
        return index;
    }

    /// <summary>DV787: the line across the bar that shows where a drop at <paramref name="index"/> (<see cref="DropIndex"/>) lands: in the gap above that module, or above Chat.</summary>
    public static HudRect DropLine(DockedLayout dock, int index, float thickness, float gap)
    {
        DockModule[] docked = dock.Modules.Where(m => m.Docked).ToArray();
        DockModule at = docked[Math.Min(index, docked.Length - 1)];
        float top = at.Module == HudModule.Chat || at.Heading.Height <= 0f ? at.Body.Top : at.Heading.Top;
        return new HudRect(at.Body.Left, MathF.Round(top - gap / 2f - thickness / 2f), at.Body.Width, thickness);
    }

    /// <summary>
    /// DV787: why docking is refused in <paramref name="candidate"/> (the layout with the module docked), or null when it is allowed: visible Chat is never
    /// less than half the bar's height between its margins (the spec's 520 of 1040 at 1080 lines); DV790: nor is the map's height cut more than the
    /// default arrangement cuts it (<paramref name="defaultCut"/>: only a short screen cuts it) to make room for another piece.
    /// </summary>
    public static string DockRefusal(DockedLayout candidate, HudModule module, float defaultCut = 0f, bool showChat = true)
    {
        // DV1098: hidden Chat is a zero-height insertion point at the end of the stack.
        if (candidate == null || candidate.Chat.Top > candidate.Bar.Bottom
            || module == HudModule.Map && (candidate.PaneShowing != HudModule.Map || candidate.Minimap.Width <= 0f || candidate.Minimap.Height <= 0f))
            return Loc.T(Tx.no_room_to_dock_the_float_another, Title(module).ToLowerInvariant());
        if (showChat && candidate.Chat.Top > candidate.Bar.Bottom - candidate.Bar.Height / 2f)
            return Loc.T(Tx.no_room_to_dock_the_the_chat, Title(module).ToLowerInvariant());
        if (module != HudModule.Map && candidate.MapCut > defaultCut + 0.5f)
            return Loc.T(Tx.no_room_to_dock_the_without_shrinking, Title(module).ToLowerInvariant());
        return null;
    }

    /// <summary>A module's section title and name tab.</summary>
    public static string Title(HudModule module) => module switch
    {
        HudModule.Pane => string.Empty,
        _ => module.ToString(),
    };

    /// <summary>
    /// DV790: the alert chips: <paramref name="count"/> squares in tg's order in a column over the view against the bar's inner edge
    /// (<see cref="DockedLayout.ChipsAt"/>), from the top down, a chip gap apart; a further column beside it where one runs out of height.
    /// </summary>
    public static List<HudRect> ChipRow(DockedLayout dock, int count) => ChipRow(dock.ChipsAt, dock.ChipCell, dock.ChipGap, dock.Bar.Left, count);

    private static List<HudRect> ChipRow(HudRect chipsAt, float cell, float gap, float barLeft, int count)
    {
        var chips = new List<HudRect>(Math.Max(0, count));
        float step = cell + gap;
        int perColumn = Math.Max(1, (int)MathF.Floor((chipsAt.Height + gap) / step));
        float away = chipsAt.Left < barLeft ? -step : step; // further columns away from the bar
        for (int i = 0; i < count; i++)
            chips.Add(new HudRect(chipsAt.Left + i / perColumn * away, chipsAt.Top + i % perColumn * step, cell, cell));
        return chips;
    }

    /// <summary>
    /// DEVIATION(DV784): the docked bar's sections, each a frame round its body with its heading over it (<see cref="SectionHeading"/> high): every
    /// docked module but Chat, top to bottom (DV787). The chat window's own title bar is the Chat section's header.
    /// </summary>
    public static List<DockSection> Sections(DockedLayout dock)
    {
        var sections = new List<DockSection>(5);
        if (dock == null)
            return sections;
        foreach (DockModule m in dock.Modules.Where(m => m.Docked && m.Module != HudModule.Chat))
            sections.Add(new DockSection(Title(m.Module), m.Body, m.Heading));
        return sections;
    }

    /// <summary>
    /// The stat panel window's first place (before the player moves it): under the minimap's first place <paramref name="minimap"/>, or right of
    /// it when it does not fit under it, kept on the screen. tg opens the stat panel at login (D430), and the minimap shows from the join
    /// (D315): neither covers the other.
    /// </summary>
    public static HudRect StatPanelPlace(HudRect minimap, float screenWidth, float screenHeight, float width, float height, float gap)
    {
        float below = minimap.Bottom + gap;
        if (below + height <= screenHeight - gap)
            return new HudRect(minimap.Left, below, width, height);
        float right = Math.Max(0f, Math.Min(minimap.Right + gap, screenWidth - width));
        return new HudRect(right, minimap.Top, width, Math.Max(1f, Math.Min(height, screenHeight - gap - minimap.Top)));
    }

    /// <summary>DV785: where the command verbs' button (tg's stat panel tabs) stands in the docked layout: at the right end of the Info section's header <paramref name="heading"/>, centred on it.</summary>
    public static HudRect CommandsPlace(HudRect heading, float width, float height)
        => new(heading.Right - width, MathF.Round(heading.Top + (heading.Height - height) / 2f), width, height);

    /// <summary>
    /// DV790: the strip the Settings, lock and Commands buttons stand on: the Map pane's heading, else a docked Status pane's (the map floating); none
    /// (empty) while both float, since a floating Status's heading is its drag tab.
    /// </summary>
    public static HudRect Strip(DockedLayout dock)
        => dock == null ? default : dock.Of(HudModule.Pane).Heading.Width > 0f ? dock.Of(HudModule.Pane).Heading
            : dock.Of(HudModule.Status).Docked ? dock.Of(HudModule.Status).Heading : default;

    /// <summary>
    /// DV790: whether the panes are locked: the saved choice, unless there is no <see cref="Strip"/> to show the lock button on (the map and Status both
    /// floating), when it is ignored so a saved lock never leaves the panes undraggable with no way to unlock them there.
    /// </summary>
    public static bool PanesLocked(bool saved, DockedLayout dock) => saved && (dock == null || Strip(dock).Width > 0f);

    /// <summary>DV790: a pane tab's width, reference pixels: the tabs stand side by side from the strip's left, a section pad apart.</summary>
    public const float PaneTabWidth = 40f;

    /// <summary>DV790: the strip's buttons' (Settings, Commands) and tabs' text size at <paramref name="unit"/>.</summary>
    public static int StripFont(float unit) => Math.Max(8, (int)MathF.Round(SectionHeading * 0.75f * unit));

    /// <summary>
    /// DV790: a button <paramref name="width"/> pixels wide on the strip <paramref name="strip"/> with its right edge a section pad left of
    /// <paramref name="right"/> (the strip's right end, or the next button's left), as tall as the strip less the frame's line under it, so every
    /// button on the strip shares one baseline and stays off the pane's frame.
    /// </summary>
    public static HudRect StripButton(HudRect strip, float unit, float right, float width)
    {
        float pad = MathF.Round(SectionPad * unit), line = Math.Max(1f, MathF.Round(unit));
        return new HudRect(right - pad - width, strip.Top, width, strip.Height - line);
    }

    /// <summary>
    /// DV785: the font size a one-line text of <paramref name="width"/> pixels at <paramref name="size"/> is drawn at to fit <paramref name="room"/>
    /// pixels (the version tag in the docked Info section): its own size where it fits, else smaller by the share it overflows, at least 1.
    /// </summary>
    public static int FitFont(int size, float width, float room) => width <= room || width <= 0f ? size : Math.Max(1, (int)(size * room / width));

    /// <summary>The docked action slots: <see cref="ActionSlots.Count"/> cells of <paramref name="cell"/> in rows filling <paramref name="area"/>'s width, <see cref="UiTokens.ActionCellGap"/> apart.</summary>
    public static HudRect[] ActionGrid(HudRect area, float cell, float unit)
    {
        if (area.Width <= 0f)
            return Array.Empty<HudRect>();
        float gap = MathF.Round(UiTokens.ActionCellGap * unit);
        int perRow = Math.Max(1, (int)MathF.Floor((area.Width + gap) / (cell + gap)));
        var grid = new HudRect[ActionSlots.Count];
        for (int i = 0; i < grid.Length; i++)
            grid[i] = new HudRect(area.Left + i % perRow * (cell + gap), area.Top + i / perRow * (cell + gap), cell, cell);
        return grid;
    }
}
