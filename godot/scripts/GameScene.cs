using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Anomaly.Client.Hud;
using Anomaly.Client.Light;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_GameScene;

namespace Anomaly.Client;

/// <summary>
/// The game scene (scenes/game.tscn): the map, the entities, the first-person camera, the HUD and the input, fed by an
/// <see cref="IWorldFeed"/> (the real connection or the fake world). The play loop itself is the engine-free
/// <see cref="PlaySession"/> (M2): every frame it polls the feed, moves the render clock (which stops at the data), predicts the
/// own capsule from the keys and the view and sends its frames (D103), places the other mobs from their samples, and keeps the
/// camera layer; this scene reads the keys, draws, and turns the player's actions into the messages the server takes.
/// <para>
/// Controls (all remappable, D53 and D70; the defaults): mouse look (captured; Esc releases, a click captures again), WASD or
/// the arrows move relative to the view, C rest or get up, Shift (tapped alone) walk or run, F combat mode, the left mouse button tg's left click and
/// the right button tg's right click (held: the radial), ` the dev console, F9 the analyzer, F10 the options, F1 camera
/// (first person, free fly, orbit), F2 ceiling, F3 debug HUD, F4 names overlay, \ the dev menu (GameScene.Dev.cs); the rest is
/// docs/running.md's table (ui-overhaul.md section 3). In the free camera WASD (Shift faster), Q and E
/// fly the camera and the avatar stands still. The orbit is the third-person play view (DV53): the keys, the clicks and the crosshair
/// work as in the first person, the mouse wheel zooms, cursor mode's pointer clicks the world, and what the mob cannot see is shaded.
/// </para>
/// </summary>
public partial class GameScene : Node3D
{
    private const string OptionsPath = "user://options.cfg";
    private const string DefaultOptionsPath = "res://default-options.cfg"; // D324: what a new player starts from

    private IWorldFeed _feed;
    private MapRenderer _map;
    private EntityLayer _entities;
    private Vector3 _lyingEyeShift;
    private Vector3 _orbitShift; // DV1721: the eased move of the third-person centre to past the lying head // DV1721: the eased move of the lying first-person eye to the head
    private BuildGhost _buildGhost;
    private IconLibrary _ghostIcons;
    // Third-person play (the owner, 2026-10-16): the own mob's line of sight and its shade (Space Station 14's FOV).
    private int _hideAbove; // the levels above this one are not drawn (the map editor; 0: all are)
    private Func<float, float, int, bool> _inView; // the entities' sight (the own stack, _hideAbove, the third person's field of view), made once
    private int _viewLevel; // the own mob's level, 0 without one

    // D383: the eyes of the open map views on another level than the own stack (Render/MapViewSight.cs), drawn for the map views alone;
    // rebuilt when the views' eyes or the own level change. Empty with no own level (the free camera and the map editor draw every level).
    private IReadOnlyList<MapViewSight.Eye> _otherEyes = Array.Empty<MapViewSight.Eye>();
    private int _otherEyesKey, _otherEyesVersion = -1, _otherEyesLevel = -1;
    private Func<float, float, int, bool> _inOtherEye;

    private void UpdateOtherEyes(int level)
    {
        if (MapViewSight.Version == _otherEyesVersion && level == _otherEyesLevel)
            return;
        _otherEyesVersion = MapViewSight.Version;
        _otherEyesLevel = level;
        ReplicaWorld replica = _feed?.Replica;
        var others = new List<MapViewSight.Eye>();
        if (level != 0 && replica != null)
            foreach (MapViewSight.Eye eye in MapViewSight.Eyes)
                if (!replica.SameStack(eye.Z, level))
                    others.Add(eye);
        if (others.Count == 0 && _otherEyes.Count == 0)
            return;
        _otherEyes = others.Count == 0 ? Array.Empty<MapViewSight.Eye>() : others;
        _otherEyesKey++;
        GD.Print(others.Count == 0 ? "[anomaly] map views: none on another level"
            : $"[anomaly] map views on another level: {string.Join("; ", others.Select(e => $"{e.X},{e.Y},{e.Z} reach {e.Reach}"))}");
    }
    private readonly FovMask _fov = new();
    private FovShadow _fovShadow;
    private CameraStatic _cameraStatic;
    private bool _fovOn;
    private float _scopeZoom = 1f; // the scope's field of view zoom now (ScopeZoom, DV98)
    private bool _handsShown; // D285: the held things are drawn (ViewModel)

    // The free look's facing of the own mob (Godot's yaw: radians counter-clockwise from north), apart from the camera's.
    private double _bodyYaw;
    // the owner (2026-11-20): till then the free look's mob faces the crosshair, after a shot, a hit or a throw at the world (AimedAtWorld)
    private double _aimFacingUntil = double.NegativeInfinity;

    private void AimedAtWorld() => _aimFacingUntil = App.NowSeconds + _options.AimFacingSeconds;

    /// <summary>
    /// The keys and the facing the prediction is given: the camera's yaw and the keys as they are, or in the third person's free look
    /// (<see cref="CameraRig.OrbitFreeLook"/>) the mob turned to the way the keys point from the camera, walking forward that way; standing,
    /// it keeps its last facing. For a while after a shot (<see cref="AimedAtWorld"/>) the free look's mob faces the crosshair, the keys strafing.
    /// </summary>
    private (MoveKeys Keys, double Yaw) FreeLookMove(MoveKeys keys, double now)
    {
        if (!_rig.OrbitFreeLook || now <= _aimFacingUntil)
        {
            _bodyYaw = _rig.Yaw;
            return (keys, _rig.Yaw);
        }
        int forward = ((keys & MoveKeys.Forward) != 0 ? 1 : 0) - ((keys & MoveKeys.Back) != 0 ? 1 : 0);
        int right = ((keys & MoveKeys.Right) != 0 ? 1 : 0) - ((keys & MoveKeys.Left) != 0 ? 1 : 0);
        if (forward == 0 && right == 0)
            return (MoveKeys.None, _bodyYaw);
        // the yaw grows to the left (counter-clockwise): a key to the right turns the mob clockwise from the camera's view
        _bodyYaw = Mathf.Wrap(_rig.Yaw + Math.Atan2(-right, forward), -Math.PI, Math.PI);
        return (MoveKeys.Forward, _bodyYaw);
    }
    private int _ownZ = 1;
    private readonly ViewTurn _viewTurn = new();
    private bool _observing; // protocol 51 (DV201): the camera looked through another mob's eyes last frame
    private RenderPose _eyePose; // the drawn pose of the mob the camera looks from, when another (ViewerPosition)
    private bool _cameraEye; // DV382: the mob the camera looked from last frame was a camera eye (seen from a ghost's orbit)
    private CameraMode _modeBeforeObserving;
    private RenderPose _ownPose; // DV917: the own mob's drawn pose this frame (the overmind's eye is not predicted: it aims from here)
    private bool _wasGhost; // DV68: the own mob was a ghost last frame (its camera starts in the orbit, and goes back to the eye in the body)

    // DV68: a ghost's orbit (and a noclip one) passes through walls as the ghost does; any other stays inside the own mob's room.
    private bool OrbitCollides => !_wasGhost && _session?.Prediction.Params.NoClip != true;

    // The dev switch farcam (SightFlags.FarCamera): the camera rises over the walls and ceilings, as it did before it was kept inside the room,
    // every level of the own stack drawn, and it backs off FarCameraReach times as far as the options' farthest.
    // D441: the views that start in the third person (a ghost, the overmind, a camera eye: the AI's, a navigation computer's) always have it.
    private bool OrbitFar => _wasGhost || _cameraEye || _feed?.Replica != null && (_feed.Replica.OwnVision.Sight & SightFlags.FarCamera) != 0;

    private const float FarCameraReach = 10f;

    private bool OrbitInRoom => !OrbitFar && (OrbitCollides || !_ownRoofed);

    // A roof or a floor is over the own tile: with noclip nothing keeps the camera under it, and from above it the roof over the own room is cut away.
    private bool _ownRoofed;

    // DEVIATION(DV1107): dissolve only camera-covered wall turfs along the station AI's own orbit.
    private bool _aiWallCrossing, _aiWallFadeActive, _aiLensObstructed;
    private readonly Vector4[] _aiWallFades = new Vector4[24];
    private readonly Dictionary<Vector3I, float> _aiCrossingWalls = new();
    private readonly HashSet<(int X, int Y, int Z)> _aiWallTargets = new();
    private Func<int, int, int, bool> _aiWallFilter;
    private readonly List<Vector3I> _aiWallKeys = new();

    private static bool AiCameraCovered(ReplicaWorld replica, int x, int y, int z)
        => AiWallCrossing.Covered(replica.StaticChunks, x, y, z);

    private bool CanFadeAiWall(int x, int y, int z)
        => _feed.Replica.SameStack(z, _ownZ) && _map.IsWallCell(x, y, z) && AiCameraCovered(_feed.Replica, x, y, z);

    // Back faces are culled and a ray starting inside a wall has no entry face. Guard the
    // lens itself, never the intervening arm. Only submitted, pick-through fades count.
    private bool AiLensInsideSolid(Vector3 lens)
    {
        var (x, y, z) = AiWallCrossing.LensCell(new(lens.X, lens.Y, lens.Z));
        if (z < 1 || z > _map.Size.Levels || !_feed.Replica.SameStack(z, _ownZ))
            return false;
        return _map.IsWallCell(x, y, z) && !_aiWallKeys.Contains(new Vector3I(x, y, z))
            || _map.InsideDoorLeaf(lens, x, y, z);
    }

    private void UpdateAiWallFade(double delta)
    {
        if (!_aiWallCrossing && !_aiWallFadeActive)
            return;
        _aiWallTargets.Clear();
        Vector3 lens = _rig.Camera.GlobalPosition;
        if (_aiWallCrossing && _rig.Mode == CameraMode.Orbit)
        {
            Vector3 armStart = _rig.OrbitArmStart;
            AiWallCrossing.Collect(new(lens.X, lens.Y, lens.Z), new(armStart.X, armStart.Y, armStart.Z),
                _aiWallFilter ??= CanFadeAiWall, _aiWallTargets);
        }

        _aiWallKeys.Clear();
        _aiWallKeys.AddRange(_aiCrossingWalls.Keys);
        foreach (Vector3I cell in _aiWallKeys)
        {
            if (!_aiWallCrossing || !CanFadeAiWall(cell.X, cell.Y, cell.Z))
                _aiCrossingWalls.Remove(cell);
            else if (!_aiWallTargets.Contains((cell.X, cell.Y, cell.Z)))
            {
                float opacity = Mathf.MoveToward(_aiCrossingWalls[cell], 0, (float)delta * 5);
                if (opacity == 0)
                    _aiCrossingWalls.Remove(cell);
                else
                    _aiCrossingWalls[cell] = opacity;
            }
        }
        foreach (var (x, y, z) in _aiWallTargets)
        {
            var cell = new Vector3I(x, y, z);
            _aiCrossingWalls.TryGetValue(cell, out float fade);
            _aiCrossingWalls[cell] = Mathf.MoveToward(fade, 1, (float)delta * 12);
        }

        int count = 0;
        _aiWallKeys.Clear();
        // A fast move can put the lens in a newly covered wall before it has faded in.
        // Reserve its slot now, even if old fades still occupy the entire shader budget.
        var at = AiWallCrossing.LensCell(new(lens.X, lens.Y, lens.Z));
        var lensCell = new Vector3I(at.X, at.Y, at.Z);
        if (_aiWallTargets.Contains(at))
        {
            _aiCrossingWalls[lensCell] = 1f;
            _aiWallFades[count++] = new Vector4(TileSpace.WorldX(at.X), TileSpace.WorldY(at.Z), TileSpace.WorldZ(at.Y), 1f);
            _aiWallKeys.Add(lensCell);
        }
        foreach (var pair in _aiCrossingWalls)
        {
            if (count == _aiWallFades.Length)
                break;
            Vector3I cell = pair.Key;
            if (cell == lensCell)
                continue;
            _aiWallFades[count++] = new Vector4(TileSpace.WorldX(cell.X), TileSpace.WorldY(cell.Z), TileSpace.WorldZ(cell.Y), pair.Value);
            if (pair.Value >= 0.70f)
                _aiWallKeys.Add(cell);
        }
        _map.SetAiWallFades(_aiWallFades, count);
        _pickWorld.AiFadedWalls = _aiWallKeys.Count > 0 ? _aiWallKeys : null;
        _aiWallFadeActive = count > 0;
    }

    // The third-person camera stays inside the own mob's room: a wall, a full-tile window or a closed opaque door of whatever level of the
    // own stack the point is on stops it, and so do a floor between levels (open space lets it through), a ceiling and the floor under the mob.
    private bool OrbitBlocked(Vector3 p)
    {
        if (!OrbitCollides)
            return false;
        int x = FovMask.Cell(p.X / TileSpace.TileSize + 0.5f), y = FovMask.Cell(-p.Z / TileSpace.TileSize + 0.5f), z = _ownZ;
        float floor = TileSpace.WorldY(z);
        if (OrbitFar) // the far camera: the own level's walls alone stop it, from the floor to the wall's top
            return p.Y >= floor && p.Y <= floor + WorldScale.WallHeight + 0.15f && _feed.Replica.IsOpaque(x, y, z) && _feed.Replica.IsSolid(x, y, z) && _map.IsFilledAt(x, y, z, p);
        while (p.Y >= floor + TileSpace.LevelHeight)
        {
            if (_map.HasCeilingAt(x, y, z))
                return true;
            if (!_map.LevelAbove(z))
                return false; // the open sky over the top level
            if (!_map.OpenBelow(x, y, z + 1))
                return true;
            z++;
            floor += TileSpace.LevelHeight;
        }
        while (p.Y < floor)
        {
            if (!_map.OpenBelow(x, y, z))
                return true;
            z--;
            floor -= TileSpace.LevelHeight;
        }
        return _map.StopsCamera(x, y, z) && _map.IsFilledAt(x, y, z, p);
    }
    private CameraRig _rig;
    private Anomaly.Client.Render.PhotoCamera _photoCamera;

    // DV702: whether the own entity carries a light that is on now (a camera's flash in the hand)
    private bool OwnLit() => _feed.Replica != null && _feed.Replica.TryGet(_feed.OwnEntity, out ReplicaEntity me) && me.Light.On && !me.Light.IsNone;
    private PlaySession _session;
    private PlayOptions _options;
    private HudLayer _hudLayer;
    private ScreenEffectsOverlay _screenEffects; // D290
    private Render.HandsDarkness _handsDarkness;
    private VisorOverlay _visor; // the view through a worn helmet, mask or glasses
    private CompassPanel _compass;
    private Hud.BodyMarker _bodyMarker; // DV54: where a ghost's body lies (protocol version 23)
    private Render.MesonLayer _mesonLayer; // protocol version 31: the turfs of SEE_TURFS (the mesons) through the walls
    private (float R, float G, float B) _lightFloor;
    private Render.ViewBlurLayer _viewBlur; // protocol version 29: the game plane's blur (tg's eye blur) over the 3D view
    private Render.LookLayer _look; // D298: the colour grade, the grain and the vignette, under every 2D layer
    private Render.OutlinePass _outline; // D298: the edge outlines, under the camera
    private Render.EcholocationPass _echoPass; // DV900: the echolocation's view, under the camera
    private readonly Shared.Play.EchoView _echoView = new();
    private bool _echoWasActive;
    private Render.MirrorPass _mirrors; // the live mirror's reflection
    private DevConsolePanel _console;
    private MinimapPanel _minimap;

    // the floating minimap's first top, in HUD tiles: under the action bar's two rows
    private const float MinimapTop = 2.4f;
    private MinimapWindow _minimapWindow; // version 113 (D430): tg's minimap display
    private HudRect _minimapFirstPlace;
    private Label _cameraHint;
    private Tween _cameraHintTween;
    private OptionsPanel _optionsPanel;
    private EscMenu _escMenu; // D282
    private GuidebookWindow _guidebook; // docs/ai/specs/guidebook.md: opened from the Esc menu
    private int _escapeSerial = -1;
    private HudTextLabel _cursorHint; // D282: cursor mode is told on the screen
    private Panel _cursorFrame; // and framed: a white line at the screen's edges
    private Crosshair _crosshair;
    private int _gunSightHits; // DV96: the feed's hit count the crosshair last marked
    private LightLayer _light;
    private GasFog _gasFog;
    private BenchRunner _bench;
    private string _appliedQuality;
    private RenderPreset _appliedGraphics;
    private float _viewDistance = 100f;
    private (float Start, float End, float Share) _fog; // the darkness in the distance as it was last set
    private float _inOpen; // 1 while the camera is in open space, eased
    private readonly DevConsoleModel _consoleModel = new();

    private AutoWalker _walker;
    private HeldDirs _autoWalkHeld;
    private readonly Queue<ScriptedInput> _script = new();
    private readonly Queue<DevCommandRequest> _devScript = new();
    private static readonly Dictionary<string, Key> KeyNames = new();

    private bool _ceiling = true;
    private bool _fullbright;
    private bool _minimapMobs; // D315: the dev trackers on the minimap (the server's minimapmobs)
    private bool _playerMarkersOn; // the dev menu's markers over the players in the world (the same feed)
    private Dev.PlayerMarkers _playerMarkers;
    private bool _names;
    private bool _namesOverHeads; // D443: the dev menu's names over heads; tg draws none, so only an admin's view shows them
    private StatsCorner _statsCorner;
    private bool _ownSeen;
    private string _lastServerText = string.Empty;
    private long _targetUnderCrosshair;

