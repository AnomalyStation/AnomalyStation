using System.Globalization;
using System.Linq;
using Godot;
using Anomaly.Client.Hud;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_GameScene_Interaction;

namespace Anomaly.Client;

// M4a P7 (D124-D128, D131; docs/ai/specs/interaction.md): the game scene's interaction half: the pick under the crosshair and its highlight, the mouse and keys, hover and
// the radial, cursor mode and the native windows, the feedback, and the scripted shot scenarios. The engine-free parts are in Shared/Play (WorldPicker, HudPicker, RadialModel,
// ContainerLayout, ThrowVisual); this file only reads the engine's input and draws.
public partial class GameScene
{
    private WorldPickAdapter _pickWorld;
    private readonly MulticamViews _multicam = new();

    private MulticamAim CurrentMulticamAim()
    {
        if (_lensView is { Camera: > 0 } lens && LensContext?.Data is { } data
            && CameraViewPose.IdOfRef(data.Str("camera")) == lens.Camera)
            return new(lens.Yaw, lens.Pitch, lens.Camera, (int)data.Num("x"), (int)data.Num("y"), (int)data.Num("z"), (byte)data.Num("dir"));
        var aim = new MulticamAim(_rig.Yaw, (float)LookDown.ClampPitch(_rig.Pitch, false));
        var world = _feed.Replica;
        if (world.TryGet(world.EyeEntity, out var eye) && ObserverVision.IsCameraEye(eye.TypePath))
            return aim with { X = eye.State.X, Y = eye.State.Y, Z = eye.State.Z };
        return aim;
    }
    private WorldPicker _picker;
    private HudPicker _hudPicker;
    private HoverHighlight _highlight;
    private TargetFocus _focus;
    private Radial _radial;
    private CanvasLayer _wheelLayer, _actionListLayer;
    private ChatLines _chatLines;
    private ViewModel _viewModel;
    private ContainerWindow _storageWindow;
    private Anomaly.Client.Shared.Tgui.TguiWindows _tguiWindows;
    private Hud.Tgui.TguiHost _tguiHost;
    private AudioStreamPlayer _lobbySounds;
    private Hud.TooltipView _tooltipView; // protocol version 19: tg's tooltip of the hovered HUD object

    /// <summary>M5 slice 3: a tgui window is open (the mouse is free for it, as for the dev menu).</summary>
    private StatPanelWindow _statPanel;
    private bool TguiOpen => _tguiWindows?.AnyShown == true; // slice 4D-1: a withheld strip window holds no pointer, as a withheld storage window does not
    private readonly InventoryExpander _inventoryExpander = new(); // slice 4A: keeps tg's inventory expanded on the human HUD
    private readonly RadialModel _radialModel = new();
    private readonly BalloonModel _balloon = new();
    private PickHit _hit;

    // Version 34 (DV94): the camera's aim this frame (the eye and the crosshair's direction), null when the view does not aim at the world.
    private ShotAim? _aim;
    private PickShape _hitShape;
    private PickHit _spillSurface;

    // DV2047: a pick of what stops a shot of a type (null: any that no glass lets through), and where the next shot of the own gun ends short of the crosshair's point.
    private WorldPickAdapter _shotWorld;
    private WorldPicker _shotPicker;
    private string _shotType;
    private Vector2? _gunBlocked;
    private ClickTarget _target;
    private PickHit _emptyAim; // the empty tile that the thing in hand would build on, none when the crosshair is on something
    private ClickTarget _darkCell; // third person: the cell under the crosshair that the mob cannot see, for a shot only (nothing names it to the player)
    private readonly MouseOwner _mouse = new(); // D282: cursor mode and the pointer
    private bool _throwModeOn;
    private bool _radialSticky;
    // DV694: the inventory overlay (the inventory key), shown only while the cursor is free on the human HUD; Tab alone frees the cursor
    private bool _inventoryOpen;
    private bool InventoryShown => _inventoryOpen && _mouse.CursorMode && _hudLayer?.HumanHud == true;
    // DV694, DV1096: sticky pointer menus share one hover, confirmation and dismissal path.
    private bool _inventoryMenu, _inventoryMenuHand;
    private bool _inventoryMenuWorld, _heldList;
    private MouseButton _secondaryButton = MouseButton.Right;
    private ClickTarget _rightTarget, _radialTarget;
    private Vector2 _inventoryMenuAnchor;
    private IReadOnlyList<string> _inventoryMenuPrefixes;
    private ItemMenuSource _listSource;
    private WorldMenuSource _worldSource;

    private PickRay? _throwRay; // D328: the crosshair's ray this frame, for the one-key throw
    private double _throwLead;
    private long _throwExclude;
    private ClickModifiers _rightModifiers;
    private readonly Queue<(double At, MouseButton Button, Vector2 Point)> _pendingReleases = new();
    // Protocol version 17 (drag and drop): the cursor mode's left press, drag and release, and the dragged icon under the pointer.
    private readonly DragModel _drag = new();
    private long _fitsAsked; // DV1726: the dragged item last asked about, 0 while nothing is dragged
    private InvPlace _dragFrom; // slice 4B-2: the inventory item a cursor-mode press was on (Kind None: none), checked against each new message
    private bool _pressQuick; // slice 4B-2: that press was bound to the quick transfer
    private bool _dragCarryShortcut;
    private readonly InventoryNotice _inventoryNotice = new(); // slice 4B-2: the "inventory opened" notice, once per opening
    private (long Item, double At) _actedOn; // slice 4B-2: what the player last clicked or used in hand (a listed storage opening by it)
    private readonly HeldStorageView _heldStorage = new();
    private readonly StripOpenings _stripOpenings = new(); // slice 4D-1: each strip window that opens turns the Tab inventory on once
    private long _strippedDrag; // slice 4D-1: the mob last dragged onto the own mob (tg's way of opening its strip window), for telling the strip target
    private PopupMenu _stripMenu; // slice 4D-1: tg's alternate actions on a strip slot
    private (int Window, string Key, List<(string Action, string Label)> Offered) _stripMenuFor;
    // DV695: the first-person drag of oneself (a press on the own body held until the release); whether the own body can be shown at all
    private readonly SelfDrag _selfDrag = new();
    private bool _ownBodyShowable;
    private TextureRect _dragIcon;
    private IAppearanceTextures _dragTextures;
    private readonly Queue<(double At, Vector2 Point)> _pendingMoves = new();

    // the input script's radial=LABEL (slice T4c): when to aim the held radial at the entry of that label, just before its release
    private (double At, string Label)? _pendingRadial;
    private Vector2 _scriptedMouse; // where a scripted drag's mouse is (a captured mouse does not move: the way moved is counted from here)
    private MouseButton _scriptedDrag; // the button a scripted drag holds
    private readonly List<(double At, Action Do)> _shotSteps = new();
    private int _shotNext;

    // Version 119: the topmost clickable vis_contents child of an entity with a pixel at a point of its picture (the steak on a griddle), each child
    // drawn alone as the HUD draws a slot's item (HudPicker.HitsChild); 0 for none.
    private static long WorldVisChildAt(ReplicaWorld replica, IAppearanceTextures textures, long id, int px, int py)
    {
        if (textures == null || !replica.TryGet(id, out ReplicaEntity entity) || entity.State.VisChildren?.Items is not { Length: > 0 } items)
            return 0;
        for (int k = items.Length - 1; k >= 0; k--)
        {
            if (!textures.TryCompose(replica, items[k].Appearance, entity.State.Dir, App.NowSeconds, out ComposedAppearance composed) || composed.Texture == null)
                continue;
            var drawn = new HudChildDrawn(items[k].Id, HudPictures.RasterOf(composed.Texture), composed.OriginX, composed.OriginY, WholeBox: items[k].MouseOpaque);
            if (HudPicker.HitsChild(drawn, px - 1, py - 1))
                return items[k].Id;
        }
        return 0;
    }

    private void BuildInteractionUi(CanvasLayer ui, IAppearanceTextures textures)
    {
        ReplicaWorld replica = _feed.Replica;
        _pickWorld = new WorldPickAdapter(_map, _entities);
        _entities.WallAt = _pickWorld.IsWallCell; // DV1723: a data HUD is not shown through a wall
        _picker = new WorldPicker(_pickWorld) { VisChildAt = (id, px, py) => WorldVisChildAt(replica, textures, id, px, py) };
        _hudPicker = new HudPicker(new CompositeSurface(this));
        _highlight = new HoverHighlight();
        AddChild(_highlight);

        var windows = new CanvasLayer { Name = "Windows", Layer = 2 };
        AddChild(windows); // not an interface layer: a container opened in the world still opens with the interface hidden
        MenuStyle.StyleLayer(windows);
        _viewModel = new ViewModel();
        _viewModel.Bind(replica, textures, _rig.Camera); // D285: the held things hang in front of the camera
        _entities.OwnFired = colour =>
        {
            _crosshair?.Fired(App.NowSeconds); // DV96: the gun crosshair opens
            return _viewModel.Fire(colour); // D176: the own gun's kick and muzzle flash
        };
        _entities.OwnMuzzle = _viewModel.TryMuzzle; // D285: the own bolts start at the gun's muzzle
        _entities.OwnGunAt = start => _session.GunAt(new System.Numerics.Vector3(start.X, start.Y, start.Z)) is { } at ? new Vector3(at.X, at.Y, at.Z) : null;
        _shotWorld = new WorldPickAdapter(_map, _entities) { PickSkips = id => replica.TryGet(id, out ReplicaEntity thing) && ShotLook.Passes(_shotType, thing.TypePath) };
        _shotPicker = new WorldPicker(_shotWorld);
        _entities.ShotReach = (shot, from, way, shooter) =>
        {
            const float gun = 0.5f; // what is nearer than the gun reaches is the shooter's own seat, exosuit or shield
            int z = shot.State.Z;
            Vector3 at = from + way * gun;
            (_shotType, _shotWorld.PickExclude) = (shot.TypePath, shooter);
            PickHit hit = _shotPicker.Pick(new PickRay(at.X, -at.Z, at.Y - TileSpace.WorldY(z), z, way.X, -way.Z, way.Y, EntityLayer.BoltBlendMetres), shooter);
            return hit.IsHit ? gun + (float)hit.Distance : EntityLayer.BoltBlendMetres;
        };
        _entities.OwnFlashShown = () => ShotShown(ShotSign.Flash);
        _session.Shots.Fired += OnOwnShot;
        _storageWindow = new ContainerWindow();
        windows.AddChild(_storageWindow);
        _storageWindow.Bind(replica, textures, HudGroup.Storage, Tx.open_container.Text, "storage", _options, SaveOptions);
        // slice 4B-2: a storage the Tab inventory lists is shown in its right column, never in tg's window
        _storageWindow.Suppress = items => _session != null && (_listedStorage = InventoryRules.ListedStorage(items, _session.Storages.Storages,
            _heldStorage.EmptyTarget(_session.Storages, App.NowSeconds - _actedOn.At < InventoryRules.ActedOnSeconds ? _actedOn.Item : 0))) != 0;
        _hudLayer.DockResized += () =>
        {
            _optionsPanel.RefreshDockOptions();
            SaveOptions();
        };
        _hudLayer.DockGripReleased += OnDockGripReleased;
        _hudLayer.ArrangeRefused += line => _balloon.Add(line, App.NowSeconds); // DV787: under the crosshair, as tg's balloon alerts
        _hudLayer.SettingsPressed += () => _optionsPanel.Visible = true; // DV790: the docked strip's Settings, as F10
        // Version 17: BYOND draws the dragged object's icon at the pointer; above the HUD and the windows.
        var dragLayer = new CanvasLayer { Name = "Drag", Layer = 3 };
        AddChild(dragLayer); // stays with the windows: a thing dragged out of an open container
        _dragIcon = new TextureRect { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Modulate = new Color(1f, 1f, 1f, 0.8f), TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        dragLayer.AddChild(_dragIcon);
        _dragTextures = textures;

        // M5 slice 3 (D148, protocol 16): tg's tgui windows, drawn natively over the HUD.
        Anomaly.Client.Shared.Tgui.TguiContext.CopyText = text => DisplayServer.ClipboardSet(text);
        _tguiWindows = new Anomaly.Client.Shared.Tgui.TguiWindows(_options.WindowSizes)
        {
            SendAct = (window, action, parameters) => _session.UiAct(window, action, parameters),
            SendClose = window => _session.UiClose(window),
            SendTopic = href => _session?.Topic(href),
            // slice 4D-1: on the human HUD tg's strip window is shown by the Tab inventory's strip view, never as the native window; DEVIATION(DV794):
            // unless the player picked tg's window (read each frame, so a change shows an open one at once)
            Withhold = window => window.Interface == AiLensView.Interface ||
                window.Interface == StripView.Interface && _hudLayer?.HumanHud == true && _options.Hud.StripMenuShown == StripMenuView.Inventory,
        };
        // slice 4D-1: the strip view's right-click menu of tg's alternate actions on a slot (a small menu at the pointer, as the chat's radio menu)
        _stripMenu = new PopupMenu { Name = "StripMenu" };
        _stripMenu.IdPressed += OnStripMenuPicked;
        ui.AddChild(_stripMenu);
        _departmentMenu = new PopupMenu { Name = "ChatDepartments", HideOnCheckableItemSelection = false };
        _departmentMenu.IdPressed += ToggleChatDepartment;
        ui.AddChild(_departmentMenu);
        _tguiWindows.PositionsChanged += SaveOptions;
        _tguiHost = new Hud.Tgui.TguiHost { CreateFeed = viewport => new CameraFeed(viewport, _map, _entities, _light) };
        _tguiHost.LobbySettings = () => _optionsPanel.Visible = true; // D282
        var tguiLayer = new CanvasLayer { Name = "Tgui", Layer = 5 }; // over the HUD, the crosshair and the screentips
        AddChild(tguiLayer); // not an interface layer: a console or computer used in the world opens its window with the interface hidden
        MenuStyle.StyleLayer(tguiLayer);
        tguiLayer.AddChild(_tguiHost);
        _tguiHost.Bind(_tguiWindows, textures);
        // M10 slice F: tg's lobby screen: its menu sounds (tgui-lobby audio.ts: a one-shot at 0.6) and its info TV's font
        _lobbySounds = new AudioStreamPlayer { Name = "LobbySounds", Bus = Anomaly.Client.Audio.SoundPlayer.UiBus, VolumeDb = Mathf.LinearToDb(0.6f) };
        AddChild(_lobbySounds);
        _tguiHost.BindLobby(path =>
        {
            AudioStream stream = _sound?.Library?.Get(path, false);
            if (stream == null)
                return;
            _lobbySounds.Stream = stream;
            _lobbySounds.Play();
        }, Hud.Maptext.MaptextRenderer.Shared.Fonts.Get(Anomaly.Client.Shared.Maptext.MaptextFont.Grand9K, false, false));

        // Protocol version 19 (DV47): tg's tooltip, over everything (tg's tooltip is a window of its own over the map and the browsers).
        _tooltipView = new Hud.TooltipView { Name = "TooltipView" };
        var tooltipLayer = new CanvasLayer { Name = "Tooltip", Layer = 6 };
        AddChild(tooltipLayer);
        MenuStyle.StyleLayer(tooltipLayer);
        _interfaceLayers.Add(tooltipLayer);
        tooltipLayer.AddChild(_tooltipView);

        _chatLines = new ChatLines();
        ui.AddChild(_chatLines);
        ui.MoveChild(_chatLines, 0);
        _statsCorner = new StatsCorner { Visible = false };
        ui.AddChild(_statsCorner);
        ui.MoveChild(_statsCorner, 1);
        BuildThingsHere(ui, replica, textures); // ui-overhaul.md 18: under the wheel, which opens over it on an item of the grid
        // DV1096: put lists above TGUI and its tooltips, below Settings. As a later sibling of
        // the TGUI layer this also receives _Input before its scroll containers and the chat.
        _wheelLayer = ui;
        _actionListLayer = new CanvasLayer { Name = "ActionList", Layer = 7 };
        AddChild(_actionListLayer);
        MenuStyle.StyleLayer(_actionListLayer);
        _interfaceLayers.Add(_actionListLayer);
        _radial = new Radial { BindingsOf = () => _options.Bindings, ListInput = OnActionListInput, ListSize = () => _options.ListScale };
        ui.AddChild(_radial);
        _radial.Bind(_radialModel, replica, textures);
        // protocol version 108: tg's stat panel, its verb tabs the command verbs (the AI's "AI Commands" tab) among the others
        var commands = new StatPanelWindow();
        commands.Bind(replica, command => _session?.RunVerb(command), (action, parameters) => _session?.UiAct(Limits.StatPanelUiWindow, action, parameters),
            href => _session?.Topic(href),
            ui, _options, SaveOptions, () => _hudLayer?.TopLeftRowRight(48f) ?? 0f, StatPanelFirstPlace());
        _statPanel = commands;
        commands.EditActions = () => _actionsView?.SetOpen(true); // DV1716
        commands.DockedIn = () => _hudLayer?.InfoHeading is HudRect head ? new Rect2(head.Left, head.Top, head.Width, head.Height) : null; // DV785
        commands.DockedFont = () => _hudLayer?.StripFontSize ?? 14; // DV790: as the Settings button beside it
        // protocol version 78 (DV387): the popup windows and the AI's multicamera windows
        var viewWindows = new ViewWindows { CreateFeed = _tguiHost.CreateFeed, Views = _multicam, CurrentAim = CurrentMulticamAim };
        AddChild(viewWindows);
        viewWindows.Bind(replica, ui, _options, SaveOptions, () => _session);

        _feed.ContextHintsReceived += OnHints;
        replica.RadialChanged += OnServerRadial;
        replica.ScreenEntryChanged += OnScreenEntry;
        replica.ScreenEntryRemoved += OnScreenGone;
        BuildShotScript();
    }

    // under the minimap's first place, so neither covers the other at the join (tg opens the stat panel at login)
    private Rect2 StatPanelFirstPlace()
    {
        Vector2 screen = GetViewport().GetVisibleRect().Size;
        HudRect at = HudFrame.StatPanelPlace(_minimapFirstPlace, screen.X, screen.Y, 340f, 420f, 8f);
        return new Rect2(at.Left, at.Top, at.Width, at.Height);
    }

    private void TeardownInteraction()
    {
        if (_feed == null)
            return;
        _feed.ContextHintsReceived -= OnHints;
        try
        {
            _feed.Replica.ScreenEntryChanged -= OnScreenEntry;
            _feed.Replica.ScreenEntryRemoved -= OnScreenGone;
            _feed.Replica.RadialChanged -= OnServerRadial;
        }
        catch (NotImplementedException)
        {
        }
    }

    // The HUD pick reads the native windows first (they are drawn over the HUD), then the HUD layer's entries.
    private sealed class CompositeSurface : IHudSurface
    {
        private readonly GameScene _scene;

        public CompositeSurface(GameScene scene) => _scene = scene;

        public void Collect(List<HudDrawn> bottomToTop)
        {
            _scene._hudLayer.Collect(bottomToTop);
            _scene._storageWindow.Collect(bottomToTop);
        }
    }

    // ---- hover, hints, throw mode ----

    private void OnHints(ContextHintsMessage hints)
    {
        hints.Name = string.IsNullOrEmpty(hints.Name) ? hints.Name : Loc.Name(hints.Name, hints.NameRecord);
        KeyChips.Arrived(hints, _options.Hints); // DV760: readied for the mode, the wheel's entries too
        _session.HintsArrived(hints);
        // DV694: the answer to the hover of the inventory wheel's item brings its action buttons and tg's context entries
        if (_inventoryMenu && _radialModel.Phase == RadialPhase.Open && _radialModel.ServerMenu == 0 && HintsFor(_radialTarget) == hints)
        {
            // ui-overhaul.md 18: an item lying in the world (a cell of the "Things here" grid or of the Nearby panel) has the world wheel's entries
            List<RadialEntry> entries = ItemWheelEntries(hints);
            if (!entries.SequenceEqual(_radialModel.Entries))
                _radialModel.SetEntries(entries);
            if (KeyChips.ServerName(hints) is string named)
                _radial.Title = named;
            if (App.Instance.Args.Automated)
                GD.Print($"[anomaly] inventory wheel: {Describe(_radialTarget)} offers {string.Join(", ", entries.Select(e => "\"" + e.Label + "\""))}");
            return;
        }
        // Version 36 (D230): the answer to the radial's re-hover (OpenRadial) brings the entries possible now; they replace the open radial's
        // only when they differ (a replacement re-centres the aim).
        if (_radialModel.Phase != RadialPhase.Open || _radialSticky || _radialModel.ServerMenu != 0 || HintsFor(_radialTarget) != hints)
            return;
        List<RadialEntry> fresh = RadialModel.Build(hints, PileAt(_radialTarget).Count, _radialTarget.Kind == TargetKind.Entity);
        if (!fresh.SequenceEqual(_radialModel.Entries))
            _radialModel.SetEntries(fresh);
    }

    private void OnScreenEntry(ScreenEntry entry)
    {
        if (entry.Group != HudGroup.Hotkeys || !_feed.Replica.TryGetAppearance(entry.Appearance, out AppearanceEntry app))
            return;
        string state = _feed.Replica.ResolveString(app.IconState);
        if (state is "act_throw" or "act_throw_on")
            _throwModeOn = state == "act_throw_on";
    }

    private void OnScreenGone(long id)
    {
    }

    // ui-overhaul.md section 5: Godot sends no key release for keys let go while the window has no focus (Input.release_pressed_events clears the
    // key state only), so a lost focus drops a lone Ctrl's or Shift's waiting action
    // (DV695: and a held drag of oneself ends, nothing sent: its release would never come)
    // DEVIATION(DV871): the walk key held (PlayOptions.WalkHold), tg's "Hold to toggle move intent": its press sends the toggle and its release sends it again, from
    // either state (WalkHoldPairing). The release is also looked for each frame, and a text field, a panel, the free camera or a lost focus ends the hold, each
    // sending the paired toggle once, so the intent is never left switched.
    private readonly WalkHoldPairing _walkHold = new();

    private void BeginWalkHold(Key key)
    {
        if (KeyboardTaken || _rig.Mode == CameraMode.Free)
            return;
        if (_walkHold.Press((int)key, _hudLayer.HasWalkButton))
            _session.ToggleMoveIntent();
    }

    private void EndWalkHold()
    {
        if (_walkHold.Release())
            _session.ToggleMoveIntent();
    }

    private void UpdateWalkHold()
    {
        if (_walkHold.Held && (!Input.IsPhysicalKeyPressed((Key)_walkHold.Key) || KeyboardTaken || PanelsOpen || _rig.Mode == CameraMode.Free))
            EndWalkHold();
    }

    private void OnFocusLost()
    {
        if (_radialModel.ActionList)
            CloseInventoryMenu();
        else if (_radialModel.Phase == RadialPhase.Pressed)
            _radialModel.Reset();
        EndWalkHold();
        _modifierTap.Drop();
        _selfDrag.Cancel();
        _slotKeys.Cancel(); // ui-overhaul.md section 10: a held slot key's release would never come either: the strip ends, nothing taken
        _dockCursorReleased = false; // DV782: a grip dragged when the window lost focus ends and saves, without waiting for the cursor key's release
        _hudLayer?.CancelDrags(); // Focus can leave the window before the scene creates the HUD.
    }

    // DV695: something other than the view takes the mouse: the emote wheel, a radial (the context one or the server's), the dev menu, a text field
    private bool SelfDragOverlay => _emoteWheel.IsOpen || _radialModel.Phase != RadialPhase.Closed || DevMenuHasMouse || TextFieldTyping;

    // The hints that belong to what is hovered now (the answer to an older hover is dropped).
    // DV382: what the own view looks from: a camera eye's drawn place (the AI's eye far from its core), else the own predicted mob
    // DV917: the overmind's eye, which the server flies, from its drawn place
    private (float X, float Y, int Z) ViewerPosition() => _cameraEye ? (_eyePose.X, _eyePose.Y, (int)_eyePose.Z)
        : _session.Overmind ? (_ownPose.X, _ownPose.Y, (int)_ownPose.Z) : _session.Prediction.RenderPosition();

    private ClickTarget _hudHover; // the HUD entry the free pointer hovers (cursor mode), else none
    private TooltipMessage _hudTip;

    // T5b: what the world picks leave out: the own mob, unless its body is drawn for its own eye, where it is a target like anyone (LookDown.PickExclude);
    // DV2040: not with a gun in hand, whose shot at one's own feet is one at the floor (the health doll still turns it on oneself)
    private long OwnPickExclude => LookDown.PickExclude(_feed.OwnEntity, _entities.OwnBodyInView && !_feed.GunSight.Gun);

    // tg's screentip of a hovered HUD entry (on_mouse_enter names it, with its click hints), drawn as the pointer's tooltip where tg's own
    // tooltip (openToolTip: action buttons, alerts) says nothing: the AI's and the cyborgs' HUD buttons have only their names (the owner, 2026-11-14)
    // DEVIATION(DV763): tg shows the screentip (top of the screen) and the item's tooltip (by the item) at once; here both are the one box at the
    // pointer, so the server's tooltip, when it comes, gains the hint lines instead of replacing them, and the box before it is drawn in the theme
    // the server's tooltips use (tg's HUD style, read from the HUD's sheets before the first tooltip), so it keeps its look when the description
    // arrives. Classic keeps upstream's boxes: the server's tooltip replaces the screentip, which is drawn in tg's default theme.
    private TooltipMessage HudTooltip(TooltipMessage server)
    {
        bool classic = _options.Hints == HintMode.Classic;
        if (classic && server != null)
            return server;
        if (server?.Theme != null)
            _tipTheme = server.Theme;
        string text;
        if (_hudHover.Kind == TargetKind.Screen && _hudHover.Id == TabInventory.SpriteId)
        {
            // slice 4A: over the own sprite of the Tab inventory the prompt names the part under the pointer
            if (server != null || TabInventory.PartName(_hudLayer.SpriteZoneAt(_hudHover.IconX, _hudHover.IconY)) is not string part)
                return server;
            text = KeyChips.TooltipText(null, part, []);
        }
        else if (LiveHud.IsOurs(_hudHover))
        {
            // slice 4B-2: an item in a storage panel's cell is named from the server's Storages message; ui-overhaul.md 18:
            // the Nearby panel names its item in its footer, no tooltip over it
            InvPlace place = _hudLayer.PlaceOf(_hudHover);
            if (server != null || place.Kind == InvKind.Nearby || _hudLayer.ItemOf(place).Name is not string item)
                return server;
            text = KeyChips.TooltipText(null, item, []);
        }
        else if (!_hudHover.IsSet || HintsFor(_hudHover) is not ContextHintsMessage h || string.IsNullOrEmpty(h.Name))
            return server;
        else
            text = KeyChips.TooltipText(server?.Text, h.Name, KeyChips.WithKeys(KeyChips.Prompts(h, _options.Bindings, _options.Hints), _options.HintKeys));
        string theme = KeyChips.TipTheme(_options.Hints, server?.Theme, _tipTheme, classic || _tipTheme != null ? null : HudStyleTheme());
        if (_hudTip?.Text != text || _hudTip.Theme != theme)
            _hudTip = new TooltipMessage { Kind = TooltipKind.Show, Text = text, Theme = theme };
        return _hudTip;
    }

    private string _tipTheme; // the theme of the server's last tooltip, none before the first

    // DV763: the theme the server's tooltips will have, from the HUD's own sheets, before the first has come
    private string HudStyleTheme() => _feed.Replica is ReplicaWorld replica
        ? KeyChips.HudStyleTheme(replica.Screen.Values.Select(e => replica.TryGetAppearance(e.Appearance, out AppearanceEntry app) ? replica.ResolveResource(app.Icon) ?? replica.ResolveString(app.Icon) : null))
        : null;

    private Func<int, int, int, TargetKind, bool> _aiTargetCheck;

    private bool AiTargetVisible(int x, int y, int z, TargetKind kind)
    {
        ReplicaWorld replica = _feed.Replica;
        if (_aiLensObstructed || replica == null || (replica.OwnVision.Sight & SightFlags.Blind) != 0 || !replica.SameStack(z, _ownZ)
            || !AiCameraCovered(replica, x, y, z) || string.IsNullOrEmpty(replica.TurfTypeAt(x, y, z)))
            return false;
        // An entity can stand over open space. The opening itself has no floor to mark.
        return kind switch
        {
            TargetKind.Turf => TurfStyle.Classify(replica.TurfTypeAt(x, y, z)) != TurfKind.Void,
            TargetKind.Ceiling => !_picker.CeilingsHidden && replica.CeilingAt(x, y, z).Exists,
            _ => true,
        };
    }

    // Recheck retained world targets (a held button, a wheel, a grid item) when coverage changes.
    private bool CanAimAt(in ClickTarget target)
        => _picker?.AiCameraTarget == null || target.Kind is TargetKind.None or TargetKind.Screen
            || TileOfTarget(target, out var tile) && AiTargetVisible(tile.X, tile.Y, tile.Z, target.Kind);

    private ContextHintsMessage HintsFor(in ClickTarget target) => CanAimAt(target) ? KeyChips.AnswerFor(_session.Hints, target) : null;

    private string TargetName(in ClickTarget target)
    {
        if (!CanAimAt(target))
            return string.Empty;
        string named = KeyChips.ServerName(HintsFor(target));
        if (target.Kind == TargetKind.Turf)
            return KeyChips.TurfName(_feed.Replica.TurfTypeAt(target.X, target.Y, target.Z), named);
        if (named != null)
            return named;
        if (target.Kind == TargetKind.Entity && _feed.Replica.TryGet(target.Id, out ReplicaEntity e) && !string.IsNullOrEmpty(e.State.Name))
            return Loc.NameOf(_feed.Replica, e.Id, e.State.Name);
        if (target.Kind == TargetKind.Ceiling)
            return Tx.ceiling.Text; // the server names a ceiling only in reach (DV691)
        return string.Empty;
    }

    // ---- the frame ----

    // The first person's ray: through the screen's middle (the crosshair) or the pointer.
    private PickRay MakeRay(Camera3D camera, int z, bool pointer = false)
    {
        Vector2 at = GetViewport().GetMousePosition();
        Vector3 origin = pointer ? camera.ProjectRayOrigin(at) : camera.GlobalPosition;
        Vector3 dir = pointer ? camera.ProjectRayNormal(at) : (-camera.GlobalTransform.Basis.Z).Normalized();
        return Viewed(new PickRay(origin.X, -origin.Z, origin.Y - TileSpace.WorldY(z), z, dir.X, -dir.Z, dir.Y, WorldPicker.Range), camera);
    }

    // The camera's forward and right on a ray (PickShape.FacesEye: an item's picture is square to the view, its right the camera's). T5a: past
    // straight down the ray's own ground track points back, and a right taken from it would turn such a picture round.
    private static PickRay Viewed(in PickRay ray, Camera3D camera)
    {
        Basis b = camera.GlobalTransform.Basis;
        Vector3 view = (-b.Z).Normalized();
        return ray with { ViewEast = view.X, ViewNorth = -view.Z, ViewUp = view.Y, RightEast = b.X.X, RightNorth = -b.X.Z };
    }

    // The third-person pick's ray: from the camera through the screen's middle (the crosshair) or the pointer. lead is how far along it the
    // own mob is (the camera's distance from it), so the pick's distances count from the mob as the first person's count from the eye.
    private PickRay ThirdPersonRay(Camera3D camera, int z, bool pointer, out double lead)
    {
        Vector3 origin, dir;
        if (pointer)
        {
            Vector2 at = GetViewport().GetMousePosition();
            origin = camera.ProjectRayOrigin(at);
            dir = camera.ProjectRayNormal(at);
        }
        else
        {
            origin = camera.GlobalPosition;
            dir = (-camera.GlobalTransform.Basis.Z).Normalized();
        }
        (float px, float py, int pz) = ViewerPosition();
        var mob = new Vector3(TileSpace.WorldX(px), TileSpace.WorldY(pz) + _session.Camera.EyeHeight + _eyeLift, TileSpace.WorldZ(py));
        Vector3 view = (-camera.GlobalTransform.Basis.Z).Normalized(); // the camera's forward: an item's picture is square to it (PickShape.FacesEye)
        var ray = new PickRay(origin.X, -origin.Z, origin.Y - TileSpace.WorldY(z), z, dir.X, -dir.Z, dir.Y, WorldPicker.Range, view.X, -view.Z, view.Y);
        lead = WorldPicker.CameraLead(ray, mob.X, -mob.Z, mob.Y - TileSpace.WorldY(z));
        return ray with { MaxMetres = lead + WorldPicker.Range };
    }

    // Version 34 (DV94): the third person aims from the own mob's eye toward what the camera's ray hit (or along the ray): a shot leaves the
    // body, not the camera behind it.
    private PickRay EyeRay(in PickRay ray, float ox, float oy, int z) => EyeRay(ray, ox, oy, z, _hit);

    // the ray from the own eye (the camera layer's: lower lying, a small body's own) through what the camera's ray hit (the ray's end without a hit)
    private PickRay EyeRay(in PickRay ray, float ox, float oy, int z, in PickHit _hit)
    {
        double eastE = TileSpace.WorldX(ox), northE = -TileSpace.WorldZ(oy), upE = _session.Camera.EyeHeight + _eyeLift;
        double tx = _hit.IsHit ? _hit.HitEast : ray.OriginEast + ray.DirEast * ray.MaxMetres;
        double ty = _hit.IsHit ? _hit.HitNorth : ray.OriginNorth + ray.DirNorth * ray.MaxMetres;
        // (a hit on another level: its height is over that level's floor, D325)
        double tz = _hit.IsHit ? _hit.HitUp + (_hit.Z - z) * TileSpace.LevelHeight : ray.OriginUp + ray.DirUp * ray.MaxMetres;
        double dx = tx - eastE, dy = ty - northE, dz = tz - upE, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (length < 1e-6)
            return ray with { OriginEast = eastE, OriginNorth = northE, OriginUp = upE };
        return new PickRay(eastE, northE, upE, z, dx / length, dy / length, dz / length, ray.MaxMetres);
    }

    private void UpdateInteraction(double now)
    {
        Camera3D camera = _rig.Camera;
        bool firstPerson = _rig.Mode == CameraMode.FirstPerson && _session.Aiming && camera != null;
        // Third-person play (the owner, 2026-10-16): the orbit view aims as the first person does, along the crosshair from the camera;
        // in cursor mode the pointer aims at the world as BYOND's and Space Station 14's mouse does (the HUD under it first).
        bool thirdPerson = _rig.Mode == CameraMode.Orbit && _session.Aiming && camera != null;
        bool panels = PointerPanelsOpen;
        // DV695: the view lost (a window, death, a stun that lays the body down, a body swap), something else taking the mouse, or the left
        // button let go where the release never reached OnSelfDragReleased: the drag of oneself ends, nothing sent
        if (_selfDrag.Lost(_feed.OwnEntity, firstPerson, _mouse.CursorMode, panels, _ownBodyShowable, SelfDragOverlay, Input.IsMouseButtonPressed(MouseButton.Left), _feed.Replica?.Own.HandsBlocked == true))
            _selfDrag.Cancel();
        if (_picker.AiCameraTarget != null)
        {
            if (_things.IsOpen && !AiTargetVisible(_things.Tile.X, _things.Tile.Y, _things.Tile.Z, TargetKind.Entity))
                CloseThingsHere("camera coverage lost");
            if (_radialModel.Phase == RadialPhase.Open && _radialModel.ServerMenu == 0 && !CanAimAt(_radialTarget))
            {
                if (_inventoryMenu)
                    CloseInventoryMenu();
                else
                    _radialModel.Reset();
            }
        }
        UpdateThingsHere(); // ui-overhaul.md 18
        // a tgui window under the pointer takes it: the world behind the window is not hovered (no outline or tooltip of it over the window)
        bool pointerAim = (firstPerson || thirdPerson) && _mouse.CursorMode && !panels && !DevToolInHand && !_drag.Dragging && !PointerHud().IsSet && !PointerOnWindow();
        bool aiming = (firstPerson || thirdPerson) && !_mouse.CursorMode && !panels || pointerAim;
        _hit = default;
        _spillSurface = default;
        _hitShape = null;
        _aimed = null;
        _gunBlocked = null;
        bool reach = false;
        if (aiming)
        {
            (float ox, float oy, int z) = ViewerPosition();
            long exclude = thirdPerson && pointerAim ? 0 : OwnPickExclude;
            _pickWorld.PickExclude = exclude;
            double lead = 0;
            PickRay ray = thirdPerson ? ThirdPersonRay(camera, z, pointerAim, out lead) : MakeRay(camera, z, pointerAim);
            bool altCeiling = Input.IsKeyPressed(Key.Alt);
            _picker.PickEmptyCeilings = altCeiling || HoldsACeilingTool();
            _picker.EmptyCeilingsYield = !altCeiling;
            _picker.SeeIntoWalls = _entities.TRayShown; // DV356
            _picker.SeatTile = _feed.Replica != null && _feed.Replica.TryGet(_feed.OwnEntity, out ReplicaEntity me) && PostureBits.IsBuckled(me.State.Posture)
                ? (me.State.X, me.State.Y, me.State.Z) : default;
            // with a gun in hand, or about to throw, the third person's crosshair is ahead of the own mob
            bool ahead = thirdPerson && !pointerAim && (_feed.GunSight.Gun || _throwModeOn);
            _hit = ahead ? _picker.PickAhead(ray, exclude, lead) : _picker.PickOrCell(ray, exclude, lead);
            // third person: what the mob cannot see is not clicked (it is in the dark)
            _darkCell = default;
            if (thirdPerson && _fovOn && _hit.IsHit && !_fov.CellVisible(_hit.X, _hit.Y, _fov.Z))
            {
                _darkCell = new ClickTarget(TargetKind.Turf, 0, _hit.X, _hit.Y, _hit.Z);
                _hit = default;
            }
            _spillSurface = _hit;
            _hit = _picker.SpillTarget(_hit, ray, exclude, _feed.Replica, ClickButton.Left, PreviewModifiers(), _throwModeOn);
            _hitShape = _hit.IsHit ? _picker.LastShape : null;
            (_throwRay, _throwLead, _throwExclude) = (ray, lead, exclude); // the one-key throw's pick (ThrowAtCrosshair)
            double metres = WorldPicker.Nearest(TileSpace.WorldX(ox), -TileSpace.WorldZ(oy), _session.Camera.EyeHeight + _eyeLift, z, LiftedPick.ForReach(_hit, _feed.Replica, _hitShape), _hitShape, out System.Numerics.Vector3 nearest);
            reach = metres <= _feed.Replica?.Own.HandReach;
            _aimed = double.IsFinite(metres) ? (new Vector3(nearest.X, nearest.Y + TileSpace.WorldY(z), nearest.Z), metres) : null;
            GunSightMessage gun = _feed.GunSight;
            PickHit point = _spillSurface;
            // with a thing in hand that builds on empty tiles, a plain left click goes to the one that is outlined
            BuildPreviewMessage preview = _feed.BuildPreview;
            _emptyAim = preview.OnEmpty && !_throwModeOn && PreviewModifiers() == ClickModifiers.None && _feed.Replica != null
                ? _picker.EmptyTile(thirdPerson ? EyeRay(ray, ox, oy, z, point) : ray, exclude, _feed.Replica.Own.HandReach) : default;
            // D320: the held tool's next build on the aimed tile; the server names the tile, none where a click would not build
            bool builds = BuildGhostPlacement.Shows(preview, _emptyAim.IsHit ? _emptyAim : _hit);
            _buildGhost?.Show(builds ? (preview.X, preview.Y, preview.Z) : _emptyAim.IsHit ? (_emptyAim.X, _emptyAim.Y, _emptyAim.Z) : null, builds ? preview : null, _ghostIcons);
            (_shotType, _shotWorld.PickExclude) = (gun.Glass ? ShotLook.BeamPath : null, exclude);
            if (gun.Glass && point.Id != 0 && _feed.Replica?.TryGet(point.Id, out ReplicaEntity pane) == true && ShotLook.IsGlass(pane.TypePath)) // a beam goes on to what is behind it
                point = ahead ? _shotPicker.PickAhead(ray, exclude, lead) : _shotPicker.PickOrCell(ray, exclude, lead);
            PickRay eye = thirdPerson ? EyeRay(ray, ox, oy, z, point) : ray;
            double far = GunWay.Far(eye, point);
            _aim = PlaySession.AimOf(eye, far);
            if (gun.Gun && !pointerAim && _viewModel.LeftHand is bool left && GunWay.Blocked(_shotPicker, eye, far, point, exclude, left) is { IsHit: true } met)
                _gunBlocked = camera.UnprojectPosition(new Vector3((float)met.HitEast, (float)met.HitUp + TileSpace.WorldY(met.Z), -(float)met.HitNorth));
        }
        else
        {
            _aim = null;
            _darkCell = default;
            _throwRay = null;
            _emptyAim = default;
            _buildGhost?.Show(null, null, null);
        }
        if (_session.MouseHeld != ClickButton.None)
            _session.MouseDrag(ClickTarget.Of(_hit), HeldModifiers(), _aim, now); // version 34: the held button's aim (tg's full auto follows it)
        _target = ClickTarget.Of(_emptyAim.IsHit ? _emptyAim : _hit);
        _targetUnderCrosshair = _hit.Kind == TargetKind.Entity ? _hit.Id : 0;
        // The hover: a thing or a cell under the crosshair (tg's screentip names a turf too: its hints carry the wall's or floor's name; while
        // throwing, a cell's hint is the throw).
        ClickTarget hover = _hit.Kind is TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling ? _target : ClickTarget.None;
        // version 100 also (slice T4b): the hover on a mob carries the body zone looked at (the cached zone map), so the hints name what a click does;
        // not in cursor mode, where tg's zone selector holds the player's choice
        if (PlaySession.HoverCarriesZone(hover, _mouse.CursorMode))
            hover = hover with { Aim = _entities.AimZoneAt(hover.Id, hover.IconX, hover.IconY, hover.Picture) };
        // Protocol version 14: in cursor mode the pointer hovers the HUD entry under it, as BYOND's mouse over the screen does (tg's hover
        // states: the suit display's percentage, an inventory slot's outline, the action buttons' names), and leaving it is an unhover.
        // A tgui window lying over the HUD takes the pointer: the HUD under it is not hovered (no tooltip of it over the window).
        if (_mouse.CursorMode && _session.Aiming && !PointerPanelsOpen && !pointerAim)
            hover = PointerOnWindow() ? ClickTarget.None : ClickTarget.Of(_hudPicker.PickScreen(GetViewport().GetMousePosition().X, GetViewport().GetMousePosition().Y));
        // DV694: while the inventory wheel is open its item stays hovered (the server's hints for it fill the wheel), and no tooltip shows over it
        bool menu = _inventoryMenu && _radialModel.Phase == RadialPhase.Open;
        if (menu)
            hover = _radialTarget;
        else if (_things.IsOpen)
            hover = PileAimedTarget(); // ui-overhaul.md 18: the "Things here" grid's aimed item, so the server's hints are its (its wheel)
        // ui-overhaul.md 18: the item of the Tab inventory's Nearby cell under the pointer, named in the panel's footer
        InvPlace hovered = _hudLayer.InventoryOpen && hover.Kind == TargetKind.Screen ? _hudLayer.PlaceOf(hover) : default;
        _hudLayer.NearbyAimed = hovered.Kind == InvKind.Nearby ? hovered.Item : 0;
        if (!CanAimAt(hover))
            hover = ClickTarget.None;
        _session.Hover(hover, now);
        _hudHover = hover.Kind == TargetKind.Screen && !menu ? hover : default;
        // DV695: the drag mark replaces it; ui-overhaul.md 18: the wheel of an item of the "Things here" grid hides it (its disc is elsewhere), and
        // the client's own wheels (world, inventory, emote) hide it too, so it never shows through their see-through centre disc
        bool wheelOpen = (_radialModel.Phase == RadialPhase.Open && _radialModel.ServerMenu == 0) || _emoteWheel.IsOpen;
        _crosshair.Visible = (firstPerson || thirdPerson) && !PointerPanelsOpen && !_mouse.CursorMode && !_selfDrag.Holding && !(_things.IsOpen && menu) && !wheelOpen;
        _crosshair.Set(_hit.Kind == TargetKind.Entity, reach);
        GunSightMessage sight = _shotGunSight ?? _feed.GunSight; // DV96: the shooter's crosshair while a gun is held (a shot scenario's own, below)
        _crosshair.SetGun(sight.Gun, sight.ConeDegrees, _rig.FovDegrees);
        _crosshair.SetBlocked(_gunBlocked);
        if (_feed.GunSightHits != _gunSightHits)
        {
            _gunSightHits = _feed.GunSightHits;
            _crosshair.Hit(now);
        }
        UpdatePointerIcon(now, _hit.Kind == TargetKind.Entity); // version 111: tg's pointer icon in place of the crosshair's drawing
        _crosshair.Animate(now);
        // DEVIATION(DV1105): consume only this frame's crosshair pick and hover. No extra ray or target state.
        // The held anatomical view owns the painted zones and labels until its key is released.
        bool anatomy = UpdateAnatomicalFocus(camera, aiming, _hit);
        if (!anatomy && (_options.TargetHologram != TargetScope.Off || _options.TargetOutline != TargetScope.Off || _options.TargetPartName)
            && aiming && _crosshair.IsVisibleInTree() && !pointerAim && !EditorOn && !InLobby
            && !_leaving && !_interfaceHiddenNow && _cover == null && _feed.Phase == FeedPhase.Playing && _feed.Replica != null
            && !_echoView.Active && !WindowsOpen && !KeyboardTaken && !DevMenuHasMouse && !_things.IsOpen
            && !_drag.Dragging && _radialModel.Phase != RadialPhase.Open && GetWindow()?.HasFocus() == true
            && TargetFocusMask.Matches(_hit, _hitShape, hover, _feed.Replica.OwnVision)
            && (!_fovOn || _fov.CellVisible(_hit.X, _hit.Y, _fov.Z))
            && TargetInk.For(_options, _hitShape, hover.Aim, reach) is { Visible: true } ink)
        {
            _focus ??= new TargetFocus(this, _crosshair);
            _focus.Show(_hitShape, hover, _entities, _map, ink);
        }
        else if (_focus?.Active == true)
            _focus.Hide();
        // A tile and a thing are outlined only with their options on (the owner, 2026-10-09 and 2026-10-13).
        // Version 17: while dragging in cursor mode, the world thing under the pointer (where the drag would land) is outlined.
        PickShape dragShape = null;
        PickHit dragOver = _drag.Dragging && camera != null ? PointerWorldPick(camera, out dragShape) : default;
        if (aiming && !_emptyAim.IsHit && (_hit.Kind is TargetKind.Turf or TargetKind.Ceiling ? _options.HighlightTile : _hit.Kind == TargetKind.Entity && _options.HighlightThing))
            _highlight.Show(_hit, _hitShape, camera.GlobalTransform.Basis, now);
        else if (dragOver.Kind == TargetKind.Entity && !PointerHud().IsSet)
            _highlight.Show(dragOver, dragShape, camera.GlobalTransform.Basis, now);
        else
            _highlight.Show(default, null, Basis.Identity, now);
        // slice 4B-2: a drag of an inventory item ends, nothing sent, once a message took the item from where it was pressed (gone, moved, its
        // storage gone); while it goes on, the cell under the pointer has a light rim
        if (_drag.Pressed && _dragFrom.Item != 0 && !InventoryRules.DragHolds(_dragFrom, _hudLayer.PlaceOf(_drag.Source)))
        {
            if (App.Instance.Args.Automated)
                GD.Print($"[anomaly] drag: item #{_dragFrom.Item} left its place, the drag ends");
            _drag.Cancel();
            _dragFrom = default;
        }
        _hudLayer.DragOver = _drag.Dragging && _dragFrom.Item != 0 ? PointerHud() : default;
        // DV1726: a drag of an own item asks once where it fits; the answer lights those places while it lasts
        long dragged = _drag.Dragging && _dragFrom.Kind is InvKind.Hand or InvKind.Slot or InvKind.Cell ? _dragFrom.Item : 0;
        if (dragged != 0 && dragged != _fitsAsked)
            _feed.SendInventoryFitsAsk(dragged);
        _fitsAsked = dragged;
        _hudLayer.DragFits = dragged != 0 && _feed.InventoryFits.Item == dragged ? _feed.InventoryFits : null;
        UpdateDragIcon(now);

        Vector2 size = GetViewport().GetVisibleRect().Size;
        var metrics = _options.HudMetricsAt(size.X, size.Y);
        _viewModel.Update(now, _handsShown, _feed.OwnEntity, HeldHolder());
        // slice 4C-2: tg's storage window is never shown on the human HUD: the Tab inventory shows the storage open (the other container's panel)
        _storageWindow.Withheld = _hudLayer.HumanHud;
        _storageWindow.Update(now, metrics);
        // DEVIATION(DV1093): for SS14 faithful held uses, defer tg's close click until the replacement view actually closes.
        StorageWindowChange storage = _heldStorage.Update(_session.Storages, _hudLayer.HeldItem, HeldStorageEnabled,
            InventoryShown, _hudLayer.CompactStorage, _storageWindow.Suppressed ? _listedStorage : 0, _storageWindow.OpenCloseEntry, now);
        ApplyStorageChange(storage);
        // slice 4C-2: the Storages message brought an other container where the last had none: the Tab inventory turns on, as tg's window appearing did
        // (the flag is taken only on the human HUD, so a container still open at join turns it on once that HUD is up)
        if (InventoryRules.TabOnForOther(_hudLayer.HumanHud, _session?.Storages) && (storage.Close == 0 || _storageWindow.Suppressed))
        {
            OpenContainer(_hudLayer.OtherStorage);
            if (App.Instance.Args.Automated)
                GD.Print($"[anomaly] storage window: the other container #{_hudLayer.OtherStorage} opened");
        }
        // slice 4D-1: a strip window that opened turns the Tab inventory on, once per window (taken only on the human HUD, as the other container's);
        // DV794: not with tg's window picked, where it shows itself (one still open when the choice turns to the inventory opens it then)
        if (_stripOpenings.TakeNew(_tguiWindows.Open.Where(w => w.Interface == StripView.Interface).Select(w => w.Index),
            _hudLayer.HumanHud && _options.Hud.StripMenuShown == StripMenuView.Inventory))
        {
            OpenInventoryFor();
            if (App.Instance.Args.Automated)
                GD.Print("[anomaly] strip: tg's strip window opened, shown in the Tab inventory");
        }
        UpdateCompact();

        if (_radialModel.Phase == RadialPhase.Pressed && _radialModel.Update(now))
            OpenRadial();
        // DV694: the inventory wheel is aimed by the free pointer from its centre; it ends when the wheel closes (a pick, a cancel, cursor mode off)
        // (ui-overhaul.md 18: the "Things here" grid's item wheel, with the pointer freed for the grid and no cursor mode, stays)
        if (_radialModel.ActionList && !ActionListCurrent())
            CloseInventoryMenu();
        else if (_inventoryMenu && (!_radialSticky || _radialModel.Phase != RadialPhase.Open || _radialModel.ServerMenu != 0 || !_mouse.CursorMode && !_things.IsOpen && !_heldList))
            EndInventoryMenu();
        else if (_inventoryMenu)
            _radial.AimPointer(GetViewport().GetMousePosition());
        if (_radialModel.ServerMenu != 0 && _radialModel.Phase == RadialPhase.Open)
        {
            if (_mouse.CursorMode)
            {
                // cursor mode: the pointer aims the server's radial from the screen's centre (the captured mouse aims it by its movement)
                Vector2 pointer = GetViewport().GetMousePosition() - HudLayer.ViewCentre(GetViewport()); // DV786: the view's middle
                _radialModel.AimAt(pointer.X, pointer.Y);
            }
            int lit = _radialModel.Highlight;
            if (lit >= 0 && lit < _radialModel.Entries.Count && _radialModel.Entries[lit].ClickOnHover)
                PickServerRadial(); // tg's click_on_hover
        }
        (_radial.UiScale, _radial.WheelSize) = (_options.UiScale, _options.RadialScale); // ui-overhaul.md 18: the wheel's own size; tg's menus keep the UI scale
        _radial.Opacity = _options.RadialOpacity;
        _radial.Refresh();
        UpdateFeedback(now, camera, aiming, pointerAim);
        RunShotScript(now);
        while (_pendingMoves.Count > 0 && _pendingMoves.Peek().At <= now)
        {
            Vector2 point = _pendingMoves.Dequeue().Point;
            // a drag's move: the way moved and the held button, as a mouse's has (the engine's own drag and drop of controls counts the way)
            MouseButtonMask mask = _scriptedDrag == MouseButton.Right ? MouseButtonMask.Right : _scriptedDrag == MouseButton.Middle ? MouseButtonMask.Middle : MouseButtonMask.Left;
            var motion = new InputEventMouseMotion { Position = point, GlobalPosition = point, Relative = point - _scriptedMouse, ScreenRelative = point - _scriptedMouse, ButtonMask = mask };
            _scriptedMouse = point;
            Input.WarpMouse(point);
            Input.ParseInputEvent(motion);
        }
        if (_pendingRadial is { } radial && radial.At <= now)
        {
            _pendingRadial = null;
            AimScriptedRadial(radial.Label);
        }
        while (_pendingReleases.Count > 0 && _pendingReleases.Peek().At <= now)
        {
            var release = _pendingReleases.Dequeue();
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = release.Button, Pressed = false, Position = release.Point, GlobalPosition = release.Point });
        }
    }

    // An input script's radial=LABEL: the open radial's entry of that label aimed, logged so a script whose label was not offered shows it.
    private void AimScriptedRadial(string label)
    {
        string offered = string.Join(", ", _radialModel.Entries.Select(e => "\"" + e.Label + "\""));
        string on = _radialModel.ServerMenu != 0 ? "tg's radial" : Describe(_radialTarget);
        GD.Print(_radialModel.AimAtLabel(label)
            ? $"[anomaly] radial: picked \"{label}\" on {on}"
            : $"[anomaly] radial: \"{label}\" not offered on {on}{(_radialModel.Phase == RadialPhase.Open ? string.Empty : " (the radial is not open)")}; offered: {(offered.Length > 0 ? offered : "none")}");
    }

    private static readonly List<ProgressBarInfo> NoBars = new();
    private static readonly List<PromptLine> NoPrompts = new();

    private void UpdateFeedback(double now, Camera3D camera, bool aiming, bool pointerAim)
    {
        Vector2 view = GetViewport().GetVisibleRect().Size;
        var metrics = _options.HudMetricsAt(view.X, view.Y);
        _chatLines.Metrics = metrics;
        // ui-overhaul.md section 6: the prompts stand beside the crosshair, or beside the free pointer when it aims at the world (cursor mode)
        _chatLines.PromptAnchor = pointerAim ? GetViewport().GetMousePosition() : HudLayer.ViewCentre(GetViewport()); // DV786: beside the crosshair in the view's middle
        _chatLines.PromptReach = pointerAim ? KeyChips.PointerReach : _crosshair.Extent;
        if (_hudLayer != null)
            _hudLayer.CrosshairReach = _crosshair.Extent; // DV809: the compact container view stays under the crosshair drawn now
        // beside the crosshair they end before the vitals and their chips, their text cut (the free pointer's block keeps its own room)
        _chatLines.PromptRightEdge = pointerAim || _hudLayer == null ? float.PositiveInfinity : _hudLayer.PanelLeftEdge;
        _chatLines.TextScale = metrics.TextScale; // scales with the HUD
        _chatLines.Balloon = _balloon.Current(now, out float alpha);
        _chatLines.BalloonAlpha = alpha;
        string name = null;
        List<PromptLine> prompts = NoPrompts;
        if (_selfDrag.Holding)
            // DV695: while dragging oneself, only the name of a thing in reach under the crosshair (DV691), no action lines
            name = SelfDrag.PromptName(_target, aiming ? KeyChips.PromptName(HintsFor(_target), _feed is not FakeFeed, TargetName(_target)) : null);
        // ui-overhaul.md 18: no prompts while the "Things here" grid is open (its footer names the aimed item), nor under an open wheel
        else if (!_things.IsOpen && aiming && _options.CrosshairHints && _target.IsSet && _target.Kind != TargetKind.Screen && _radialModel.Phase != RadialPhase.Open && !_emoteWheel.IsOpen)
        {
            ContextHintsMessage answer = HintsFor(_target);
            string targetName = KeyChips.PromptName(answer, _feed is not FakeFeed, TargetName(_target)) ?? "";
            List<PromptLine> lines = KeyChips.WithKeys(KeyChips.Prompts(answer, _options.Bindings, _options.Hints), _options.HintKeys); // DV760
            if (targetName.Length > 0 || lines.Count > 0)
                (name, prompts) = (targetName, lines);
        }
        _chatLines.PromptName = name == null ? null : Loc.T(name);
        _chatLines.Prompts = prompts;
        (_chatLines.PromptAlpha, _chatLines.PromptTextOnly) = (_options.HintOpacity, _options.HintTextOnly); // DV760
        List<ProgressBarInfo> bars = _feed.Replica.Images.Count > 0 ? ProgressBars.Of(_feed.Replica) : NoBars;
        _chatLines.PlaceBars(bars, _feed.Replica.OwnEntity, _hudLayer.ActionButtonOf);
    }

    // ---- the mouse ----

    private static ClickModifiers HeldModifiers()
    {
        var modifiers = ClickModifiers.None;
        // Ctrl and Shift with a click are bindings of their own (ui-overhaul.md section 3: Ctrl+left click is the Pull action's, Shift+left
        // click the Examine action's; OnMouseButton adds their modifier); only tg's Alt and Alt-Shift go with any click.
        if (Input.IsPhysicalKeyPressed(Key.Alt)) modifiers |= ClickModifiers.Alt;
        if (modifiers != ClickModifiers.None && Input.IsPhysicalKeyPressed(Key.Shift)) modifiers |= ClickModifiers.Shift;
        return modifiers;
    }

    private ClickModifiers PreviewModifiers()
    {
        ClickModifiers held = HeldModifiers();
        PlayAction? action = _options.Bindings.ActionOfPress("MouseLeft", Input.IsPhysicalKeyPressed(Key.Shift) && !_modifierTap.HeldAlone("Shift"),
            Input.IsPhysicalKeyPressed(Key.Ctrl) && !_modifierTap.HeldAlone("Ctrl"));
        return held != ClickModifiers.None || !KeyBindings.TakesModifiedMouse(action) ? held : KeyBindings.ModifiedClick(action.Value, false, false);
    }

    // version 51: BYOND's DblClick after the second of two clicks on one thing (a ghost follows a mob, jumps to a turf)
    private readonly DoubleClick _doubleClick = new();

    // The owner (2026-11-13, D328): one key throws the held thing (or a mob held in an aggressive grab, as tg's throw does) at once where
    // the crosshair points, along the camera's aim (protocol 81's Throw action), whatever a spill under the crosshair would pass the click to.
    private void ThrowAtCrosshair()
    {
        if (_throwRay is not PickRay ray)
            return;
        if (_rig.Mode != CameraMode.Orbit || _mouse.CursorMode)
        {
            SendThrow(ClickTarget.Of(_throwModeOn ? _hit : _picker.PickOrCell(ray, _throwExclude, _throwLead)));
            return;
        }
        PickHit ahead = _picker.PickAhead(ray, _throwExclude, _throwLead);
        (float x, float y, int z) = ViewerPosition();
        SendThrow(ClickTarget.Of(ahead), PlaySession.AimOf(EyeRay(ray, x, y, z, ahead)));
    }

    // D328: the Throw action at a target; DV30: at a mob, aimed at the body part under the crosshair (tg's zone_selected)
    private void SendThrow(ClickTarget target, ShotAim? aim = null)
    {
        if (target.Kind == TargetKind.Entity && target.IconX != 0)
            target = target with { Aim = _entities.AimZoneAt(target.Id, target.IconX, target.IconY, target.Picture) };
        if (!_session.Throw(target, aim ?? _aim))
            return;
        AimedAtWorld();
        _viewModel?.LetGo(); // D285: a thrown thing is gone from the hand at once
        _crosshair.PulseNow(App.NowSeconds);
        _viewModel?.Clicked(); // D285: the held thing swings as it leaves the hand
    }

    // DV724, DV1755: the wheel's Buckle or Climb, tg's drag of oneself onto the thing (D230), the server's to check: its checks, delays and stun all apply
    private void DropSelfOn(in ClickTarget thing)
    {
        if (_feed.OwnEntity != 0)
            _session.Drop(new DragRelease(new ClickTarget(TargetKind.Entity, _feed.OwnEntity, 0, 0, 0, 16, 16), thing, ClickButton.Left, ClickModifiers.None, 255));
    }

    // DV1755: whether the up key takes the own mob up: it flies, or is at a ladder
    private bool OwnGoesUp()
        => _session.Prediction.Flies || _feed.Replica is { } replica && replica.TryGet(_feed.OwnEntity, out ReplicaEntity me) && replica.LadderAt(me.State.X, me.State.Y, me.State.Z);

    private void SendClick(in ClickTarget clicked, ClickButton button, ClickModifiers modifiers, ShotAim? aim = null, bool carryShortcut = false)
    {
        if (!CanAimAt(clicked))
            return;
        if (clicked.Kind == TargetKind.Screen && clicked.Id == WornBlock.TabId) // DV789: the worn tab opens or closes its block, on the client alone
        {
            if (button == ClickButton.Left)
            {
                _options.Hud.WornOpen = !_options.Hud.WornOpen;
                SaveOptions();
            }
            return;
        }
        // D183: with an item in the active hand, a click on a limb of the health doll is a click on the own mob aimed at that limb; slice 4A: a click on
        // the own sprite of the Tab inventory is one on the doll, or on the own mob at the part of the sprite clicked
        bool holds = _viewModel?.HasItem == true;
        ClickTarget target = clicked.Kind == TargetKind.Screen && clicked.Id == TabInventory.SpriteId
            ? TabInventory.SelfClick(clicked, modifiers, holds, _feed.OwnEntity, _hudLayer.DollEntry, _hudLayer.SpriteZoneAt(clicked.IconX, clicked.IconY))
            : DragModel.SelfItemClickOnDoll(clicked, modifiers, holds, _hudLayer.IsDoll, _feed.OwnEntity,
                clicked.Kind == TargetKind.Screen ? BodyZoneAim.DollFaceAt(_hudLayer.DollZoneAt(clicked.Id, clicked.IconX, clicked.IconY), clicked.IconX, clicked.IconY) : AimZone.None);
        // DV724: with Interact to sit, an empty-hand plain left click on a free seat sits one in it, as the interact key does (InteractToSit.ClickSits)
        if (button == ClickButton.Left && modifiers == ClickModifiers.None && _feed.OwnEntity != 0
            && InteractToSit.ClickSits(_options.InteractToSit, target, _hudLayer.HeldItem, _hudLayer.CombatOn, HintsFor(target)))
        {
            DropSelfOn(target);
            return;
        }
        if (_throwRay is PickRay ray && _spillSurface.Kind == TargetKind.Entity && target == ClickTarget.Of(_hit))
            target = ClickTarget.Of(_picker.SpillTarget(_spillSurface, ray, _throwExclude, _feed.Replica, button, modifiers, _throwModeOn));
        ClickTarget aimed = target;
        // DV30: a click on a mob's picture aims at the body part under the crosshair (the server selects it as tg's zone_selected)
        if (target.Kind == TargetKind.Entity && target.IconX != 0)
            aimed = target with { Aim = _entities.AimZoneAt(target.Id, target.IconX, target.IconY, target.Picture) };
        // version 34 (DV94): a click on the world carries the camera's aim (a gun's shot flies along the crosshair)
        bool sent = _session.Click(aimed, button, modifiers, target.Kind is TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling ? aim ?? _aim : null, carryShortcut);
        if (sent)
        {
            // DV1109: sample the aim at the sent New Camera press, before the server round trip.
            var replica = _feed.Replica;
            if (target.Kind == TargetKind.Screen && replica.Screen.TryGetValue(target.Id, out var screen)
                && replica.TryGetAppearance(screen.Appearance, out var look) && replica.ResolveString(look.IconState) == "new_cam")
            {
                _multicam.SetOwner(replica.OwnEntity);
                _multicam.Place(CurrentMulticamAim());
            }
            // slice 4C-2: tg's way of opening the container already open as the other container shows it again: the Tab inventory turns on
            if (InventoryRules.ReopensOther(button, modifiers, target.Kind == TargetKind.Entity ? target.Id : 0, _hudLayer.OtherStorage, InventoryShown, _hudLayer.HumanHud))
                ReopenOther();
            double now = App.NowSeconds;
            // slice 4B-2: what was clicked (the item in a clicked hand box or slot), for telling a listed storage's window opening by it
            InvPlace clickedPlace = _hudLayer.PlaceOf(target);
            _actedOn = (clickedPlace.Item != 0 ? clickedPlace.Item : target.Id, now);
            _heldStorage.Clicked(_actedOn.Item);
            if (_doubleClick.Clicked(target, button, now))
                _session.DblClick(target, button, modifiers);
            _crosshair.PulseNow(now);
            _highlight.PulseNow(now);
            ReplicaEntity clickedThing = null;
            if (target.Kind == TargetKind.Entity)
                _feed.Replica?.TryGet(target.Id, out clickedThing);
            if (button == ClickButton.Left && target.Kind is TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling
                && _viewModel?.Clicked(clickedThing) is SwingSound.Whoosh whoosh) // D285: the held thing swings; DV586: in combat mode it whooshes
                _sound?.PlayOwn(whoosh.File, whoosh.Volume);
            else if (button == ClickButton.Right && target.Kind is TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling)
                _viewModel?.RightClicked(); // DV361: a mech's right arm fires
            // a shot or a hit, not a swap of hands or a click on the own mob
            bool atWorld = target.Kind is TargetKind.Turf or TargetKind.Ceiling || target.Kind == TargetKind.Entity && target.Id != _feed.OwnEntity;
            if (button != ClickButton.Middle && atWorld)
                AimedAtWorld();
            // the hit's burst starts at the point the crosshair met the picture (the owner, 2026-10-10)
            if (target.Kind == TargetKind.Entity && _hit.Kind == TargetKind.Entity && _hit.Id == target.Id)
                _entities.RememberAimedHit(target.Id, new Vector3((float)_hit.HitEast, TileSpace.WorldY(_hit.Z) + (float)_hit.HitUp, -(float)_hit.HitNorth), now);
        }
        if (App.Instance.Args.Automated)
        {
            string what = target.Kind switch { TargetKind.Entity => "#" + target.Id, TargetKind.Screen => "screen #" + target.Id, TargetKind.Turf => $"turf {target.X},{target.Y},{target.Z}", _ => "nothing" };
            GD.Print($"[anomaly] click: {button}{(modifiers != ClickModifiers.None ? "+" + modifiers : string.Empty)} on {(sent ? what : "nothing")}{(sent && target.IconX > 0 ? $" icon {target.IconX},{target.IconY}" : string.Empty)}");
        }
    }

    // Left, middle or a right tap in the captured view: a click on what is under the crosshair; in cursor mode, on the HUD entry under the pointer.
    private void ClickAtCrosshair(ClickButton button, ClickModifiers modifiers, bool carryShortcut = false)
    {
        if (button == ClickButton.Middle && (modifiers & ClickModifiers.Shift) != 0 && (!_mouse.CursorMode || !PointerHud().IsSet))
        {
            Camera3D camera = _rig.Camera;
            // DV917: the overmind's Shift+middle is sent too (tg overmind.dm:6-8 takes the middle click first: it rallies), from its eye's drawn place
            if (camera == null || !_session.Aiming) return;
            (float ox, float oy, int z) = _session.Overmind || _picker.AiCameraTarget != null ? ViewerPosition() : _session.Prediction.RenderPosition();
            double lead = 0;
            PickRay ray = _rig.Mode == CameraMode.Orbit
                ? ThirdPersonRay(camera, z, _mouse.CursorMode, out lead)
                : MakeRay(camera, z, _mouse.CursorMode);
            PickHit pointed = _picker.PickOrCell(ray, OwnPickExclude, lead);
            if (pointed.IsHit && (!_fovOn || _fov.CellVisible(pointed.X, pointed.Y, _fov.Z)))
                // DV232: the aim from the eye through the point aimed at, where the server puts the arrow
                SendClick(ClickTarget.Of(pointed), button, modifiers, PlaySession.AimOf(_rig.Mode == CameraMode.Orbit ? EyeRay(ray, ox, oy, z, pointed) : ray));
            return;
        }
        if (_mouse.CursorMode)
        {
            PickHit hud = _hudPicker.PickScreen(GetViewport().GetMousePosition().X, GetViewport().GetMousePosition().Y);
            // Off the HUD a click in cursor mode clicks the world under the pointer, as BYOND's mouse does (D369, interaction.md 4.4)
            if (!hud.IsHit)
            {
                PickHit world = PointerWorldPick(_rig.Camera, out _);
                if (world.IsHit)
                    SendClick(ClickTarget.Of(world), button, modifiers, carryShortcut: carryShortcut);
                return;
            }
            SendClick(ClickTarget.Of(hud), button, modifiers);
            return;
        }
        if (!_target.IsSet)
        {
            if (button == ClickButton.Middle)
                _session.Keybinding(KeybindingCode.SwapHands); // tg's middle click is swap_hand(): with nothing under the crosshair it is the keybinding
            else if (_feed.GunSight.Gun && _darkCell.IsSet && _session.Click(_darkCell, button, modifiers, _aim))
                AimedAtWorld(); // DV2040: a gun fires along the crosshair into the dark too
            return;
        }
        SendClick(button == ClickButton.Left ? _target : ClickTarget.Of(_hit), button, modifiers, carryShortcut: carryShortcut); // (an RCD's right click takes down the wall aimed at)
    }

    private bool OrbitZoomable(bool shift) => _rig.Mode == CameraMode.Orbit && !shift
        && Input.MouseMode == Input.MouseModeEnum.Captured && _radialModel.Phase == RadialPhase.Closed;

    // A Mac trackpad sends no wheel buttons: two-finger scroll is a pan gesture, a pinch a magnify gesture
    private void OnTrackpadZoom(InputEvent gesture)
    {
        if (gesture is InputEventPanGesture pan && OrbitZoomable(pan.ShiftPressed))
            _rig.Zoom(pan.Delta.Y);
        else if (gesture is InputEventMagnifyGesture { Factor: > 0f } pinch && OrbitZoomable(pinch.ShiftPressed))
            _rig.Zoom(-Mathf.Log(pinch.Factor) / Mathf.Log(1.12f)); // pinch apart (factor > 1) moves the camera in
    }

    private static string MouseBinding(MouseButton button) => button switch
    {
        MouseButton.Left => "MouseLeft",
        MouseButton.Right => "MouseRight",
        MouseButton.Middle => "MouseMiddle",
        _ => null,
    };

    private PlayAction? PointerAction(MouseButton button)
        => MouseBinding(button) is string name ? _options.Bindings.LiveActionOf(name) : null;

    private void OnMouseButton(InputEventMouseButton button)
    {
        bool automated = App.Instance.Args.Automated;
        bool wheel = button.Pressed && button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown;
        if (_radialModel.ActionList)
        {
            if (!button.Pressed)
                return; // the list took the pointer and ended any previous hold on entry
            if (!ActionListCurrent())
                CloseInventoryMenu();
            else if (wheel)
                _radial.ScrollList(button.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
            else
                PickSticky(PointerAction(button.ButtonIndex), button.Position);
            return; // no modified world click or control under the list can take this press
        }
        if (_slotKeys.Holding && button.Pressed && (wheel || button.ButtonIndex == MouseButton.Right))
        {
            // ui-overhaul.md section 10: while a slot key is held the wheel moves the strip's highlight and the right button cancels it
            if (wheel)
                _slotKeys.Scroll(button.ButtonIndex == MouseButton.WheelDown ? 1 : -1, SlotKeys.StorageOf(_session.Storages.Storages, _slotKeys.HeldCell));
            else
                _slotKeys.Cancel();
            return;
        }
        if (OnThingsHereMouse(button))
            return; // ui-overhaul.md 18: the "Things here" grid's own
        if (wheel && OrbitZoomable(button.ShiftPressed))
        {
            _rig.Zoom(button.ButtonIndex == MouseButton.WheelUp ? -1 : 1); // third-person play: the wheel zooms the view in and out
            return;
        }
        if (_selfDrag.Holding && SelfDragOverlay)
            _selfDrag.Cancel(); // DV695: an overlay that takes this button ends the drag of oneself before it does, nothing sent
        if (OnEmoteWheelMouse(button))
            return; // M9 slice B: the emote wheel's own
        if (wheel && _mouse.CursorMode && _hudLayer.ScrollColumn(button.Position.X, button.Position.Y, button.ButtonIndex == MouseButton.WheelUp ? -1 : 1))
            return; // slice 4B-2: the wheel over the Tab inventory's right column scrolls its panels
        if (wheel)
        {
            // version 70: BYOND's MouseWheel over the aimed thing (tg's RPD: the wheel picks the pipe layer, D320: Shift with it turns the next build)
            if (_session.Aiming && (Input.MouseMode == Input.MouseModeEnum.Captured || _mouse.CursorMode || automated) && _radialModel.Phase == RadialPhase.Closed && !PointerPanelsOpen)
                _session.MouseWheel(_target, button.ButtonIndex == MouseButton.WheelUp, HeldModifiers() | (button.ShiftPressed ? ClickModifiers.Shift : ClickModifiers.None));
            return;
        }
        if (!button.Pressed)
        {
            if (button.ButtonIndex == _secondaryButton && _radialModel.Phase != RadialPhase.Closed)
                OnRightReleased(App.NowSeconds);
            if (button.ButtonIndex == MouseButton.Left && _drag.Pressed)
                OnLeftReleased(button.Position);
            else if (button.ButtonIndex == MouseButton.Left && _selfDrag.Holding)
                OnSelfDragReleased();
            // A late left release after dismissal cannot end a newer middle-button hold.
            if (button.ButtonIndex == MouseButton.Left && _session.MouseHeld == ClickButton.Left
                || button.ButtonIndex == MouseButton.Middle && _session.MouseHeld == ClickButton.Middle)
                _session.MouseUp(_target, HeldModifiers(), _aim); // version 34: BYOND's MouseUp (stops tg's full auto)
            return;
        }
        if (DevMenuHasMouse && TryDevToolClick(button))
        {
            GetViewport().SetInputAsHandled(); // the dev menu's map tool took it (GameScene.DevTools.cs)
            return;
        }
        if (Input.MouseMode != Input.MouseModeEnum.Captured && !automated && !_mouse.CursorMode && !_things.IsOpen)
            return; // D282: a panel has the pointer (SyncMouse captures it again when the panel closes); ui-overhaul.md 18: not the grid's item wheel
        if (_selfDrag.Holding && button.ButtonIndex == MouseButton.Right)
        {
            _selfDrag.Cancel(); // DV695: the right button drops the drag of oneself, and is nothing more
            return;
        }
        string name = MouseBinding(button.ButtonIndex);
        PlayAction? action = name == null ? null : _options.Bindings.LiveActionOf(name);
        ClickModifiers modifiers = HeldModifiers();
        // ui-overhaul.md section 3 (SS14's ExamineEntity and TryPullObject): a button bound to Examine (Shift+left click) or Pull (Ctrl+left click)
        // is tg's left click with Shift or Ctrl, and with a modifier held on top of the binding (KeyBindings.ModifiedClick: Pull bound to Shift+left
        // click is tg's Ctrl-click), so it takes the left click's ways (cursor mode, the radial)
        (PlayAction? modified, bool ownShift, bool ownCtrl) = name == null || modifiers != ClickModifiers.None ? (null, false, false) : _options.Bindings.MatchPress(name, button.ShiftPressed, button.CtrlPressed);
        if (modified == PlayAction.Point && ownShift)
            action = PlayAction.Point; // DV722: Point bound to the middle button with Shift is the Point key, run at the switch below after the radial checks
        if (KeyBindings.TakesModifiedMouse(modified))
        {
            modifiers = KeyBindings.ModifiedClick(modified.Value, button.ShiftPressed && !ownShift, button.CtrlPressed && !ownCtrl);
            action = PlayAction.PrimaryClick;
        }
        // M8z (D245): Shift alone counts with the middle button, tg's shift-middle-click (pointing); Shift does not run with it
        if (action == PlayAction.MiddleClick && Input.IsPhysicalKeyPressed(Key.Shift))
            modifiers |= ClickModifiers.Shift;
        if (_radialModel.ServerMenu != 0 && _radialModel.Phase == RadialPhase.Open)
        {
            // Version 15: tg's radial stays open until answered: a left click picks the slice aimed at (the centre: the close button),
            // the right button closes it as the centre does.
            if (action == PlayAction.PrimaryClick)
                PickServerRadial();
            else if (action == PlayAction.SecondaryClick)
                CloseServerRadial();
            return;
        }
        if (_radialSticky && _radialModel.Phase == RadialPhase.Open)
        {
            PickSticky(action, button.Position);
            return;
        }
        // slice 4E (SS14's MovePulledObject): the right button bound with a modifier moves the pulled thing with the cursor captured; in cursor mode
        // the press stays the right click (the inventory's item menu)
        if (modified == PlayAction.MovePulled && !_mouse.CursorMode)
        {
            MovePulledAtCrosshair();
            return;
        }
        bool carryShortcut = PlaySession.IsCarryMousePress(button.ButtonIndex == MouseButton.Left, modifiers,
            button.CtrlPressed || button.ShiftPressed || button.MetaPressed);
        switch (action)
        {
            case PlayAction.PrimaryClick when _mouse.CursorMode && button.ButtonIndex == MouseButton.Left:
                // Version 17: in cursor mode the left press may start a drag (of a HUD entry, an item in a slot or a world thing under the
                // pointer); its release is the click (on the HUD entry, as before) or the drop.
                ClickTarget source = PointerHud();
                if (!source.IsSet)
                    source = ClickTarget.Of(PointerWorldPick(_rig.Camera, out _));
                bool wallMount = source.Kind == TargetKind.Entity && _feed.Replica?.TryGet(source.Id, out ReplicaEntity pressed) == true && pressed.TypePath != null && Shared.World.PropKinds.IsWallMountType(pressed.TypePath);
                // slice 4B-2: a press on an item of the Tab inventory (its drag follows InventoryRules.Drop), and whether it is the quick transfer's
                InvPlace pressedPlace = source.Kind == TargetKind.Screen ? _hudLayer.PlaceOf(source) : default;
                // HeldModifiers omits Ctrl when Alt is down. Only Alt alone invokes a stored item's action.
                if (pressedPlace.Kind == InvKind.Cell && modifiers == ClickModifiers.Alt && button.CtrlPressed)
                    modifiers |= ClickModifiers.Ctrl;
                _dragFrom = pressedPlace.Kind is InvKind.Hand or InvKind.Slot or InvKind.Cell or InvKind.Nearby or InvKind.Strip && pressedPlace.Item != 0 ? pressedPlace : default;
                _pressQuick = InventoryRules.IsQuickTransfer(_options.Bindings, KeyBindings.NameOf(name, button.ShiftPressed, button.CtrlPressed), button.AltPressed);
                _dragCarryShortcut = carryShortcut;
                if (!_drag.Press(source, ClickButton.Left, modifiers, button.Position.X, button.Position.Y, App.NowSeconds, !wallMount))
                    ClickAtCrosshair(ClickButton.Left, modifiers, carryShortcut); // nothing under the pointer: as before
                break;
            case PlayAction.PrimaryClick when button.ButtonIndex == MouseButton.Left && _selfDrag.Press(_target, _feed.OwnEntity, _mouse.CursorMode, modifiers, App.NowSeconds):
                // DV695: a plain press on the own body sends nothing (no MouseDown either, so no full auto or held use): the release decides
                break;
            case PlayAction.PrimaryClick:
                // version 34: BYOND's MouseDown before the press's click (tg's full auto takes the press and drops the click)
                if (button.ButtonIndex == MouseButton.Left && _aim.HasValue && CanAimAt(_target))
                    _session.MouseDown(_target, ClickButton.Left, modifiers, _aim, App.NowSeconds, ShootsAt(_target));
                ClickAtCrosshair(ClickButton.Left, modifiers, carryShortcut);
                break;
            case PlayAction.SecondaryClick:
                if (_mouse.CursorMode && OpenStripMenu(button.Position))
                    break; // slice 4D-1: the strip panel's own right click
                if (_mouse.CursorMode && OpenInventoryMenu(button.Position, modifiers))
                    break; // DV694: on an inventory item the wheel of what can be done with it, not tg's right click (which took it to the hand)
                if (_mouse.CursorMode)
                    ClickAtCrosshair(ClickButton.Right, modifiers);
                else
                    BeginSecondary(button.ButtonIndex, modifiers);
                break;
            case PlayAction.MiddleClick:
                // BYOND's MouseDown of the middle press too: a selected MOD module's dig (the drill's) runs while the button is held, as a pick's (DV348, DV354)
                if (button.ButtonIndex == MouseButton.Middle && _aim.HasValue && (modifiers & ClickModifiers.Shift) == 0 && !_mouse.CursorMode && CanAimAt(_target))
                    _session.MouseDown(_target, ClickButton.Middle, modifiers, _aim, App.NowSeconds);
                ClickAtCrosshair(ClickButton.Middle, modifiers);
                break;
            case PlayAction.Point:
                OnInteractionKey(action); // DV722: Point bound to a mouse button is the Point key
                break;
        }
    }

    // ---- drag and drop (protocol version 17; docs/ai/specs/interaction.md section 8) ----

    // Whether the pointer is over a tgui window or the chat window (the control under it is one of theirs), or a window of the dev menu.
    private bool PointerOnWindow() => GetViewport().GuiGetHoveredControl() is Control over
        && (_tguiHost?.IsAncestorOf(over) == true || _chatWindow?.IsAncestorOf(over) == true)
        || DevMenuHasMouse && _imgui.IsOverWindow(GetViewport().GetMousePosition());

    // DV2044: whether a gun in the hand is surely fired at what is under the crosshair. A thing in reach may take the gun, open or answer, unless in combat mode; at the next one's
    // mouth the shot is a slow one. The server measures the reach from a place that may be a little off.
    private bool ShootsAt(in ClickTarget target)
    {
        if (_mouse.CursorMode)
            return false; // (the server fires no gun then)
        if (target.Kind != TargetKind.Entity)
            return target.Kind is TargetKind.Turf or TargetKind.Ceiling || !target.IsSet && _darkCell.IsSet;
        if (_aimed is (_, double metres) && metres > _feed.Replica.Own.HandReach + 0.3)
            return true;
        bool mob = _feed.Replica.TryGet(target.Id, out ReplicaEntity e) && Shared.World.PropKinds.Is(e.TypePath, "/mob");
        return target.Id != _feed.OwnEntity && (mob ? _entities.AimZoneAt(target.Id, target.IconX, target.IconY, target.Picture) != AimZone.Mouth : _hudLayer.CombatOn);
    }

    // DV2044: an own round is fired now: its flash, its light and its sound (its kick is the session's)
    private void OnOwnShot(GunReadyMessage gun, long tick)
    {
        static Color Colour(uint rgba) => new((rgba >> 24) / 255f, ((rgba >> 16) & 255) / 255f, ((rgba >> 8) & 255) / 255f);
        if (gun.Flash)
            _entities.OwnFlash(Colour(gun.FlashRgba != 0 ? gun.FlashRgba : BulletRgba));
        if (gun.Sound != null)
            _sound?.PlayShot(gun);
        _light?.FlashMuzzle(gun.Muzzle);
        if (App.Instance.Args.Automated)
            GD.Print(FormattableString.Invariant($"[anomaly] own shot shown at {App.NowSeconds:0.000} s, for tick {tick}, {(tick - _feed.Tick) * 50} ms ahead"));
    }

    // DV2044: whether what the server tells now is of an own round that was shown already
    private bool ShotShown(ShotSign sign, string sound = null)
    {
        bool shown = _session.Shots.Shown(sign, sound);
        if (App.Instance.Args.Automated && (shown || sign == ShotSign.Flash))
            GD.Print(FormattableString.Invariant($"[anomaly] own shot's {sign} told at {App.NowSeconds:0.000} s, in tick {_feed.Tick}, {(shown ? "shown already" : "not shown yet")}"));
        return shown;
    }

    // the mean colour of the picture of tg's bullet, which most rounds without a colour of their own have
    private const uint BulletRgba = 0x88725AFF;

    // The HUD entry (or the item shown in a slot) under the pointer.
    private ClickTarget PointerHud()
    {
        Vector2 pointer = GetViewport().GetMousePosition();
        return ClickTarget.Of(_hudPicker.PickScreen(pointer.X, pointer.Y));
    }

    // The world thing or cell under the pointer: the pick along the camera's ray through the pointer (the crosshair's pick is the ray
    // through the screen's centre).
    private PickHit PointerWorldPick(Camera3D camera, out PickShape shape)
    {
        shape = null;
        if (camera == null || !_session.Aiming)
            return default;
        if (_rig.Mode == CameraMode.Orbit)
        {
            // third-person play: the pointer's ray from the camera, nothing out of the own mob's sight
            (_, _, int oz) = ViewerPosition();
            _pickWorld.PickExclude = 0;
            PickRay far = ThirdPersonRay(camera, oz, true, out double lead);
            PickHit found = _picker.PickOrCell(far, 0, lead);
            if (_fovOn && found.IsHit && !_fov.CellVisible(found.X, found.Y, _fov.Z))
                return default;
            found = _picker.SpillTarget(found, far, 0, _feed.Replica, ClickButton.Left, PreviewModifiers(), _throwModeOn);
            shape = found.IsHit ? _picker.LastShape : null;
            return found;
        }
        (_, _, int z) = ViewerPosition(); // DV917: the overmind's eye is not predicted, its level is the drawn one
        _pickWorld.PickExclude = OwnPickExclude;
        PickRay ray = MakeRay(camera, z, pointer: true);
        PickHit hit = _picker.PickOrCell(ray, OwnPickExclude);
        hit = _picker.SpillTarget(hit, ray, OwnPickExclude, _feed.Replica, ClickButton.Left, PreviewModifiers(), _throwModeOn);
        shape = _picker.LastShape;
        return hit;
    }

    // A cursor-mode release clicks its pressed HUD/world target, or drops onto the current target after a drag.
    private void OnLeftReleased(Vector2 at)
    {
        _drag.Move(at.X, at.Y);
        ClickTarget over = DragModel.ChooseOver(PointerHud(), ClickTarget.Of(PointerWorldPick(_rig.Camera, out _)));
        bool dragged = _drag.Dragging;
        if (dragged)
            over = DragModel.SelfOnDoll(over, _hudLayer.IsDoll, _feed.OwnEntity);
        (InvPlace from, bool quick, bool carryShortcut) = (_dragFrom, _pressQuick, _dragCarryShortcut);
        (_dragFrom, _pressQuick, _dragCarryShortcut) = (default, false, false);
        _hudLayer.DragOver = default;
        DragOutcome outcome = _drag.Release(over, App.NowSeconds, out DragRelease release);
        _dragIcon.Visible = false;
        if (!CanAimAt(release.Source) || !CanAimAt(release.Over))
            return;
        // tg: code/_onclick/drag_drop.dm:99-101 (is_drag_clickable): an inventory item's drag let go on its own place is its click
        if (dragged && DragModel.ClicksOnItsOwnPlace(from, _hudLayer.PlaceOf(over)))
            (dragged, outcome, release) = (false, DragOutcome.Click, DragModel.AsClick(release));
        // slice 4B-2: a drag of an item of the Tab inventory, released over anything (nothing at all is the floor): one move, tg's drop, a use on oneself or nothing
        if (dragged && from.Item != 0)
        {
            SendInventory(InventoryRules.Drop(from, _hudLayer.PlaceOf(over), _hudLayer.ActiveHand, _hudLayer.StripShown), release);
            return;
        }
        // slice 4B-2: a click on a storage panel, and the quick transfer on an item of the inventory; anything else stays what it was
        if (outcome == DragOutcome.Click && release.Source.Kind == TargetKind.Screen)
        {
            InvPlace place = _hudLayer.PlaceOf(release.Source);
            InvSend? send = quick ? InventoryRules.QuickTransfer(place, _hudLayer.ActiveHand, _hudLayer.BackStorage, _hudLayer.OtherStorage)
                : InventoryRules.Click(place, release.Modifiers, _hudLayer.ActiveHand, _hudLayer.HeldItem, _hudLayer.StripShown);
            if (send is InvSend inventory)
            {
                SendInventory(inventory, release);
                return;
            }
        }
        switch (outcome)
        {
            case DragOutcome.Click:
                if (DragModel.ClickIsSent(release))
                    SendClick(DragModel.SelfCtrlClickOnDoll(release.Source, release.Modifiers, _hudLayer.IsDoll, _feed.OwnEntity,
                        release.Source.Kind == TargetKind.Screen ? _hudLayer.DollZoneAt(release.Source.Id, release.Source.IconX, release.Source.IconY) : AimZone.None), release.Button, release.Modifiers, carryShortcut: carryShortcut);
                break;
            case DragOutcome.Drop:
                SendDrop(DragModel.SelfFromDoll(release, _hudLayer.IsDoll, _feed.OwnEntity)); // DV417
                break;
        }
    }

    // DV695: the first-person drag of oneself let go: on the own body the click with the press's zone, on a thing the drop of the own mob onto it
    // (unless the server's answer to the hover says it is out of reach, DV691), on anything else nothing.
    private void OnSelfDragReleased()
    {
        bool outOfReach = HintsFor(_target)?.Name is { Length: 0 };
        switch (_selfDrag.Release(_target, _feed.OwnEntity, outOfReach, App.NowSeconds, out DragRelease release))
        {
            case SelfDragOutcome.Click:
                SendClick(release.Source, release.Button, release.Modifiers);
                break;
            case SelfDragOutcome.Drop:
                SendDrop(release);
                break;
            default:
                if (App.Instance.Args.Automated)
                    GD.Print($"[anomaly] drop: yourself onto {Describe(_target)}{(outOfReach ? " out of reach" : string.Empty)}: nothing sent");
                break;
        }
    }

    // Slice 4B-2: what the Tab inventory's rules chose for a drag, a click or the quick transfer (InventoryRules): the server decides every move.
    private void SendInventory(in InvSend send, in DragRelease release)
    {
        switch (send.Kind)
        {
            case InvSendKind.Move:
                bool sent = _session.InventoryMove(send.Item, send.To, send.Storage, send.Index);
                if (App.Instance.Args.Automated)
                    GD.Print($"[anomaly] move: item #{send.Item} to {send.To}{(send.Storage != 0 ? " #" + send.Storage : string.Empty)}{(send.Index != 0 ? " index " + send.Index : string.Empty)}{(sent ? string.Empty : " (not sent)")}");
                break;
            case InvSendKind.TgDrop:
                SendDrop(release);
                break;
            case InvSendKind.SelfUse:
                SendClick(release.Over, ClickButton.Left, ClickModifiers.None);
                break;
            case InvSendKind.Examine:
                // tg's Shift+click on a stored item: the server takes it for an item its own carried storages show (DV696)
                SendClick(new ClickTarget(TargetKind.Screen, send.Item, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.Shift);
                break;
            case InvSendKind.StoredClick:
                // DV696: the server checks that the storage still shows this item to the player.
                SendClick(InventoryRules.MenuTarget(send.Item), ClickButton.Left, send.Modifiers);
                break;
            case InvSendKind.WorldClick:
                // slice 4C-2: an item of the Nearby strip: tg's click on it where it lies, as the world's click on it (tg decides reach)
                SendClick(new ClickTarget(TargetKind.Entity, send.Item, 0, 0, 0, 16, 16), ClickButton.Left, send.Modifiers);
                break;
            case InvSendKind.StripUse:
            case InvSendKind.StripClose:
                // slice 4D-1: tg's own act on the strip window shown (its slot button's `use`), or the close its own X sends
                Anomaly.Client.Shared.Tgui.TguiWindow strip = _hudLayer.StripShown is StripModel shown ? _tguiWindows.Get(shown.Window) : null;
                string key = send.Index >= 0 && send.Index < StripView.Keys.Length ? StripView.Keys[send.Index] : null;
                if (strip?.Context == null || strip.Interface != StripView.Interface || send.Kind == InvSendKind.StripUse && key == null)
                    break;
                if (send.Kind == InvSendKind.StripClose)
                    _tguiWindows.Close(strip);
                else
                    strip.Context.Act("use", ("key", key));
                if (App.Instance.Args.Automated)
                    GD.Print(send.Kind == InvSendKind.StripClose ? $"[anomaly] strip: window {strip.Index} closed" : $"[anomaly] strip: use {key} (window {strip.Index})");
                break;
            case InvSendKind.StripExamine:
                // slice 4D-1: the world's Shift+click on the strip target, where the client can tell which mob it is
                if (_hudLayer.StripTarget != 0)
                    SendClick(new ClickTarget(TargetKind.Entity, _hudLayer.StripTarget, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.Shift);
                else if (App.Instance.Args.Automated)
                    GD.Print("[anomaly] strip: the target is not known, no examine sent");
                break;
            case InvSendKind.Refused:
                // nothing was sent: the client's own balloon says why, as tg's balloon alerts say a refusal's reason
                _session.Storages.RefuseLocally(send.Item, App.NowSeconds);
                _balloon.Add(InventoryRules.NoBackpack, App.NowSeconds);
                if (App.Instance.Args.Automated)
                    GD.Print($"[anomaly] move: item #{send.Item} has no backpack to go into: refused");
                break;
            default:
                if (App.Instance.Args.Automated)
                    GD.Print($"[anomaly] move: {Describe(release.Source)} onto {Describe(release.Over)}: nothing sent");
                break;
        }
    }

    // Slice 4D-1: a right click on the strip panel (true: it was on the panel, nothing else is done with it): on a slot with tg's alternate actions a
    // small menu of them at the pointer with tg's labels (InventoryRules.StripAlternates); anywhere else on the panel nothing.
    private bool OpenStripMenu(Vector2 at)
    {
        InvPlace place = _hudLayer.PlaceOf(PointerHud());
        if (place.Kind is not (InvKind.Strip or InvKind.StripSprite or InvKind.StripClose))
            return false;
        List<(string Action, string Label)> offered = InventoryRules.StripAlternates(place, _hudLayer.StripShown).ToList();
        if (offered.Count == 0 || _hudLayer.StripShown is not StripModel strip)
            return true;
        _stripMenuFor = (strip.Window, StripView.Keys[place.Index], offered);
        _stripMenu.Clear();
        for (int i = 0; i < offered.Count; i++)
            _stripMenu.AddItem(offered[i].Label, i);
        _stripMenu.Popup(new Rect2I((int)at.X, (int)at.Y, 0, 0));
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] strip: the menu of {StripView.Keys[place.Index]}: {string.Join(", ", offered.Select(o => o.Label))}");
        return true;
    }

    // DV694: a right click (a tap, no modifier) on an item of the inventory (a hand box, a bar cell, a worn slot's cell, a storage panel's cell) opens
    // the wheel of what can be done with it where it is, centred at the pointer and kept on the screen (InventoryRules.MenuItem, MenuEntries); false
    // anywhere else, where the right click stays what it was. The item is hovered at once so the server's hints for it fill the wheel (OnHints).
    // ui-overhaul.md 18: a right click on an item of the Nearby panel opens its world wheel (InventoryRules.WorldMenuItem), as on the grid's cells.
    private bool OpenInventoryMenu(Vector2 at, ClickModifiers modifiers)
    {
        ClickTarget pick = PointerHud();
        InvPlace place = _hudLayer.PlaceOf(pick);
        long item = InventoryRules.MenuItem(place, modifiers);
        bool world = item == 0 && (item = InventoryRules.WorldMenuItem(place, modifiers)) != 0;
        if (item == 0)
            return false;
        (int hand, long held) = SlotKeys.ActiveHand(_feed.Replica);
        _listSource = new ItemMenuSource(pick, place, hand, held);
        OpenItemWheel(item, world, place.Kind == InvKind.Hand && place.Index == hand, at, _hudLayer.ItemOf(place).Name);
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] inventory wheel: opened on item #{item} ({place.Kind}) at {_radial.Centre.Value.X:0},{_radial.Centre.Value.Y:0}: {string.Join(", ", _radialModel.Entries.Select(e => "\"" + e.Label + "\""))}");
        return true;
    }

    // DV694: the sticky wheel of an item centred near `at`, aimed by the pointer and picked by a left click: the inventory's entries for an item the
    // player has (InventoryRules.MenuEntries, on its screen target), or with `world` the world wheel's for an item lying in the world
    // (RadialModel.Build, on the item itself; ui-overhaul.md 18). The item is hovered at once so the server's hints for it fill the wheel (OnHints).
    private void OpenItemWheel(long item, bool world, bool activeHand, Vector2 at, string title)
    {
        _radialTarget = world ? new ClickTarget(TargetKind.Entity, item, 0, 0, 0, 16, 16) : InventoryRules.MenuTarget(item);
        if (!CanAimAt(_radialTarget))
            return;
        if (world && _options.InventoryList)
            _worldSource = WorldMenuSource.Capture(_feed.Replica, _radialTarget);
        _inventoryMenuAnchor = at;
        _inventoryMenuPrefixes = !world && InventoryRules.CanChooseDepartments(item, _feed.Replica?.Screen, _feed.Replica?.RadioPrefixes)
            ? _feed.Replica.RadioPrefixes : null;
        (_inventoryMenuHand, _inventoryMenuWorld) = (activeHand && !world, world);
        OpenPointerMenu(at, title);
    }

    // Validate again on the press. A swap or replica change may precede the next HUD update.
    private bool ActionListCurrent()
    {
        ReplicaWorld replica = _feed?.Replica;
        if (replica == null || InLobby || _interfaceHiddenNow || PanelsOpen || DevMenuHasMouse || TextFieldTyping || _emoteWheel.IsOpen)
            return false;
        if (_inventoryMenuWorld && (!CanAimAt(_radialTarget) || !_worldSource.Current(replica, _heldList ? _target : _radialTarget)))
            return false;
        if (_heldList)
            return _session.Aiming && !_mouse.CursorMode && !_things.IsOpen;
        if (_things.IsOpen)
            return _things.Tile == _worldSource.Tile && _things.Items.Contains(_worldSource.Subject);
        (int hand, long held) = SlotKeys.ActiveHand(replica);
        return _mouse.CursorMode && _listSource.Current(_hudLayer.PlaceOf(_listSource.Pick), hand, held)
            && (_inventoryMenuPrefixes == null || InventoryRules.DepartmentsCurrent(_radialTarget.Id, replica.Screen, _inventoryMenuPrefixes, replica.RadioPrefixes));
    }

    private void OpenPointerMenu(Vector2 at, string title)
    {
        _inventoryMenu = true;
        _radialSticky = true;
        ContextHintsMessage hints = HintsFor(_radialTarget);
        _radialModel.OpenSticky(ItemWheelEntries(hints), asList: _options.InventoryList);
        if (_radialModel.TakeListPointer(_drag, _selfDrag, () => _session.MouseUp(_target, HeldModifiers(), _aim)))
        {
            (_dragFrom, _pressQuick) = (default, false);
            _hudLayer.DragOver = default;
            _dragIcon.Visible = false;
            _slotKeys.Cancel();
            _chatWindow?.SetActionListOpen(true);
            _radial.Reparent(_actionListLayer, keepGlobalTransform: false);
        }
        _radial.Centre = at; // drawn moved in from the screen's edges as far as its labels need (Radial.Centre)
        _radial.MoveToFront(); // over the docked chat column, which the wheel may reach into
        _radial.Title = title ?? KeyChips.ServerName(hints) ?? string.Empty;
        _session.Rehover(); // fresh hints for what is possible now
        _session.Hover(_radialTarget, App.NowSeconds);
        _radial.Refresh();
    }

    private List<RadialEntry> ItemWheelEntries(ContextHintsMessage hints)
        => _heldList ? RadialModel.Build(hints, PileAt(_radialTarget).Count, _radialTarget.Kind == TargetKind.Entity)
            : _inventoryMenuWorld ? RadialModel.Build(hints, 0, true)
            : InventoryRules.MenuEntries(hints, _inventoryMenuHand, _feed.Replica?.Actions, _feed.Replica?.Screen, _radialTarget.Id, _inventoryMenuPrefixes);

    // DV694: the inventory wheel is over (picked, cancelled, replaced by a server menu, cursor mode off): the client's wheel is drawn at the crosshair again
    private void EndInventoryMenu()
    {
        (_inventoryMenu, _inventoryMenuWorld) = (false, false);
        if (_radial.GetParent() == _actionListLayer)
        {
            _chatWindow?.SetActionListOpen(false);
            _radial.Reparent(_wheelLayer, keepGlobalTransform: false);
        }
        if (_heldList)
        {
            _heldList = false;
            SyncMouse();
        }
        _worldSource = default;
        _radial.Centre = null;
        _radial.Refresh();
    }

    // DV694: Esc closes the open inventory wheel first, as the top thing over the view (true: it was open)
    private bool CloseInventoryMenu()
    {
        if (!_inventoryMenu || _radialModel.Phase != RadialPhase.Open)
            return false;
        _radialModel.Reset();
        _radialSticky = false;
        EndInventoryMenu();
        return true;
    }

    // Slice 4D-1: a pick in that menu: tg's `alt` act on the strip window it was opened for, while that window is still the strip window
    private void OnStripMenuPicked(long id)
    {
        (int window, string key, List<(string Action, string Label)> offered) = _stripMenuFor;
        Anomaly.Client.Shared.Tgui.TguiWindow strip = _tguiWindows?.Get(window);
        if (offered == null || id < 0 || id >= offered.Count || strip?.Context == null || strip.Interface != StripView.Interface)
            return;
        strip.Context.Act("alt", ("key", key), ("alternate_action", offered[(int)id].Action));
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] strip: alt {key} {offered[(int)id].Action} (window {window})");
    }

    // Slice 4D-1: the strip window the Tab inventory shows (the last opened), and its target as far as the client can tell (the window names no
    // entity: the mob last dragged onto oneself, else the one mob of that name next to the player)
    private void UpdateStripView()
    {
        StripModel model = StripView.ModelOf(StripView.Current(_tguiWindows?.Open));
        _hudLayer.Strip = model;
        _hudLayer.StripTarget = model != null && _hudLayer.HumanHud && InventoryShown ? StripView.TargetOf(model.Name, _strippedDrag, StripMobs()) : 0;
        if (App.Instance.Args.Automated)
        {
            // for scripted runs: where the strip panel and each slot's middle are, whenever they move
            StripLayout placed = _hudLayer.StripPlaced;
            string where = !placed.Shown ? "none" : $"panel {placed.Panel}, target #{_hudLayer.StripTarget}, X at {Middle(placed.Close)}, sprite at {Middle(placed.Sprite)}, "
                + string.Join(", ", StripView.Keys.Select((k, i) => placed.Cells[i].Width > 0f ? k + " at " + Middle(placed.Cells[i]) : null).Where(s => s != null));
            if (where != _stripLogged)
                GD.Print("[anomaly] strip view: " + (_stripLogged = where));
            static string Middle(HudRect r) => $"{r.Left + r.Width / 2f:0}x{r.Top + r.Height / 2f:0}";
        }
    }

    private string _stripLogged = "none";

    private IEnumerable<(long Id, string Name, int Distance)> StripMobs()
    {
        ReplicaWorld replica = _feed.Replica;
        if (replica == null || !replica.TryGet(_feed.OwnEntity, out ReplicaEntity me))
            yield break;
        foreach (ReplicaEntity e in replica.Entities)
        {
            if (e.Id != me.Id && e.State.Z == me.State.Z && e.IsMob())
                yield return (e.Id, e.State.Name, Math.Max(Math.Abs(e.State.X - me.State.X), Math.Abs(e.State.Y - me.State.Y)));
        }
    }

    // Slice 4D-1: the client sent tg's way of opening a strip window (the mob `dragged` dropped onto oneself): it is the strip target, and with a strip
    // window already open and Tab off the Tab inventory turns on at once (tg only brings its window forward; ours is withheld)
    private void StripDropSent(long dragged)
    {
        _strippedDrag = dragged;
        bool mob = _feed.Replica?.TryGet(dragged, out ReplicaEntity e) == true && e.IsMob();
        bool open = _tguiWindows?.Open.Any(w => w.Interface == StripView.Interface) == true;
        if (!StripView.ReopensStrip(dragged, _feed.OwnEntity, _feed.OwnEntity, mob, open, InventoryShown, _hudLayer.HumanHud))
            return;
        OpenInventoryFor();
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] strip: tg's strip opened again by its way (#{dragged} onto oneself), shown in the Tab inventory");
    }

    private void SendDrop(in DragRelease release)
    {
        bool sent = _session.Drop(release);
        if (sent && release.Source.Kind == TargetKind.Entity && release.Over.Kind == TargetKind.Entity && release.Over.Id == _feed.OwnEntity && release.Source.Id != _feed.OwnEntity)
            StripDropSent(release.Source.Id); // slice 4D-1: a body dragged onto oneself (the doll counts) opens its strip window
        if (sent && InventoryRules.ReopensOtherByDrag(release.Source.Kind == TargetKind.Entity ? release.Source.Id : 0, release.Over.Kind == TargetKind.Entity ? release.Over.Id : 0,
                _feed.OwnEntity, _hudLayer.OtherStorage, InventoryShown, _hudLayer.HumanHud))
            ReopenOther(); // slice 4C-2: the other container dragged onto oneself, tg's way of opening it
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] drop: {Describe(release.Source)} onto {Describe(release.Over)}{(sent ? string.Empty : " (not sent)")} after {release.DragTime} ds");
    }

    private static string Describe(in ClickTarget target) => target.Kind switch
    {
        TargetKind.Entity => "#" + target.Id,
        TargetKind.Screen => "screen #" + target.Id,
        TargetKind.Turf => $"turf {target.X},{target.Y},{target.Z}",
        _ => "nothing",
    };

    // The dragged thing's icon at the pointer while dragging (BYOND draws it there).
    private void UpdateDragIcon(double now)
    {
        if (_dragIcon == null)
            return;
        // DV695: the first-person drag of oneself draws the own body's icon at the crosshair, as cursor mode draws the dragged thing at the pointer
        bool self = _selfDrag.Holding && !_mouse.CursorMode;
        if (!self && (!_drag.Dragging || !_mouse.CursorMode))
        {
            _dragIcon.Visible = false;
            return;
        }
        TableRef icon = DragModel.IconOf(_feed.Replica, self ? _selfDrag.Pressed : _drag.Source);
        if (icon.IsNone && !self && LiveHud.IsOurs(_drag.Source))
            icon = _hudLayer.ItemOf(_hudLayer.PlaceOf(_drag.Source)).Picture; // slice 4B-2: a storage panel's item
        if (icon.IsNone || _dragTextures == null || !_dragTextures.TryCompose(_feed.Replica, icon, 2, now, out ComposedAppearance composed) || composed.Texture == null)
        {
            _dragIcon.Visible = false;
            return;
        }
        Vector2 view = GetViewport().GetVisibleRect().Size;
        float scale = _options.HudMetricsAt(view.X, view.Y).PixelScale; // the HUD's own pixel size, as a slot draws the item
        var size = new Vector2(composed.PixelWidth, composed.PixelHeight) * scale;
        Vector2 pointer = self ? HudLayer.ViewCentre(GetViewport()) : GetViewport().GetMousePosition(); // DV786
        _dragIcon.Texture = composed.Texture;
        _dragIcon.Size = size;
        _dragIcon.Position = pointer - size / 2f;
        _dragIcon.Visible = true;
    }

    private void PickSticky(PlayAction? action, Vector2 at)
    {
        if (_inventoryMenu)
            _radial.AimPointer(at, confirming: true);
        RadialOutcome sticky = _radialModel.PickSticky(action, out RadialEntry picked);
        _radialSticky = false;
        if (_inventoryMenu && App.Instance.Args.Automated)
            GD.Print(sticky == RadialOutcome.Choice ? $"[anomaly] inventory wheel: picked \"{picked.Label}\" on {Describe(_radialTarget)}" : "[anomaly] inventory wheel: closed, nothing picked");
        bool onGrid = _things.IsOpen;
        if (_inventoryMenu)
            EndInventoryMenu();
        if (sticky == RadialOutcome.Choice)
            ExecuteChoice(picked, _radialTarget);
        // A pick in a grid item's menu closes that grid. "Things here" from a world list opens a new one.
        if (onGrid && ThingsHereState.WheelEndCloses(sticky, picked))
            CloseThingsHere("picked on its item's wheel");
    }

    private void BeginSecondary(MouseButton button, ClickModifiers modifiers)
    {
        _rightTarget = ClickTarget.Of(_hit);
        _rightModifiers = modifiers;
        _secondaryButton = button;
        _worldSource = _options.InventoryList ? WorldMenuSource.Capture(_feed.Replica, _rightTarget) : default;
        _radialModel.Press(App.NowSeconds);
    }

    private void OnRightReleased(double now)
    {
        if (_radialSticky)
            return;
        // A slow frame can put the hold threshold between the last update and release.
        if (_options.InventoryList && _radialModel.Update(now))
        {
            OpenRadial();
            return;
        }
        RadialOutcome outcome = _radialModel.Release(now, out RadialEntry choice);
        _worldSource = default;
        switch (outcome)
        {
            case RadialOutcome.Tap:
                if (_rightTarget.IsSet)
                    SendClick(_rightTarget, ClickButton.Right, _rightModifiers);
                break;
            case RadialOutcome.Choice:
                ExecuteChoice(choice, _radialTarget);
                break;
        }
        _radial.Refresh();
    }

    // ---- the radial ----

    // Version 15 (DV40): tg's radial menus the server shows; the newest open one is drawn at the crosshair, sticky until answered.
    private void OnServerRadial(RadialMenuMessage changed)
    {
        RadialMenuMessage top = _feed.Replica.TopRadial;
        if (top != null)
        {
            if (_inventoryMenu)
                EndInventoryMenu();
            _radialSticky = true;
            _radialModel.OpenServer(top);
            _radial.Title = string.Empty;
        }
        else if (_radialModel.ServerMenu != 0)
        {
            _radialModel.Reset();
            _radialSticky = false;
        }
        _radial.Refresh();
    }

    // The aimed slice of the server's radial is the player's pick (tg's slice Click); the centre is its close button's.
    private void PickServerRadial()
    {
        long menu = _radialModel.ServerMenu;
        bool closeButton = _radialModel.ServerCloseButton;
        RadialOutcome outcome = _radialModel.Confirm(out RadialEntry picked);
        _radialSticky = false;
        if (outcome == RadialOutcome.Choice)
            _session.RadialPick(menu, picked.Element);
        else if (outcome == RadialOutcome.Cancel && closeButton)
            _session.RadialPick(menu, 0);
        else if (_feed.Replica.TopRadial is RadialMenuMessage still)
        {
            // no close button: tg's menu stays until it is answered
            _radialSticky = true;
            _radialModel.OpenServer(still);
        }
        _radial.Refresh();
    }

    // Esc or the right button: the centre button (tg's close), when the menu has one.
    private bool CloseServerRadial()
    {
        if (_radialModel.ServerMenu == 0 || !_radialModel.ServerCloseButton)
            return false;
        _session.RadialPick(_radialModel.ServerMenu, 0);
        _radialModel.Reset();
        _radialSticky = false;
        _radial.Refresh();
        return true;
    }

    // The number keys 1 to 9 pick the server radial's slices by position.
    private bool OnServerRadialKey(InputEventKey key)
    {
        if (_radialModel.ServerMenu == 0 || _radialModel.Phase != RadialPhase.Open)
            return false;
        int number = key.PhysicalKeycode switch
        {
            Key.Key1 or Key.Kp1 => 1, Key.Key2 or Key.Kp2 => 2, Key.Key3 or Key.Kp3 => 3, Key.Key4 or Key.Kp4 => 4, Key.Key5 or Key.Kp5 => 5,
            Key.Key6 or Key.Kp6 => 6, Key.Key7 or Key.Kp7 => 7, Key.Key8 or Key.Kp8 => 8, Key.Key9 or Key.Kp9 => 9,
            _ => 0,
        };
        if (number == 0 || !_radialModel.SelectNumber(number))
            return false;
        PickServerRadial();
        return true;
    }

    private void OpenRadial()
    {
        _radialTarget = _rightTarget;
        if (!CanAimAt(_radialTarget))
        {
            _radialModel.Reset();
            return;
        }
        if (_options.InventoryList)
        {
            // DV1096: free only the pointer. The world remains aimed at the original target,
            // without enabling cursor mode, opening inventory or aiming through the list.
            _heldList = _inventoryMenuWorld = true;
            _inventoryMenuPrefixes = null;
            if (!ActionListCurrent())
            {
                _heldList = _inventoryMenuWorld = false;
                _radialModel.Reset();
                return;
            }
            Vector2 at = HudLayer.ViewCentre(GetViewport());
            if (PlaySession.HoverCarriesZone(_radialTarget, _mouse.CursorMode))
                _radialTarget = _radialTarget with { Aim = _entities.AimZoneAt(_radialTarget.Id, _radialTarget.IconX, _radialTarget.IconY, _radialTarget.Picture) };
            OpenPointerMenu(at, _radialTarget.IsSet ? TargetName(_radialTarget) : Tx.nothing_here.Text);
            SyncMouse();
            if (Input.MouseMode == Input.MouseModeEnum.Visible)
                Input.WarpMouse(at);
            return;
        }
        ContextHintsMessage hints = HintsFor(_radialTarget);
        List<ReplicaEntity> pile = PileAt(_radialTarget);
        _radialModel.SetEntries(RadialModel.Build(hints, pile.Count, _radialTarget.Kind == TargetKind.Entity));
        _session.Rehover(); // version 36: fresh hints for what is possible now (OnHints)
        _radial.Title = _radialTarget.IsSet ? TargetName(_radialTarget) : Tx.nothing_here.Text;
    }

    // The things lying on the tile of the target: entities that are not mobs (a pile), at most ThingsGrid.MaxItems (GameScene.ThingsHere).
    private List<ReplicaEntity> PileAt(in ClickTarget target)
    {
        var pile = new List<ReplicaEntity>();
        if (TileOfTarget(target, out (int X, int Y, int Z) tile))
            ThingsHereState.PileOn(_feed.Replica, _feed.OwnEntity, tile, pile);
        return pile;
    }

    private void ExecuteChoice(in RadialEntry choice, in ClickTarget target)
    {
        if (!CanAimAt(target))
            return;
        if (choice.DragsOntoSelf)
        {
            // DV898: tg's drag of the held or looked-at thing onto oneself (a long drag: never tg's quick drag as a click); no strip window follows
            if (_feed.OwnEntity != 0)
                _session.Drop(new DragRelease(target, new ClickTarget(TargetKind.Entity, _feed.OwnEntity, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None, 255));
            return;
        }
        switch (choice.Kind)
        {
            case RadialKind.ChatDepartments:
                OpenChatDepartments(target.Id, _inventoryMenuPrefixes, _inventoryMenuAnchor);
                break;
            case RadialKind.Hint:
            case RadialKind.Examine:
                SendClick(target, choice.Button, choice.Modifiers);
                break;
            case RadialKind.ThrowAt:
                SendThrow(target); // D328: one action, whatever the throw mode is
                break;
            case RadialKind.SwapHand:
                _session.Keybinding(KeybindingCode.SwapHands);
                break;
            case RadialKind.Sleep:
                _session.Keybinding(KeybindingCode.VerbSleep); // version 37 (D240)
                break;
            case RadialKind.Succumb:
                _session.Keybinding(KeybindingCode.VerbSuccumb);
                break;
            case RadialKind.DropSelf:
                // version 36 (D230): Buckle, tg's drag of oneself onto the thing (a long drag: never tg's quick drag as a click)
                if (_feed.OwnEntity != 0)
                    _session.Drop(new DragRelease(new ClickTarget(TargetKind.Entity, _feed.OwnEntity, 0, 0, 0, 16, 16), target, ClickButton.Left, ClickModifiers.None, 255));
                break;
            case RadialKind.StopPulling:
                _session.Keybinding(KeybindingCode.StopPulling);
                break;
            case RadialKind.DropOntoSelf:
                // version 37 (D238): Strip, tg's drag of the mob onto oneself (the doll in first person) opens his strip window
                if (_feed.OwnEntity != 0 && _session.Drop(new DragRelease(target, new ClickTarget(TargetKind.Entity, _feed.OwnEntity, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None, 255))
                    && target.Kind == TargetKind.Entity && !choice.Carries)
                    StripDropSent(target.Id); // slice 4D-1: tg's way of opening the strip window (the Carry's drop lifts the body instead)
                break;
            case RadialKind.Extra:
                _session.ContextPick(target, choice.Label); // version 86 (DV503): the table's Flip; DV694: an item's action button
                break;
            case RadialKind.UseInHand:
                // DV694: the inventory wheel's "Use in hand" on the active hand's item: tg's activate-in-hand keybinding, as the Z key
                _actedOn = (_hudLayer.HeldItem, App.NowSeconds);
                _heldStorage.Clicked(_actedOn.Item);
                _session.Keybinding(KeybindingCode.ActivateInhand);
                break;
            case RadialKind.ThingsHere:
                OpenThingsHere(target); // ui-overhaul.md 18: the grid of the pile (GameScene.ThingsHere)
                break;
            case RadialKind.Item:
                SendClick(new ClickTarget(TargetKind.Entity, choice.ItemId, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None);
                break;
        }
    }

    private float _dizzy;

    // D285: what moves the held things besides their own motions: the head bob, the own mob's shake (tg's jitter animates its pixel offsets) and
    // tg's dizziness wobble of the view
    private ViewModel.Holder HeldHolder()
    {
        double shakeX = 0, shakeY = 0;
        ReplicaWorld replica = _feed.Replica;
        if (replica.TryGet(_feed.OwnEntity, out ReplicaEntity me) && me.Animation != null && replica.TryGetAppearance(me.State.Appearance, out AppearanceEntry root)
            && Anomaly.Client.Shared.Icons.AnimationPlayback.TryEvaluate(me.Animation, _session.RenderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond,
                Anomaly.Client.Shared.Icons.AnimatedBase.Of(root), out Anomaly.Client.Shared.Icons.AnimatedLook look, double.NaN))
            (shakeX, shakeY) = (look.PixelX, look.PixelY);
        CameraLayer camera = _session.Camera;
        _dizzy = Mathf.MoveToward(_dizzy, camera.Wobbling ? 1f : 0f, (float)GetProcessDeltaTime() * 2f);
        GunKick kick = camera.Kick; // a fresh kick only: a gun with none (a mech's) kicks lightly
        HeldKick held = kick.SinceKick < HeldPose.KickFresh ? new HeldKick(kick.LastDegrees, kick.Heavy, kick.RollSide) : default;
        float lowered = _entities.OwnBodyInView ? LookDown.HeldLowered(_rig.Pitch, _rig.FovDegrees, _rig.Camera.Near, _rig.EyeUp) : 0f; // T5a
        return new ViewModel.Holder(camera.BobAmount, camera.BobPhase, shakeX, shakeY, _dizzy, held, lowered, _visor?.Hands ?? 0f);
    }

    // ---- keys ----

    private void OnInteractionKey(PlayAction? action, StoragePlace? openOn = null)
    {
        // slice 4E: V and Shift+V are the inventory key with the backpack's or the belt's panel scrolled into view when it opens; ui-overhaul.md
        // section 10: a slot key's tap, with its storage's panel (openOn); DV809: either one the compact panel instead when that option has room
        StoragePlace? panel = openOn ?? action switch { PlayAction.OpenBackpack => StoragePlace.Back, PlayAction.OpenBelt => StoragePlace.Belt, _ => null };
        if (panel != null)
            _heldStorage.CancelRequest();
        if (panel is StoragePlace place && OpenContainer(_session?.Storages.At(place)?.Entity ?? 0, shortcut: true))
            return;
        if (panel != null)
            action = PlayAction.Inventory;
        if (action is PlayAction.Inventory && _hudLayer?.HumanHud != true)
            action = PlayAction.CursorMode; // another HUD has no inventory overlay: its inventory key is Tab's, as before
        if (action is PlayAction.CursorMode && _devMenuOpen && (_devMenuFocused || !_mouse.CursorMode) && !_cursorKeyLetGo)
        {
            ToggleDevMenuFocus(); // the owner (2026-11-10): the dev menu stays open, Tab gives the mouse to the game and back
            return;
        }
        // DV694: Tab only frees the cursor; the inventory key opens and closes the inventory overlay on the human HUD (elsewhere it is Tab's)
        if (action is PlayAction.CursorMode or PlayAction.Inventory)
        {
            if (InLobby) // the lobby has no view to give the mouse to: a stray Tab would only hide the pointer
                return;
            CloseThingsHere("the cursor-mode key"); // ui-overhaul.md 18: the key then does what it does
            // DEVIATION(DV721): held, the cursor-mode key frees a captured pointer on its press and captures it again on its release (OnKeyUp)
            if (action == PlayAction.CursorMode && _options.FreeCursorHold && _mouse.CursorMode != _cursorKeyLetGo)
                return;
            bool was = InventoryShown;
            (bool Cursor, bool Inventory) view = action == PlayAction.CursorMode ? TabInventory.TabPressed(_mouse.CursorMode, was)
                : TabInventory.InventoryPressed(_mouse.CursorMode, was, _hudLayer.HumanHud);
            SetView(view);
            if (was && !InventoryShown)
                _heldStorage.CancelRequest();
            if (panel != null && InventoryShown && !was)
                _hudLayer.ScrollToPlace = panel;
            if (App.Instance.Args.Automated)
                GD.Print($"[anomaly] {(action == PlayAction.CursorMode ? "cursor mode key" : "inventory key")}: cursor {(view.Cursor ? "free" : "captured")}, inventory {(InventoryShown ? "open" : "closed")}{(panel != null ? ", panel " + panel : "")}");
            // slice 4B-2: opening the inventory opens the carried storages as tg's opening does (the rustle), at most once a second
            if (_inventoryNotice.Opened(InventoryShown && !was, _hudLayer.HumanHud, App.NowSeconds))
            {
                _session.InventoryOpened();
                if (App.Instance.Args.Automated)
                    GD.Print("[anomaly] inventory: opened, the notice sent");
            }
            return;
        }
        if (_rig.Mode == CameraMode.Free)
            return; // Q and E fly the free camera; the avatar stands still
        switch (action)
        {
            case PlayAction.DropItem:
                _viewModel.LetGo(); // D285: a dropped thing is gone from the hand at once
                // D329: put down at the crosshair's point, or as far that way as the hand gets; tg's drop key without a crosshair (cursor mode)
                if (!_session.PutDown(ClickTarget.Of(_hit), _aim))
                    _session.Keybinding(KeybindingCode.DropItem);
                break;
            case PlayAction.ThrowMode:
                ThrowAtCrosshair();
                break;
            case PlayAction.SwapHand:
                _heldStorage.CancelRequest();
                _session.Keybinding(KeybindingCode.SwapHands);
                break;
            case PlayAction.SwapHeldItems:
                _heldStorage.CancelRequest();
                _session.RunVerb(PlayOptions.SwapHeldVerb); // DV1722
                break;
            case PlayAction.ActivateInHand:
                if (_options.UseInHandOnSelf)
                {
                    // DV723: one verb; the server decides on the item in the active hand when it runs (eat, drink, open, or tg's use in hand)
                    UseHeld(alternate: false);
                }
                else
                {
                    _actedOn = (_hudLayer.HeldItem, App.NowSeconds);
                    _heldStorage.Clicked(_actedOn.Item);
                    _session.Keybinding(KeybindingCode.ActivateInhand);
                }
                break;
            case PlayAction.QuickEquip:
                _session.Keybinding(KeybindingCode.QuickEquip);
                break;
            case PlayAction.QuickEquipBag or PlayAction.QuickEquipBelt or PlayAction.QuickEquipLeftPocket or PlayAction.QuickEquipRightPocket or PlayAction.QuickEquipSuitStorage:
                _session.Keybinding(KeyBindings.QuickEquipCodeOf(action.Value)); // slice 4E: tg's quick_equip_belt keybindings (smart_equip_targeted)
                break;
            case PlayAction.WorldInteract:
                _heldStorage.CancelRequest();
                // slice 4E (DV697): tg's empty-hand click on what the crosshair points at (the pointer's world pick in cursor mode), the server's to check
                ClickTarget interacted = _mouse.CursorMode ? ClickTarget.Of(PointerWorldPick(_rig.Camera, out _)) : _target;
                if (!CanAimAt(interacted))
                    break;
                _heldStorage.Clicked(interacted.Id);
                // DV724: on a seat whose empty-hand click does nothing, the wheel's Buckle (tg's drag of oneself onto it), the server's to check
                if (_options.InteractToSit && _feed.OwnEntity != 0 && InteractToSit.Buckles(HintsFor(interacted), _hudLayer.HeldItem != 0))
                    DropSelfOn(interacted);
                else
                    _session.Interact(interacted);
                break;
            case PlayAction.Climb:
                // DV1755: the wheel's Climb on what the crosshair points at; going up first where the plain key is the up key
                switch (ClimbKey.OnPress(OwnGoesUp(), HintsFor(_target), _options.Bindings.ActionOfPress(_pressKey, shift: false)))
                {
                    case ClimbKey.Press.Climb:
                        DropSelfOn(_target);
                        break;
                    case ClimbKey.Press.Up:
                        _session.Keybinding(KeybindingCode.ZLevelUp);
                        break;
                }
                break;
            case PlayAction.AltInteract:
                // slice 4E: tg's alt-click on what the crosshair points at; in cursor mode on what the pointer is over (a HUD entry, else the world)
                ClickTarget altTarget = _mouse.CursorMode ? PointerHud() : _target;
                if (_mouse.CursorMode && !altTarget.IsSet)
                    altTarget = ClickTarget.Of(PointerWorldPick(_rig.Camera, out _));
                else if (_mouse.CursorMode && altTarget.Kind == TargetKind.Screen)
                    altTarget = InventoryRules.AltInteractTarget(altTarget, _hudLayer.PlaceOf(altTarget), _pressExtraShift, _pressExtraCtrl);
                if (altTarget.IsSet)
                    SendClick(altTarget, ClickButton.Left, ClickModifiers.Alt);
                break;
            case PlayAction.SearchTile:
                // DEVIATION(DV1754): tg's Alt-Shift-click as a key of its own; in cursor mode on the world under the pointer, nothing over the HUD
                ClickTarget searched = !_mouse.CursorMode ? _target : PointerHud().IsSet ? default : ClickTarget.Of(PointerWorldPick(_rig.Camera, out _));
                if (searched.IsSet)
                    SendClick(searched, ClickButton.Left, ClickModifiers.Alt | ClickModifiers.Shift);
                break;
            case PlayAction.AltUseInHand:
                // slice 4E: tg's alt-click on the item in the active hand, as a click on it in its hand slot with Alt; DV723: with the fill-ins the
                // server decides (a held smokable goes on the mouth, anything else is that alt-click)
                if (_hudLayer.HeldItem != 0 && _options.UseInHandOnSelf)
                    UseHeld(alternate: true);
                else if (_hudLayer.HeldItem != 0)
                    SendClick(InventoryRules.MenuTarget(_hudLayer.HeldItem), ClickButton.Left, ClickModifiers.Alt);
                break;
            case PlayAction.MovePulled:
                MovePulledAtCrosshair();
                break;
            case PlayAction.HoldThrow:
                _session.Keybinding(KeybindingCode.HoldThrowMode);
                break;
            case PlayAction.StopPulling:
                _session.Keybinding(KeybindingCode.StopPulling);
                break;
            case PlayAction.Pull:
                // tg's Ctrl-click on what the crosshair points at, with a modifier held on top of the binding (KeyBindings.ModifiedClick), else stop pulling
                if (_target.IsSet)
                    SendClick(_target, ClickButton.Left, KeyBindings.ModifiedClick(PlayAction.Pull, _pressExtraShift, _pressExtraCtrl));
                else
                    _session.Keybinding(KeybindingCode.StopPulling);
                break;
            case PlayAction.Resist:
                _session.Keybinding(KeybindingCode.Resist); // version 37 (M8z): tg's resist keybinding
                break;
            case PlayAction.CraftingMenu or PlayAction.LanguageMenu or PlayAction.Navigate or (>= PlayAction.BlobBlobbernaut and <= PlayAction.BlobHelp):
                // ui-overhaul.md section 6, slice E: the click of tg's button the human HUD no longer draws; nothing on a HUD without one
                // DEVIATION(DV918): a blob key, the click of the overmind's HUD button (only the overmind gets these keys, KeyBindings.ActionOf)
                long menu = LiveHud.ButtonEntry(_feed.Replica, action.Value);
                if (menu != 0)
                    _session.Click(new ClickTarget(TargetKind.Screen, menu, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None);
                break;
            case PlayAction.ViewPetCommands:
                _session.Keybinding(KeybindingCode.ViewPetCommands); // version 59 (gaps C2): tg's view pet commands: held, hover a pet
                break;
            case PlayAction.Scoreboard:
                _session.Keybinding(KeybindingCode.Scoreboard); // version 93 (DV585): the deathmatch scoreboard, while held
                break;
            case >= PlayAction.SlotSuitStorage and <= PlayAction.SlotRightPocket:
                OnSlotKey(SlotKeys.CellOf(action.Value)); // ui-overhaul.md section 10 (DV693): tg's click on the slot, or the scroll strip
                break;
            case >= PlayAction.ActionButton1 and <= PlayAction.ActionButton20:
                // section 15: tg's click on the action button in that slot (the second row's keys: the row under it), with the actions menu open or closed
                UseActionSlot(action.Value - PlayAction.ActionButton1 + 1);
                break;
            case PlayAction.PreviousAbilityPage:
            case PlayAction.NextAbilityPage:
                int pageStep = ActionSlots.KeyPageStep(action.Value, KeyboardTaken);
                if (pageStep != 0)
                    _actionsView?.Turn(pageStep);
                break;
            case PlayAction.ActionsMenu:
                ToggleActionsMenu(); // section 15: Space Station 14's OpenAbilitiesMenu
                break;
            case PlayAction.Examine:
                // tg's shift-click on what is under the crosshair (ShiftClickOn -> examinate), with a modifier held on top of the binding
                ClickAtCrosshair(ClickButton.Left, KeyBindings.ModifiedClick(PlayAction.Examine, _pressExtraShift, _pressExtraCtrl));
                break;
            case PlayAction.Point:
                // DEVIATION(DV722): Point is a key of its own, sent as tg's shift-middle-click on what is under the crosshair (ShiftMiddleClickOn -> pointed)
                ClickAtCrosshair(ClickButton.Middle, ClickModifiers.Shift);
                break;
        }
    }

    // ---- ui-overhaul.md section 10 (DV693): the bottom slots' keys and their scroll strip (SlotKeys) ----

    private readonly SlotKeys _slotKeys = new();
    private string _pressKey; // the physical key of the press RunKeyAction runs now (its bare name)

    // A slot key's press: tg's click on the slot with the active hand, or with an empty hand on a storage the hold for the strip; the human HUD only
    // (another HUD has no bottom slots of tg's human HUD)
    private void OnSlotKey(int cell)
    {
        if (_hudLayer?.HumanHud != true || cell == 0)
            return;
        RunSlotAct(_slotKeys.Press(cell, _hudLayer.HeldItem, SlotKeys.StorageOf(_session.Storages.Storages, cell), App.NowSeconds, _pressKey));
    }

    // A key let go: the release of the physical key that started the hold (whatever modifiers are held, Shift+3 or a lone Shift alike) draws the
    // highlighted item, or a tap opens the inventory on its panel
    private void OnSlotKeyUp(string key)
    {
        if (_slotKeys.Holding)
            RunSlotAct(_slotKeys.ReleaseKey(key, SlotKeys.StorageOf(_session.Storages.Storages, _slotKeys.HeldCell), App.NowSeconds));
    }

    private void RunSlotAct(in SlotKeyAct act)
    {
        if (act.Kind == SlotKeyActKind.OpenInventory)
            OnInteractionKey(PlayAction.Inventory, act.Place);
        else
            SlotKeys.Send(_session, act, SlotKeys.SlotEntry(_feed.Replica, act.Cell), _hudLayer.ActiveHand);
        if (App.Instance.Args.Automated && act.Kind != SlotKeyActKind.None)
            GD.Print($"[anomaly] slot key {act.Cell}: {act.Kind}{(act.Item != 0 ? " #" + act.Item : "")}");
    }

    // tg's way of moving the pulled thing, its empty-hand click on a turf (turf/attack_hand: Move_Pulled). The server takes it to the point under the crosshair, as far as the pull
    // lasts (DV2033), so the click goes to the own tile, which is always in reach, with the camera's aim. Only with the active hand empty (with an item held tg's click would use it
    // on the floor) and the cursor captured.
    private void MovePulledAtCrosshair()
    {
        if (!_mouse.CursorMode && _hudLayer.HeldItem == 0 && _aim != null && _feed.Replica?.TryGet(_feed.OwnEntity, out ReplicaEntity me) == true)
            SendClick(new ClickTarget(TargetKind.Turf, 0, me.State.X, me.State.Y, me.State.Z, 16, 16), ClickButton.Left, ClickModifiers.None);
    }

    // Whether a key of the action a held keybinding came from is down now (a binding's key past its modifiers; a mouse binding counts as down)
    private bool HeldKeyDown(KeybindingCode code)
    {
        PlayAction action = code switch
        {
            KeybindingCode.HoldThrowMode => PlayAction.HoldThrow,
            KeybindingCode.Resist => PlayAction.Resist,
            KeybindingCode.ViewPetCommands => PlayAction.ViewPetCommands,
            _ => PlayAction.Scoreboard,
        };
        foreach (string name in _options.Bindings.KeysOf(action))
        {
            if (!Enum.TryParse(name[(name.LastIndexOf('_') + 1)..], out Key key) || Input.IsPhysicalKeyPressed(key))
                return true;
        }
        return false;
    }

    private bool _cursorKeyLetGo; // DV721: OnInteractionKey is being told of the cursor-mode key's release

    private void OnKeyUp(InputEventKey key)
    {
        string name = key.PhysicalKeycode.ToString();
        if (_walkHold.Held && (int)key.PhysicalKeycode == _walkHold.Key)
            EndWalkHold();
        OnSlotKeyUp(name); // ui-overhaul.md section 10: the held slot key's release, before anything that ends this early
        if (_options.FreeCursorHold && _options.Bindings.Has(PlayAction.CursorMode, name))
        {
            if (_hudLayer.ResizingDock)
                _dockCursorReleased = true; // the grip's drag ends first; its release then lets the cursor go
            else
                ReleaseHeldCursor();
        }
        // a lone Ctrl or Shift let go with nothing else pressed: its press's action now (ModifierTap), unless a panel took the keys meanwhile
        if (_modifierTap.Release(name, KeyboardTaken || _rig.Mode == CameraMode.Free) is PlayAction tapped && !_console.IsOpen && !_optionsPanel.IsOpen && !_escMenu.IsOpen && !GuidebookOpen)
        {
            (_pressExtraShift, _pressExtraCtrl) = (false, false); // the lone modifier is the binding itself
            RunKeyAction(tapped, name);
            OnSlotKeyUp(name); // ui-overhaul.md section 10: a slot key on a lone modifier fires on its release, which is the hold's release too: a tap
        }
        if (_console.IsOpen || _optionsPanel.IsOpen || GuidebookOpen || _rig.Mode == CameraMode.Free)
            return;
        OnEmoteWheelKeyUp(key);
        if (_options.Bindings.Has(PlayAction.HoldThrow, key.PhysicalKeycode.ToString()))
            _session.Keybinding(KeybindingCode.HoldThrowMode, up: true);
        if (_options.Bindings.Has(PlayAction.Resist, key.PhysicalKeycode.ToString()))
            _session.Keybinding(KeybindingCode.Resist, up: true); // tg's resist/up: the resist button unlit
        if (_options.Bindings.Has(PlayAction.ViewPetCommands, key.PhysicalKeycode.ToString()))
            _session.Keybinding(KeybindingCode.ViewPetCommands, up: true);
        if (_options.Bindings.Has(PlayAction.Scoreboard, key.PhysicalKeycode.ToString()))
            _session.Keybinding(KeybindingCode.Scoreboard, up: true);
        // D430: tg's up of a datum bound on the Controls page (block movement's release lets the mob move); the emotes have none
        foreach (TgKeybinding kb in TgKeybindings.All)
        {
            if (kb.Category != TgKeybindings.EmoteCategory && _options.Bindings.Has(kb.Action, name))
                _session.NamedKeybinding(kb.Name, up: true);
        }
    }

    // DV782: the hold-to-free key was let go while a dock grip was dragged: the drag ends (and saves its width) before the mouse goes back to the view
    private bool _dockCursorReleased;

    private void OnDockGripReleased()
    {
        if (!_dockCursorReleased)
            return;
        _dockCursorReleased = false;
        ReleaseHeldCursor();
    }

    private void ReleaseHeldCursor()
    {
        if (MouseOwner.HoldReleaseCaptures(_mouse.CursorMode, InventoryShown || WindowsOpen || DevMenuHasMouse, _drag.Pressed))
        {
            _cursorKeyLetGo = true;
            OnInteractionKey(PlayAction.CursorMode);
            _cursorKeyLetGo = false;
        }
        else if (WindowsOpen && !InventoryShown)
            _mouse.KeptForWindows(); // DV721: closing the last window gives the mouse back.
    }

    // D292: the chat window's input or a text field of a tgui window has the keyboard
    private bool TextFieldTyping => (ChatTyping || _tguiHost?.Typing == true) && GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;

    // ui-overhaul.md section 5: a text field has the keyboard (the say window, the chat input, a tgui window's field, any LineEdit or TextEdit, the
    // dev menu's ImGui field): a lone Shift or Ctrl does nothing in the game (ModifierTap)
    private bool KeyboardTaken => _imgui?.WantsText == true || GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;

    private bool MovesOwn(string key)
        => _options.Bindings.ActionOf(key) is PlayAction.MoveForward or PlayAction.MoveBack or PlayAction.MoveLeft or PlayAction.MoveRight or PlayAction.MoveUp or PlayAction.MoveDown;

    // D292: the text field lets the keyboard go and the view takes the mouse; the windows stay open
    private void BackToGame()
    {
        GetViewport().GuiReleaseFocus();
        SetCursorMode(false);
    }

    // A control underneath the list must not see even the press that dismisses it.
    private void OnActionListInput(InputEvent input)
    {
        if (_leaving || EditorOn || PanelsOpen || _emoteWheel.IsOpen || DevMenuHasMouse)
            return;
        switch (input)
        {
            case InputEventMouseButton button:
                GetViewport().SetInputAsHandled();
                if (button.Pressed)
                {
                    _modifierTap.AnyPress("Mouse" + button.ButtonIndex);
                    OnMouseButton(button);
                }
                break;
            case InputEventPanGesture pan:
                GetViewport().SetInputAsHandled();
                if (pan.Delta.Y != 0)
                    _radial.ScrollList(Math.Sign(pan.Delta.Y));
                break;
        }
    }

    private bool _leftAsRight;

    // The button of a press or a release. A Mac tells of the left button as the right one while Ctrl is held; what is down on the mouse itself says which it was.
    private MouseButton ButtonOf(InputEventMouseButton told)
    {
        if (told.ButtonIndex != MouseButton.Right || !OS.HasFeature("macos"))
            return told.ButtonIndex;
        if (told.Pressed)
            _leftAsRight = told.CtrlPressed && (DisplayServer.MouseGetButtonState() & (MouseButtonMask.Left | MouseButtonMask.Right)) == MouseButtonMask.Left;
        return _leftAsRight ? MouseButton.Left : MouseButton.Right;
    }

    // D292 (the owner, 2026-10-29): the cursor-mode key (Tab) or Esc in a text field goes back to the game, before the field takes it (the
    // chat switches its channel with Shift+Tab, DV224)
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse)
            mouse.ButtonIndex = ButtonOf(mouse);
        // a Ctrl or Shift that flies the own body is no part of another press
        if (@event is InputEventWithModifiers with && @event is InputEventKey or InputEventMouseButton)
            (with.CtrlPressed, with.ShiftPressed) = (with.CtrlPressed && !_modifierTap.HeldAlone("Ctrl"), with.ShiftPressed && !_modifierTap.HeldAlone("Shift"));
        // ModifierTap: any key or button pressed while a lone Ctrl or Shift waits cancels its action (seen here, before a window or field takes it)
        if (@event is InputEventKey { Pressed: true, Echo: false } pressed)
            _modifierTap.AnyPress(pressed.PhysicalKeycode.ToString(), moves: _modifierTap.Waiting != null && MovesOwn(pressed.PhysicalKeycode.ToString()));
        else if (@event is InputEventMouseButton { Pressed: true } clicked)
            _modifierTap.AnyPress("Mouse" + clicked.ButtonIndex);
        // DV1096: take input before a focused control or a chat or storage panel underneath the list.
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape, ShiftPressed: false }
            && _radialModel.ActionList && !_leaving && !EditorOn && !PanelsOpen)
        {
            CloseInventoryMenu();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!_leaving && App.Instance.Playing && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F8 })
        {
            StopPlay(null); // the map editor's Play: F8 goes back to the editor, over every window and menu
            GetViewport().SetInputAsHandled();
            return;
        }
        // (in the map editor every key is the editor's: the push-to-talk key, N, was taken from its text fields, and the microphone started)
        if (!_leaving && !EditorOn && @event is InputEventKey talk && PushToTalkInput(talk))
            return; // D307
        // the fullscreen key (F12) works over every window and menu (a player's report: not in the options): taken here before the GUI and OnKey's early returns;
        // the options panel's key capture (a child, its _Input runs first) has already taken a key being bound
        if (!_leaving && @event is InputEventKey { Pressed: true, Echo: false } full && _options.Bindings.ActionOfPress(full.PhysicalKeycode.ToString(), full.ShiftPressed, full.CtrlPressed) == PlayAction.Fullscreen)
        {
            ToggleFullscreen();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_leaving || EditorOn || @event is not InputEventKey { Pressed: true, Echo: false, ShiftPressed: false } key
            || (key.PhysicalKeycode != Key.Escape && !_options.Bindings.Has(PlayAction.CursorMode, key.PhysicalKeycode.ToString())))
            return;
        // DEVIATION(DV203): Esc closes Settings when it is open, the top window, before a focused control or the Esc menu under it takes the key
        // (the panel's own key capture, a child, has already taken an Esc that cancels a binding); the mouse goes back as the Settings key's close does
        if (key.PhysicalKeycode == Key.Escape && _optionsPanel.IsOpen)
        {
            _optionsPanel.Visible = false;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (TextFieldTyping)
        {
            BackToGame();
            GetViewport().SetInputAsHandled();
        }
        else if (key.PhysicalKeycode != Key.Escape && !PanelsOpen && GetViewport().GuiGetFocusOwner() is not (null or LineEdit or TextEdit))
            GetViewport().GuiReleaseFocus(); // a focused label (a browse() page's) would spend Tab on Godot's focus navigation: it goes on to OnKey
    }

    // D292: Esc closes the top window, a machine's first, then the open storage (tg's close button); false when none is open
    // (ui-overhaul.md 18: the "Things here" grid's item wheel back to the grid, then the grid)
    private bool CloseTopWindow() => _things.Escape(_inventoryMenu && _radialModel.Phase == RadialPhase.Open) switch
    {
        ThingsEsc.ItemWheel => CloseInventoryMenu(),
        ThingsEsc.Grid => CloseThingsHere("Esc"),
        _ => CloseActionsMenu() || _tguiWindows?.CloseTop() == true || CloseStorage(),
    };

    // D292: the close-windows key (Shift+Esc)
    private void CloseAllWindows()
    {
        _heldStorage.CancelRequest();
        _tguiWindows?.CloseAll();
        CloseStorage();
        if (_heldStorage.Owned != 0 && _hudLayer.CompactStorage == 0 && InventoryShown)
            SetView((false, false));
        _hudLayer.CompactStorage = 0;
    }

    // Slice 4A: tg's worn slots exist as screen entries only while tg's inventory is expanded, so the client clicks tg's inventory toggle (which the
    // human HUD does not draw) once whenever it shows collapsed (InventoryExpander); in first person the slots are neither drawn nor clicked
    private void ExpandInventory()
    {
        long toggle = _inventoryExpander.Next(_hudLayer.CollapsedToggle, _hudLayer.ExpandedToggle);
        if (toggle != 0)
            _session?.Click(new ClickTarget(TargetKind.Screen, toggle, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None);
    }

    private bool CloseStorage()
    {
        long close = _storageWindow?.CloseEntry ?? 0;
        return close != 0 && _session.Click(new ClickTarget(TargetKind.Screen, close, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None);
    }

    private void ReopenOther()
    {
        OpenContainer(_hudLayer.OtherStorage);
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] storage window: the other container #{_hudLayer.OtherStorage} opened again");
    }

    private void SetCursorMode(bool on)
    {
        if (_mouse.CursorMode == on)
            return;
        _mouse.Set(on);
        CursorModeChanged();
    }

    // DV694: cursor mode and the inventory overlay as the key rules give them (TabInventory.TabPressed, InventoryPressed, InventoryEvent); the
    // inventory only with the cursor free. Opening the inventory makes cursor mode the player's own, so a machine's window closing does not end it.
    private void SetView((bool Cursor, bool Inventory) view)
    {
        bool open = view.Cursor && view.Inventory;
        if (_mouse.CursorMode != view.Cursor)
        {
            _mouse.Set(view.Cursor);
            CursorModeChanged();
        }
        else if (open && !_inventoryOpen)
            _mouse.Set(true);
        _inventoryOpen = open;
    }

    // DV694 and DV809: Esc closes the visible inventory or compact panel. MouseOwner tracks which window freed the pointer.
    private bool CloseInventory()
    {
        _heldStorage.CancelRequest();
        if (!InventoryShown && _hudLayer?.CompactStorage > 0)
        {
            _hudLayer.CompactStorage = 0;
            return true;
        }
        if (!InventoryShown)
            return false;
        SetView((false, false));
        return true;
    }

    // DV694: something tg opened that the inventory shows (a container, a strip window, a listed storage's window): the inventory opens
    private void OpenInventoryFor() => SetView(TabInventory.InventoryEvent(_mouse.CursorMode, _inventoryOpen, _hudLayer.HumanHud));

    private long _listedStorage; // DV809: the listed storage tg's storage window showed when it was last suppressed

    private bool HeldStorageEnabled => HeldStorageView.Enabled(_options, _hudLayer.HumanHud);

    private void UseHeld(bool alternate)
    {
        if (!alternate || HeldStorageEnabled)
            _actedOn = (_hudLayer.HeldItem, App.NowSeconds);
        ApplyStorageChange(_heldStorage.Use(_session, _hudLayer.HeldItem, alternate, _hudLayer.HumanHud,
            InventoryShown, _hudLayer.CompactStorage, App.NowSeconds));
    }

    private void ApplyStorageChange(StorageWindowChange change)
    {
        if (change.Dismiss != 0)
        {
            if (_hudLayer.CompactStorage == change.Dismiss)
                _hudLayer.CompactStorage = 0;
            else if (InventoryShown)
                SetView((false, false));
        }
        if (change.Open != 0)
        {
            if (!OpenContainer(change.Open) && _heldStorage.Owned == change.Open)
                _hudLayer.ScrollToPlace = StoragePlace.Hand;
            if (change.Close != 0 && App.Instance.Args.Automated)
                GD.Print($"[anomaly] storage window: a listed storage opened by tg's click (tg's window closed, screen #{change.Close})");
        }
        change.SendClose(_session);
    }

    // DEVIATION(DV809): held, worn and nearby containers share the inventory column, and the Docked layout opens them by its own
    // option, the compact panel by default (HudOptions.ContainersShown). A storage shortcut toggles a compact panel or falls through to the ordinary inventory key, which handles its
    // scroll position and opening notice.
    private bool OpenContainer(long storage, bool shortcut = false)
    {
        if (!CompactContainer.Opens(_options.Hud.ContainersShown, storage, InventoryShown, _hudLayer?.HumanHud == true,
            _hudLayer?.CompactRoom == true, _session?.Storages.Storages, _session?.Hotbar))
        {
            if (_hudLayer != null && _hudLayer.CompactStorage != storage)
                _hudLayer.CompactStorage = 0;
            if (!shortcut)
                OpenInventoryFor();
            return false;
        }
        if (shortcut && _hudLayer.CompactStorage == storage)
        {
            _hudLayer.CompactStorage = 0;
            return true;
        }

        _hudLayer.CompactStorage = storage;
        if (_mouse.Windows(true, reopened: true))
            CursorModeChanged();
        if (App.Instance.Args.Automated)
            GD.Print($"[anomaly] compact container: #{storage} opened");
        if (shortcut && _inventoryNotice.Opened(true, _hudLayer.HumanHud, App.NowSeconds))
            _session.InventoryOpened();
        return true;
    }

    // DV809: a view change or a resize transfers the open container to the full inventory.
    private void UpdateCompact()
    {
        if (_hudLayer.CompactStorage != 0 && (_options.Hud.ContainersShown != ContainerView.Compact || !_hudLayer.CompactRoom))
        {
            bool transferHeld = _heldStorage.TransferCompact(_hudLayer.CompactStorage, InventoryShown);
            _hudLayer.CompactStorage = 0;
            if (!InventoryShown)
            {
                OpenInventoryFor();
                if (transferHeld)
                    _hudLayer.ScrollToPlace = StoragePlace.Hand;
            }
        }
    }

    // Cursor mode was turned on or off (by Tab or by a window, MouseOwner); the pointer follows in SyncMouse.
    private void CursorModeChanged()
    {
        if (App.Instance.Args.Automated)
            GD.Print("[anomaly] cursor: " + (_mouse.CursorMode ? "free" : "captured"));
        CloseThingsHere("cursor mode"); // ui-overhaul.md 18
        _radialModel.Reset();
        _radialSticky = false;
        if (_inventoryMenu)
            EndInventoryMenu();
        if (!_mouse.CursorMode)
            _inventoryOpen = false; // DV694: the inventory overlay is never shown with the view captured
        _drag.Cancel(); // version 17: a cursor-mode drag ends with cursor mode
        if (_mouse.CursorMode && _session.MouseHeld != ClickButton.None)
            _session.MouseUp(_target, HeldModifiers(), _aim); // (no gun goes on firing with the cursor free)
        if (!_mouse.CursorMode)
            _actionsView?.SetOpen(false); // section 15: the actions menu needs the pointer: it closes with cursor mode (Tab)
        (_dragFrom, _pressQuick) = (default, false);
        _selfDrag.Cancel(); // DV695: and the first-person drag of oneself ends when cursor mode starts (Tab, a window), with nothing sent
        if (_dragIcon != null)
            _dragIcon.Visible = false;
    }

    // ---- the scripted shot scenarios (ANOMALY_SHOT=hover|radial|radial3|radial8|radial20|invwheel|things|thingswheel|nearby3|nearbyscroll|hud|container|throw|livehud|gun|pointer, with --fake-server; see godot/tools/README) ----

    private FakeServer FakeServerOrNull => (_feed as FakeFeed)?.Server;

    private GunSightMessage _shotGunSight; // the "gun" scenario's sight in place of the server's

    private void BuildShotScript()
    {
        string scenario = System.Environment.GetEnvironmentVariable("ANOMALY_SHOT");
        FakeServer server = FakeServerOrNull;
        if (string.IsNullOrEmpty(scenario) || server == null)
            return;
        void At(double seconds, Action what) => _shotSteps.Add((seconds, what));
        void Pick(long id, double seconds)
        {
            At(seconds, () => AimAtEntity(id));
            At(seconds + 0.45, () => ClickAtCrosshair(ClickButton.Left, ClickModifiers.None));
        }
        switch (scenario)
        {
            case "hover":
                At(0.8, () => AimAtEntity(server.ToolboxId));
                break;
            case "radial":
                At(0.8, () => AimAtEntity(server.ToolboxId));
                At(1.8, () => BeginSecondary(MouseButton.Right, ClickModifiers.None));
                At(2.7, () => _radialModel.Motion(78, -45));
                break;
            case "radial3":
            case "radial8":
            case "radial20":
                // the wheel with a set number of entries (ui-overhaul.md 18): opened on the toolbox, then given the shot's entries, held as a sticky
                // list's so the server's fresh hints for the toolbox do not replace them (OnHints)
                At(0.8, () => AimAtEntity(server.ToolboxId));
                At(1.8, () => BeginSecondary(MouseButton.Right, ClickModifiers.None));
                At(2.9, () =>
                {
                    _radialSticky = true;
                    _radialModel.SetEntries(ShotEntries(scenario));
                });
                At(3.0, () => _radialModel.Motion(78, -45));
                break;
            case "invwheel":
                // the inventory's wheel: the toolbox picked up, the cursor freed, a right click on its hand box, the pointer aimed up and right
                Pick(server.ToolboxId, 0.8);
                At(2.0, () => SetCursorMode(true));
                At(2.4, () =>
                {
                    if (ShotFindItem(server.ToolboxId) is Vector2 at)
                        Input.WarpMouse(at);
                });
                At(2.6, () => OpenInventoryMenu(GetViewport().GetMousePosition(), ClickModifiers.None));
                At(3.0, () =>
                {
                    if (_radial.Centre is Vector2 wheel)
                        Input.WarpMouse(wheel + new Vector2(70f, -40f));
                });
                break;
            case "things":
            case "thingswheel":
                // ui-overhaul.md 18: twelve things on the toolbox's tile (it and eleven tools), the wheel's "Things here" on it, the pointer on the
                // third cell; then (thingswheel) a right click on the fourth cell opens its wheel, the pointer aimed up and right
                At(0.5, () => server.ShotPile(server.ToolboxId, 11));
                At(0.8, () => AimAtEntity(server.ToolboxId));
                At(1.8, () => ExecuteChoice(new RadialEntry(RadialKind.ThingsHere, Tx.things_here.Text), _target));
                At(2.2, () => ShotWarpToCell(2));
                if (scenario == "thingswheel")
                {
                    At(2.5, () => ShotPress(MouseButton.Right, ShotCell(3)));
                    At(2.9, () =>
                    {
                        if (_radial.Centre is Vector2 wheel)
                            Input.WarpMouse(wheel + new Vector2(70f, -40f) * WheelSizes.For(ScreenSize.X, ScreenSize.Y, _options.RadialScale).Scale);
                    });
                }
                break;
            case "nearby3":
            case "nearbyscroll":
                // ui-overhaul.md 18: the Tab inventory's Nearby panel: three items lying near (the toolbox, the welder and a tool), the pointer on the
                // second; or (nearbyscroll) forty more and a worn backpack of 21 slots, so the panel grows up to the backpack's panel and scrolls
                At(0.5, () => server.ShotPile(server.ToolboxId, scenario == "nearby3" ? 1 : 40));
                if (scenario == "nearbyscroll")
                    At(0.5, () => server.ShotBackpack(21, 9));
                At(1.5, () => OnInteractionKey(PlayAction.Inventory));
                At(2.2, () =>
                {
                    if (ShotFind(place => place.Kind == InvKind.Nearby && place.Index == 1) is Vector2 at)
                        Input.WarpMouse(at);
                });
                if (scenario == "nearbyscroll")
                    At(2.5, () => ShotPress(MouseButton.WheelDown, GetViewport().GetMousePosition()));
                break;
            case "hud":
                Pick(server.ToolboxId, 0.8);
                At(2.0, () => SetCursorMode(true));
                break;
            case "container":
                Pick(server.ToolboxId, 0.8);
                At(2.0, () => _session.Click(new ClickTarget(TargetKind.Screen, 2001, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
                break;
            case "gun":
                // the fake server holds no gun: the sight of a buckshot-wide cone is set here, and fired once for the bloom (ui-overhaul.md 6)
                At(0.8, () => { AimAtEntity(server.ToolboxId); _shotGunSight = new GunSightMessage(true, 4f, 0); });
                At(2.5, () => _crosshair.Fired(App.NowSeconds));
                break;
            case "pointer":
                // cursor mode with the pointer on the floor right of the middle, clear of the inventory window: the prompts stand beside the pointer
                At(0.8, () => AimAtEntity(server.ToolboxId));
                At(1.5, () => SetCursorMode(true));
                At(1.8, () => Input.WarpMouse(GetViewport().GetVisibleRect().Size * new Vector2(0.7f, 0.45f)));
                break;
            case "livehud":
                // the doll coloured by damage, one level per part (head 1, chest 2, left arm 3, right arm 4, left leg 5, right leg none), a
                // wound outline on the right arm, and combat mode on (tg's toggle in the corner, ui-overhaul.md 6, slice E); tg's zone selector is not shown
                At(0.5, () => _session.DevCommand("damage me brute 40 head"));
                At(0.55, () => _session.DevCommand("damage me brute 80 chest"));
                At(0.6, () => _session.DevCommand("damage me brute 30 l_arm"));
                At(0.65, () => _session.DevCommand("damage me brute 40 r_arm"));
                At(0.7, () => _session.DevCommand("damage me brute 50 l_leg"));
                At(0.75, () => _session.DevCommand("wound me r_arm slash severe"));
                if (System.Environment.GetEnvironmentVariable("ANOMALY_SHOT_DISABLED") == "1")
                    At(0.8, () => _session.DevCommand("wound me l_arm blunt critical")); // tg's compound fracture disables the left arm (doll key 7)
                // slice D: three of tg's alerts as chips by the doll (no oxygen, weightless in the HUD's style, cold)
                foreach (string alert in new[] { "not_enough_oxy", "weightless", "cold" })
                    At(0.85, () => _session.DevCommand("alert me " + alert));
                At(1.0, () => _session.ToggleCombatMode());
                // slice C: the toolbox in the left hand, then the welder in the right, which stays active: both hand boxes and the hint strip show
                Pick(server.ToolboxId, 1.1);
                At(1.9, () => _session.Keybinding(KeybindingCode.SwapHands));
                Pick(server.WelderId, 2.1);
                if (System.Environment.GetEnvironmentVariable("ANOMALY_SHOT_CURSOR") == "1")
                    At(3.0, () => SetCursorMode(true)); // the cursor freed: tg's zone selector shows at its place
                break;
            case "throw":
                Pick(server.WelderId, 0.8);
                At(2.0, () => _session.Keybinding(KeybindingCode.ToggleThrowMode));
                At(2.5, () => AimAtPoint(PickGrid.Tile * (server.TileOfThing(server.ToolboxId).X - 0.5) + 0.0, PickGrid.Tile * (server.TileOfThing(server.ToolboxId).Y - 0.5) + 6.0, 0.0));
                At(3.0, () => ClickAtCrosshair(ClickButton.Left, ClickModifiers.None));
                break;
        }
        // ANOMALY_SHOT_THEME=<id> (the options file's word, "graphite-ember"): the interface theme for the shot
        string themeId = System.Environment.GetEnvironmentVariable("ANOMALY_SHOT_THEME");
        foreach (UiTheme theme in Enum.GetValues<UiTheme>())
            if (InterfaceColors.IdOf(theme) == themeId)
                At(0.1, () => InterfaceThemes.Current = theme);
        // ANOMALY_SHOT_RADIAL_SCALE=<percent> (50 to 200): the wheels' and the "Things here" grid's size option for the shot, not saved
        if (int.TryParse(System.Environment.GetEnvironmentVariable("ANOMALY_SHOT_RADIAL_SCALE"), out int radialScale))
            At(0.1, () => _options.RadialScalePercent = Math.Clamp(radialScale, 50, 200));
        _shotSteps.Sort((a, b) => a.At.CompareTo(b.At));
        GD.Print($"[anomaly] shot scenario: {scenario} ({_shotSteps.Count} steps)");
    }

    // The radialN shots' entries: tg's clicks, the server's extras and the fixed entries of a thing, a full mob and an item in hand.
    private static List<RadialEntry> ShotEntries(string scenario)
    {
        RadialEntry Hint(string label, ClickButton button, ClickModifiers modifiers = ClickModifiers.None) => new(RadialKind.Hint, label, button, modifiers);
        var examine = new RadialEntry(RadialKind.Examine, Tx.examine.Text, ClickButton.Left, ClickModifiers.Shift);
        return scenario switch
        {
            "radial3" => new() { new(RadialKind.Extra, Tx.toggle_internals.Text), new(RadialKind.UseInHand, Tx.use_in_hand.Text), examine },
            "radial8" => new()
            {
                Hint(Tx.open.Text, ClickButton.Right), Hint(Tx.pick_up.Text, ClickButton.Left), Hint(Tx.pull.Text, ClickButton.Left, ClickModifiers.Ctrl), examine,
                new(RadialKind.ThrowAt, Tx.throw_at.Text), new(RadialKind.SwapHand, Tx.swap_hand.Text), new(RadialKind.ThingsHere, Tx.things_here.Text), new(RadialKind.Cancel, Tx.cancel.Text),
            },
            _ => new()
            {
                Hint(Tx.help_up.Text, ClickButton.Left), Hint(Tx.shove.Text, ClickButton.Right), Hint(Tx.pull.Text, ClickButton.Left, ClickModifiers.Ctrl),
                Hint(Tx.point_at.Text, ClickButton.Middle, ClickModifiers.Shift), Hint(Tx.grab_limb.Text, ClickButton.Right, ClickModifiers.Ctrl),
                Hint(Tx.look_closer.Text, ClickButton.Left, ClickModifiers.Ctrl | ClickModifiers.Shift), Hint(Tx.alt_use.Text, ClickButton.Left, ClickModifiers.Alt),
                new(RadialKind.DropOntoSelf, Tx.strip.Text), new(RadialKind.Extra, Tx.offer_item.Text), new(RadialKind.Extra, Tx.turn_over.Text), new(RadialKind.Extra, Tx.turn_around.Text),
                new(RadialKind.DropSelf, Tx.buckle.Text), new(RadialKind.Extra, Tx.climb_in.Text), new(RadialKind.Extra, Tx.adjust.Text), new(RadialKind.Extra, Tx.activate.Text),
                new(RadialKind.UseInHand, Tx.use_in_hand.Text), examine, new(RadialKind.ThrowAt, Tx.throw_at.Text), new(RadialKind.SwapHand, Tx.swap_hand.Text), new(RadialKind.Cancel, Tx.cancel.Text),
            },
        };
    }

    // Where on the screen the HUD shows an item the inventory's wheel opens on (a hand box, a cell); null when it is not shown.
    private Vector2? ShotFindItem(long item) => ShotFind(place => InventoryRules.MenuItem(place, ClickModifiers.None) == item);

    // Where on the screen the HUD shows an inventory place (searched from the bottom up, the lower part of the screen); null when none is shown.
    private Vector2? ShotFind(Func<InvPlace, bool> wanted)
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        for (float y = size.Y - 2f; y > size.Y / 4f; y -= 4f)
            for (float x = 2f; x < size.X; x += 4f)
                if (wanted(_hudLayer.PlaceOf(ClickTarget.Of(_hudPicker.PickScreen(x, y)))))
                    return new Vector2(x, y);
        return null;
    }

    // ui-overhaul.md 18: the middle of the "Things here" grid's visible cell `visible`, and the pointer moved there
    private Vector2 ShotCell(int visible)
    {
        HudRect cell = _things.Layout.CellAt(visible);
        return new Vector2(cell.Left + cell.Width / 2f, cell.Top + cell.Height / 2f);
    }

    private void ShotWarpToCell(int visible) => Input.WarpMouse(ShotCell(visible));

    // a press of a mouse button at a point, through the engine's input as the player's would come
    private static void ShotPress(MouseButton button, Vector2 at)
    {
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = at, GlobalPosition = at });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = at, GlobalPosition = at });
    }

    private void RunShotScript(double now)
    {
        double t = now - _startedAt;
        while (_shotNext < _shotSteps.Count && t >= _shotSteps[_shotNext].At)
            _shotSteps[_shotNext++].Do();
    }

    // Turns the view to a point (east, north, up metres on the own level).
    private void AimAtPoint(double east, double north, double up)
    {
        Camera3D camera = _rig.Camera;
        if (camera == null)
            return;
        Vector3 eye = camera.GlobalPosition;
        double de = east - eye.X, dn = north - -eye.Z, du = up - eye.Y;
        _rig.Yaw = (float)Math.Atan2(-de, dn);
        _rig.Pitch = (float)Math.Atan2(du, Math.Sqrt(de * de + dn * dn));
    }

    private void AimAtEntity(long id)
    {
        if (!_feed.Replica.TryGet(id, out ReplicaEntity e))
            return;
        AimAtPoint(TileSpace.WorldX(e.State.X), -TileSpace.WorldZ(e.State.Y), TileSpace.WorldY(e.State.Z) + 0.2);
    }

    // D295: with something in the active hand but a gun (whose shots go through a hole), a look up through a hole aims at the empty
    // ceiling there, so rods or a floor tile build it without Alt; an empty hand or throw mode leave the hole as it is
    private bool HoldsACeilingTool()
    {
        HeldHandsView hands = HeldHands.Find(_feed.Replica);
        TableRef held = hands.LeftActive ? hands.Left : hands.Right;
        if (hands.Throwing || held.IsNone || !_feed.Replica.TryGetAppearance(held, out AppearanceEntry app)) return false;
        return !HeldHands.IsGunIcon(_feed.Replica.ResolveResource(app.Icon) ?? _feed.Replica.ResolveString(app.Icon));
    }
}