    private double _rateAt;
    private long _rateSent, _rateReceived;
    private double _sentPerSecond, _receivedPerSecond;
    private int _frames;
    private double _startedAt;
    private double _scriptBase; // the time the scripted steps count from: the scene's start, or the map editor's first scene's
    private double _lastFrameAt;
    private long _interactionTicks, _interactionMax;
    private bool _leaving;
    private bool _keepFeed; // D306: the feed goes on to the between rounds screen
    private Action _sceneChange; // the map editor's Play or Stop: the change of the scene, done at the start of the next frame

    public override void _Ready()
    {
        App app = App.Instance;
        _feed = app.Feed;
        app.ScreenshotWhere = () => WhereLine(CultureInfo.InvariantCulture);
#if ANOMALY_EDITOR
        Anomaly.Client.Editor.PreviewTint.Clear(); // (the map editor's preview is its scene's: a round played from it starts with none)
#endif
        if (_feed == null || _feed.Phase != FeedPhase.Playing)
        {
            GD.PrintErr("[anomaly] game: there is no running connection to play on");
            app.GoToConnect(Tx.there_is_no_connection.Text);
            _leaving = true;
            return;
        }

        ClientArgs args = app.Args;
        _options = LoadOptions(args);
        MenuStyle.SetFonts(_options);
        // D119 (revised by the owner, 2026-11-20): the one wall and ceiling height, the server's (protocol 91), before anything is built from it
        // (the meshes, the mounts, the lamps), so the server's shots meet the ceiling this client draws
        float wallHeight = (_feed.Map?.WallHeightMillimetres ?? MapGrid.MinWallHeightMillimetres) / 1000f;
        if (!WorldScale.SetWallHeight(wallHeight))
            GD.PrintErr($"[anomaly] the server's wall height {wallHeight} m is outside {WorldScale.MinWallHeight} to {WorldScale.MaxWallHeight}: keeping {WorldScale.WallHeight} m");
        // D120: the standing eye (read by the camera layer every frame; set once here like the wall height).
        if (!WorldScale.SetEyeHeight(args.EyeHeight ?? _options.EyeHeight))
            GD.PrintErr($"[anomaly] eye height {args.EyeHeight ?? _options.EyeHeight} m is outside {WorldScale.MinEyeHeight} to {WorldScale.MaxEyeHeight}: keeping {WorldScale.EyeHeight} m");
        // D121: the item scale (the planner and the prop shader read it when the world is built).
        if (!WorldScale.SetItemScale(args.ItemScale ?? _options.ItemScale))
            GD.PrintErr($"[anomaly] item scale {args.ItemScale ?? _options.ItemScale} is outside {WorldScale.MinItemScale} to {WorldScale.MaxItemScale}: keeping {WorldScale.ItemScale}");
        // D152 (block windows): windows, grilles and girders as blocks (the planner, the renderer and the pick boxes read it when the world is built).
        WorldScale.SetBlockPieces(_options.BlockWindows);
        WorldLooks.Active = WorldLooks.Parse(FileAccess.FileExists(WorldLooksPath) ? FileAccess.GetFileAsString(WorldLooksPath) : null); // (before the map is planned)
        LoadLightPriorities();
        LoadZoneMaps(); // package 6b: the authored zones of the xenomorph frames, before any mob is drawn
        _map = GetNode<MapRenderer>("Map");
        _map.GlowSwitched = LampGlowSwitched;
        _entities = GetNode<EntityLayer>("Entities");
        _rig = GetNode<CameraRig>("Rig");
        _photoCamera = new Anomaly.Client.Render.PhotoCamera { Name = "PhotoCamera" }; // DV685: the pictures tg's camera takes
        AddChild(_photoCamera);
        // The map draws the tiles and the static props itself (M3 P6, scope 2i); the entity layer keeps the mobs and whatever moves.
        // Both take their pictures from tg's icons through one set of textures.
        var textures = new AppearanceTextures();
        // the map editor looks at a whole station from far above: the model parts too small to be seen from there are not drawn (map-editor.md 5.6)
        Render.ChunkBatch.SmallPartRange = app.Editing ? EditorSmallPartRange : 0f;
        BeginLoading(textures); // the map is built over the next frames under the loading screen, then FinishReady (GameScene.Loading.cs)
    }

    // The rest of the scene, made once its map is built.
    private void FinishReady(AppearanceTextures textures)
    {
        App app = App.Instance;
        ClientArgs args = app.Args;
        _entities.Bind(_feed, textures, _map);
        _entities.Rest = _map.TryRest; // things at rest lie on shelves and table tops (docs/ai/specs/models.md)
        _entities.RestIn = _map.TryRestIn; // DV2024: and in open crates, which take them along
        _entities.OwnVomited += () => _session?.Camera.Heave(_rig.Pitch); // DV1437: the view bows as the own mob throws up
        _entities.LieOn = _map.TryLieOn; // DV127: bodies lie on beds, stretchers and tables
        _entities.RampOn = _map.TryRampOn; // D325: things on the stairs are drawn up the flight (DV370)
        // The map is built: from now on a sheet first drawn mid-game is decoded on a worker thread, not in the frame (IconLibrary.Background).
        IconPrefetch.Start(textures.Library);
        _feed.ServerTextReceived += OnServerText;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"[anomaly] world: {_map.ChunkCount} chunks, {_map.WallCount} walls, {_map.FloorCount} floors, {_map.PropCount} props, {_map.PieceCount} pieces, atlas {_map.AtlasEntries} pictures {_map.AtlasSize.X}x{_map.AtlasSize.Y}, {_map.TileLayers} tile layers in {_map.TilePages} page(s), built in {_map.LoadSeconds:0.00} s, walls and ceiling {WorldScale.WallHeight:0.##} m high, eye {WorldScale.EyeHeight:0.##} m, items at {WorldScale.ItemScale:0.##} of the tile scale"));

        // On a network that is not localhost the server is asked to keep two frames of this player's input queued (scope 2d).
        bool remote = args.SimulatesNetwork || (args.HasConnect && !IsLoopback(args.Host));
        _session = new PlaySession(_feed, _options, remote ? 2 : 1);
        _session.LogLine += line => GD.Print("[anomaly] " + line);
        // The layer asks the pose source once per entity per frame: the predicted own capsule, the others from their samples (IPoseSource).
        _entities.Poses = _session.Poses;
        _map.Poses = _session.Poses; // a model carried along (a pulled closet) glides as the things do (DV67)
        _session.Poses.RampOn = _map.TryRampOn; // DV371: a climb up the flight is no level jump
        // DEVIATION(DV1082): a dead basic mob's picture is turned on its side only when it is taller than wide (PoseSource.DrawnPosture)
        _session.Poses.BindPictures(textures.Compositor, () => _feed.Replica == null ? null : textures.TablesOf(_feed.Replica));
        _fovShadow = FovShadow.Create(this);
        BuildUi(app);
        BuildAudio(); // before the dev menu applies its saved settings to it
        BuildDevUi(textures.Library);

        // D288: the sky is a starfield; the light is P7's layer: the sources as Godot lights, the sun and the light of space on what is open to it (D114's grid as the dev comparison).
        Starfield.Apply(GetNode<WorldEnvironment>("WorldEnvironment").Environment);
        Starfield.AddFlare(this);
        AddChild(_dust = new SpaceDust());
        AddChild(_buildGhost = new BuildGhost { Name = "BuildGhost" }); // D320: the held tool's next build on the aimed tile
        _ghostIcons = textures.Library;
        if (_minimap != null)
            _minimap.Icons = textures.Library; // tg's minimap blips
        if (_minimapWindow != null)
            _minimapWindow.Icons = textures.Library; // tg's minimap display
        AddChild(_shuttleFx = new ShuttleFx { Name = "ShuttleFx", OwnZ = () => _session?.Prediction is { } own ? own.RenderPosition().Item3 : 0 });
        _feed.Spawned += _shuttleFx.OnSpawned;
        Quality.Environment = GetNode<WorldEnvironment>("WorldEnvironment").Environment; // the preset sets its fog (DV62)
        Quality.Entities = _entities; // and whether the mobs cast shadows (D288)
        // The grid's strength and ambient, tuned on MetaStation's pictures (P7 tuned its defaults on a dev room); ANOMALY_LIGHT_STRENGTH and ANOMALY_LIGHT_AMBIENT override them for tuning.
        _light = new LightLayer { Name = "Light", Strength = EnvFloat("ANOMALY_LIGHT_STRENGTH", MetaLightStrength), Ambient = Vector3.One * EnvFloat("ANOMALY_LIGHT_AMBIENT", MetaLightAmbient) };
        _light.Poses = _session.Poses;
        _light.OwnShotsLately = () => _session.Shots.Lately;
        _light.ProneLightOrigin = _entities.ProneLightOrigin;
        _light.PictureLift = _entities.PictureLiftOf;
        _light.LightLayerBox = id => _map != null && _map.TryLightLayerBox(id, out Aabb tube) ? tube : null;
        _light.BlinkingGlows = glows => { if (_map != null) _map.BlinkingGlows(glows); else glows.Clear(); };
        _light.Dynamic = System.Environment.GetEnvironmentVariable("ANOMALY_LIGHT_GRID") != "1"; // ANOMALY_LIGHT_GRID=1: start on the old grid, for side-by-side shots
        // D288's energies, tuned on MetaStation's pictures; ANOMALY_LAMP, ANOMALY_SUN and ANOMALY_SKY override them for tuning
        _light.LampStrength = EnvFloat("ANOMALY_LAMP", _light.LampStrength);
        _light.SunStrength = EnvFloat("ANOMALY_SUN", _light.SunStrength);
        _light.SkyGain = EnvFloat("ANOMALY_SKY", _light.SkyGain);
        _light.HullLight = EnvFloat("ANOMALY_HULL_LIGHT", _light.HullLight);
        _light.FillShare = EnvFloat("ANOMALY_FILL", _light.FillShare);
        AddChild(_light);
        // DV62: the gases in the beams' fog, and the beams tinted by them.
        _gasFog = new GasFog { Name = "GasFog" };
        AddChild(_gasFog);
        _gasFog.Bind(_feed.Replica, _gasLayer, _rig.Camera);
        // DV386: the AI camera net's static over the tiles no camera sees, for a camera eye's viewer (protocol version 78)
        _cameraStatic = new CameraStatic { Name = "CameraStatic" };
        AddChild(_cameraStatic);
        _cameraStatic.Bind(_feed.Replica);
        _light.GasAt = _gasFog.At;
        _light.DoorFaceAt = _map.DoorFaceAt; // a closed door's cell is lit by its sides (DoorCellLight)
        _map.DoorFaceChanged += _light.DoorFaceChanged;
        if (ReplicaHasLightState(_feed.Replica))
            _light.Attach(_feed, _rig.Camera);
        else
        {
            // No grid to light the world: a flat ambient so that the geometry can be seen (a dev fallback; the real light is the grid's).
            GD.Print("[anomaly] light: the replica has no version-3 light state yet (protocol P5): the light grid stays off, flat ambient");
            RenderingServer.GlobalShaderParameterSet(LightGridUniforms.Ambient, new Vector3(0.55f, 0.55f, 0.6f));
        }
        Quality.Occlusion = args.Occlusion ?? true;
        ApplyQuality(args.Quality != null && RenderPreset.TryParse(args.Quality, out RenderPreset forced) ? forced : _options.Graphics);

        _names = args.Names || _options.Dev.NamesOverlay;
        bool played = app.Playing; // a round of the map editor's (GameScene.EditorPlay.cs): the camera's arguments are the editor's, not the round's
        if (args.Camera.HasValue && !played)
            _rig.SetMode(args.Camera.Value);
        else if (app.Editing)
            _rig.SetMode(CameraMode.Free); // the map editor has no player to look through
        _rig.OrbitBlocked = OrbitBlocked;
        if (args.YawDegrees.HasValue && !played)
            _rig.Yaw = Mathf.DegToRad((float)args.YawDegrees.Value);
        if (args.PitchDegrees.HasValue && !played)
            _rig.Pitch = Mathf.DegToRad((float)args.PitchDegrees.Value);
        if (args.AutoWalk)
            _walker = new AutoWalker(args.Seed ?? StableSeed(args.Name));
        // (the map editor's Play and Stop change the scene: its script goes on where it was, App.ScriptStartedAt)
        bool scriptGoesOn = app.HasEditor && app.ScriptStartedAt.HasValue;
        foreach (ScriptedInput step in args.Keys.Skip(scriptGoesOn ? app.ScriptKeysDone : 0))
            _script.Enqueue(step);
        foreach (DevCommandRequest request in args.DevCommands.OrderBy(r => r.AfterSeconds).Skip(scriptGoesOn ? app.ScriptDevDone : 0))
            _devScript.Enqueue(request);
        // The free camera starts above the south edge of the map, looking down at it, unless the arguments say otherwise.
        // (the map editor's camera starts over its map: a small map's world is larger than the map, DV509)
#if ANOMALY_EDITOR
        Vector2 extent = app.Editor is { } open && !played ? new Vector2(open.Document.Width, open.Document.Height) * TileSpace.TileSize : _map.Extent;
#else
        Vector2 extent = _map.Extent;
#endif
        _rig.PlaceFree(new Vector3(extent.X / 2f, 0.62f * extent.X, -extent.Y / 2f + 0.38f * extent.Y));
        if (((args.Camera == CameraMode.Free && !played) || (app.Editing && !args.Camera.HasValue)) && !args.PitchDegrees.HasValue)
            _rig.Pitch = Mathf.DegToRad(-55f);
        if (args.View.HasValue && !played)
        {
            var v = args.View.Value;
            _rig.PlaceFree(new Vector3(TileSpace.WorldX((float)v.X), (float)v.Eye, TileSpace.WorldZ((float)v.Y)));
            _rig.Yaw = Mathf.DegToRad((float)v.Yaw);
            _rig.Pitch = Mathf.DegToRad((float)v.Pitch);
        }

        StartEditor(app, args);
        StartPlayed(app);
        _startedAt = App.NowSeconds;
        _scriptBase = scriptGoesOn ? app.ScriptStartedAt.Value : _startedAt;
        if (app.HasEditor)
            app.ScriptStartedAt = _scriptBase;
        _lastFrameAt = _startedAt;
        _rateAt = _startedAt;
        SetProcessInput(true);
        SetProcessUnhandledInput(true);
        app.SummaryProvider = Summary;
        GD.Print($"[anomaly] game: {_feed.Description}: map {_feed.Map.Width}x{_feed.Map.Height}x{_feed.Map.Levels}, {_feed.Count} entities, own #{_feed.OwnEntity}, camera {_rig.Mode}, input buffer target {(remote ? 2 : 1)}");
    }

    private void BuildUi(App app)
    {
        _viewBlur = new Render.ViewBlurLayer { Name = "ViewBlur" };
        AddChild(_viewBlur);
        _look = new Render.LookLayer { Name = "Look" };
        AddChild(_look);
        _mirrors = new Render.MirrorPass { Name = "Mirrors" };
        AddChild(_mirrors);
        _outline = new Render.OutlinePass { Name = "Outline" };
        _rig.Camera.AddChild(_outline);
        _echoPass = new Render.EcholocationPass { Name = "Echolocation" };
        _rig.Camera.AddChild(_echoPass);
        Quality.AmbientOcclusion = new Render.AmbientOcclusionPass { Name = "AmbientOcclusion" };
        _rig.Camera.AddChild(Quality.AmbientOcclusion);
        // gaps E2a: the weather of the own level (protocol 84), a haze under the camera and its precipitation around it
        var weather = new Render.WeatherView { Name = "Weather" };
        AddChild(weather);
        weather.Bind(_feed, _rig.Camera);
        _mesonLayer = new Render.MesonLayer { Name = "MesonView" };
        AddChild(_mesonLayer);
        BuildPhysicsView();
        // D290: the own mob's burning, toxins, radiation, shock and hits over the 3D view, under every HUD layer (as tg's fullscreens)
        var effects = new CanvasLayer { Name = "ScreenEffectsLayer", Layer = 0 };
        AddChild(effects);
        _screenEffects = new ScreenEffectsOverlay();
        effects.AddChild(_screenEffects);
        _visor = new VisorOverlay();
        effects.AddChild(_visor);
        _handsDarkness = new Render.HandsDarkness { Name = "HandsDarkness" };
        AddChild(_handsDarkness);
        _hudLayer = new HudLayer { Name = "HealthHud", Layer = 2 };
        AddChild(_hudLayer);
        MenuStyle.StyleLayer(_hudLayer);
        // tg's sprites through the same atlas that draws the pictures; without converted icons the flat stand-in shapes.
        IAppearanceTextures textures = app.Textures ?? (IconPaths.Exists && _entities.Textures != null ? _entities.Textures : new PlaceholderTextures());
        _hudLayer.Bind(_feed.Replica, textures, _options);
        // DV741: the HUD's art follows the interface theme, at once when the theme changes
        if (textures is AppearanceTextures themed)
        {
            themed.Library.SheetAlias = HudArt.Sheet;
            _themedTextures = themed;
            InterfaceThemes.Changed += ForgetHudArt;
        }
        _hudLayer.DamageTaken += () =>
        {
            _session.Camera.AddShake(0.035f, 0.25f);
            _screenEffects.Hit();
            // slice 4A: the Tab inventory closes when the player takes damage, unless the player types or a window needs the pointer
            if (_hudLayer.HumanHud && TabInventory.CloseOnDamage(true, InventoryShown, KeyboardTaken, WindowsOpen || PanelsOpen || DevMenuHasMouse))
                SetView((false, false)); // DV694: the inventory overlay closes, back to the view; Tab's cursor mode alone stays
        };

        var ui = new CanvasLayer { Name = "Ui", Layer = 3 };
        AddChild(ui);
        MenuStyle.StyleLayer(ui);
        _interfaceLayers.Add(ui);
        _bodyMarker = new Hud.BodyMarker { Name = "BodyMarker" };
        ui.AddChild(_bodyMarker);
        _bodyMarker.Bind((textures as AppearanceTextures)?.Library);
        _focusView = new Hud.AnatomicalFocusView { Name = "AnatomicalFocus" }; // ui-overhaul.md section 20
        ui.AddChild(_focusView);
        _crosshair = new Crosshair();
        _crosshair.SetScale(_options.CrosshairScalePercent / 100f);
        ui.AddChild(_crosshair);
        _cameraHint = new Label { Name = "CameraHint", Modulate = new Color(1, 1, 1, 0), MouseFilter = Control.MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        _cameraHint.AddThemeColorOverride("font_outline_color", Colors.Black);
        _cameraHint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _cameraHint.OffsetTop = 40;
        _cameraHint.GrowHorizontal = Control.GrowDirection.Both;
        ui.AddChild(_cameraHint);
        // D315: the minimap
        _minimap = new MinimapPanel();
        ui.AddChild(_minimap);
        var minimapChrome = new WindowChrome(_minimap, "minimap", _options, SaveOptions);
        _minimap.Bind(_options, minimapChrome, SaveOptions);
        _minimap.Icons = _ghostIcons; // tg's minimap blips (null until the icons are loaded, which set it then)
        // under the two rows of action buttons (DV1716; HUD tiles from the top, which grow with the screen and the HUD scale) until the player drags it;
        // its place keeps its share of the screen, the panel sizes and scales itself
        Vector2 screen = GetViewport().GetVisibleRect().Size;
        float tile = _options.HudMetricsAt(screen.X, screen.Y).Tile;
        minimapChrome.Place(new Vector2(0.25f, MinimapTop) * tile, Vector2.One * MinimapPanel.Side);
        // the size the panel gives itself there (MinimapPanel.Follow), for the stat panel's first place under it
        float minimapSide = MinimapPanel.Side * _options.MinimapSizePercent / 100f * screen.Y / 1080f;
        _minimapFirstPlace = new HudRect(0.25f * tile, MinimapTop * tile, minimapSide, minimapSide);
        _compass = new CompassPanel();
        ui.AddChild(_compass);
        _compass.Bind(_options, new WindowChrome(_compass, "compass", _options, SaveOptions));
        _minimapWindow = new MinimapWindow();
        _minimapWindow.Bind(ui, _options, SaveOptions);
        _minimapWindow.Icons = _ghostIcons; // tg's sprites (null until the icons are loaded, which set it then)
        _console = new DevConsolePanel();
        ui.AddChild(_console);
        _console.Bind(_consoleModel, () => _options.Bindings, new WindowChrome(_console, "dev_console", _options, SaveOptions));
        _console.Submitted += OnConsoleSubmitted;
        _consoleModel.Interface = InterfaceCommand;
        _consoleModel.UiKey = () => KeyChips.KeyOf(_options.Bindings, PlayAction.HideInterface);
        _optionsPanel = new OptionsPanel();
        ui.AddChild(_optionsPanel);
        _optionsPanel.Bind(_options, new WindowChrome(_optionsPanel, "settings", _options, SaveOptions));
        _optionsPanel.PreviewMap = () => !_leaving && !_interfaceHiddenNow && _cover == null && !EditorOn
            && _feed?.Phase == FeedPhase.Playing && !InLobby ? _minimap.VisibleMap(_viewLevel) : default;
        _optionsPanel.DockMapHeightChanged += _hudLayer.SetMapHeightFromSettings;
        _hudLayer.DockFitChanged += _optionsPanel.SetDockFallback;
        _optionsPanel.Changed += OnOptionsChanged;
        _optionsPanel.ResetRequested += ResetSettings;
        _optionsPanel.AchievementSoundTested += TestAchievementSound;
        _optionsPanel.PlayerInfo = () => _feed?.PlayerInfo; // chat.md 7.3: the character filter's names and the automatic entry's words
        _optionsPanel.HighlightsApplied += RehighlightChat;
        InterfaceThemes.Current = _options.Theme; // DV740: the saved theme, for every surface that follows it
        ApplyDevUiScale();
        ApplyFrameRate();
        BuildInteractionUi(ui, textures);
        BuildSpeechUi(ui, (textures as AppearanceTextures)?.Library);
        BuildTextToSpeech();
        BuildChatWindow(ui);
        ApplyKeyHints();
        BuildEmoteWheel(ui);
        BuildActionsMenu(ui); // ui-overhaul.md section 15: the actions menu (K) and the top-left row's states and keys
        BuildEscMenu();
    }

    // D282: Esc's menu and the Settings window, over every other layer.
    private void BuildEscMenu()
    {
        var layer = new CanvasLayer { Name = "Menu", Layer = 10 };
        AddChild(layer);
        _menuLayer = layer;
        MenuStyle.StyleLayer(layer);
        _optionsPanel.Reparent(layer); // the Settings window opens over the lobby and the tgui windows, under the menu
        _console.Reparent(layer); // the owner (2026-11-02): the dev console over every window, the chat too
        _guidebook = new GuidebookWindow(); // over the game and Settings, under the Esc menu
        layer.AddChild(_guidebook);
        _guidebook.Bind(_options, new WindowChrome(_guidebook, "guidebook", _options, SaveOptions), () => _optionsPanel.DescribedSettings(), SaveOptions);
        _escMenu = new EscMenu();
        layer.AddChild(_escMenu);
        _escMenu.Build((path, loop) => _sound?.Library?.Get(path, loop), _options.Sizes);
        _optionsPanel.Changed += _escMenu.RefreshMenuText;
        _escMenu.Act = (action, parameters) => _session?.UiAct(Limits.EscapeMenuUiWindow, action, parameters);
        _escMenu.Settings = () => _optionsPanel.Visible = true;
        _escMenu.Guidebook = () => _guidebook.Open();
        _escMenu.QuitText = App.Instance.Playing ? Tx.back_to_the_editor.Text : null;
        _escMenu.Quit = () =>
        {
            if (App.Instance.Playing)
                StopPlay(null); // the map editor's Play: the game is left for the editor, not the program
            else
                App.Instance.Quit(0);
        };
        _escMenu.Vote = () => _session?.Topic(HtmlText.VoteCommand); // DV364
        _escMenu.WindowScale = () => _options.WindowScaleFor(GetViewport().GetVisibleRect().Size.Y);
        _escMenu.SendBugReport = report => _session?.BugReport(report) == true;
        _escMenu.ClientInfo = BugReportClientInfo;
        _cursorFrame = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        var frameLine = new StyleBoxFlat { DrawCenter = false, BorderColor = new Color(1, 1, 1, 0.8f) };
        frameLine.SetBorderWidthAll(1);
        _cursorFrame.AddThemeStyleboxOverride("panel", frameLine);
        _cursorFrame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_cursorFrame);
        _cursorHint = new HudTextLabel { Visible = false };
        _cursorHint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _cursorHint.GrowHorizontal = Control.GrowDirection.Both; // centred on the screen as its text grows
        _cursorHint.OffsetTop = 8;
        layer.AddChild(_cursorHint);
        _lobbyCorner = _escMenu.LobbyCorner();
        _lobbyCorner.Visible = false;
        layer.AddChild(_lobbyCorner);
    }

    // A bug report's client lines: the build, the machine, and the view as the arguments --camera and --view take it, so the
    // report's frame can be looked at again (the Esc menu stops the camera, so it is the view the screenshot shows).
    private string BugReportClientInfo()
    {
        string[] driver = OS.GetVideoAdapterDriverInfo();
        long memory = OS.GetMemoryInfo()["physical"].AsInt64();
        string view = "none";
        if (_rig.Camera != null)
        {
            Vector3 eye = _rig.Camera.GlobalPosition;
            view = string.Create(CultureInfo.InvariantCulture,
                $"{_rig.Mode}, --view {eye.X / TileSpace.TileSize + 0.5f:0.00},{-eye.Z / TileSpace.TileSize + 0.5f:0.00},{eye.Y:0.00},{Mathf.RadToDeg(_rig.Yaw):0.0},{Mathf.RadToDeg(_rig.Pitch):0.0}");
        }
        return string.Create(CultureInfo.InvariantCulture,
            $"Version: {BuildInfo.Display}\nOS: {OS.GetName()} {OS.GetVersion()}\nCPU: {OS.GetProcessorName()} ({OS.GetProcessorCount()} threads)\n"
            + $"RAM: {(memory > 0 ? $"{memory / (1024.0 * 1024 * 1024):0.0} GB" : "unknown")}\n"
            + $"GPU: {RenderingServer.GetVideoAdapterName()} ({RenderingServer.GetVideoAdapterVendor()}, {RenderingServer.GetVideoAdapterApiVersion()}, driver {(driver.Length > 1 ? driver[1] : "unknown")})\n"
            + $"Renderer: {RenderingServer.GetCurrentRenderingDriverName()}, {RenderingServer.GetCurrentRenderingMethod()}\n"
            + $"FPS: {Engine.GetFramesPerSecond():0}, screen {DisplayServer.ScreenGetRefreshRate():0} Hz\n"
            + $"Preset: {_appliedQuality}\nWindow: {DisplayServer.WindowGetSize()}\nView: {view}");
    }

    private Control _lobbyCorner; // D283: the lobby's Change Log, Bug Report and Exit

    private void ToggleEscMenu()
    {
        if (InLobby && !_escMenu.IsOpen)
            return; // D283: the lobby has no Esc menu, its gear button opens Settings
        if (_escMenu.IsOpen)
            _escMenu.Close();
        else
            _escMenu.Open();
    }

    /// <summary>D282: a panel over the game holds the keys and the pointer (the menu, the options, the dev console).</summary>
    private OpenPanels Panels => (_escMenu.IsOpen ? OpenPanels.EscMenu : 0) | (_optionsPanel.IsOpen ? OpenPanels.Options : 0) | (_console.IsOpen ? OpenPanels.Console : 0)
        | (GuidebookOpen ? OpenPanels.Guidebook : 0) | (_minimapWindow?.Visible == true ? OpenPanels.MinimapWindow : 0);
    private bool PanelsOpen => PanelGate.HoldsKeys(Panels); // a panel that takes the keys (and the pointer)
    private bool PointerPanelsOpen => PanelGate.HoldsPointer(Panels); // also tg's minimap display, drawn on with the pointer while the player walks

    private bool GuidebookOpen => _guidebook?.IsOpen == true;

    // D282: the one place the pointer is freed and captured (MouseOwner); a scripted run leaves the mouse alone.
    private void SyncMouse()
    {
        if (App.Instance.Args.Automated || DisplayServer.GetName() == "headless" || !GetWindow().HasFocus())
            return;
        // the map editor: the pointer is free but while the right mouse button turns the view
        Input.MouseModeEnum want = (EditorOn ? !_editorLooking : _mouse.Free(PointerPanelsOpen || DevMenuHasMouse || _things.IsOpen || _heldList)) ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        if (Input.MouseMode != want)
            Input.MouseMode = want;
    }

    // DV741: the pictures drawn from the old sheets go, and the next frame draws them from the theme's
    private AppearanceTextures _themedTextures;

    private void ForgetHudArt()
    {
        _themedTextures?.Clear();
        _hudLayer?.ForgetArt();
        _tguiHost?.ForgetIcons();
    }

    public override void _ExitTree()
    {
        InterfaceThemes.Changed -= ForgetHudArt;
        if (_themedTextures != null)
            _themedTextures.Library.SheetAlias = null; // the app's shared textures read every sheet as named outside a round
        App.Instance.VersionTagWidth = 0f;
        App.Instance.VersionTagInset = Vector2.Zero;
        App.Instance.HudTextScale = null; // the version tag goes back to the screen's own size
        App.Instance.ScreenshotWhere = null;
        _playJoining?.Dispose(); // a round the map editor was starting
        _playStarting?.Dispose();
        TeardownInteraction();
        TeardownSpeech();
        TeardownSpeechToText();
        TeardownTextToSpeech();
        TeardownChatTranslation();
        TeardownDev();
        _session?.Dispose();
        // The statics would hold this scene's world (its decoded sheets) until the next scene finishes building its own.
        if (Quality.Entities == _entities)
            Quality.Entities = null;
        if (!IsInstanceValid(Quality.AmbientOcclusion) || IsAncestorOf(Quality.AmbientOcclusion))
            Quality.AmbientOcclusion = null;
        ChatText.Pictures = null;
        if (_feed != null)
        {
            _feed.ServerTextReceived -= OnServerText;
            if (_shuttleFx != null)
                _feed.Spawned -= _shuttleFx.OnSpawned; // the between rounds screen keeps the feed, and its next round spawns
        }
        // The feed belongs to the game from the hand-over on: leaving the scene (or the program) leaves the server, unless the
        // between rounds screen takes it on (D306).
        if (_feed != null && !_keepFeed)
        {
            _feed.Disconnect();
            (_feed as IDisposable)?.Dispose();
        }
    }

    private ShuttleFx _shuttleFx;
    private SpaceDust _dust;
    private double _hyperspaceCheck;
    private Vector3? _hyperspaceFlow;
    private (int MinX, int MinY, int MaxX, int MaxY, int Z)? _hyperspaceShip;

    // Tiles past the own ship's hull the view still reaches in hyperspace: tg keeps SHUTTLE_TRANSIT_BORDER (16) of transit around each
    // ship, so another ship on the reserved level is 32 tiles or more away
    private const int HyperspaceViewMargin = 6;

    // tg's parallax streams while the own area is in transit; here the hyperspace tunnel (D300) shows when the own ship has tg's transit tiles around it
    private void StepHyperspaceSky(double delta)
    {
        if ((_hyperspaceCheck -= delta) <= 0 && _feed.Replica is { } replica && _session?.Prediction is { } own)
        {
            _hyperspaceCheck = 0.5;
            (float x, float y, int z) = own.RenderPosition();
            Func<int, int, string> turfAt = (cx, cy) => replica.TurfTypes.ElementAtOrDefault(replica.TurfTypeIndexAt(cx, cy, z));
            System.Numerics.Vector3? flow = HyperspaceSky.Flow((int)x, (int)y, turfAt);
            _hyperspaceFlow = flow is { } f ? new Vector3(f.X, f.Y, f.Z) : null;
            _hyperspaceShip = flow.HasValue && HyperspaceSky.ShipBounds((int)x, (int)y, turfAt) is var b ? (b.MinX, b.MinY, b.MaxX, b.MaxY, z) : null;
        }
        Starfield.SetHyperspace(_hyperspaceFlow, delta);
        if (_feed.Replica is { } world && _session?.Prediction is { } me)
        {
            int z = me.RenderPosition().Item3;
            _shuttleFx.StepJets(_hyperspaceFlow, world, z, (cx, cy) => world.TurfTypes.ElementAtOrDefault(world.TurfTypeIndexAt(cx, cy, z)), delta);
        }
    }

    public override void _Process(double delta)
    {
        if (StepBuild())
            return;
        UpdateInterfaceVisibility();
        Dev.FrameProbe.BeginFrame();
        Dev.FrameProbe.Record();
        if (_sceneChange is { } change && !_leaving)
        {
            // the map editor's Play or Stop, asked for in the middle of the last frame or by a key: the scene is left here, where nothing of it is half done
            _sceneChange = null;
            _leaving = true;
            change();
            return;
        }
        if (_leaving || _feed == null)
            return;
        using var probeAll = Dev.FrameProbe.Scope("GameScene");
        double now = App.NowSeconds;
        double dt = Math.Max(0, now - _lastFrameAt);
        _lastFrameAt = now;
        _frames++;
        OpenFirstSetup();

        if (_cover == null) // (the script's clock stands while the loading screen is up: GameScene.Loading.cs)
            RunScript(now);
        // a mouse press another part of the interface took (the dev menu) cancels a lone modifier too; one whose release went elsewhere is dropped
        _modifierTap.Frame((long)Input.GetMouseButtonMask(), _modifierTap.Waiting is string waiting && Enum.TryParse(waiting, out Key held) && Input.IsPhysicalKeyPressed(held), dt);
        _session?.ReleaseLetGo(HeldKeyDown); // a held keybinding whose release went to a panel, the free camera or another window: released now
        // the keys are polled, so a field of the dev menu being typed in (ImGui's) is a UI that holds them too
        bool uiOpen = PanelsOpen || _imgui?.WantsText == true || _tguiHost?.Typing == true || ChatTyping;
        MoveKeys keys = _rig.Mode == CameraMode.Free || uiOpen ? MoveKeys.None : (_walker != null ? WalkerKeys(now) : ReadMoveKeys());
        keys = LensMovement(keys, uiOpen, now);
        bool controlling = _rig.Mode != CameraMode.Free && !uiOpen;
        if (_feed.Replica is { } turnReplica && turnReplica.Own.HasMotion && !_session.Ghosting) // DV703: Turn around turns the own view
        {
            MotionParams turnAsk = turnReplica.Own.Params;
            float turned = (float)_viewTurn.Step(turnAsk.TurnSeq, turnAsk.TurnYaw, _rig.Yaw, dt);
            if (turned != _rig.Yaw)
                _rig.Yaw = (float)(_bodyYaw = turned); // the free look's body turns with it
        }
        // One who flies goes where the view looks; the third person's camera looks down on them by itself. The eye of the AI or the blob, looked at from far above, stays on its level.
        double steep = _rig.Mode != CameraMode.Orbit ? _rig.Pitch : _cameraEye || _session.Overmind ? Math.Max(0f, _rig.Pitch) : MoveWish.ThirdPersonPitch(_rig.Pitch);
        var flight = new FlightKeys(keys | ReadFlightKeys(), _rig.Yaw, steep);
        (MoveKeys moveKeys, double facing) = FreeLookMove(keys, now);
        _entities.OwnMoving = moveKeys != MoveKeys.None;
        using (Dev.FrameProbe.Scope("GameScene/session.Frame"))
            _session.Frame(now, moveKeys, facing, controlling, flight);
        ApplyMapLook();
        PollServerFiles(); // DV1070, DV1072: an internet sound to play, a file prompt to open
        while (_feed.TryTakePhotoRequest(out PhotoRequestMessage photo)) // DV685: a picture this client's camera took, rendered from the own eye
            _photoCamera.Take(photo, _rig.Camera, _feed.SendPhoto, OwnLit);
        Starfield.SetSun(EditorOn ? EditorSunAzimuth(_feed.Replica?.SunAzimuth ?? float.NaN) : _feed.Replica?.SunAzimuth ?? float.NaN, dt); // tg's SSsun, moved once a minute
        bool ashen = _feed.Replica?.IsNoParallax(_ownZ) == true; // D305: Lavaland's own sky (the own or the watched mob's level, last frame's)
        Starfield.SetAshen(ashen);
        if (_light != null)
        {
            _light.SunDirection = Starfield.SunDirection; // D288: the sun's light comes from the sun the sky draws
            _light.Ashen = ashen;
        }
        Starfield.SetMoon((_feed.Replica?.Tick ?? 0) / 20.0); // 20 ticks a second
        StepHyperspaceSky(delta);
        Starfield.UpdateFlare(_rig.Mode);
#if ANOMALY_EDITOR
        if (App.Instance.Play is { } round && (_feed.Phase is FeedPhase.BetweenRounds or FeedPhase.Closed || round.Over))
        {
            // the map editor's Play: a round that ended by itself goes back to the editor, which says why
            StopPlay(round.Failure ?? (_feed.Phase == FeedPhase.Closed ? "The round's connection ended: " + _feed.CloseReason : "The round ended."));
            return;
        }
#endif
        if (_feed.Phase == FeedPhase.BetweenRounds)
        {
            // D306: tg's world/Reboot ended the round: the connection waits on the host's lobby for the next one
            GD.Print("[anomaly] the round has ended: waiting for the next one");
            _sound?.CarryOver(GetTree().Root); // the round-end song plays on over the screen between the rounds
            _leaving = true;
            _keepFeed = true;
            App.Instance.GoToBetweenRounds();
            return;
        }
        if (_feed.Phase == FeedPhase.Closed)
        {
            // M3 I1c: the server closed the session or the connection dropped. A scripted run keeps its exit code (1); an interactive one goes back to
            // the connect screen with the server's reason on it and the name and the address filled in (App.LastTarget), where one click takes the
            // character back with the kept reconnect token. The reason is logged either way.
            ConnectionLoss loss = ConnectionLoss.Of(App.Instance.Args, DisplayServer.GetName() == "headless", _feed.CloseReason, duringGame: true);
            GD.PrintErr(loss.LogLine);
            _leaving = true;
            if (loss.Quit)
            {
                App.Instance.Quit(loss.ExitCode);
                return;
            }
            App.Instance.GoToConnect(loss.Notice, _feed.CloseCode);
            return;
        }

        // D160 (the owner, 2026-10-19): a ghost is seen in the third person's free look by default (the camera turns around the ghost, the
        // ghost flies the way the keys point from the camera), the view key switching it to the first person and back; back in the body the
        // view is the eye again. A ghost's orbit looks down through the station, its ceilings off.
        bool ghost = _session.Ghosting || _session.Overmind; // DV917: the overmind's eye is seen as a ghost is
        if (ghost != _wasGhost)
        {
            _wasGhost = ghost;
            if (_rig.Mode != CameraMode.Free)
            {
                _bodyYaw = _rig.Yaw;
                _rig.SetMode(ghost ? CameraMode.Orbit : CameraMode.FirstPerson);
            }
        }
        // The third-person view looks down through the station from above the walls; turned level, its camera is under them and sees the
        // ceilings as the first person does (last frame's camera: this frame's is placed below).
        // DV382: a camera eye is seen as a ghost is, from its orbit through the station, its ceilings off
        bool ghostView = ghost || _cameraEye;
        // a camera that stays inside the room (OrbitBlocked) sees the ceilings as the first person does, also over a tall room's upper level
        bool orbitUnder = _rig.Mode == CameraMode.Orbit && !ghostView && (OrbitInRoom || _rig.GlobalPosition.Y < TileSpace.WorldY(_ownZ) + WorldScale.WallHeight - 0.02f);
        // (the map editor's camera, flown under the walls into a room, sees the room as a player does: with its ceiling)
        bool ceilingShown = (_ceiling || !DevAccessAllowed) && (_rig.Mode == CameraMode.FirstPerson || orbitUnder || EditorOn && EditorUnder || App.Instance.Args.ShowCeiling);
        _map.SetCeilingVisible(ceilingShown);
        // the roof and the underside: with the ceilings in the game (the third person's view from above sees into the rooms), by the Hull switch in the editor
        _map.SetHullVisible(EditorOn ? _editorHullOn : ceilingShown);
        // the far camera looks into every room of its own level: a one-level room's ceiling is the floor of the level above, cut with the ceilings
        _map.SetFloorsAbove(_rig.Mode == CameraMode.Orbit && (OrbitFar || !OrbitCollides) && !EditorOn && !ceilingShown ? TileSpace.WorldY(_ownZ) + WorldScale.WallHeight * 0.5f : 1e9f);
        _map.RenderTick = _session.RenderTick; // M4v: the static props' animate() chains play at the entities' render tick
        using (Dev.FrameProbe.Scope("GameScene/map.Update"))
            _map.Update(dt, _session?.RenderTick ?? double.NaN);
        // D444: the preset's draw distance is for walking about, the third-person view's too, a ghost's and a camera eye's far camera included (it
        // hangs back from the eye by its orbit); past it nothing is drawn. The free camera (inspection, screenshots) sees the whole map.
        if (_bench == null && _rig.Camera != null)
            _rig.Camera.Far = _rig.Mode == CameraMode.FirstPerson ? ScopeZoom.FarPlane(_viewDistance, _scopeZoom) // D361: a zoomed view sees further (last frame's zoom)
                : _rig.Mode == CameraMode.Orbit ? _viewDistance + _rig.OrbitDistance + CameraRig.OrbitAimLead
                : Math.Max(_viewDistance, 700f);
        // the owner (2026-11-02): in hyperspace the view ends a little past the own ship, so the other ships and their gas on the
        // reserved level do not show through the tunnel (the sky is not clipped)
        if (_bench == null && _rig.Camera != null && _hyperspaceShip is { } ship && _rig.Mode != CameraMode.Free)
        {
            Vector3 lens = _rig.Camera.GlobalPosition;
            float reach = 0f;
            foreach (int cx in new[] { ship.MinX - HyperspaceViewMargin, ship.MaxX + HyperspaceViewMargin })
                foreach (int cy in new[] { ship.MinY - HyperspaceViewMargin, ship.MaxY + HyperspaceViewMargin })
                    reach = Math.Max(reach, lens.DistanceTo(new Vector3(TileSpace.WorldX(cx), TileSpace.WorldY(ship.Z), TileSpace.WorldZ(cy))));
            _rig.Camera.Far = Math.Min(_rig.Camera.Far, reach);
        }
        if (_bench != null)
        {
            _bench.Frame(now);
            if (_bench.Finished)
            {
                App.Instance.Quit(0);
                return;
            }
        }
        long own = _feed.OwnEntity;
        RenderPose pose = default;
        bool hasOwn = false;
        float standHeight = 0f;
        if (own != 0 && _feed.Replica.TryGet(own, out ReplicaEntity ownEntity) && _session.Poses.TryGetPose(ownEntity, out pose))
        {
            hasOwn = true;
            _ownSeen = true;
            _ownPose = pose;
            // (the eye is over the feet, wherever they are: up the stairs, on a table, in a fall, in flight)
            // DEVIATION(DV890): carried over the shoulders or on a back, the eye rises with the body drawn on the carrier (whose spot the pose is)
            if (_entities != null && _entities.TryRiderLift(own, out float riderLift))
                standHeight = Math.Max(0f, riderLift);
            // DEVIATION(DV154): on a table or a crate under a ceiling the eye is the drawn body's, which ends there
            else if (pose.OnFeet && pose.Rise > 0f && !PostureBits.IsLying(pose.Posture)
                && BodyEyes.StaysUnderCeilings(ownEntity, (byte)(pose.Posture | ownEntity.State.Posture))
                && BodyEyes.Covered(_feed.Replica, (int)Math.Round(pose.X), (int)Math.Round(pose.Y), pose.Z))
            {
                float ownEye = OwnBodyEye(own, false, pose) ?? CameraLayer.StandingEye;
                (float share, float sink) = BodyEyes.CeilingFit(_bodyTop * _bodySize, BodyEyes.TallOf(ownEntity.State), pose.Rise, !ownEntity.FlightAt(_session.RenderTick).IsMoving, covered: true);
                standHeight = BodyEyes.RiseOn(pose.Rise - sink, ownEye, share, true) - pose.Rise;
            }
            // DV127: lying on a bed or a table the eye rises with the body drawn on its top (EntityLayer's LieOn)
            else if (PostureBits.IsLying(pose.Posture) && _session.Poses.DrawnMount(ownEntity)?.IsMob() != true
                && PlayerSpritePose.SupportCell(ownEntity.TypePath, ownEntity.State, pose, ownEntity.FlightAt(_session.RenderTick)) is { } lieCell
                && _map.TryLieOn(lieCell.X, lieCell.Y, lieCell.Z, out float lie))
                standHeight = pose.OnFeet ? Math.Max(0f, lie - Math.Max(0f, pose.Rise)) : lie;
            // a stool's sitter (chair.dm:336): the eye rises with the body its pixel_z raises
            if (_entities != null)
                standHeight += _entities.SeatLiftOf(own);
        }
        else if (own != 0 && _session.Predicting)
        {
            // In a locker (or any container) the own mob is no entity (ReplicatedFields.IsEntity: on a turf only), but the
            // private block still carries its capsule, kept on the container's turf (LocomotionSeam.Follow): the eye stays
            // there, as tg's view centres on the mob's turf, instead of falling to the map's corner.
            (float x, float y, int z) = _session.Prediction.RenderPosition(out float feetAt);
            pose = new RenderPose(x, y, z, 0, MoveWish.YawByte(_session.Prediction.Yaw), 0, feetAt, OnFeet: true);
            hasOwn = true;
        }

        // M10x slice C (protocol 51): tg's do_observe made client.eye another mob: the camera is that mob's first person view
        // DEVIATION(DV201): at its drawn position and eye height, turned to its replicated yaw, level; the observer's mouse does not turn it
        long eye = _feed.Replica.EyeEntity;
        RenderPose eyePose = default;
        ReplicaEntity eyeEntity = null;
        bool observing = ObserverVision.Observing(own, eye, eye != 0 && _feed.Replica.TryGet(eye, out eyeEntity) && _session.Poses.TryGetPose(eyeEntity, out eyePose));
        // DEVIATION(DV382): a camera eye (a navigation computer's) is seen from a ghost's orbit, turned by the mouse, the keys moving it the
        // way they point from the camera
        bool cameraEye = observing && ObserverVision.IsCameraEye(eyeEntity.TypePath);
        // DV386: keep the guard active even when blinded, zoomed out or both picture options are off.
        bool aiView = cameraEye && !ghost && !EditorOn && _feed.Replica.TryGet(own, out ReplicaEntity aiOwner)
            && AiWallCrossing.MainEye(aiOwner.TypePath, eyeEntity.TypePath, false);
        bool stationAiEye = aiView && (_feed.Replica.OwnVision.Sight & SightFlags.Blind) == 0;
        if (observing != _observing || cameraEye != _cameraEye)
        {
            if (observing && !_observing)
                _modeBeforeObserving = _rig.Mode;
            _observing = observing;
            _cameraEye = cameraEye;
            if (cameraEye)
            {
                _bodyYaw = _rig.Yaw;
                _rig.SetMode(CameraMode.Orbit);
            }
            else if (observing)
                _rig.SetMode(CameraMode.FirstPerson);
            else
                _rig.SetMode(_modeBeforeObserving);
        }
        if (_aiWallFadeActive && (!stationAiEye || _eyePose.Z != eyePose.Z
            || new Vector2(_eyePose.X - eyePose.X, _eyePose.Y - eyePose.Y).LengthSquared() > 6.25f))
            _aiCrossingWalls.Clear();
        _eyePose = eyePose;
        bool throughLens = UpdateLens(own, cameraEye && !ghost);
        _map.SetMainLens(throughLens ? _lensView.Camera : 0);
        if (observing)
        {
            pose = eyePose;
            hasOwn = true;
            standHeight = 0f;
        }

        // Third-person play: what the own mob cannot see is shaded and not drawn (not for a ghost, nor in the free camera).
        _ownZ = pose.Z;
        (int ownX, int ownY) = ((int)Math.Round(pose.X), (int)Math.Round(pose.Y));
        _ownRoofed = hasOwn && (_map.HasCeilingAt(ownX, ownY, _ownZ) || _map.LevelAbove(_ownZ) && !_map.OpenBelow(ownX, ownY, _ownZ + 1));
        _fovOn = _rig.Mode == CameraMode.Orbit && hasOwn && !ghost && !cameraEye && _options.ThirdPersonFov;
        StepPlumbingMarkers(pose, hasOwn && !ghost);
        // the light and the gas fog are the own level's, whatever height the camera hangs at (third person and the free camera rise above the walls, a level's height);
        // they are built at the end of _Ready, and a frame can come before
        if (_light != null)
        {
            _light.OwnBeamFromBody = _rig.Mode == CameraMode.Orbit && hasOwn && !ghost && !cameraEye;
            // the free camera's own level (its height), and that of one who flies: its eye is on the next level before its feet; the map editor's camera hangs far above the
            // level it edits
            bool byCamera = _rig.Mode == CameraMode.Free || _rig.Mode == CameraMode.FirstPerson && _session.Prediction.Flies;
            _light.ViewLevel = EditorOn ? _editorLevel : hasOwn && !byCamera ? pose.Z : 0;
            _light.Fullbright = _fullbright;
            if (_gasFog != null)
                _gasFog.ViewLevel = _light.ViewLevel;
        }
        if (_gasLayer != null)
            _gasLayer.Sight = _fovOn ? _fov : null;
        if (_fovOn)
            _fov.Update(_feed.Replica.IsOpaque, pose.X, pose.Y, pose.Z);
        _fovShadow.Apply(_fovOn ? _fov : null, 1f);
        // in the game every level is drawn, in the third person too (roofs in its way are cut by SetFloorsAbove)
        // (the map editor: the levels above the edited one, unless it shows them, and the levels that are no part of its stack)
        _hideAbove = EditorOn ? EditorHideAbove : 0;
        UpdateOtherEyes(EditorOn ? 0 : hasOwn ? (int)pose.Z : 0);
        _map.SetSight(_fovOn ? _fov : null, EditorOn ? _editorLevel : hasOwn ? pose.Z : 0, _hideAbove, _otherEyes, _otherEyesKey);
        if (_light != null)
            _light.OtherEyes = _otherEyes;
        if (_light != null)
            _light.LevelsAboveHidden = _hideAbove != 0;
        // the things of the own level's stack only, as the map draws them: a server without interest sends every level's (Lavaland's mobs hung over the station);
        // the third-person sight is the own level's mask laid over every level of the stack, as MapRenderer.SetSight lays it (a mob seen down through open space)
        _viewLevel = hasOwn ? (int)pose.Z : 0;
        _gasLayer?.ShowLevels(EditorOn ? 0 : _viewLevel, _hideAbove);
        _entities.InSight = EditorOn ? _editorInSight ??= (_, _, z) => EditorLevelShown(z) : _viewLevel != 0 || _hideAbove != 0 || _fovOn ? _inView ??= (x, y, z) =>
            (_viewLevel == 0 || (_feed?.Replica?.SameStack(z, _viewLevel) ?? true)) && (_hideAbove == 0 || z <= _hideAbove) && (!_fovOn || _fov.PointVisible(x, y, _fov.Z))
            : null;
        _entities.InMapView = _otherEyes.Count == 0 ? null : _inOtherEye ??= (x, y, z) =>
        {
            foreach (MapViewSight.Eye eye in _otherEyes)
                if (eye.Sees(x, y, z))
                    return true;
            return false;
        };
        _entities.SeeMobs = hasOwn && !observing && ObserverVision.SeesMobs(_feed.Replica?.OwnVision ?? VisionState.Normal, ghost,
            _feed.Replica.TryGet(own, out ReplicaEntity seer) ? seer.State.Posture : (byte)0);
        _entities.PlayerNames = _namesOverHeads && DevAccessAllowed && !_interfaceHiddenNow; // the hidden interface hides the names over heads too
        _entities.MirrorViewer = _mirrors.Update(_rig.Camera, _map, delta); // the camera's place is last frame's: a frame late, unseen
        // T5a: looking down far enough, the own body is drawn for its own eye (its pose's posture: lying and limp, as the entity layer draws it)
        ReplicaEntity body = null;
        bool onTurf = own != 0 && _feed.Replica.TryGet(own, out body);
        _entities.OwnBodyInView = _rig.Camera != null && LookDown.ShowsOwnBody(_rig.Pitch, _rig.FovDegrees, _rig.Camera.Near, _rig.EyeUp, _rig.Mode == CameraMode.FirstPerson,
            onTurf, ghost, observing, PostureBits.IsLying(pose.Posture), PostureBits.IsLimp(pose.Posture), onTurf && body.IsExosuit(), _scopeZoom >= 1.01f)
            || _rig.Mode == CameraMode.FirstPerson && onTurf && !ghost && !observing && _entities.OwnOnBed; // DV1721: lying on a bed, the own body is seen
        _rig.LyingOnBed = onTurf && !ghost && !observing && _entities.OwnOnBed;
        _ownBodyShowable = LookDown.CanShowOwnBody(_rig.Mode == CameraMode.FirstPerson, onTurf, ghost, observing, PostureBits.IsLying(pose.Posture),
            PostureBits.IsLimp(pose.Posture), onTurf && body.IsExosuit(), _scopeZoom >= 1.01f); // DV695: a held drag of oneself ends when the body cannot be shown
        _entities.NearView = (_rig.Mode == CameraMode.FirstPerson && hasOwn, _rig.Pitch, _rig.FovDegrees, _rig.EyeUp); // DV1442
        using (Dev.FrameProbe.Scope("GameScene/entities.Update"))
            _entities.Update(_session.RenderTick, now, observing ? eye : own, LookDown.HidesOwnMob(_rig.Mode == CameraMode.FirstPerson, observing), _names && DevAccessAllowed);

        // M7x slice D, DV98: tg's scope narrows the first-person field of view by its range modifier (and slows the mouse by as much)
        _scopeZoom = ScopeZoom.Approach(_scopeZoom, _rig.Mode == CameraMode.FirstPerson ? ScopeZoom.Of(_feed.Replica) : 1f, (float)delta);
        _rig.FovDegrees = ScopeZoom.FovDegrees(_options.FovDegrees, _scopeZoom);
        _rig.MouseSensitivity = _options.MouseSensitivity / _scopeZoom;
        _rig.OrbitOffset = new Vector3(_options.OrbitOffset.X, _options.OrbitOffset.Y, _options.OrbitOffset.Z);
        (_rig.OrbitMinDistance, _rig.OrbitMaxDistance) = (_options.OrbitMinDistance, _options.OrbitMaxDistance * (OrbitFar ? FarCameraReach : 1f));
        // D361: and every zoom (a scope, binoculars, farsight) draws the dark distance fog back by as much, easing with it
        _inOpen = Mathf.MoveToward(_inOpen, _light.InOpen ? 1f : 0f, (float)delta * 2f);
        float fogReach = ScopeZoom.Reach(_scopeZoom) * (OrbitFar && _rig.Mode == CameraMode.Orbit ? FarCameraReach : 1f); // (the far camera's, as far back as it goes)
        var fog = ScopeZoom.Fog(_options.FogTiles, fogReach, _rig.Camera.Far, _inOpen);
        if (fog != _fog && !EditorOn)
        {
            Render.LookLayer.ApplyFog(Quality.Environment, fog);
            _fog = fog;
        }
        _session.Camera.BodyEye = OwnBodyEye(own, ghost || observing, pose); // D346: a possessed corgi, a mouse or a cyborg sees from its own height
        _session.Camera.Kick.Scale = _viewModel?.RecoilScale ?? 1f; // DV96: the held gun's own recoil tuning
        CameraOffsets offsets = _session.CameraFrame(dt);
        (float kickUp, float kickRight) = _session.Camera.Kick.TakeAim(); // DV96: the gun kick's aim part turns the view itself
        if (kickUp != 0f || kickRight != 0f)
            _rig.Turn(kickUp, kickRight);
        if (offsets.FovDegrees != 0f)
            _rig.FovDegrees += offsets.FovDegrees;
        if (_light != null)
        {
            _light.StridePhase = _session.Camera.BobPhase; // D288: the own flashlight sways with the walk
            _light.Stride = _session.Camera.Stride;
        }
        if (observing && !cameraEye) // DV382: the mouse turns the orbit round a camera eye
        {
            offsets = new CameraOffsets(0f, ObserverVision.EyeHeight(pose.Posture), 0f, 0f);
            _rig.Yaw = ObserverVision.Yaw(pose.Yaw);
            _rig.Pitch = 0f;
        }
        _eyeLift = standHeight + pose.Rise;
        Vector3 feet = hasOwn ? new Vector3(TileSpace.WorldX(pose.X), TileSpace.WorldY(pose.Z) + standHeight + pose.Rise, TileSpace.WorldZ(pose.Y)) : Vector3.Zero; // DV371: a level change's rise
        if (hasOwn && pose.Climb > 0f)
        {
            // DV1700: on a ladder the eye bobs and sways with each rung
            (float bobUp, float bobRight) = ClimbShake.Eye(now, pose.Climb);
            feet += new Vector3(MathF.Cos(_rig.Yaw) * bobRight, bobUp, -MathF.Sin(_rig.Yaw) * bobRight);
        }
        // DEVIATION(DV1721): lying in first person the eye is at the drawn body's head, not over its middle (eased as the body lies down or turns)
        Vector3 headShift = Vector3.Zero;
        if (hasOwn && _rig.Mode != CameraMode.Orbit && _entities.OwnLyingHead is Vector3 head)
            headShift = new Vector3(head.X - feet.X, _entities.OwnOnBed ? (float)LyingTuning.BedEyeRiseMetres : 0f, head.Z - feet.Z);
        _lyingEyeShift = headShift.LengthSquared() > 4f ? headShift : _lyingEyeShift.Lerp(headShift, Mathf.Min(1f, (float)delta * 8f));
        feet += _lyingEyeShift;
        bool typing = _imgui?.WantsText == true || _tguiHost?.Typing == true;
        // DV127: follow the same support as the drawn patient, including the offset of an extended tray.
        var proneAnchor = _rig.Mode == CameraMode.Orbit && onTurf && !ghost && !observing && !EditorOn ? _entities.ProneOrbitAnchor : null;
        bool steadyOrbit = aiView && !throughLens && _rig.Mode == CameraMode.Orbit;
        bool aiOrbit = steadyOrbit && stationAiEye;
        _aiWallCrossing = aiOrbit && _options.AiWallCrossing;
        // DV1721: the lying body's centre (past its head) eased as the body turns, so the view does not swing round with each turn of its heading
        Vector3 orbitShift = proneAnchor is { } anchored ? anchored.Position - feet : Vector3.Zero;
        _orbitShift = (orbitShift - _orbitShift).LengthSquared() > 4f ? orbitShift : _orbitShift.Lerp(orbitShift, Mathf.Min(1f, (float)delta * 6f));
        _rig.UpdateRig(delta, proneAnchor != null ? feet + _orbitShift : feet, hasOwn, typing ? Vector3.Zero : FlyWish(), !typing && (EditorOn ? EditorHeld("cam.fast") : Input.IsPhysicalKeyPressed(Key.Shift)),
            offsets, proneAnchor?.Body, steadyOrbit);
        if (throughLens)
        {
            _rig.GlobalPosition = _lensPosition;
            _rig.Rotation = new Vector3(_lensView.Pitch, _lensView.Yaw, 0f);
        }
        UpdateAiWallFade(delta);
        _dust.Step(_feed.Replica, hasOwn && _rig.Mode != CameraMode.Free && !cameraEye ? feet : null, (int)pose.Z, _rig.Camera.GlobalPosition, delta);
        _map.SetEyeOccluder(_rig.Camera.GlobalPosition);
        _map.UpdateFarHull(_rig.Camera, _ownZ, _inOpen, _options.FogTiles > 0, _appliedGraphics?.ObjectChunks ?? 0, delta);
        _aiLensObstructed = aiOrbit && AiLensInsideSolid(_rig.Camera.GlobalPosition);
        Vector2 window = GetViewport().GetVisibleRect().Size; // DV786: the docked bar pushes the view (last frame's layout; the HUD is laid out after)
        float offset = HudLayer.ViewMiddle is Vector2 middle ? middle.X - window.X / 2f : 0f;
        _rig.SetLensShift(window.Y > 0f ? offset / window.Y : 0f);
        _crosshair.Position = new Vector2(offset, 0f);
        _bodyMarker.Update(_rig.Camera, _feed.Replica?.OwnBody, new Vector2(pose.X, pose.Y));
        VisionState vision = _feed.Replica?.OwnVision ?? VisionState.Normal;
        byte posture = _feed.Replica.TryGet(own, out ReplicaEntity viewer) ? viewer.State.Posture : (byte)0;
        bool corpse = ObserverVision.CorpseSight(vision, ghost, posture);
        // a body that cannot move (limp: unconscious, dead) looks round freely; its body keeps the way it fell (the server, LyingFacing)
        bool limp = hasOwn && !ghost && PostureBits.IsLimp(posture);
        // D285: the held things are the own first person's: not a ghost's, nor while seeing through other eyes, lying limp or looking down a scope
        _handsShown = _rig.Mode == CameraMode.FirstPerson && hasOwn && !ghost && !observing && !limp && _scopeZoom < 1.01f;
        _viewBlur.Reduced = _options.ReduceScreenEffects;
        _viewBlur.Update(corpse ? null : _feed.Replica, _session.RenderTick);
        _cameraStatic.SetMainEye(aiView ? pose.Z : 0, stationAiEye, _map, _aiLensObstructed);
        bool mesons = hasOwn && !_aiLensObstructed && (!aiView || stationAiEye) && ObserverVision.Mesons(vision, ghost, posture);
        bool binaryMesons = _map.UpdateAiBinaryWalls(mesons && aiOrbit && _options.AiBinaryMesons, delta);
        _mesonLayer.Update(_feed.Replica, pose.X, pose.Y, (int)pose.Z, mesons && !binaryMesons, delta, aiView);
        // DV900: the echolocation's view: black but for the pale outlines of what the echo reaches round the eye
        if (EditorOn || !hasOwn)
            _echoView.Update(null, 0, 0, 0, now);
        else
            _echoView.Update(_feed.Replica, (int)MathF.Round(pose.X), (int)MathF.Round(pose.Y), (int)MathF.Round(pose.Z), now);
        _echoPass.Update(_echoView, _feed.Replica, _entities.Textures, now);
        _entities.HideImages = _echoView.Active;
        if (_echoView.Active != _echoWasActive && App.Instance.Args.Automated)
            GD.Print($"[anomaly] echo: view {(_echoView.Active ? "on" : "off")} on level {_echoView.Level}"); // for the shot scripts' logs
        _echoWasActive = _echoView.Active;
        // protocol version 31 (DV81): tg's lighting cutoff lifts the dark (the light grid's floor, light_grid.gdshaderinc)
        (float R, float G, float B) floor = EditorOn ? EditorLightFloor : vision.LightFloor; // (the map editor's own: its dark areas shown lit)
        if (floor != _lightFloor)
        {
            _lightFloor = floor;
            _light.VisionFloor = new Vector3(floor.R, floor.G, floor.B); // the layer scales it with the grid's share (D288)
        }

        // M5 slice 3: tg's windows; while one is open the mouse is free for it (as for the dev menu), and captured again after the last.
        // The owner (2026-10-16): the windows and the tooltips follow the screen's height and their own scale, not the HUD's.
        float windowScale = PixelFontGrid.Snap(_options.WindowScaleFor(GetViewport().GetVisibleRect().Size.Y));
        SyncLobbyChat();
        _screenEffects?.Update(InLobby ? null : _feed.Replica, _options.FullscreenStrength, (float)delta);
        Vector2 screenSize = GetViewport().GetVisibleRect().Size;
        // beside the docked HUD's bar the visor reaches the view's further edge, evenly on both sides of the crosshair
        var viewArea = new Rect2(Vector2.Zero, screenSize);
        if (_hudLayer.Dock is DockedLayout docked)
        {
            float half = Math.Max(docked.ViewMiddleX - docked.World.Left, docked.World.Right - docked.ViewMiddleX);
            viewArea = new Rect2(docked.ViewMiddleX - half, 0f, 2f * half, screenSize.Y);
        }
        _visor?.Update(InLobby ? null : _feed.Replica, _rig.Mode == CameraMode.FirstPerson && !observing && !EditorOn, viewArea, _rig.Yaw, _rig.Pitch, _options.HeadBob,
            _options.FullscreenStrength, (float)delta);
        if (_tguiHost != null)
            _tguiHost.Opacity = _options.WindowOpacity;
        using (Dev.FrameProbe.Scope("GameScene/tgui.Update"))
            _tguiHost?.Update(_feed.Replica, windowScale);
        UpdateSpeech(now, windowScale, _chatLines?.TextScale ?? 1f);
        UpdateMic();
        UpdateWalkHold();
        UpdateTextToSpeech();
        UpdateEmoteWheel(now);
        // Protocol version 19: the tooltip under the pointer, while the pointer is free (cursor mode hovers the HUD).
        _tooltipView?.Show(HudTooltip(_feed.Replica?.Tooltip), GetViewport().GetMousePosition(), GetViewport().GetVisibleRect().Size, windowScale, _mouse.CursorMode || WindowsOpen);
        // version 52 (G4): tg's escape menu window is the menu's data
        if (_feed?.Replica?.UiWindows.TryGetValue(Limits.EscapeMenuUiWindow, out UiWindowState escape) == true && escape.Serial != _escapeSerial)
        {
            _escapeSerial = escape.Serial;
            _escMenu.Show(escape.Data);
        }
        // the lobby has no view to give the mouse to: whatever captured it there (leaving the chat's input by Tab, Esc or a click) frees it again
        // (the dev menu with the mouse is a window too: the HUD takes clicks beside it)
        if (_mouse.Windows(WindowsOpen || _hudLayer?.CompactStorage > 0 || InLobby || DevMenuHasMouse, reopened: InLobby || DevMenuHasMouse))
            CursorModeChanged();
        SyncMouse();
        _session.CursorFree(_mouse.CursorMode);
        _cursorHint.Visible = _mouse.CursorMode && !PointerPanelsOpen && !InLobby;
        _cursorFrame.Visible = _mouse.CursorMode && !InLobby;
        _lobbyCorner.Visible = InLobby && !PointerPanelsOpen;
        // the corner's buttons and margin keep their share of the screen
        _escMenu.ScaleLobbyCorner(GetViewport().GetVisibleRect().Size.Y / 1080f);
        if (_cursorHint.Visible)
        {
            _cursorHint.Text = Loc.T(Tx.cursor_mode_returns_to_the_view, KeyLabel(PlayAction.CursorMode));
            _cursorHint.FontSize = Mathf.RoundToInt(20.8f * windowScale); // as the windows: larger on a tall screen
            // at the screen's top edge, or under the build's version tag in the top-right corner where a centred hint reaches it (a narrow window)
            Vector2 hintSize = _cursorHint.GetCombinedMinimumSize();
            float left = HudLayer.ViewCentre(GetViewport()).X - hintSize.X / 2f;
            Rect2 tag = App.Instance?.VersionTagRect ?? default;
            float top = tag.HasArea() && left + hintSize.X > tag.Position.X ? tag.End.Y + 4f : 2f;
            _cursorHint.OffsetTop = top;
            _cursorHint.OffsetBottom = top + hintSize.Y;
            _cursorHint.Size = hintSize; // a Control never shrinks by itself: a size left from a larger font would shift the centred text right
            _cursorHint.Position = _cursorHint.Position with { X = left }; // DV786: over the view's middle
        }
        long interactionStart = System.Diagnostics.Stopwatch.GetTimestamp();
        // DV1108: keep the coverage gate installed even while blind. The gate then rejects every world hit.
        bool aiAim = cameraEye && !ghost && !EditorOn && _feed.Replica.TryGet(own, out ReplicaEntity aimOwner)
            && AiWallCrossing.MainEye(aimOwner.TypePath, eyeEntity.TypePath, false);
        _picker.CeilingsHidden = !ceilingShown;
        _pickWorld.PickTopLevel = _hideAbove; // a level the view does not draw takes no click
        _picker.AiCameraTarget = aiAim ? (_aiTargetCheck ??= AiTargetVisible) : null;
        UpdateInteraction(now);
        UpdatePhysicsView(now, hasOwn, pose);
        _interactionTicks += System.Diagnostics.Stopwatch.GetTimestamp() - interactionStart;
        _interactionMax = Math.Max(_interactionMax, System.Diagnostics.Stopwatch.GetTimestamp() - interactionStart);
        UpdateDev(now, hasOwn, pose);
        UpdateEditor();
        _hudLayer.RenderTick = _session.RenderTick; // M4v slice 4: the screen objects' flicks and animate() chains play at the entities' render tick
        _hudLayer.CursorMode = _mouse.CursorMode; // ui-overhaul.md 6: tg's zone selector shows only while the cursor is free
        _hudLayer.InventoryOpen = InventoryShown; // DV694: the inventory overlay (the inventory key), never for cursor mode alone
        _hudLayer.SelfDrag = _selfDrag.Holding; // DV695: the hint strip reads "Yourself" while the own body is dragged
        _hudLayer.SelfDragPicture = _selfDrag.HintPicture(_feed.Replica); // with the own body's picture, as the drag mark shows it
        _hudLayer.Hotbar = _session.Hotbar; // DV693: the names of the held items
        _hudLayer.Storages = _session.Storages; // slice 4B-2: the right column's panels
        _hudLayer.SlotKeys = _slotKeys; // ui-overhaul.md section 10: the held slot key's scroll strip
        UpdateActionSlots(); // section 15: the slots follow the server's action buttons; the row draws the slotted ones
        UpdateStripView(); // slice 4D-1: the strip view's window and target
        // slice T5c: the doll's part under the free pointer, so its eyes and mouth show tg's hover pictures
        _hudLayer.DollHover = _hudHover.Kind == TargetKind.Screen ? BodyZoneAim.DollFaceAt(_hudLayer.DollZoneAt(_hudHover.Id, _hudHover.IconX, _hudHover.IconY), _hudHover.IconX, _hudHover.IconY) : AimZone.None;
        _hudLayer.HeldHints = _session.Held; // the hint strip's lines for the held item
        _hudLayer.HeldBuildTurns = _feed.BuildPreview is { IsSet: true, Dir: not 0 }; // Shift with the wheel turns the RPD's next pipe; a floor has no direction
        using (Dev.FrameProbe.Scope("GameScene/hud.Update"))
            _hudLayer.Update(now);
        _hudLayer.DarkenBehindHands(_handsDarkness, _handsShown);
        // Use this frame's rectangles for both display and input, including during a live pane drag.
        _minimap.Docked = _hudLayer.Dock is DockedLayout dock ? new Rect2(dock.Minimap.Left, dock.Minimap.Top, dock.Minimap.Width, dock.Minimap.Height) : null;
        int deck = _feed.Replica?.Map == null ? pose.Z : _feed.Replica.Cells.DeckOf(pose.Z); // over or under the station: its nearest level
        _minimap.Follow(_feed, hasOwn, deck, pose.X, pose.Y, _rig.Yaw, _minimapMobs ? _feed.MinimapMobs : null);
        _compass.Follow(hasOwn ? own : 0, pose.X, pose.Y, TileSpace.WorldY(pose.Z) + pose.Rise, _rig.Yaw, _rig.Pitch, _visor.Compass, CompassCorner(), (float)delta);
        _minimapWindow.Follow(_feed); // version 113: tg's minimap display, while the own mob has one open
        UpdateChatWindow(windowScale);
        _session.HandsNow(_hudLayer.ActiveHand, _hudLayer.HeldItem, _hudLayer.CombatOn); // a new held item or combat mode: fresh hints without a new look
        FrameActionsMenu(now); // section 15: over the row the HUD laid out this frame
        ExpandInventory(); // slice 4A: tg's worn slots kept on the screen for the Tab inventory
        UpdateRates(now);
        _statsPose = pose;
        _statsHasOwn = hasOwn;
        UpdateStatsCorner();
        if (_console.IsOpen)
            _console.Refresh();
    }

    private Anomaly.Protocol.MapLook _mapLook; // the map's own sky and sun that the sky and the light were given
    private bool _mapLookGiven;
    private float _sunStrengthOwn = float.NaN; // the sun's strength as the game, the environment or the dev menu has it, kept while a map sets its own

    // The map's own sky and sun (protocol 87): the sky's kind and the sun's disc and height are the sky's, the light's strength and colour the light layer's.
    // The map editor shows the settings that are being edited, saved or not.
    private void ApplyMapLook()
    {
        Anomaly.Protocol.MapLook look = EditorOn ? EditorMapLook() : _feed.Map?.Look;
        if (_mapLookGiven && Equals(look, _mapLook))
            return;
        (_mapLook, _mapLookGiven) = (look, true);
        Starfield.SetLook(look);
        if (_light == null)
            return;
        if (float.IsNaN(_sunStrengthOwn))
            _sunStrengthOwn = _light.SunStrength;
        _light.SunStrength = look == null ? _sunStrengthOwn : look.Sun ? look.SunEnergy : 0f;
        _light.SunTint = look == null ? Light.LightLayer.DefaultSunTint : new Color((look.SunColour >> 16 & 255) / 255f, (look.SunColour >> 8 & 255) / 255f, (look.SunColour & 255) / 255f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_leaving)
            return;
        if (EditorOn && EditorInput(@event))
            return;
        switch (@event)
        {
            // the screen's pixels, not the frame's: the fullscreen resolution does not change the mouse's sensitivity
            case InputEventMouseMotion motion when Input.MouseMode == Input.MouseModeEnum.Captured:
                if (_radialModel.Phase == RadialPhase.Open)
                    _radialModel.Motion(motion.ScreenRelative.X, motion.ScreenRelative.Y); // the radial is aimed with the mouse, the view stays
                else if (_emoteWheel.IsOpen)
                    _emoteWheel.Model.Motion(motion.ScreenRelative.X, motion.ScreenRelative.Y); // M9 slice B: so is the emote wheel
                else
                {
                    (float up, float right) = _rig.Look(motion.ScreenRelative);
                    _session?.Camera.Kick.Compensate(up, right); // DV96: pulling the gun's climb back down
                }
                break;
            case InputEventMouseMotion pointer when _drag.Pressed:
                _drag.Move(pointer.Position.X, pointer.Position.Y); // version 17: the cursor mode's drag
                break;
            case InputEventMouseButton { Pressed: true } when TextFieldTyping:
                BackToGame(); // D292: a click outside the chat's or a window's text field gives the game the keys and the mouse back
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton button:
                OnMouseButton(button);
                break;
            case InputEventPanGesture or InputEventMagnifyGesture:
                OnTrackpadZoom(@event);
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                OnKey(key);
                break;
            case InputEventKey { Pressed: false } released:
                OnKeyUp(released);
                break;
        }
    }

    private void OnKey(InputEventKey key)
    {
        if (_tguiWindows?.TakesKeys == true && !_console.IsOpen && !KeyboardTaken)
        {
            // tg's KeyComboModal waits for a key: the next one pressed (Esc too) is the window's, a modifier alone waits on
            string combo = key.PhysicalKeycode == Key.Escape ? "Escape" : Shared.Tgui.Interfaces.KeyComboModal.Format(key.PhysicalKeycode.ToString(), key.AltPressed, key.CtrlPressed, key.ShiftPressed);
            if (combo != null)
                _tguiWindows.KeyCombo(combo);
            return;
        }
        if (key.PhysicalKeycode == Key.Escape && _emoteWheel.IsOpen)
        {
            _emoteWheel.Close();
            return;
        }
        if (key.PhysicalKeycode == Key.Escape && _slotKeys.Cancel())
            return; // ui-overhaul.md section 10: Esc cancels a held slot key's strip, nothing taken
        if (key.PhysicalKeycode == Key.Escape)
        {
            // D282, D292: a focused text field lets the keyboard go, else the top window closes, else Esc opens and closes the menu
            if (_options.Bindings.ActionOfPress(key.PhysicalKeycode.ToString(), key.ShiftPressed, key.CtrlPressed) == PlayAction.CloseWindows)
                CloseAllWindows();
            else if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
                GetViewport().GuiReleaseFocus();
            else if (_escMenu.IsOpen || !CloseTopWindow() && !CloseInventory())
                ToggleEscMenu();
            return;
        }
        if (_escMenu.IsOpen && _options.Bindings.ActionOfPress(key.PhysicalKeycode.ToString(), key.ShiftPressed, key.CtrlPressed) == PlayAction.EscapeMenu)
        {
            ToggleEscMenu(); // DV871: the escape menu's own key closes it, as Esc does
            return;
        }
        if (_escMenu.IsOpen || GuidebookOpen)
            return; // the game behind the menu or the guidebook gets no keys
        if (key.PhysicalKeycode is Key.Enter or Key.KpEnter && !_console.IsOpen && _tguiHost?.Typing != true && _tguiWindows?.Enter() == true)
            return; // version 16: Enter submits the top input modal
        if (key.PhysicalKeycode is Key.Up or Key.Down && !_console.IsOpen && _tguiWindows?.Arrow(key.PhysicalKeycode == Key.Up ? -1 : 1) == true)
            return; // the list input's selection moves with the arrow keys
        if (key.AltPressed && key.PhysicalKeycode is >= Key.A and <= Key.Z && !_console.IsOpen && _tguiWindows?.AltLetter((char)('a' + (key.PhysicalKeycode - Key.A))) == true)
            return; // a window's own Alt keys (Spawn Search's Alt+R, Alt+N, Alt+F)
        if (key.CtrlPressed && !_console.IsOpen && _tguiHost?.Typing != true && WindowScaleKey(key.PhysicalKeycode))
            return;
        if (!_console.IsOpen && !_optionsPanel.IsOpen && OnThingsHereKey(key))
            return; // ui-overhaul.md 18: the "Things here" grid's number keys, never the slot keys' while it is open
        if (!_console.IsOpen && !_optionsPanel.IsOpen && OnServerRadialKey(key))
            return;
        if (_optionsPanel.IsOpen || _console.IsOpen)
        {
            if (_optionsPanel.IsOpen && _options.Bindings.Has(PlayAction.Options, key.PhysicalKeycode.ToString()))
                _optionsPanel.Visible = false;
            return;
        }
        // version 109: every key pressed goes to the server in tg's form too, as BYOND's keyDown does: an action button bound to it through tg's
        // key-combo window fires (the keybinding datums go by name, below)
        if (!KeyboardTaken && Shared.Tgui.Interfaces.KeyComboModal.Format(key.PhysicalKeycode.ToString(), key.AltPressed, key.CtrlPressed, key.ShiftPressed) is string pressedCombo)
            _session?.KeyCombo(pressedCombo);
        // ui-overhaul.md section 5, a press does one thing: Ctrl+Q throws and does not also drop (the pair's action first, else the key's), and
        // Ctrl alone (down a level) waits for its release with nothing else pressed, and does nothing while a text field has the keyboard (ModifierTap)
        string name = key.PhysicalKeycode.ToString();
        (PlayAction? pressed, bool ownShift, bool ownCtrl) = _options.Bindings.MatchPress(name, key.ShiftPressed, key.CtrlPressed, key.AltPressed, _session?.Overmind == true); // DV918: the blob keys for the overmind
        PlayAction? action = pressed;
        // a key bound to Pull or Examine: only a modifier held on top of its binding goes with tg's click (KeyBindings.ModifiedClick)
        (_pressExtraShift, _pressExtraCtrl) = (key.ShiftPressed && !ownShift, key.CtrlPressed && !ownCtrl);
        if (action == PlayAction.ToggleMoveIntent && _options.WalkHold)
        {
            BeginWalkHold(key.PhysicalKeycode); // DV871: the walk key held, not a switch
            return;
        }
        if (!_modifierTap.Wait(name, action, KeyboardTaken || DevToolInHand || _rig.Mode == CameraMode.Free, ModifierTap.OtherModifiers(name, key.ShiftPressed, key.CtrlPressed, key.AltPressed, key.MetaPressed), (long)Input.GetMouseButtonMask(), atOnce: NoClickWith()))
            RunKeyAction(action, name);
    }

    private readonly ModifierTap _modifierTap = new();

    // Whether a Ctrl or Shift that goes down now is surely the flight's, not the first half of a click: the own body flies by itself and there is nothing at hand to pull or look at.
    private bool NoClickWith()
        => _session?.Prediction.Driven == true && !_mouse.CursorMode
            && !(_target.Kind == TargetKind.Entity && _aimed is (_, double metres) && metres <= _feed.Replica?.Own.HandReach + 0.3);

    private bool _pressExtraShift, _pressExtraCtrl;

    // The action of a key press (key: the physical key's name), or of a lone Ctrl or Shift let go (ModifierTap).
    private void RunKeyAction(PlayAction? action, string key)
    {
        if (_lensView is { Camera: > 0 } && !LensInputBlocked)
            _lensView.Press(action);
        _pressKey = key; // ui-overhaul.md section 10: the physical key a slot key's hold ends on
        if (action is PlayAction bound && TgKeybindings.Of(bound) is TgKeybinding kb)
        {
            if (kb.Name == SayChannels.Admin)
            {
                // tg's admin say key (client_procs.dm:1052) opens tg's say window on the Admin channel, for admins only. The client has no say
                // window (the chat window is the only chat) and its input has no Admin channel: admins send admin say from the console
                // (cmd_admin_say TEXT), and the key does nothing.
                return;
            }
            // D430: a tg keybinding datum bound on the Controls page: the server runs it (version 109), with the tile under the crosshair
            _session?.NamedKeybinding(kb.Name, tile: TileOfTarget(_target, out (int X, int Y, int Z) tile) ? tile : null);
            return;
        }
        switch (action)
        {
            case PlayAction.Rest:
                _session.Rest();
                break;
            case PlayAction.ToggleMoveIntent:
                _session.ToggleMoveIntent();
                break;
            case PlayAction.AdminHelp:
                _escMenu.CreateTicket();
                break;
            case PlayAction.CharacterMenu:
                _escMenu.OpenCharacter();
                break;
            case PlayAction.EscapeMenu:
                ToggleEscMenu();
                break;
            case PlayAction.StatPanel:
                _statPanel?.Toggle();
                break;
            case PlayAction.ToggleCombatMode:
                _session.ToggleCombatMode();
                break;
            case PlayAction.MoveUp when ClimbKey.UpKeyClimbs(_options.UpKeyClimbs, OwnGoesUp(), HintsFor(_target)):
                DropSelfOn(_target); // DV1755: the wheel's Climb
                break;
            case PlayAction.MoveUp:
            case PlayAction.MoveDown:
                // a ladder (the server's to find); one who flies goes up and down while the key is held (ReadFlightKeys)
                _session.Keybinding(action == PlayAction.MoveUp ? KeybindingCode.ZLevelUp : KeybindingCode.ZLevelDown);
                break;
            case PlayAction.Console:
                _console.Open();
                GetViewport().SetInputAsHandled();
                break;
            case PlayAction.DevMenu:
                ToggleDevMenu();
                break;
            case PlayAction.ChatCommand:
                if (_options.ControlPreset != ControlPreset.Ss14 || KeyboardTaken || ChatTyping)
                    break; // a key typed into a text field is text, not a command
                // Leave a saved draft and its channel intact. Never put a command into lobby OOC.
                if (_chatInput.Value.Length != 0 || !_chatInput.Allowed(SayChannels.Say))
                    break;
                _chatWindow.FocusInput(SayChannels.Say);
                _chatWindow.AppendInput("/");
                GetViewport().SetInputAsHandled();
                break;
            case PlayAction.CloseWindows:
                CloseAllWindows();
                break;
            case PlayAction.Options:
                _optionsPanel.Visible = true;
                break;
            case PlayAction.CameraMode:
                if (!DevAccessAllowed)
                    break; // the free camera sees past walls: admins only
                _rig.CycleMode();
                AnnounceCamera();
                break;
            case PlayAction.ThirdPersonView:
                // F5: the first person and the third person's free look, for a ghost too (D160); a camera eye is seen from its orbit only (DV382)
                if (_cameraEye)
                    break;
                if (_rig.Mode == CameraMode.Orbit)
                {
                    _rig.Yaw = (float)_bodyYaw; // the first person looks where the mob faces
                    _rig.SetMode(CameraMode.FirstPerson);
                }
                else
                {
                    _bodyYaw = _rig.Yaw; // the mob keeps facing where it faced
                    _rig.SetMode(CameraMode.Orbit);
                }
                AnnounceCamera();
                break;
            case PlayAction.DebugHud:
                _options.ShowStats = !_options.ShowStats;
                SaveOptions();
                break;
            case PlayAction.HideInterface:
                if (!InLobby)
                    InterfaceCommand("toggle");
                break;
            default:
                if (!OnSpeechKey(action) && !OnEmoteWheelKey(action) && !OnChatChannelKey(action))
                    OnInteractionKey(action);
                break;
        }
    }

    private void OnConsoleSubmitted(string command)
    {
        if (_consoleModel.TryRunLocal(command))
            return; // help and clear: the client's own, never sent
        if (EditorOn && EditorCommand(command))
            return;
        if (App.Instance.Playing && command.Trim() == "editor stop")
        {
            StopPlay(null);
            return;
        }
        // D298: "option KEY=VALUE" sets one of the options file's lines for this run (--dev-after compares the looks in one run)
        if (command.StartsWith("option ", StringComparison.Ordinal))
        {
            string[] pair = command.Substring(7).Split('=', 2);
            string problem = null;
            if (pair.Length == 2 && _options.TrySet(pair[0].Trim(), pair[1].Trim(), out problem))
                OnOptionsChanged();
            else
                GD.PrintErr($"[anomaly] option: {command}: {(pair.Length == 2 ? problem : "expected KEY=VALUE")}");
            return;
        }
        _consoleModel.OnSent(command, App.NowSeconds);
        _session.DevCommand(command);
    }

    // The owner (2026-10-24): 2.2 (was 2.5).
    private const float MetaLightStrength = 2.2f;
    // The owner (2026-10-17): a place without light (a maintenance tunnel) is almost black, as tg's unlit turf is.
    // The owner (2026-10-24): darker still, 0.001 (was 0.008).
    private const float MetaLightAmbient = 0.001f;

    private static float EnvFloat(string name, float fallback)
        => float.TryParse(System.Environment.GetEnvironmentVariable(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

    // The replica's version-3 members are protocol P5's; until they exist the light layer is not attached (its grid reads them every frame).
    private static bool ReplicaHasLightState(ReplicaWorld replica)
    {
        try
        {
            _ = replica.BaseLightIndexAt(1, 1, 1);
            _ = replica.IsOpaque(1, 1, 1);
            return true;
        }
        catch (NotImplementedException)
        {
            return false;
        }
    }

    private void ApplyQuality(RenderPreset preset)
    {
        if (preset == _appliedGraphics)
            return;
        _appliedGraphics = preset;
        _appliedQuality = preset.Name;
        _viewDistance = preset.ViewDistance;
        _session?.SetObjectRange(preset.ObjectChunks);
        Quality.Apply(preset, GetViewport(), _rig.Camera, _light);
        ApplyLook();
    }

    // D298: after the preset
    private void ApplyLook()
    {
        _look?.Configure(_options);
        _outline?.Configure(_options.OutlineWidth, _options.OutlinePercent / 100f);
        Render.LookLayer.ApplyEnvironment(Quality.Environment, _options);
        _fog = default; // the next frame sets it
        if (EditorOn && Quality.Environment != null)
            Quality.Environment.FogEnabled = false; // the map editor looks at a map from far above: the game's distance fog would hide it
    }

    // The owner (2026-10-16): Ctrl+= (or the keypad's +) and Ctrl+- grow and shrink tg's windows and the tooltips by 10 per cent, Ctrl+0 resets them.
    private bool WindowScaleKey(Key key)
    {
        int now = _options.WindowScalePercent;
        int next = PlayOptions.WindowScaleAfterKey(key.ToString(), now);
        if (next < 0)
            return false;
        _options.WindowScalePercent = Math.Clamp(next, PlayOptions.MinWindowScale, PlayOptions.MaxWindowScale);
        if (_options.WindowScalePercent != now)
            SaveOptions();
        return true;
    }

    // The texts outside the Settings window that name a key (the chat input's placeholder and mic tooltip, the "Things here" footer's chips): from
    // the bindings, rewritten whenever the options change (KeyChips, SettingsHints).
    private void ApplyKeyHints()
    {
        _chatWindow?.SetLayout(_options.CompactChat, _options.ChatChannelButton);
        _chatWindow?.SetKeyHints(_options.Bindings);
        if (_thingsView != null)
            (_thingsView.PrimaryKey, _thingsView.SecondaryKey) = (KeyChips.MouseButtonOf(_options.Bindings, PlayAction.PrimaryClick), KeyChips.MouseButtonOf(_options.Bindings, PlayAction.SecondaryClick));
    }

    private void OnOptionsChanged()
    {
        MenuStyle.SetFonts(_options);
        ApplyKeyHints(); // the texts that name a key follow the bindings
        InterfaceThemes.Current = _options.Theme; // DV740: the surfaces that follow it retint at once
        ApplyQuality(_options.Graphics);
        ApplyLook();
        ApplyFullscreenResolution();
        ApplyFrameRate();
        ApplyDevUiScale();
        _crosshair.SetScale(_options.CrosshairScalePercent / 100f);
        _session.Options.HeadBob = _options.HeadBob;
        ApplyPlayAudio();
        ForgetHighlighter(); // chat.md 7.3: new lines take the new highlight settings
        SaveOptions();
    }

    /// <summary>The console and the analyzer follow the options' dev windows scale (<see cref="PlayOptions.DevUiScale"/>).</summary>
    private void ApplyDevUiScale()
    {
        float scale = _options.DevUiScale;
        _console.ApplyScale(scale);
    }

    // D137: the fullscreen key (F12) switches the window between fullscreen and windowed.
    private void ToggleFullscreen()
    {
        App.ToggleFullscreen();
        ApplyFullscreenResolution();
    }

    private static bool IsFullscreen() => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;

    // The owner (2026-10-30): in fullscreen the whole frame is drawn at the options' resolution and scaled to the monitor (bars
    // keep its shape), so the world and every HUD piece scale together; windowed, the frame is the window's own size.
    private void ApplyFrameRate()
    {
        if (_bench != null)
            return; // the benchmark measures with vsync off and no cap
        DisplayServer.WindowSetVsyncMode(_options.VSync switch
        {
            0 => DisplayServer.VSyncMode.Disabled,
            2 => DisplayServer.VSyncMode.Adaptive,
            _ => DisplayServer.VSyncMode.Enabled,
        });
        Engine.MaxFps = _options.MaxFps;
    }

    private void ApplyFullscreenResolution()
    {
        Window root = GetTree().Root;
        (int width, int height) = _options.FullscreenResolution;
        bool scaled = width > 0 && height > 0 && IsFullscreen();
        root.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        root.ContentScaleSize = scaled ? new Vector2I(width, height) : Vector2I.Zero;
        root.ContentScaleMode = scaled ? Window.ContentScaleModeEnum.Viewport : Window.ContentScaleModeEnum.Disabled;
    }

    /// <summary>The <c>--keys</c> script and the <c>--dev-after</c> commands: key steps go through the engine's input (as a keyboard would), view steps set the yaw or pitch.</summary>
    private void RunScript(double now)
    {
        while (_script.Count > 0 && now - _scriptBase >= _script.Peek().AtSeconds)
        {
            ScriptedInput step = _script.Dequeue();
            App.Instance.ScriptKeysDone++;
            if (Dev.Tracy.On) // the capture's marks: tools/perf/tracy-frames.py splits a run at its key presses
                Dev.Tracy.Message($"script: {step.Action} {step.Key}{(step.Action == ScriptAction.Press ? "+" : step.Action == ScriptAction.Release ? "-" : "")}");
            switch (step.Action)
            {
                case ScriptAction.Press or ScriptAction.Release when step.Key.StartsWith("MOUSE", StringComparison.Ordinal):
                {
                    // MOUSELEFT+ ... MOUSELEFT-: a mouse button held at the crosshair (the screen's centre) until its release step, so view steps can come between
                    Vector2 centre = GetViewport().GetVisibleRect().Size / 2f;
                    Input.ParseInputEvent(WithHeldKeys(new InputEventMouseButton { ButtonIndex = ScriptButton(step.Key[5..]), Pressed = step.Action == ScriptAction.Press, Position = centre, GlobalPosition = centre }));
                    break;
                }
                case ScriptAction.Press:
                case ScriptAction.Release:
                    Key key = ScriptKey(step.Key);
                    // a held SHIFT, CTRL, META or ALT counts, as a keyboard's does (Shift+T, a menu's Ctrl+S)
                    Input.ParseInputEvent(new InputEventKey
                    {
                        PhysicalKeycode = key, Keycode = key, Pressed = step.Action == ScriptAction.Press,
                        ShiftPressed = key != Key.Shift && Input.IsPhysicalKeyPressed(Key.Shift),
                        CtrlPressed = key != Key.Ctrl && Input.IsPhysicalKeyPressed(Key.Ctrl),
                        MetaPressed = key != Key.Meta && Input.IsPhysicalKeyPressed(Key.Meta),
                        AltPressed = key != Key.Alt && Input.IsPhysicalKeyPressed(Key.Alt),
                    });
                    break;
                case ScriptAction.Yaw:
                    _rig.Yaw = Mathf.DegToRad((float)step.Value);
                    break;
                case ScriptAction.Pitch:
                    _rig.Pitch = Mathf.DegToRad((float)step.Value);
                    break;
                case ScriptAction.Click:
                    MouseButton index = ScriptButton(step.Key);
                    Vector2 point = step.At is { } at ? new Vector2(at.X, at.Y) : GetViewport().GetVisibleRect().Size / 2f;
                    if (step.At != null)
                    {
                        // a point of the screen (the dev menu's windows): the mouse goes there first, as a hand would move it
                        Input.WarpMouse(point);
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = point, GlobalPosition = point });
                    }
                    Input.ParseInputEvent(WithHeldKeys(new InputEventMouseButton { ButtonIndex = index, Pressed = true, Position = point, GlobalPosition = point }));
                    _pendingReleases.Enqueue((now + 0.06, index, point)); // M4a: a scripted click is a tap, so the right one is still the shove
                    break;
                case ScriptAction.Gesture when step.At is { } where && step.To is { } moved:
                {
                    // a trackpad's two fingers: the pointer is there, then the gesture as the system sends it
                    var spot = new Vector2(where.X, where.Y);
                    Input.WarpMouse(spot);
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = spot, GlobalPosition = spot });
                    Input.ParseInputEvent(step.Value > 0 ? new InputEventMagnifyGesture { Position = spot, Factor = (float)step.Value }
                        : new InputEventPanGesture { Position = spot, Delta = new Vector2(moved.X, moved.Y) });
                    break;
                }
                case ScriptAction.Drag when step.At is { } from && step.To is { } to:
                {
                    // version 17: the press at the start, the pointer moved there in five steps over 0.25 s, the release 0.1 s later
                    var start = new Vector2(from.X, from.Y);
                    var end = new Vector2(to.X, to.Y);
                    MouseButton held = ScriptButton(step.Key);
                    Input.WarpMouse(start);
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = start, GlobalPosition = start });
                    Input.ParseInputEvent(WithHeldKeys(new InputEventMouseButton { ButtonIndex = held, Pressed = true, Position = start, GlobalPosition = start }));
                    (_scriptedMouse, _scriptedDrag) = (start, held);
                    for (int i = 1; i <= 5; i++)
                        _pendingMoves.Enqueue((now + 0.05 * i, start.Lerp(end, i / 5f)));
                    _pendingReleases.Enqueue((now + 0.35, held, end));
                    break;
                }
                case ScriptAction.Radial:
                {
                    if (_radialModel.ServerMenu != 0 && _radialModel.Phase == RadialPhase.Open)
                    {
                        // tg's radial is open: the right button would be its close button, so the slice is only aimed by its label now
                        // and the script's next left click picks it (PickServerRadial), as a player aims and clicks
                        AimScriptedRadial(step.Text);
                        break;
                    }
                    // slice T4c: the right button held at the crosshair (the radial opens after RadialModel.HoldSeconds), the entry aimed by its label
                    // at 0.5 s (fresh hints have come by then), then let go: the release chooses it (OnRightReleased)
                    Vector2 centre = GetViewport().GetVisibleRect().Size / 2f;
                    Input.ParseInputEvent(WithHeldKeys(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = centre, GlobalPosition = centre }));
                    _pendingRadial = (now + 0.5, step.Text);
                    _pendingReleases.Enqueue((now + 0.5, MouseButton.Right, centre));
                    break;
                }
                case ScriptAction.Type:
                    foreach (char c in step.Text)
                    {
                        Key letter = char.IsAsciiLetter(c) ? Key.A + (char.ToUpperInvariant(c) - 'A') : char.IsAsciiDigit(c) ? Key.Key0 + (c - '0') : Key.None;
                        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = letter, Keycode = letter, Unicode = c, Pressed = true });
                        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = letter, Keycode = letter, Unicode = c, Pressed = false });
                    }
                    break;
            }
            // a typed text is logged with the control that had the keyboard, so a script whose letters went nowhere shows it
            string typed = step.Action == ScriptAction.Type ? $"\"{step.Text}\" into {GetViewport().GuiGetFocusOwner()?.GetClass() ?? "nothing"}" : string.Empty;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"[anomaly] script: t={now - _scriptBase:0.00} {step.Action} {step.Key}{(step.Action is ScriptAction.Yaw or ScriptAction.Pitch ? step.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)}{typed}"));
        }
        while (_devScript.Count > 0 && now - _scriptBase >= _devScript.Peek().AfterSeconds)
        {
            DevCommandRequest request = _devScript.Dequeue();
            App.Instance.ScriptDevDone++;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"[anomaly] dev: t={now - _scriptBase:0.00} {request.Text}"));
            OnConsoleSubmitted(request.Text);
            if (_sceneChange != null)
                return; // the line leaves the scene (the map editor's Stop): the script's next steps are the next scene's
        }
    }

    private static MouseButton ScriptButton(string name) => name switch
    {
        "RIGHT" => MouseButton.Right,
        "MIDDLE" => MouseButton.Middle,
        "WHEELUP" => MouseButton.WheelUp,
        "WHEELDOWN" => MouseButton.WheelDown,
        _ => MouseButton.Left,
    };

    // A scripted press of a mouse button with SHIFT, CTRL, META or ALT held counts as a mouse's does (the map editor's Shift + drag).
    private static InputEventMouseButton WithHeldKeys(InputEventMouseButton press)
    {
        press.ShiftPressed = Input.IsPhysicalKeyPressed(Key.Shift);
        press.CtrlPressed = Input.IsPhysicalKeyPressed(Key.Ctrl);
        press.MetaPressed = Input.IsPhysicalKeyPressed(Key.Meta);
        press.AltPressed = Input.IsPhysicalKeyPressed(Key.Alt);
        return press;
    }

    private static Key ScriptKey(string name) => name switch
    {
        "UP" => Key.Up,
        "DOWN" => Key.Down,
        "LEFT" => Key.Left,
        "RIGHT" => Key.Right,
        _ => Enum.TryParse(name, true, out Key parsed) ? parsed : Key.None,
    };

    /// <summary>--autowalk: random view-relative keys, re-picked when blocked (the soak).</summary>
    private MoveKeys WalkerKeys(double now)
    {
        // The walker speaks absolute directions; the avatar's wish is world-space too, so it is turned into keys relative to the view.
        Vector3 pos = _session.Predicting ? new Vector3(_session.Prediction.Predicted.X / 256f, _session.Prediction.Predicted.Y / 256f, 0) : Vector3.Zero;
        _autoWalkHeld = _walker.Update(now, (int)Math.Round(pos.X), (int)Math.Round(pos.Y));
        return AbsoluteToKeys(_autoWalkHeld, _rig.Yaw);
    }

    // The keys that give the wish of an absolute mask at the view's yaw (the inverse of MoveWish for the four cardinal directions).
    private static MoveKeys AbsoluteToKeys(HeldDirs held, double yaw)
    {
        double east = ((held & HeldDirs.East) != 0 ? 1 : 0) - ((held & HeldDirs.West) != 0 ? 1 : 0);
        double north = ((held & HeldDirs.North) != 0 ? 1 : 0) - ((held & HeldDirs.South) != 0 ? 1 : 0);
        if (east == 0 && north == 0)
            return MoveKeys.None;
        // Facing (-sin, cos), right (cos, sin) in (east, north).
        double forward = -Math.Sin(yaw) * east + Math.Cos(yaw) * north;
        double right = Math.Cos(yaw) * east + Math.Sin(yaw) * north;
        MoveKeys keys = MoveKeys.None;
        if (forward > 0.35) keys |= MoveKeys.Forward;
        if (forward < -0.35) keys |= MoveKeys.Back;
        if (right > 0.35) keys |= MoveKeys.Right;
        if (right < -0.35) keys |= MoveKeys.Left;
        return keys;
    }

    // Straight up and down, for one who flies.
    private MoveKeys ReadFlightKeys()
        => LensContext != null ? MoveKeys.None : (IsDown(PlayAction.MoveUp) ? MoveKeys.Up : MoveKeys.None) | (IsDown(PlayAction.MoveDown) ? MoveKeys.Down : MoveKeys.None);

    private MoveKeys ReadMoveKeys()
    {
        MoveKeys keys = MoveKeys.None;
        // Physical keys: the same keys on every keyboard layout.
        if (IsDown(PlayAction.MoveForward)) keys |= MoveKeys.Forward;
        if (IsDown(PlayAction.MoveBack)) keys |= MoveKeys.Back;
        if (IsDown(PlayAction.MoveLeft)) keys |= MoveKeys.Left;
        if (IsDown(PlayAction.MoveRight)) keys |= MoveKeys.Right;
        return keys;
    }

    private bool IsDown(PlayAction action)
    {
        foreach (string name in _options.Bindings.KeysOf(action))
        {
            if (name is "Ctrl" or "Shift")
            {
                if (_modifierTap.HeldAlone(name)) // (the first half of many presses: it counts once it is held alone)
                    return true;
                continue;
            }
            if (KeyBindings.IsMouseButton(name))
            {
                MouseButton button = name == "MouseLeft" ? MouseButton.Left : name == "MouseRight" ? MouseButton.Right : MouseButton.Middle;
                if (Input.IsMouseButtonPressed(button))
                    return true;
                continue;
            }
            if (!KeyNames.TryGetValue(name, out Key key))
            {
                key = Enum.TryParse(name, true, out Key parsed) ? parsed : Key.None;
                KeyNames[name] = key;
            }
            if (key != Key.None && Input.IsPhysicalKeyPressed(key))
                return true;
        }
        return false;
    }

    private Vector3 FlyWish()
    {
        if (_rig.Mode != CameraMode.Free)
            return Vector3.Zero;
        if (EditorOn && !(_editorLooking && (_editorCamera == EditorCamera.Fly || _editorTop)) && !(_editorTop && EditorKeysFree()))
            return Vector3.Zero; // the map editor flies while the right mouse button is held; in its top view the keys move the map at any time (but while a field is typed in)
        if (EditorOn)
            return EditorFlyKeys(); // (the editor's own keys: Edit, Hotkeys)
        MoveKeys keys = ReadMoveKeys();
        float x = ((keys & MoveKeys.Right) != 0 ? 1 : 0) - ((keys & MoveKeys.Left) != 0 ? 1 : 0);
        float z = ((keys & MoveKeys.Forward) != 0 ? 1 : 0) - ((keys & MoveKeys.Back) != 0 ? 1 : 0);
        float y = (Input.IsPhysicalKeyPressed(Key.E) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Q) ? 1 : 0);
        return new Vector3(x, y, z);
    }

    private void UpdateRates(double now)
    {
        if (now - _rateAt < 1.0)
            return;
        double span = now - _rateAt;
        long sent = _feed.BytesSent, received = _feed.BytesReceived;
        _sentPerSecond = (sent - _rateSent) / span;
        _receivedPerSecond = (received - _rateReceived) / span;
        _rateSent = sent;
        _rateReceived = received;
        _rateAt = now;
    }

    // D137: the debug HUD's numbers, which the dev menu's Stats tab shows (and the debug HUD key's (F3) pinned window): the connection, the
    // prediction, the player and the server's last text.
    private RenderPose _statsPose;
    private bool _statsHasOwn;

    // the compass's first place: the view's top right, under the version, the ping and the numbers where these stand in the view
    private Vector2 CompassCorner()
    {
        Vector2 view = GetViewport().GetVisibleRect().Size;
        HudMetrics metrics = _options.HudMetricsAt(view.X, view.Y);
        float top = UiTokens.TopRoom(metrics), margin = UiTokens.ScreenMargin * UiTokens.HudUnit(metrics);
        if (_hudLayer.Dock is not DockedLayout dock)
            return new Vector2(view.X - 48f * metrics.TextScale, Math.Max(top, _statsCorner.Bottom + margin)); // left of the alerts' column, as the numbers
        bool numbersInView = _statsCorner.RightEdge > dock.World.Left && _statsCorner.RightEdge <= dock.World.Right;
        return new Vector2(dock.World.Right - margin, numbersInView ? Math.Max(top, _statsCorner.Bottom + margin) : top);
    }

    // D138: the debug HUD key's (F3) corner, drawn by the game's UI: the FPS, then the server's numbers as this client sees them.
    private void UpdateStatsCorner()
    {
        // the HUD's text size (HudMetrics.TextScale), for the version tag as well, which the App draws on every screen
        Vector2 view = GetViewport().GetVisibleRect().Size;
        var metrics = _options.HudMetricsAt(view.X, view.Y);
        App.Instance.HudTextScale = metrics.TextScale;
        // DV782, DV790: in the docked layout the version tag and the numbers stay in the Status pane's Info band, or the view's top right while Status floats
        HudRect info = _hudLayer?.Dock is DockedLayout dock ? HudFrame.VersionRoom(dock) : default;
        App.Instance.VersionTagWidth = Math.Max(0f, info.Width - 2 * MathF.Round(HudFrame.SectionPad * UiTokens.Unit(metrics))); // inside the section's frame
        App.Instance.VersionTagInset = info.Width > 0f ? new Vector2(view.X - info.Right, info.Top) : Vector2.Zero;
        (_statsCorner.LeftEdge, _statsCorner.RightEdge) = (info.Left, info.Right);
        _statsCorner.BottomEdge = info.Width > 0f ? info.Bottom : 0f;
        StatsCorner.TextAlpha = _options.HudTextOpacity;
        _statsCorner.Visible = _options.ShowStats;
        if (!_statsCorner.Visible) return;
        CultureInfo c = CultureInfo.InvariantCulture;
        _statsCorner.TextScale = metrics.TextScale * metrics.StatsScale;
        _statsCorner.Unit = UiTokens.Unit(metrics) * metrics.StatsScale;
        // ui-overhaul.md section 6: the ping and the FPS in one chip, the numbers as the template's arguments
        _statsCorner.Chip = Loc.T(Tx.ping_ms_fps, _feed.RoundTripMs, (int)Math.Round(Engine.GetFramesPerSecond()));
        _statsCorner.Lines = new[]
        {
            string.Create(c, $"tick {_feed.Tick} (lag {_session.Clock.LagTicks:0.0})"),
            PredictionLine(c),
            string.Create(c, $"in {Bytes(_receivedPerSecond)}/s   out {Bytes(_sentPerSecond)}/s"),
            // the last frame's draw calls: the world's passes, the lamps' and the sun's shadows, the HUD
            string.Create(c, $"draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}"),
            WhereLine(c),
        };
    }

    // The owner (2026-10-15): where the player stands (tg's tile x, y, z) and where the camera looks (a compass bearing, clockwise from north, and
    // the pitch), so a screenshot tells the place and the view.
    private string WhereLine(CultureInfo c)
    {
        float bearing = Mathf.PosMod(-Mathf.RadToDeg(_rig.Yaw), 360f); // the rig's yaw is counter-clockwise from north
        string[] names = { "N", Tx.ne.Text, "E", Tx.se.Text, "S", Tx.sw.Text, "W", Tx.nw.Text };
        string facing = names[Mathf.RoundToInt(bearing / 45f) % 8];
        string where = _statsHasOwn ? string.Create(c, $"{Mathf.RoundToInt(_statsPose.X)},{Mathf.RoundToInt(_statsPose.Y)},{_statsPose.Z}") : "-";
        return string.Create(c, $"pos {where}   look {facing} {bearing:0}   pitch {Mathf.RadToDeg(_rig.Pitch):0}   camera {_rig.Mode}");
    }

    private IEnumerable<string> ConnectionLines()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        yield return string.Create(c, $"{_feed.Description}   tick {_feed.Tick}   render {_session.Clock.RenderTick:0.0} (lag {_session.Clock.LagTicks:0.0})");
        yield return string.Create(c, $"ping {_feed.RoundTripMs} ms   fps {Engine.GetFramesPerSecond():0}   entities {_feed.Count} (mobs {_entities.MobCount})");
        // the GPU's and the renderer's CPU time against the whole frame: a frame much longer than the GPU's time is held by the CPU, which no
        // render scale speeds up; measured only while this tab is open
        Viewport root = GetViewport();
        RenderingServer.ViewportSetMeasureRenderTime(root.GetViewportRid(), true);
        yield return string.Create(c, $"frame {1000.0 / Math.Max(1.0, Engine.GetFramesPerSecond()):0.0} ms   gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(root.GetViewportRid()):0.0} ms   render cpu {RenderingServer.ViewportGetMeasuredRenderTimeCpu(root.GetViewportRid()) + RenderingServer.GetFrameSetupTimeCpu():0.0} ms   3d {root.Scaling3DMode} {root.Scaling3DScale * 100:0}%");
        if (_map.FarHullCount is { Pieces: > 0 } far)
            yield return string.Create(c, $"far hull {far.Drawn} draw calls   {far.Pieces} pieces   {far.Faces} faces");
        yield return string.Create(c, $"net in {Bytes(_receivedPerSecond)}/s   out {Bytes(_sentPerSecond)}/s");
        (double ackLast, double ackMean, int ackN) = _session.Probe.Ack;
        (double motionLast, double motionMean, int motionN) = _session.Probe.Motion;
        yield return string.Create(c, $"input->ack {ackLast:0} ms (mean {ackMean:0}, n={ackN})   key->motion {motionLast:0} ms (mean {motionMean:0}, n={motionN}){(_session.Probe.Measuring ? " ..." : string.Empty)}");
        yield return string.Create(c, $"seq sent {_feed.LastSentSeq} acked {_feed.LastAppliedSeq}");
    }

    // the prediction in brief in the debug HUD's (F3) corner (the dev menu's Stats tab has it all, PredictionLines)
    private string PredictionLine(CultureInfo c)
    {
        OwnPrediction p = _session.Prediction;
        if (!p.Active)
            return "pred -";
        (float vx, float vy) = p.VisualOffset;
        return string.Create(c, $"pred p: {p.Pending} c: {p.Counters.Corrections} o: {Math.Sqrt(vx * vx + vy * vy) * 2:0.00}m");
    }

    private IEnumerable<string> PredictionLines()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        OwnPrediction p = _session.Prediction;
        if (p.Active)
        {
            PredictionCounters pc = p.Counters;
            (float vx, float vy) = p.VisualOffset;
            yield return string.Create(c, $"reconciled {pc.Reconciliations}  corrections {pc.Corrections}  carried {pc.Carried}  snaps {pc.Snaps}  mismatches {pc.Mismatches}  max err {pc.MaxErrorTiles * 2f:0.00} m  offset {Math.Sqrt(vx * vx + vy * vy) * 2:0.00} m");
            yield return string.Create(c, $"frames sent {p.FramesSent}  pending {p.Pending}  server buffer {p.BufferDepth}  clock x{p.ClockRate:0.000}  speed {p.Params.TilesPerTick * 40f:0.0} m/s{(p.Params.CanMove ? string.Empty : Tx.cannot_move.Text)}  {p.Predicted.Posture}");
        }
        else
            yield return Tx.waiting_for_the_servers_state.Text;
        yield return string.Create(c, $"others drawn: p99 {_session.OthersSpeed.P99:0.0} m/s  peak {_session.OthersSpeed.Max:0.0} m/s");
    }

    private IEnumerable<string> PlayerLines()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        RenderPose pose = _statsPose;
        if (_statsHasOwn)
            yield return string.Create(c, $"you #{_feed.OwnEntity} at {pose.X:0.00},{pose.Y:0.00} z{pose.Z}{(_targetUnderCrosshair != 0 ? $"   crosshair: #{_targetUnderCrosshair}" : string.Empty)}");
        else
            yield return Tx.you_no_body_yet.Text;
        yield return string.Create(c, $"camera {_rig.Mode}   yaw {Mathf.RadToDeg(_rig.Yaw):0}   eye {WorldScale.EyeHeight:0.##} m");
    }

    /// <summary>Names the camera mode just switched to at the top of the screen for a moment.</summary>
    private void AnnounceCamera()
    {
        _cameraHint.Text = _rig.Mode switch
        {
            CameraMode.Free => Tx.free_camera.Text,
            CameraMode.Orbit => Tx.third_person.Text,
            _ => Tx.first_person.Text,
        };
        // the owner (2026-11-01): sized with the HUD's text, and never small on a small screen
        int size = Math.Max(30, Mathf.RoundToInt(18 * (App.Instance.HudTextScale ?? 1f)));
        _cameraHint.AddThemeFontSizeOverride("font_size", size);
        _cameraHint.AddThemeConstantOverride("outline_size", size / 4);
        _cameraHintTween?.Kill();
        _cameraHint.Modulate = new Color(1, 1, 1, _options.HudTextOpacity);
        _cameraHintTween = CreateTween();
        _cameraHintTween.TweenInterval(1.0);
        _cameraHintTween.TweenProperty(_cameraHint, "modulate:a", 0f, 0.5);
    }

    private static string Bytes(double value) => value >= 1024 ? string.Create(CultureInfo.InvariantCulture, $"{value / 1024:0.0} KB") : string.Create(CultureInfo.InvariantCulture, $"{value:0} B");

    private void OnServerText(ServerText text)
    {
        if (text.Type is Dev.PhysicsView.TextType or CostsTextType)
        {
            string list = System.Net.WebUtility.HtmlDecode(text.Html ?? string.Empty);
            if (text.Type == CostsTextType ? !TakeCosts(list) : !_physicsView.Take(list))
                foreach (string line in list.Split('\n'))
                    _consoleModel.AddLog(line);
            return;
        }
        if (text.Type == AirFeelTextType)
        {
            if (!TakeAirFeel(text.Html))
                _consoleModel.AddLog("airfeel " + text.Html);
            return;
        }
        if (text.Type == LookPaceTextType)
        {
            if (!TakeLookPace(text.Html))
                _consoleModel.AddLog("lookpace " + text.Html);
            return;
        }
        if (TakeMobInfo(text))
            return; // D140: the dev menu's Player tab
        // the text inside the line in the interface language, where the language has it; what follows sees the line as it is shown
        text = text with { Html = Loc.Html(text.Html, text.Runs), Runs = null };
        if (text.Type == BalloonModel.TextType)
        {
            // tg's balloon_alert: under the crosshair (D128), not in the chat.
            _balloon.Add(HtmlText.ToPlain(text.Html), App.NowSeconds);
            return;
        }
        ChatEntry entry = _chatLog.Add(text.Type, text.Html, App.NowSeconds); // M9 slice C: the chat window's log holds every line, as tg's chat does
        _consoleModel.OnServerText(text, App.NowSeconds, out string plain);
        ChatHighlight highlight = HighlightNew(HtmlText.ToPlain(text.Html), text.Html, quiet: entry == null); // chat.md 7.3
        if (entry != null)
            entry.Highlight = highlight;
        TranslateChat(entry); // D319
        PingOoc(entry);
        _lastServerText = ServerTextLog.OneLine(plain);
        GD.Print(ServerTextLog.LineOf(plain)); // the whole text: a long chat line or note is in the log as it came
    }

    private string Summary()
    {
        double seconds = App.NowSeconds - _startedAt;
        CultureInfo c = CultureInfo.InvariantCulture;
        (double ackLast, double ackMean, int ackN) = _session.Probe.Ack;
        (double motionLast, double motionMean, int motionN) = _session.Probe.Motion;
        PredictionCounters pc = _session.Prediction.Counters;
        // Summary runs once, when the program quits: the audio line goes with it (the smoke reads it).
        if (_sound != null)
            GD.Print(_sound.SmokeLine());
        return string.Create(c, $"{_feed?.Description} phase={_feed?.Phase} seconds={seconds:0.0} frames={_frames} tick={_feed?.Tick} deltas={_feed?.DeltaCount} entities={_feed?.Count} others_seen={_session?.OthersSeen} others_moved={_session?.OthersMoved} peak_speed={_session?.OthersSpeed.Max:0.0}m/s p99_speed={_session?.OthersSpeed.P99:0.0}m/s own_p99_speed={_session?.OwnSpeed.P99:0.0}m/s own_seen={_ownSeen} inputs={_feed?.LastSentSeq} acked={_feed?.LastAppliedSeq} ack_ms={ackMean:0}/{ackN} motion_ms={motionMean:0}/{motionN} reconciled={pc.Reconciliations} corrections={pc.Corrections} snaps={pc.Snaps} mismatches={pc.Mismatches} max_err_m={pc.MaxErrorTiles * 2:0.00} hud_items={_hudLayer?.ItemCount} chunks={_map?.ChunkCount} props={_map?.PropCount} pieces={_map?.PieceCount} handed_over={_map?.HandedOver} waited_textures={_map?.WaitedForTextures} atlas={_map?.AtlasEntries} map_load_s={_map?.LoadSeconds:0.00} quality={_appliedQuality} interaction_ms={(_frames > 0 ? _interactionTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / _frames : 0):0.000}/{_interactionMax * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0.00}");
    }

    // ---- options ----

    internal static PlayOptions LoadOptions(ClientArgs args)
    {
        PlayOptions options;
        if (args.Automated)
        {
            // A scripted run does not read or change the player's own file: the same run on every machine.
            options = new PlayOptions();
        }
        else
        {
            var errors = new List<string>();
            string path = FileAccess.FileExists(OptionsPath) ? OptionsPath : DefaultOptionsPath;
            if (path == DefaultOptionsPath)
                GD.Print("[anomaly] options: a new player, starting from the shipped settings");
            string text = FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : null;
            options = PlayOptions.Parse(text, errors);
            foreach (string error in errors)
                GD.PrintErr($"[anomaly] options file: {error}");
        }
        foreach ((string name, string value) in args.Options)
            options.TrySet(name, value, out _);
        foreach ((string action, string key) in args.Binds)
            options.TrySetBinding(action, key, out _);
        return options;
    }

    private void SaveOptions()
    {
        if (App.Instance.Args.Automated || EditorOn || _optionsReset) // the map editor's look is its own: it never writes the game's options
            return;
        using FileAccess file = FileAccess.Open(OptionsPath, FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PrintErr($"[anomaly] options: could not save {OptionsPath}: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(_options.ToText());
    }

    private bool _optionsReset; // Reset all settings was done: nothing writes the options back before the restart

    // Settings, Reset all settings: the options file and the dev windows' layout are deleted and the game starts again with the
    // same command line, from the shipped settings (a new player's). The admin keys, the speech models and the map editor's files stay.
    private void ResetSettings()
    {
        _optionsReset = true;
        Dev.ImGuiLayer.StopSavingLayout();
        foreach (string path in new[] { OptionsPath, "user://imgui.ini" })
        {
            if (FileAccess.FileExists(path) && DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path)) != Error.Ok)
                GD.PrintErr($"[anomaly] settings reset: could not delete {path}");
        }
        GD.Print("[anomaly] settings reset: restarting with the default settings");
        string[] user = OS.GetCmdlineUserArgs();
        OS.SetRestartOnExit(true, user.Length == 0 ? OS.GetCmdlineArgs() : [.. OS.GetCmdlineArgs(), "--", .. user]);
        App.Instance.Quit(0);
    }

    private static bool IsLoopback(string host)
        => host == "localhost" || host == "::1" || host == "127.0.0.1" || (host != null && host.StartsWith("127.", StringComparison.Ordinal));

    private static int StableSeed(string name)
    {
        int hash = 17;
        foreach (char ch in name)
            hash = unchecked(hash * 31 + ch);
        return hash & 0x7FFFFFFF;
    }

    // D346: the own body's eye by its standing picture (BodyEyes), measured while it stands (a lying picture is turned), and what is over
    // its cell (a body taller than the walls stays under a ceiling); null for a human of normal height (a shorter one: Q17, its height filters).
    private float _eyeLift; // how far the own eye is raised over the floor of its level beside its height over the feet, metres
    private long _bodyTopOf;
    private float _bodyTop, _bodySize = 1f; // by nature, and how many times as high it is drawn now

    private float? OwnBodyEye(long own, bool notBody, RenderPose pose)
    {
        if (notBody || own == 0 || _feed.Replica == null || !_feed.Replica.TryGet(own, out ReplicaEntity body) || body.IsExosuit())
            return null;
        if (own != _bodyTopOf)
        {
            _bodyTopOf = own;
            (_bodyTop, _bodySize) = (0f, 1f);
        }
        if (_entities.TryGetBodyTop(own, out float top, out float size))
        {
            _bodySize = size;
            if ((body.State.Posture & PostureBits.Lying) == 0)
                _bodyTop = top / size;
        }
        bool covered = BodyEyes.Covered(_feed.Replica, (int)Math.Round(pose.X), (int)Math.Round(pose.Y), pose.Z);
        return BodyEyes.For(body.TypePath, _bodyTop * _bodySize, covered, BodyEyes.HeightCut(_feed.Replica, body.State.Appearance), _bodySize);
    }
}
