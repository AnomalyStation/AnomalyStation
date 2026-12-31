using System.Linq;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.Play;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client;

/// <summary>What <see cref="EntityLayer.TryPick"/> found under the crosshair.</summary>
/// <param name="EntityId">The entity's world id (what a click action names, <c>ActionMessage.Target</c>).</param>
/// <param name="Distance">Along the ray, in metres.</param>
/// <param name="Point">Where the ray met it.</param>
public readonly record struct EntityPick(long EntityId, float Distance, Vector3 Point);

/// <summary>
/// A drawn picture for the anatomical focus (<see cref="EntityLayer.FocusOf"/>): its billboard, the picture shown, the zone of each of its pixels and
/// which of them are a lost body part's area (null for both: no body-part map).
/// </summary>
public sealed record FocusPicture(Billboard Board, ComposedRaster Picture, AimZone[] Zones, bool[] Missing);

/// <summary>
/// One node per replicated entity (D104). A mob or an item with an appearance is a <see cref="Billboard"/>: tg's own picture composed from its
/// appearance (<see cref="AppearanceTextures"/>), a Y-axis billboard whose frame is chosen by the angle between the viewer and the mob's facing
/// (the replicated yaw), or tg's rotated sprite on a floor quad when it lies (<c>Posture</c>). An entity that has no appearance (or whose icons
/// are not converted) keeps M1's placeholder: a capsule with a nose for a mob, a box for anything else. Poses come from <see cref="Poses"/>
/// (M2 P8's source: the interpolated samples, the predicted own capsule) or, until one is set, from the replica's own samples. The own
/// capsule can be hidden (first person, D101). Names are never drawn above heads (D56); a debug overlay can show them (F4).
/// <para>
/// <see cref="TryPick"/> is the pick interface of the click ray (M2 P8): the entity whose picture the ray hits, walls in front of it hiding it.
/// </para>
/// </summary>
public partial class EntityLayer : Node3D
{
    private static readonly Color[] Palette =
    {
        new(0.90f, 0.35f, 0.30f), new(0.30f, 0.65f, 0.90f), new(0.95f, 0.75f, 0.25f), new(0.45f, 0.80f, 0.40f),
        new(0.75f, 0.45f, 0.90f), new(0.95f, 0.55f, 0.20f), new(0.35f, 0.85f, 0.75f), new(0.90f, 0.50f, 0.70f),
    };

    private readonly Dictionary<long, Entry> _entries = new();
    private readonly ParticleSources _particleSources = new(); // DV687: the particle sets of each picture, found once
    private readonly List<Entry> _list = new();
    private readonly List<Entry> _flatPictures = new();
    private readonly GroundSettling _settling = new();
    private Func<(int, int, int), float> _decalHeight;
    private readonly HashSet<long> _seenOthers = new();
    private readonly HashSet<long> _movedOthers = new();
    private readonly Dictionary<long, Entry> _visuals = new(); // M4v slice 3 (protocol version 10): tg's short-lived visuals (NetField.VisHost)
    private readonly List<long> _emptyHosts = new();
    private readonly Dictionary<long, List<Entry>> _insets = new(); // M8x (D210): a host's visual helpers (/atom/movable/visual), drawn into its picture
    private VisInsets _insetLooks;

    private IWorldFeed _feed;
    private ReplicaWorld _replica;
    private ReplicaTables _tables;
    private CapsuleMesh _capsule;
    private BoxMesh _nose;
    private BoxMesh _marker;
    private bool _namesBuilt;
    private double _lastUpdateAt = -1;
    private MapRenderer _map;
    private readonly ThrowClock _throws = new();
    private static Shader _spinShader;
    private static Shader _animateShader;
    private double _renderTick; // the render tick of this Update (animate() chains play on the server's clock)
    private long _ownId; // the own mob of this Update
    private bool _hideOwn; // first person: the own mob is not drawn

    /// <summary>Whether the own body is not drawn: the camera is its eye.</summary>
    public bool HidesOwn => _hideOwn;


    /// <summary>Where the mirror that reflects the view now sees the world from (tile coordinates; null: no mirror): the own body, not drawn in first person, shows it its side.</summary>
    public Vector2? MirrorViewer { get; set; }

    /// <summary>T5a: the first-person eye looks down at its own body (<see cref="LookDown.ShowsOwnBody"/>): the body is drawn whole, not as its shadow alone.</summary>
    public bool OwnBodyInView { get; set; }

    /// <summary>DV1721: the own player holds a movement key this frame (a lying own body crawls only then).</summary>
    public bool OwnMoving { get; set; }

    /// <summary>DV1721: another lying body faster than this (metres a second) is carried, not crawling.</summary>
    private const double CrawlFastestMetresPerSecond = 3.0;

    private const double HeldSupportSeconds = 0.5;

    private double _frameNow; // the frame's time (seconds), for the lying jolts

    /// <summary>DV127: support point under the centre of the own horizontal human picture this frame.</summary>
    public (Vector3 Position, ProneOrbit Body)? ProneOrbitAnchor { get; private set; }

    // the main camera's eye at the last update: the lying cards roll toward it (DV1721)
    private Vector3 _eyeWorld;

    /// <summary>DEVIATION(DV1721): the own lying body's head (its card's head point, world), where the first-person eye goes; null standing.</summary>
    public Vector3? OwnLyingHead { get; private set; }

    /// <summary>DV1721: the own mob lies on a bed's top (last frame): in first person its body is drawn, still, for its own eye.</summary>
    public bool OwnOnBed { get; private set; }

    /// <summary>
    /// DV1442 (<see cref="LookDown.NearFade"/>): the view the standing pictures near the camera are faded for: whether it is the first person,
    /// its pitch (radians, up positive), its vertical field of view (degrees) and the eye's height over the feet (metres).
    /// </summary>
    public (bool FirstPerson, double Pitch, double FovDegrees, double EyeMetres) NearView { get; set; }

    // this Update's camera on the floor (metres, Godot's x and z) and the way its view faces there (LookDown.Ahead); no camera: no fade
    private bool _nearCamera;
    private double _nearX, _nearZ, _nearAheadX, _nearAheadZ, _nearPlane;

    /// <summary>
    /// shortcut: a mob farther than this from the mirror's own eye (tiles) keeps the main camera's facing in the mirror too (a long reach
    /// costs a second picture for every mob it covers, every frame; a mirror's own small room rarely has one this far in view anyway).
    /// </summary>
    private const float MirrorReflectRangeTiles = 16f;

    /// <summary>D176: the own mob's gun fired (tg's firing effect on the own mob), with the flash's colour: the first-person gun kicks and flashes (ViewModel).</summary>
    public Func<Color, ShotFlash> OwnFired { get; set; }

    /// <summary>DV2044: whether a flash of the own gun that the server tells of was shown already, as the round was fired (<see cref="OwnFlash"/>).</summary>
    public Func<bool> OwnFlashShown { get; set; }

    /// <summary>D285: where the own first-person gun's muzzle looks to be (ViewModel.TryMuzzle), false without one.</summary>
    public delegate bool MuzzleQuery(out Vector3 world);

    /// <summary>D285: the own bolts start at this muzzle and join their true line (from the gun, DV2047, or the eye, DV94) where that meets something.</summary>
    public MuzzleQuery OwnMuzzle { get; set; }

    /// <summary>DV2047: where from the eye, in the camera's space, the own shot was fired whose line starts at a point of the world; null when it is none of the own ones.</summary>
    public Func<Vector3, Vector3?> OwnGunAt { get; set; }

    /// <summary>How far (metres) the line of <paramref name="shot"/>, fired by <paramref name="shooter"/>, goes from a point along a unit way before it meets something.</summary>
    public delegate float ReachQuery(ReplicaEntity shot, Vector3 from, Vector3 way, long shooter);

    /// <summary>Where a shot meets something, for the way it is drawn from its gun.</summary>
    public ReachQuery ShotReach { get; set; }

    /// <summary>
    /// D285: how far a bolt flies from the gun to its line, how near the muzzle its line must start to be the own (metres), and how near a mob's
    /// middle it must start to be that mob's (metres: its line starts at its eye, DV94).
    /// </summary>
    // ShooterReach: the server trusts a shooter's eye up to 0.75 tile (1.5 m) from the mob, and a moving shooter is drawn a little behind
    // where it fired; a nearer reach missed him and drew the shot from his eye's height instead of his gun
    private const float OwnShotReach = 3f, ShooterReach = 2f;
    private static readonly Vector3 OwnMuzzleFallback = new(0.2f, -0.25f, -0.5f); // in the camera's space

    /// <summary>D285: a shot and a flash of one firing: the flash takes the shot's colour (the owner, 2026-10-28: a laser's flash was not the laser's colour).</summary>
    private const double SameFiringSeconds = 0.3;

    private const float SameFiringMetres = 3f;

    private readonly List<(ShotFlash Flash, Vector3 At, double Time)> _recentFlashes = new();
    private readonly List<(Vector3 Origin, Color Colour, double Time)> _recentShots = new();

    /// <summary>How many mobs and other entities are drawn.</summary>
    public int MobCount { get; private set; }

    public int OtherCount => _list.Count - MobCount;

    /// <summary>How many short-lived visuals (tg's <c>flick_overlay_view</c>, protocol version 10) are drawn now.</summary>
    public int VisualCount => _visuals.Count;

    /// <summary>Distinct other mobs seen so far, and how many of them were seen to move (the run summary).</summary>
    public int OthersSeen => _seenOthers.Count;

    public int OthersMoved => _movedOthers.Count;

    /// <summary>
    /// The fastest drawn speed of any entity over one frame, in metres per second, ignoring teleports (a step of more than
    /// 2.5 tiles in a frame): a walk of one tile per 3 ticks is 13.3 m/s, so a value near it (and not much above) means the
    /// motion is smooth; a jump from tick to tick would show as a spike.
    /// </summary>
    public double PeakSpeed { get; private set; }

    /// <summary>The icons and compositor behind the pictures (M2 P8's HUD draws screen objects through the same instance); null before <see cref="Bind"/>.</summary>
    public AppearanceTextures Textures { get; private set; }

    /// <summary>How many sides the pictures of an appearance have (1, 4 or 8); 1 while its icons are being read.</summary>
    public int DirectionsOf(Anomaly.Protocol.TableRef appearance) => Textures != null && _tables != null ? Textures.Directions(_tables, appearance) : 1;

    /// <summary>Where a thing at rest on a tile is drawn (a closet's shelf, a table's top: <see cref="MapRenderer.TryRest"/>); null: on the floor.</summary>
    public delegate bool RestResolver(long entityId, int x, int y, int z, float? height, out Vector3 world, out bool onSlot);

    /// <summary>The resolver of resting places (docs/ai/specs/models.md); null: things lie on the floor.</summary>
    public RestResolver Rest { get; set; }

    /// <summary>
    /// Where a thing is drawn that lies in an open crate or on a rolling table (<see cref="MapRenderer.TryRestIn"/>): the place on a shelf, or how far from where that is drawn; false:
    /// it lies in nothing.
    /// </summary>
    public delegate bool RestInResolver(ReplicaEntity item, out Vector3 at, out bool onSlot);
    public RestInResolver RestIn { get; set; }

    /// <summary>The height a body lying on a tile is drawn at, above the floor (a bed's top: <see cref="MapRenderer.TryLieOn"/>, DV127); false: on the floor.</summary>
    public delegate bool LieSupportResolver(int x, int y, int z, out float height, out (string Model, float Yaw, Vector3 Offset) support);
    public LieSupportResolver LieOn { get; set; }

    /// <summary>D325: the height a thing without a body of its own on a ramp is drawn at, by where on the tile it is (tg's stairs: <see cref="MapRenderer.TryRampOn"/>, DV370).</summary>
    public delegate bool RampResolver(float x, float y, int z, out float height);
    public RampResolver RampOn { get; set; }

    /// <summary>DV900: true while the echolocation's view is on: the private images (the replica's visuals numbered below zero) are not drawn.</summary>
    public bool HideImages { get; set; }

    /// <summary>The pose source (M2 P8's <see cref="IPoseSource"/>); null: the layer reads the replica's samples itself.</summary>
    public IPoseSource Poses { get; set; }

    /// <summary>Entities drawn as pictures (the rest are placeholders), for the run summary.</summary>
    public int PictureCount { get; private set; }

    private IStaticPropHost _host;

    /// <summary>
    /// Starts following <paramref name="feed"/>. <paramref name="textures"/> (null: the layer makes its own) is the picture source the map
    /// renderer shares; <paramref name="host"/> (the map renderer, M3 P6) draws the static props itself: an entity it claims gets no node
    /// until it moves (the static-versus-moving rule), when the host hands it back.
    /// </summary>
    public void Bind(IWorldFeed feed, AppearanceTextures textures = null, IStaticPropHost host = null)
    {
        _feed = feed;
        _host = host;
        _capsule = new CapsuleMesh { Radius = TileSpace.CapsuleRadius, Height = TileSpace.CapsuleHeight };
        _nose = new BoxMesh { Size = new Vector3(0.18f, 0.18f, 0.3f) };
        _marker = new BoxMesh { Size = new Vector3(0.6f, 0.5f, 0.6f) };
        try
        {
            _replica = feed.Replica;
        }
        catch (NotImplementedException)
        {
            _replica = null; // a feed of version 1 has no appearance tables: placeholders only
        }
        if (_replica != null)
        {
            Textures = textures ?? new AppearanceTextures();
            _tables = Textures.TablesOf(_replica);
            _insetLooks = new VisInsets(_tables);
            if (!IconPaths.Exists)
                GD.PushWarning($"[anomaly] icons: {IconPaths.Root} holds no converted icons (run tools/Anomaly.Tools.Icons); entities are drawn as placeholders");
        }
        // the join's things too are built over the first frames, nearest first (mobs and visuals at once, as in play)
        foreach (ReplicaEntity entity in feed.Entities)
            Enqueue(entity);
        feed.Spawned += Enqueue;
        feed.Despawned += Remove;
        if (_replica != null)
            _replica.SoundsReceived += HearFootsteps;
        if (_host != null)
            _host.PropMoved += AddNode;
    }

    public override void _ExitTree()
    {
        if (_feed != null)
        {
            _feed.Spawned -= Enqueue;
            _feed.Despawned -= Remove;
        }
        if (_replica != null)
            _replica.SoundsReceived -= HearFootsteps;
        if (_host != null)
            _host.PropMoved -= AddNode;
    }

    // A point two tiles before the eye (tile coordinates), on the ground, the way the view faces (its yaw: past straight down the camera's
    // forward points back, T5a).
    // With side -1, a point two tiles behind it.
    /// <summary>
    /// DEVIATION(DV1721): the lying card's pose of <paramref name="e"/> (at <paramref name="position"/>, its head the way <paramref name="yaw"/> or its
    /// bed gives) for the main camera's eye, with the body's last measured half sizes.
    /// </summary>
    private LyingFrame SolveCard(Entry e, Vector3 position, byte yaw, bool humanoid)
    {
        // a crawled body's heading is the smooth one, not its yaw byte's steps
        float headYaw = !e.LiesOnTop && !double.IsNaN(e.Facing.Heading) ? -(float)(e.Facing.Heading * Math.PI / 180)
            : PlayerSpritePose.HeadYaw(yaw, e.Support.Model, e.Support.Yaw);
        (double headEast, double headNorth) = PlayerSpritePose.HeadWay(headYaw);
        Vector3 ground = position + (e.LiesOnTop ? e.Support.Offset : Vector3.Zero);
        // the own body on a bed, seen from its own head, lies still in the bed's plane: solved for an eye straight over it
        Vector3 eye = e.Entity.Id == _ownId && _hideOwn && e.LiesOnTop ? ground + Vector3.Up * 10f : _eyeWorld;
        (float length, float width) = e.BodyHalfSize;
        if (length <= 0f)
            (length, width) = (0.8f, 0.3f);
        var input = new LyingInput
        {
            Ground = new LyingVec(ground.X, -ground.Z, ground.Y),
            HeadEast = headEast,
            HeadNorth = headNorth,
            Eye = new LyingVec(eye.X, -eye.Z, eye.Y),
            HalfLength = length,
            HalfWidth = width,
            Kind = humanoid ? LyingKind.Humanoid
                : e.Entity.TypePath?.StartsWith("/mob/living/carbon/alien", StringComparison.Ordinal) == true ? LyingKind.Xeno : LyingKind.Other,
            OnBed = e.LiesOnTop,
            BedModel = e.Support.Model,
            CrawlPhase = e.Crawl?.Phase ?? 0,
            CrawlAmount = e.LiesOnTop ? 0 : e.Crawl?.Amount ?? 0,
            WasSide = e.LyingSide,
        };
        if (e.Jolt != null && !e.LiesOnTop)
            (input.JoltEast, input.JoltNorth, input.JoltAmount) = e.Jolt.At(_frameNow);
        return LyingPose.Solve(input);
    }

    private static StandardMaterial3D _lyingShadowMaterial;
    private static PlaneMesh _lyingShadowMesh;

    // DV1721: the soft oval under a lying body, along its axis, on the surface it lies on (surfaceY), sized by its picture and the tuning
    private void PlaceLyingShadow(Entry e, in LyingFrame card, float surfaceY)
    {
        if (e.LyingShadow == null)
        {
            _lyingShadowMaterial ??= new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                DisableReceiveShadows = true,
                RenderPriority = 10, // over the floor's own blended layers
                AlbedoTexture = new GradientTexture2D // black in the middle, fading out to the oval's edge
                {
                    Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f),
                    FillTo = new Vector2(1f, 0.5f),
                    Width = 64,
                    Height = 64,
                    Gradient = new Gradient { Offsets = [0.4f, 1f], Colors = [new Color(0, 0, 0, 1), new Color(0, 0, 0, 0)] },
                },
            };
            _lyingShadowMesh ??= new PlaneMesh { Size = Vector2.One };
            e.LyingShadow = new MeshInstance3D { Mesh = _lyingShadowMesh, MaterialOverride = _lyingShadowMaterial, TopLevel = true,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            e.Node.AddChild(e.LyingShadow);
        }
        var along = new Vector3((float)card.Axis.East, 0f, -(float)card.Axis.North);
        along = along.LengthSquared() > 1e-6f ? along.Normalized() : Vector3.Right;
        var across = along.Cross(Vector3.Up); // x along, y up, z = x cross y: a right-handed basis
        float scale = (float)LyingTuning.ShadowScale;
        (float halfLength, float halfWidth) = e.BodyHalfSize.Length > 0f ? e.BodyHalfSize : (0.8f, 0.3f);
        float length = 2.5f * halfLength * scale, width = Math.Max(3.6f * halfWidth, 1.5f * halfLength) * scale; // well past the picture, so it shows round it
        Vec3 middle = PlayerSpritePose.Shader(card.Centre);
        e.LyingShadow.GlobalTransform = new Transform3D(new Basis(along * length, Vector3.Up, across * width),
            new Vector3((float)middle.X, surfaceY + 0.02f, (float)middle.Z));
        _lyingShadowMaterial.AlbedoColor = new Color(1, 1, 1, (float)LyingTuning.ShadowOpacity);
    }

    private static (double X, double Y) FrontViewer(Camera3D camera, double viewerX, double viewerY, int side = 1)
    {
        (double aheadX, double aheadZ) = LookDown.Ahead(camera.GlobalBasis.X.X, camera.GlobalBasis.X.Z);
        return (viewerX + aheadX * 2 * side, viewerY - aheadZ * 2 * side);
    }

    // How far a free vehicle's picture stands before or behind its rider's (metres): past the rider's thick body, both ways.
    private const float RideOverRider = 0.15f;

    // A thing the eye sits on (the own wheelchair, a chair): the bearing from it to the eye is undefined there (BillboardMath.ChooseDir would
    // show its front whichever way it faces), so it is seen from behind the eye, as the view looks over it.
    private const double UnderEyeTiles = 0.25;

    private static bool UnderEye(RenderPose pose, double viewerX, double viewerY)
    {
        double dx = pose.X - viewerX, dy = pose.Y - viewerY;
        return dx * dx + dy * dy < UnderEyeTiles * UnderEyeTiles;
    }

    private static readonly byte[] SelfSideDirs = { ByondDir.South, ByondDir.East, ByondDir.North, ByondDir.West };
    private static readonly StringName[] SelfSideParams = { "anomaly_self_south", "anomaly_self_east", "anomaly_self_north", "anomaly_self_west" };
    private readonly ComposedRaster[] _selfSides = new ComposedRaster[4];
    private readonly ComposedRaster[] _selfPublishedSides = new ComposedRaster[4];
    private readonly ImageTexture[] _selfTextures = new ImageTexture[4];
    private const int SelfSideSize = 128; // a 32 or 64 pixel picture at a whole multiple; a bigger one loses some pixels in the reflection
    private float _selfYaw;
    private bool _selfPublished;

    // The own hidden body's four sides and facing for the reflecting surfaces (PublishSelfReflection): a pane beside the body shows its side,
    // not the front (the owner, 2026-11-18). A lying body or a still icon shows its one picture on every side.
    // shortcut: four sides even for an eight-direction icon (the mobs' are four); its diagonals need four more globals.
    private void NoteSelfSides(IAppearanceSource tables, TableRef appearance, double seconds, Dictionary<AppearanceEntry, IReadOnlyList<FilterEntry>> filterLooks,
        ComposedRaster picture, bool lying, byte yaw)
    {
        bool turns = !lying && Textures.Directions(tables, appearance) > 1;
        for (int i = 0; i < SelfSideDirs.Length; i++)
            _selfSides[i] = turns && Textures.TryGet(tables, appearance, SelfSideDirs[i], seconds, out ComposedRaster side, out _, rootOpaque: false, filterLooks: filterLooks)
                ? side : picture;
        _selfYaw = yaw * MathF.Tau / 256f;
    }

    // The own hidden body's picture and place for the reflecting surfaces' shaders (shaders/self_reflection.gdshaderinc); null: none (third
    // person, no body, nothing drawn).
    private void PublishSelfReflection(Entry own)
    {
        Billboard board = own?.Billboard;
        GodotObject picture = board != null && own.NodeVisible ? board.PictureTexture.AsGodotObject() : null;
        if (picture == null || _selfSides[0] == null)
        {
            if (_selfPublished)
                RenderingServer.GlobalShaderParameterSet("anomaly_self_at", Vector4.Zero);
            _selfPublished = false;
            return;
        }
        for (int i = 0; i < _selfSides.Length; i++)
        {
            if (ReferenceEquals(_selfSides[i], _selfPublishedSides[i]))
                continue;
            // The shaders keep the same four textures of one size and a new picture only changes their pixels (the shader reads them by
            // their fraction of the picture): another texture, or this one at another size, makes Godot rebuild every material that reads
            // it and prepare again each mesh drawn with them (all the station's glass, 20-30 ms a time)
            Image image = AppearanceTextures.ToImage(_selfSides[i].Image.Resized(SelfSideSize, SelfSideSize));
            if (_selfTextures[i] == null)
            {
                _selfTextures[i] = ImageTexture.CreateFromImage(image);
                RenderingServer.GlobalShaderParameterSet(SelfSideParams[i], _selfTextures[i]);
            }
            else
                _selfTextures[i].Update(image);
            _selfPublishedSides[i] = _selfSides[i];
        }
        Vector3 at = board.GlobalPosition;
        var plane = PlayerSpritePose.ReflectionPlane(at.Y, _selfYaw, board.LiesFlat, board.FlatYaw, board.SpriteDepth);
        RenderingServer.GlobalShaderParameterSet("anomaly_self_yaw", plane.Yaw);
        RenderingServer.GlobalShaderParameterSet("anomaly_self_sway", board.Sway);
        SpriteRect rect = board.Rect;
        RenderingServer.GlobalShaderParameterSet("anomaly_self_at", new Vector4(at.X, plane.Height, at.Z, plane.Mode));
        RenderingServer.GlobalShaderParameterSet("anomaly_self_rect", new Vector4((float)rect.Left, (float)rect.Right, (float)rect.Bottom, (float)rect.Top));
        _selfPublished = true;
    }

    /// <summary>
    /// DV890: how far the picture of the entity <paramref name="id"/> is raised on the mob it rides (metres, as last drawn), so the own eye rises
    /// with a carried body; false when it rides none.
    /// </summary>
    public bool TryRiderLift(long id, out float metres)
    {
        metres = 0f;
        if (!_entries.TryGetValue(id, out Entry e) || e.Mount == null)
            return false;
        metres = e.RiderLift;
        return true;
    }

    /// <summary>How far the picture of the entity <paramref name="id"/> is raised by its own pixel_z (metres, as last drawn: a stool's sitter), so the own eye rises with it.</summary>
    public float SeatLiftOf(long id) => _entries.TryGetValue(id, out Entry e) ? e.SeatLift : 0f;

    /// <summary>How far the picture of a body is raised over its feet (metres, as last drawn): on a stool, on the back of another mob, in the air. What it carries is as much higher.</summary>
    internal float PictureLiftOf(ReplicaEntity body) => _entries.TryGetValue(body.Id, out Entry e) && e.Entity == body ? e.SeatLift + e.RiderLift + e.Hover : 0f;

    /// <summary>Places every entity at <paramref name="renderTick"/>.</summary>
    public void Update(double renderTick, double nowSeconds, long ownId, bool hideOwn, bool showNames)
    {
        _frameNow = nowSeconds;
        if (showNames && !_namesBuilt)
            BuildNameLabels();
        // The real time between frames (the engine's own frame delta is smoothed and not the elapsed time).
        double deltaSeconds = _lastUpdateAt < 0 ? 0 : nowSeconds - _lastUpdateAt;
        _renderTick = renderTick;
        _lastUpdateAt = nowSeconds;
        _ownId = ownId;
        ProneOrbitAnchor = null;
        OwnLyingHead = null;
        OwnOnBed = false;
        _hideOwn = hideOwn;
        Camera3D camera = GetViewport()?.GetCamera3D();
        double viewerX = 0, viewerY = 0;
        int viewerZ = TileSpace.GroundLevel;
        bool hasViewer = camera != null;
        if (hasViewer)
        {
            Vector3 eye = camera.GlobalPosition;
            _eyeWorld = eye;
            viewerZ = TileSpace.LevelAt(eye.Y);
            viewerX = eye.X / TileSpace.TileSize + 0.5;
            viewerY = -eye.Z / TileSpace.TileSize + 0.5;
            Vector3 right = camera.GlobalTransform.Basis.X;
            (_nearAheadX, _nearAheadZ) = LookDown.Ahead(right.X, right.Z);
            (_nearX, _nearZ, _nearPlane) = (eye.X, eye.Z, camera.Near);
        }
        _nearCamera = hasViewer;
        using (Dev.FrameProbe.Scope("entities/AddPending"))
            AddPending(viewerX, viewerY, viewerZ);
        DropLanded();

        // DV46: where the own body is drawn and the own mob's server tile, for the particles of the own body (NearEyeFade.OwnShift).
        bool hasOwn = _entries.TryGetValue(ownId, out Entry ownEntry) && TryPose(ownEntry.Entity, renderTick, out _ownPose);
        FindInsets();
        _flatPictures.Clear();
        bool hasLoosePictures = false;
        int pictures = 0;
        foreach (Entry e in _list)
        {
            e.DrawnProne = false;
            if (!TryPose(e.Entity, renderTick, out RenderPose pose))
                continue;
            // a mob let out of a morgue slides from it by tg's animate(): its capsule's own glide between the same two tiles would move it twice
            if (e.Entity.IsMob() && AnimationPlayback.FromNextTile(e.Entity.Animation, renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond))
                pose = pose with { X = e.Entity.State.X, Y = e.Entity.State.Y };
            if (NearEyeFade.Applies(e.Entity.TypePath))
            {
                if (!e.ShiftKnown && hasOwn)
                {
                    EntityState mine = ownEntry.Entity.State;
                    EntityState at = e.Entity.State;
                    (e.ShiftX, e.ShiftY) = NearEyeFade.OwnShift((int)at.X, (int)at.Y, at.Z, (int)mine.X, (int)mine.Y, mine.Z, _ownPose.X, _ownPose.Y);
                    e.ShiftKnown = true;
                }
                pose = pose with { X = pose.X + e.ShiftX, Y = pose.Y + e.ShiftY };
            }
            Entry pointedAt = null;
            if (e.Entity.TypePath?.StartsWith(PointArrowType, StringComparison.Ordinal) == true
                && _tables.TryGetAppearance(e.Entity.State.Appearance, out AppearanceEntry pointAppearance))
            {
                if (!e.HasLast)
                {
                    // tg's slide (point.dm: animate to the target, 1.7 ds, EASE_OUT) starts at the pointer: its tile at the hand's height
                    e.PointStart = new Vector3(TileSpace.WorldX(pose.X), TileSpace.WorldY(pose.Z) + PointHandHeight, TileSpace.WorldZ(pose.Y));
                    e.PointBorn = nowSeconds;
                }
                (float pointX, float pointY) = PointArrowPlacement.Target(pose.X, pose.Y, pointAppearance);
                pose = pose with { X = pointX, Y = pointY };
                // DV232: the server's aimed point (the arrow's shot line); an arrow on a thing follows it, kept at the same offset from it
                if (!e.HasLast && e.Entity.Shot is ShotState aimed)
                {
                    const float m = TileSpace.TileSize / 32f;
                    e.PointSpot = new Vector3((float)(aimed.OriginX / 32.0 - 0.5) * TileSpace.TileSize, TileSpace.WorldY(pose.Z) + (float)aimed.HeightPixels * m,
                        -(float)(aimed.OriginY / 32.0 - 0.5) * TileSpace.TileSize);
                    if (PointedEntry(e, pointX, pointY, pose.Z) is Entry thing)
                        (e.PointFollow, e.PointSpot) = (thing.Entity.Id, e.PointSpot - thing.LastPosition);
                }
                pointedAt = PointedEntry(e, pointX, pointY, pose.Z);
            }
            // DV890: a mob riding a mob (version 103's mount) is drawn on it (RiderPose); its picture does not step
            long mountId = e.Entity.IsMob() ? RiderPose.MountId(e.Entity.State) : 0;
            e.Mount = mountId != 0 && _entries.TryGetValue(mountId, out Entry mountEntry) && mountEntry.Entity.IsMob() ? mountEntry : null;
            // DV434: a standing mob's picture steps as it moves over the ground
            // (a rider buckled to a vehicle or a seat is carried, not walking: it does not step either)
            bool steps = e.Entity.IsMob() && e.Mount == null && !PostureBits.IsLying(pose.Posture) && !PostureBits.IsIncorporeal(pose.Posture)
                && !PostureBits.IsBuckled(e.Entity.State.Posture);
            if (steps && e.HasPose && deltaSeconds > 0)
                (e.Walk ??= new WalkSway()).Step(Math.Sqrt((pose.X - e.Pose.X) * (pose.X - e.Pose.X) + (pose.Y - e.Pose.Y) * (pose.Y - e.Pose.Y)) * TileSpace.TileSize, deltaSeconds,
                    e.Entity.IsExosuit() ? WalkSway.ExosuitStepMetres : e.Entity.HasPos ? WalkSway.CapsuleStepMetres : WalkSway.TileStepMetres);
            // DV1721: a lying body's card rocks as it crawls
            if (e.Entity.IsMob() && PostureBits.IsLying(pose.Posture) && e.HasPose && deltaSeconds > 0)
            {
                double movedEast = (pose.X - e.Pose.X) * TileSpace.TileSize, movedNorth = (pose.Y - e.Pose.Y) * TileSpace.TileSize;
                double moved = Math.Sqrt(movedEast * movedEast + movedNorth * movedNorth);
                if (moved > WalkSway.JumpMetres || pose.Z != e.Pose.Z)
                    moved = movedEast = movedNorth = 0; // a teleport or a level change
                e.LyingSpeed += (moved / deltaSeconds - e.LyingSpeed) * Math.Min(1.0, deltaSeconds * 8);
                bool held = e.Mount != null || PostureBits.IsBuckled(e.Entity.State.Posture);
                // it crawls only by its own will: the own body while its keys are held, another while it moves at no more than a crawl's
                // speed, not thrown and not limp; else it is carried off: it slides without rocking or turning, its trailing side lifted
                bool crawling = !held && !e.Entity.IsThrown && (e.Entity.Id == ownId ? OwnMoving
                    : !PostureBits.IsLimp(pose.Posture) && e.LyingSpeed <= CrawlFastestMetresPerSecond);
                (e.Crawl ??= new CrawlSway()).Step(crawling ? moved : 0, deltaSeconds);
                if (crawling)
                    e.Facing.Moved(movedEast, movedNorth, pose.Yaw); // and turns its head the way it crawls (LyingFacing)
                e.Facing.Ease(deltaSeconds);
                // thrown or knocked back (tg's throw), it lifts its trailing side once as it flies off; pulled, drifting or blown it only slides
                if (!held && e.Entity.IsThrown && !e.Thrown && moved > 0)
                    (e.Jolt ??= new LyingJolt()).Kick(-movedEast, -movedNorth, nowSeconds);
                if (moved > 0 || !e.Entity.IsThrown)
                    e.Thrown = e.Entity.IsThrown && !held;
            }
            e.Pose = new EntityPose(pose.X, pose.Y, pose.Z, pose.Dir);
            e.HasPose = true;
            var position = new Vector3(TileSpace.WorldX(pose.X), TileSpace.WorldY(pose.Z) + pose.Rise, TileSpace.WorldZ(pose.Y)); // a level change's rise (DV371), a body's feet on what it stands on
            // DEVIATION(DV370): on the stairs' flight a thing is drawn up it
            if (!pose.OnFeet && RampOn != null && RampOn(pose.X, pose.Y, (int)MathF.Round(pose.Z), out float ramp))
                position.Y += ramp;
            if (e.HasLast && deltaSeconds > 0.0005)
            {
                float step = position.DistanceTo(e.LastPosition);
                if (step < 2.5f * TileSpace.TileSize)
                {
                    PeakSpeed = Math.Max(PeakSpeed, step / deltaSeconds);
                }
            }
            e.LastPosition = position;
            e.HasLast = true;
            GroundMotion motion = e.Ground.Motion(e.Entity, renderTick);
            e.GroundInFlight = motion == GroundMotion.Flight;
            Vector3 inside = default;
            bool onShelf = false, liesIn = RestIn != null && e.Entity.State.Mount != 0 && !e.Entity.IsMob() && RestIn(e.Entity, out inside, out onShelf); // (DV2024)
            bool offMiddle = pose.OnFeet && !e.Entity.IsMob() && !liesIn; // a thing with a place and a height of its own (DV2023)
            e.OffTile = !e.Entity.FlightAt(renderTick).IsNone && (e.Entity.IsMob() || PropKinds.IsItem(e.Entity.TypePath)) || offMiddle && PropKinds.IsItem(e.Entity.TypePath);
            // A thing at rest on a tile lies on what is there: a closet's shelf (its own offset is not used), a table's top.
            e.OnSlot = false;
            e.LiesOnTop = false;
            float feet = pose.OnFeet ? Math.Max(0f, pose.Rise) : 0f; // (a lying body on a table is as high as its top already)
            e.StandsAt = e.Mount != null || !PostureBits.IsLying(pose.Posture) ? feet : 0f;
            e.Support = default;
            var restCell = e.Entity.IsMob() && e.Mount == null && PostureBits.IsLying(pose.Posture)
                ? PlayerSpritePose.SupportCell(e.Entity.TypePath, e.Entity.State, pose, e.Entity.FlightAt(renderTick))
                : null;
            e.CanRest = restCell.HasValue;
            if (liesIn)
            {
                position = onShelf ? inside : position + inside;
                e.OnSlot = onShelf;
            }
            else if (Rest != null && !offMiddle && !e.Entity.IsMob() && PropKinds.IsItem(e.Entity.TypePath)
                && e.Ground.CanUseSupport(e.Entity.State, AtRest(pose, out int tx, out int ty), motion, out bool allowSlot)
                && Rest(e.Entity.Id, tx, ty, pose.Z, e.Entity.State.Flight.IsNone ? null : pose.Rise, out Vector3 rest, out bool onSlot) && (!onSlot || allowSlot))
            {
                position = onSlot ? rest : new Vector3(position.X, rest.Y, position.Z);
                e.OnSlot = onSlot;
            }
            // DEVIATION(DV127): a body lying on a bed, a stretcher or a table lies on its top (by the tile it is drawn over, so a patient wheeled on a stretcher stays on it)
            // (a buckled one by its server tile, its bed's: drawn with the bed mid-step, the tile it is drawn over may not be the bed's yet)
            else if (LieOn != null && restCell is { } lieCell && LieOn(lieCell.X, lieCell.Y, lieCell.Z, out float lieHeight, out e.Support))
            {
                position += new Vector3(0f, Math.Max(0f, lieHeight - feet), 0f);
                e.LiesOnTop = true;
                (e.LastLieHeight, e.LastSupport, e.LastLieAt) = (lieHeight, e.Support, nowSeconds);
            }
            // a body bag (or what slides into a morgue) lies on the tray, the bed or the table under it
            else if (LieOn != null && !offMiddle && e.Ground.Bulky && e.Ground.CanUseSupport(e.Entity.State, AtRest(pose, out int bagX, out int bagY), motion, out _)
                && LieOn(bagX, bagY, pose.Z, out float bagHeight, out e.Support))
                position += new Vector3(e.Support.Offset.X, bagHeight, e.Support.Offset.Z);
            // a body buckled to a pushed or pulled bed: its tile and the bed's cell change a moment apart, so for that moment it keeps the bed
            else if (restCell.HasValue && PostureBits.IsBuckled(e.Entity.State.Posture) && nowSeconds - e.LastLieAt < HeldSupportSeconds)
            {
                position += new Vector3(0f, e.LastLieHeight, 0f);
                e.Support = e.LastSupport;
                e.LiesOnTop = true;
            }
            // the owner (2026-10-26): the arrow stands over the thing pointed at where the 3D view draws it (on a table, a mob's head)
            if (e.PointSpot is Vector3 pointSpot)
            {
                // DV232: on the aimed point (or the followed thing's), drawn over everything (Billboard.OnTop), after tg's slide from the pointer
                position = e.PointFollow == 0 ? pointSpot
                    : _entries.TryGetValue(e.PointFollow, out Entry followed) && followed.HasLast ? followed.LastPosition + pointSpot : e.LastPosition;
                position = e.PointStart.Lerp(position, PointArrowPlacement.Slide(nowSeconds - e.PointBorn));
                // the same size on the screen near or far, as tg's 32-pixel arrow (the owner, 2026-10-31: a near door's was huge, a far floor's small)
                if (hasViewer)
                    e.Node.Scale = Vector3.One * PointArrowPlacement.ScreenScale(camera.GlobalPosition.DistanceTo(position), PointArrowScale);
            }
            else if (pointedAt != null)
                position = pointedAt.LastPosition + Vector3.Up * (pointedAt.Entity.IsMob() ? PointOverMob : PointOverThing);
            bool own = e.Entity.Id == ownId;
            // the own hidden body shows the side the mirror before it sees (MirrorViewer), not its back
            bool mirrored = own && hideOwn && !OwnBodyInView && MirrorViewer is Vector2;
            // With no mirror it shows its front for shadows. Glass traces its own view of the body (NoteSelfSides).
            (double eyeX, double eyeY) = mirrored ? (MirrorViewer.Value.X, MirrorViewer.Value.Y) : own && hideOwn && hasViewer ? FrontViewer(camera, viewerX, viewerY)
                : !own && hasViewer && UnderEye(pose, viewerX, viewerY) ? FrontViewer(camera, viewerX, viewerY, -1) : (viewerX, viewerY);
            bool shownAsPicture = UpdateVisual(e, pose, position, nowSeconds, hasViewer, eyeX, eyeY);
            if (shownAsPicture)
                pictures++;
            if (e.Billboard != null)
            {
                bool swaying = steps && e.Walk != null && shownAsPicture && e.Billboard.Shown;
                e.Billboard.Sway = (swaying ? (float)e.Walk.Roll : 0f) + ClimbShake.Sway(nowSeconds, pose.Climb); // DV1700: a ladder's climber rocks with each rung
                if (swaying)
                    e.Billboard.At += Vector3.Up * (float)e.Walk.Lift;
            }
            e.NodePosition = position;
            if (e.Placeholder != null)
            {
                e.Placeholder.Visible = !shownAsPicture;
                e.Placeholder.Rotation = new Vector3(0, TileSpace.DirYaw(pose.Dir), 0);
            }
            // D288 (the owner, 2026-10-29): in first person the own body is not drawn, but its picture still casts its shadow
            bool throughWalls = !own && SeeMobs && e.Entity.IsMob();
            if (e.Billboard != null)
            {
                e.Billboard.ShadowOnly = own && hideOwn && !OwnBodyInView; // reset when no longer own: an exosuit the pilot left stayed shadow-only
                e.Billboard.OwnBody = own && hideOwn;
                e.Billboard.FacesBack = own && hideOwn && !e.Billboard.FacesEye && !e.Billboard.LiesFlat; // T5a: its picture and its shadow, standing
                e.Billboard.ThroughWalls = throughWalls;
            }
            if (e.LyingShadow != null)
                e.LyingShadow.Visible = e.LyingShadowWanted && shownAsPicture && e.Billboard is { ShadowOnly: false } && LyingTuning.ShadowOpacity > 0;
            bool ownShadow = own && hideOwn && shownAsPicture; // its shadow, and its reflection in a mirror (Billboard.ShadowOnly)
            // DV374: a mob the own SEE_MOBS shows is drawn whatever the third-person sight hides
            e.NodeVisible = own ? !hideOwn || ownShadow : throughWalls || InSight == null || InSight(pose.X, pose.Y, (int)MathF.Round(pose.Z));
            if (shownAsPicture && e.Billboard is { LiesFlat: true, Shown: true, Raster: not null }
                && !e.Entity.IsMob() && !e.IsVisual && !e.OnSlot && !e.InModel && !e.Ground.Bulky)
            {
                _flatPictures.Add(e);
                hasLoosePictures |= e.Billboard.SpriteDepth > 0f && !e.Ground.OnFloor;
            }
            // D383: a thing the own sight hides on another level a map view's eye sees is drawn on the map views' layer alone
            bool viewOnly = !e.NodeVisible && InMapView != null && InMapView(pose.X, pose.Y, (int)MathF.Round(pose.Z));
            if (viewOnly || e.ViewOnly)
            {
                e.ViewOnly = viewOnly;
                MapViewSight.Apply(e.Node, viewOnly); // every frame while drawn so: its picture's own code may add or restyle a part
                if (viewOnly)
                    e.NodeVisible = true;
            }
            if (e.Label != null)
            {
                bool label = showNames && !(own && hideOwn) && !e.NearCamera; // DV1442: not over a picture faded at the camera
                e.Label.Visible = label;
                if (label)
                    e.Label.Text = LabelText(e.Entity, own);
            }
            // the own mob's tag is hidden, not left as it was: a body one was a ghost of kept the lying body's tag in its face once revived
            if (e.Entity.IsMob())
                UpdateNameTag(_replica, e, !own && PlayerNames && !showNames && !e.NearCamera); // DV1442: its tag stood over the eye, cut by the view's top
            if (!own && e.Entity.IsMob())
            {
                if (_seenOthers.Add(e.Entity.Id))
                {
                    e.StartX = pose.X;
                    e.StartY = pose.Y;
                }
                else if (Math.Abs(pose.X - e.StartX) > 0.25f || Math.Abs(pose.Y - e.StartY) > 0.25f)
                    _movedOthers.Add(e.Entity.Id);
            }
        }
        UpdateVisuals(nowSeconds, camera);
        if (hasLoosePictures)
            SettlePictures();
        Billboard.SendMoved();
        UpdateImageTexts();
        PublishSelfReflection(hasOwn && hideOwn ? ownEntry : null);
        PictureCount = pictures;
        if (!_placeholdersLogged && pictures > 0 && nowSeconds - _firstPictureAt > 4.0)
            LogPlaceholders();
        else if (_firstPictureAt == 0 && pictures > 0)
            _firstPictureAt = nowSeconds;
    }

    private double _firstPictureAt;
    private bool _placeholdersLogged;
    private RenderPose _ownPose;

    // One line in the log, once, a few seconds into the game: which things the layer could not draw as pictures and shows as boxes or capsules (a type the server sends with no
    // appearance, or a picture the icons cannot compose), most frequent first.
    private void LogPlaceholders()
    {
        _placeholdersLogged = true;
        var byType = new Dictionary<string, int>();
        foreach (Entry e in _list)
        {
            if (e.Placeholder != null && e.Placeholder.Visible && e.NodeVisible)
                byType[e.Entity.TypePath ?? "?"] = byType.GetValueOrDefault(e.Entity.TypePath ?? "?") + 1;
        }
        int total = byType.Values.Sum();
        string top = string.Join(", ", byType.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).Take(12).Select(p => $"{p.Key} x{p.Value}"));
        GD.Print($"[anomaly] placeholders: {total} of {_list.Count} entities drawn as boxes or capsules{(total > 0 ? ": " + top : string.Empty)}");
    }

    /// <summary>How long after the player's own click its aimed point is where the next hit's burst starts.</summary>
    public const double AimedHitSeconds = 1.0;
    private readonly Dictionary<long, (Vector3 Point, double At)> _aimedMelee = new();

    /// <summary>
    /// shortcut: an attack image is the own one when the player clicked its target within <see cref="AimedHitSeconds"/> and it starts
    /// within a tile of the own mob (the wire does not name the attacker); a neighbour hitting the same target in that second loses theirs.
    /// </summary>
    /// <summary>The type of the server's mark of a mob throwing up (the core's <c>ViewEffects.VomitStream</c>).</summary>
    public const string VomitType = "/atom/movable/flick_visual/vomit";

    /// <summary>The mouth's height as a share of the eye's (a human's mouth is about three sprite rows under its eyes).</summary>
    public const float MouthShare = 0.9f;

    /// <summary>DV1437: the own mob threw up: the first-person view bows over the floor.</summary>
    public event Action OwnVomited;

    // DV1437: the stream of the mob `host` throwing up, in the mark's colour: from its mouth forward and down. In first person the own
    // stream starts just under the eye, along the view.
    private void PourVomit(long host, ReplicaEntity mark)
    {
        if (host == 0 || !_entries.TryGetValue(host, out Entry h) || !h.HasPose)
            return;
        Color colour = new(0.64f, 0.66f, 0.23f);
        if (_tables.TryGetAppearance(mark.State.Appearance, out AppearanceEntry look) && look.Rgba != 0xFFFFFFFF)
            colour = new Color(((look.Rgba >> 24) & 0xFF) / 255f, ((look.Rgba >> 16) & 0xFF) / 255f, ((look.Rgba >> 8) & 0xFF) / 255f);
        bool own = host == _ownId;
        byte dir = h.Entity.State.Dir; // BYOND: north 1, south 2, east 4, west 8
        var forward = new Vector3((TileSpace.WorldX(1) - TileSpace.WorldX(0)) * (((dir & 4) != 0 ? 1 : 0) - ((dir & 8) != 0 ? 1 : 0)), 0f,
            (TileSpace.WorldZ(1) - TileSpace.WorldZ(0)) * (((dir & 1) != 0 ? 1 : 0) - ((dir & 2) != 0 ? 1 : 0)));
        forward = forward.LengthSquared() > 0.0001f ? forward.Normalized() : Vector3.Forward;
        // the mouth is just under the eye the first-person camera would have in this body (BodyEyes: by the picture's height, so a
        // monkey, a dwarf or a large creature pours from its own head), lower when it lies
        bool lying = PostureBits.IsLying(h.Entity.State.Posture);
        float size = 1f, pictureTop = !lying && TryGetBodyTop(host, out float top, out size) ? top : 0f;
        int heightCut = _replica != null ? BodyEyes.HeightCut(_replica, h.Entity.State.Appearance) : 0;
        float eye = BodyEyes.For(h.Entity.TypePath, pictureTop, true, heightCut, size) ?? CameraLayer.StandingEye;
        if (lying)
            eye = BodyEyes.Lying(eye);
        eye *= h.Billboard?.HeightShare ?? 1f;
        Vector3 mouth = h.Node.GlobalPosition + Vector3.Up * (eye * MouthShare) + forward * Math.Min(0.18f, eye * 0.15f);
        bool ownView = false;
        if (own && _hideOwn && GetViewport()?.GetCamera3D() is Camera3D camera)
        {
            Vector3 ahead = -camera.GlobalBasis.Z;
            ahead.Y = 0f;
            if (ahead.LengthSquared() > 0.0001f)
                forward = ahead.Normalized();
            // the view bows to look steeply at the floor (CameraLayer.HeavePitchRadians), so a point ahead of the eye ends up above the
            // view's middle; the stream starts almost straight under the eye, which is below the middle of the bowed view
            mouth = camera.GlobalPosition + Vector3.Down * 0.4f + forward * 0.05f;
            ownView = true;
        }
        Render.HitBurst.Stream(this, mouth, (ownView ? forward * 0.5f + Vector3.Down * 0.5f : forward * 0.75f + Vector3.Down * 0.25f).Normalized(), colour);
        if (own && _hideOwn) // the first person only: a third-person camera stays where it is
            OwnVomited?.Invoke();
    }

    private bool IsOwnAttack(long target, Vector3 start, double now)
        => target != 0 && _aimedMelee.TryGetValue(target, out var clicked) && now - clicked.At <= AimedHitSeconds
            && _entries.TryGetValue(_ownId, out Entry own) && new Vector2(own.NodePosition.X - start.X, own.NodePosition.Z - start.Z).Length() < TileSpace.TileSize;

    /// <summary>
    /// The player clicked entity <paramref name="id"/> where the crosshair met its picture, at <paramref name="world"/> (world
    /// space): if the click hits, the burst starts there (the owner, 2026-10-10), kept relative to the picture in case it moves.
    /// </summary>
    public void RememberAimedHit(long id, Vector3 world, double now)
    {
        _aimedMelee[id] = (world, now);
        if (_entries.TryGetValue(id, out Entry e) && e.Billboard != null)
        {
            e.AimOffset = world - e.Billboard.GlobalPosition;
            e.AimAt = now;
        }
    }

    /// <summary>
    /// M9 (DV160): the point over an entity's drawn picture where its runechat lines start (tg's maptext_height over the atom), and whether the
    /// entity is drawn this frame; a static thing the map draws (an anchored machine: a vending machine's slogans) is asked of the map; false for
    /// an entity neither has.
    /// </summary>
    public bool TryGetChatPoint(long id, out Vector3 world, out bool shown)
    {
        world = default;
        shown = false;
        if (!_entries.TryGetValue(id, out Entry e) || e.Node == null || !e.Node.IsInsideTree())
            return shown = MapHost?.TryChatPoint(id, out world) == true;
        float up = e.Entity.IsMob() ? TileSpace.EyeHeight + 0.45f : 0.85f;
        // DEVIATION(DV1709): over the picture's visible top, not its icon box's (tg's maptext starts at the box top), so the text follows a short
        // or seated creature instead of floating at a standing human's height.
        if (e.Billboard != null && e.Billboard.Shown && TryGetPictureTop(id, out float top))
            up = top + 0.1f;
        world = e.Node.GlobalPosition + new Vector3(0, up, 0);
        shown = e.NodeVisible && e.Billboard?.ShadowOnly != true;
        return true;
    }

    /// <summary>
    /// D346: the height of the visible top of an entity's picture over its node (its floor), metres, as the name tag measures it (the
    /// picture's transparent rows above it left out); false without a drawn picture. The own body's is there too (its shadow-only picture).
    /// </summary>
    /// <param name="natural">The top at the picture's own height, not as shortened under a ceiling (<see cref="Billboard.HeightShare"/>).</param>
    public bool TryGetPictureTop(long id, out float top, bool natural = false)
    {
        top = 0f;
        if (!_entries.TryGetValue(id, out Entry e) || e.Billboard?.Raster == null)
            return false;
        top = e.Billboard.At.Y / (natural ? e.Billboard.HeightShare : 1f) + PictureTop(e, natural);
        return true;
    }

    // The visible top of the entity's picture over its own origin, metres.
    private static float PictureTop(Entry e, bool natural)
    {
        if (!ReferenceEquals(e.TopRaster, e.Billboard.Raster))
        {
            e.TopRaster = e.Billboard.Raster;
            AtlasBuilder.TrimBounds(e.TopRaster.Image, out _, out e.TopTransparent, out _, out _);
        }
        return (float)(e.Billboard.Rect.Top - e.TopTransparent * e.Billboard.Rect.PixelHeight) / (natural ? e.Billboard.HeightShare : 1f);
    }

    /// <summary>
    /// As <see cref="TryGetPictureTop"/>, of the body alone: what is drawn over it (a speech bubble, a light's mask, sparks) does not count, so the
    /// eye (<see cref="BodyEyes"/>) keeps its height while they come and go. At the picture's own height, not as shortened under a ceiling. The whole picture's top where the body cannot be told apart.
    /// </summary>
    /// <param name="size">How many times as high as by nature it is drawn: an effect that makes it larger or smaller, a ceiling that is too low for it.</param>
    public bool TryGetBodyTop(long id, out float top, out float size)
    {
        size = 1f;
        if (!TryGetPictureTop(id, out top, natural: true))
            return false;
        Entry e = _entries[id];
        size = e.BodySize;
        if (!ReferenceEquals(e.BodyTopRaster, e.TopRaster))
        {
            e.BodyTopRaster = e.TopRaster;
            e.BodyTransparent = e.TopTransparent;
            if (BodyMaskOf(e) is Raster body)
            {
                AtlasBuilder.TrimBounds(body, out _, out int clear, out _, out int height);
                if (height > 0)
                    e.BodyTransparent = clear;
            }
            else if (Textures != null && _tables != null)
                e.BodyTransparent = Textures.Compositor.RowsOverRoot(_tables, e.Entity.State.Appearance, e.TopRaster) ?? e.TopTransparent;
        }
        top += (float)((e.TopTransparent - e.BodyTransparent) * e.Billboard.Rect.PixelSize);
        return true;
    }

    // Only a human resolved flat this frame has a surface. A missed pose, rider or upright
    // replacement must never inherit a previous patient's position or bed offset.
    internal FlashlightBeam.Source? ProneLightOrigin(ReplicaEntity holder, int level)
    {
        if (!_entries.TryGetValue(holder.Id, out Entry e) || e.Entity != holder || !e.DrawnProne || e.Pose.Z != level
            || e.Billboard is not { LiesFlat: true, Shown: true, Raster: not null } board)
            return null;
        Vector3 at = board.GlobalPosition;
        return FlashlightBeam.ProneSurface(at.X, at.Y, at.Z, e.BodyCentre, board.FlatYaw, board.SpriteDepth);
    }

    public bool TryGetPose(long id, out EntityPose pose)
    {
        if (_entries.TryGetValue(id, out Entry e) && e.HasPose)
        {
            pose = e.Pose;
            return true;
        }
        pose = default;
        return false;
    }

    /// <summary>
    /// The pick interface of the click ray (D104, M2 P8): the nearest entity along the ray from <paramref name="origin"/> in the unit direction
    /// <paramref name="direction"/> within <paramref name="maxDistance"/> metres whose picture the ray hits on an opaque pixel (a lying mob: its
    /// quad on the floor), skipping <paramref name="ignoreId"/> (the own mob) and, with <paramref name="mobsOnly"/>, everything but mobs. A wall
    /// nearer than the hit hides it. Entities drawn as placeholders are picked by their box.
    /// </summary>
    public bool TryPick(Vector3 origin, Vector3 direction, float maxDistance, long ignoreId, bool mobsOnly, out EntityPick pick)
    {
        pick = default;
        Camera3D camera = GetViewport()?.GetCamera3D();
        Basis basis = camera != null ? camera.GlobalTransform.Basis : Basis.Identity;
        float limit = maxDistance;
        _map ??= GetParent()?.GetNodeOrNull<MapRenderer>("Map");
        if (_map != null)
            limit = Math.Min(limit, _map.RayDistance(origin, direction, maxDistance));
        float best = limit;
        bool found = false;
        foreach (Entry e in _list)
        {
            if (e.Entity.Id == ignoreId || !e.NodeVisible || !e.HasPose || (mobsOnly && !e.Entity.IsMob()))
                continue;
            float distance;
            Vector3 point;
            bool hit;
            if (e.Billboard != null && e.Billboard.Shown && e.Billboard.Raster != null)
            {
                if (e.Billboard.LiesFlat && !e.Entity.IsMob() && !DrawnFlatLayer(e, out _))
                    continue;
                hit = e.Billboard.TryPick(origin, direction, best, basis, out distance, out point);
            }
            else
                hit = PickPlaceholder(e, origin, direction, best, out distance, out point);
            if (hit && distance <= best)
            {
                best = distance;
                found = true;
                pick = new EntityPick(e.Entity.Id, distance, point);
            }
        }
        return found;
    }

    private static bool PickPlaceholder(Entry e, Vector3 origin, Vector3 direction, float max, out float distance, out Vector3 point)
    {
        // A slab test against the placeholder's box around the feet.
        bool mob = e.Entity.IsMob();
        Vector3 feet = e.Node.GlobalPosition;
        Vector3 min = feet + (mob ? new Vector3(-TileSpace.CapsuleRadius, 0, -TileSpace.CapsuleRadius) : new Vector3(-0.3f, 0, -0.3f));
        Vector3 maxCorner = feet + (mob ? new Vector3(TileSpace.CapsuleRadius, TileSpace.CapsuleHeight, TileSpace.CapsuleRadius) : new Vector3(0.3f, 0.5f, 0.3f));
        float tMin = 0, tMax = max;
        for (int axis = 0; axis < 3; axis++)
        {
            float o = origin[axis], d = direction[axis];
            if (Math.Abs(d) < 1e-9f)
            {
                if (o < min[axis] || o > maxCorner[axis])
                {
                    distance = 0;
                    point = default;
                    return false;
                }
                continue;
            }
            float t1 = (min[axis] - o) / d, t2 = (maxCorner[axis] - o) / d;
            if (t1 > t2)
                (t1, t2) = (t2, t1);
            tMin = Math.Max(tMin, t1);
            tMax = Math.Min(tMax, t2);
            if (tMin > tMax)
            {
                distance = 0;
                point = default;
                return false;
            }
        }
        distance = tMin;
        point = origin + direction * tMin;
        return true;
    }

    // DV434: a footstep heard now lands the step of the walking mob it came from: the nearest swaying mob within a tile and a half of the sound's
    // tile (the drawn mob trails the server's by the interpolation), the own mob for a sound on the listener's own tile (tg sends it unplaced).
    private void HearFootsteps(IReadOnlyList<SoundEvent> events)
    {
        foreach (SoundEvent sound in events)
        {
            if (sound.Kind != SoundKind.Play || sound.File == null || !IsStepSound(sound.File))
                continue;
            Entry best = null;
            if (!sound.Positional)
                _entries.TryGetValue(_ownId, out best);
            else
            {
                float bestDistance = 1.5f;
                foreach (Entry e in _list)
                {
                    if (e.Walk == null || !e.HasPose || MathF.Round(e.Pose.Z) != sound.Z)
                        continue;
                    float d = MathF.Sqrt((e.Pose.X - sound.X) * (e.Pose.X - sound.X) + (e.Pose.Y - sound.Y) * (e.Pose.Y - sound.Y));
                    if (d <= bestDistance)
                        (best, bestDistance) = (e, d);
                }
            }
            best?.Walk?.Land();
        }
    }

    // a mob's footstep, a hardsuit's, or an exosuit's stomp (tg's mecha stepsound: mechstep, the Ripley's powerloader_step, the Vim's servostep)
    private static bool IsStepSound(string file) => file.Contains("/footstep/", StringComparison.Ordinal) || file.Contains("/rigstep", StringComparison.Ordinal)
        || file.Contains("/mechstep", StringComparison.Ordinal) || file.Contains("/powerloader_step", StringComparison.Ordinal) || file.Contains("/servostep", StringComparison.Ordinal);

    // The pose of an entity at the render time: the pose source's, else the replica's samples (a capsule mob's continuous position
    // lerped between the two samples around the render tick, anything else by the tile glide).
    private bool TryPose(ReplicaEntity entity, double renderTick, out RenderPose pose)
    {
        if (Poses != null)
            return Poses.TryGetPose(entity, out pose);
        if (entity.HasPos && entity.TrySample(renderTick, out EntitySample from, out EntitySample to, out float t))
        {
            float x = Mathf.Lerp(from.PosX, to.PosX, t) / 256f, y = Mathf.Lerp(from.PosY, to.PosY, t) / 256f;
            pose = new RenderPose(x, y, to.Z, to.Dir, from.Yaw, to.Posture);
            return true;
        }
        if (entity.TryInterpolate(renderTick, out EntityPose glide))
        {
            pose = new RenderPose(glide.X, glide.Y, glide.Z, glide.Dir, BillboardMath.YawOfDir(glide.Dir), entity.State.Posture);
            return true;
        }
        pose = default;
        return false;
    }

    /// <summary>tg's gravitational singularity (singularity.dm): its picture with a lensing disc behind it (<see cref="SingularityLens"/>, DV50).</summary>
    internal static bool IsSingularity(string typePath) => typePath != null && PropKinds.Is(typePath, "/obj/singularity");

    // M8z (D237): tg's point arrow and its hologram (/obj/effect/temp_visual/point, point/holo), and the height its picture's bottom is drawn at
    private const string PointArrowType = StaticPropRule.PointArrowPrefix;
    private const float PointOverMob = 1.05f * TileSpace.TileSize, PointOverThing = 0.3f * TileSpace.TileSize;

    // The thing tg's arrow points at: drawn where the arrow's pixel offset ends (its tile plus its own pixel offset), the topmost by layer.
    private Entry PointedEntry(Entry arrow, float x, float y, float z)
    {
        Entry best = null;
        float bestLayer = float.NegativeInfinity;
        foreach (Entry c in _entries.Values)
        {
            if (c == arrow || !c.HasPose || !c.HasLast || c.Entity.TypePath?.StartsWith(PointArrowType, StringComparison.Ordinal) == true
                || MathF.Round(c.Pose.Z) != MathF.Round(z) || !_tables.TryGetAppearance(c.Entity.State.Appearance, out AppearanceEntry a))
                continue;
            float reach = c.Entity.IsMob() ? 0.5f : 0.05f; // a walking mob is between tiles
            if (Math.Abs(c.Pose.X + a.PixelX / 32f - x) > reach || Math.Abs(c.Pose.Y + a.PixelY / 32f - y) > reach || a.Layer < bestLayer)
                continue;
            best = c;
            bestLayer = a.Layer;
        }
        return best;
    }
    private const float PointArrowLift = 1.2f, PointHandHeight = 0.9f, PointArrowScale = 1f / 3f;
    // the clear rows under the lowest of the arrow's bobbing frames (screen_gen.dmi "arrow": drawn down to row 17 of 32), so its tip bobs down to the
    // point and up from it as tg's does, not trimmed frame by frame
    private const int PointArrowTrim = 14;

    /// <summary>tg's hotspot, a burning tile (LINDA_fire.dm): drawn as burning air (<see cref="FireVolume"/>), not as its flat sprite.</summary>
    public const string HotspotType = StaticPropRule.HotspotType;

    // How long a body would take to shrink to nothing where the ceiling is too low for it, seconds.
    private const double RoomSeconds = 0.6;

    // The scale a mob's picture is drawn at: the mob scale, a xenomorph's own (DV1713), an exosuit's tile; smaller where the ceiling is too low for the body, by the rule its body goes by.
    private float MobScaleOf(Entry e, RenderPose pose, double now)
    {
        EntityState body = e.Entity.State;
        float room = 1f;
        if (body.Tall != 0 && _replica != null && BodyEyes.StaysUnderCeilings(e.Entity, (byte)(pose.Posture | body.Posture)))
            room = MotionStep.SizeAt(_replica.CollisionView, MotionMath.Quantize(pose.X), MotionMath.Quantize(pose.Y), pose.Z, MotionMath.Quantize(Math.Max(0f, pose.Rise) / TileSpace.TileSize),
                body.Radius, body.Tall) / (float)body.Tall;
        double step = e.RoomAt > 0 ? (now - e.RoomAt) / RoomSeconds : 1;
        e.RoomAt = now;
        e.Room = Mathf.MoveToward(e.Room, room, (float)Math.Clamp(step, 0, 1));
        return (Anomaly.Core.Tg.XenoSizes.Scale(e.Entity.TypePath) ?? e.Entity.MobDrawScale()) * e.Room;
    }

    // Chooses and shows the picture of an entity; false when it has none (the placeholder stays).
    private bool UpdateVisual(Entry e, RenderPose pose, Vector3 position, double now, bool hasViewer, double viewerX, double viewerY)
    {
        if (e.Entity.TypePath == HotspotType)
            return UpdateFire(e);
        if (SmokeVolume.Applies(e.Entity.TypePath))
            return UpdateSmoke(e);
        if (FoamVolume.Applies(e.Entity.TypePath))
            return UpdateFoam(e, now);
        if (e.Entity.TypePath == BlastVolume.BlastType)
        {
            e.Blast ??= BlastVolume.Create(e.Node);
            if (_tables.TryGetAppearance(e.Entity.State.Appearance, out AppearanceEntry blastLook) && blastLook.Transform is { Length: >= 6 } scaled)
                e.Blast.SetScale(scaled[0]);
            // DV578: a blast at the top of its cell (a shot at the ceiling) carries its height on the shot's line: drawn under the ceiling
            if (e.Entity.State.Shot is ShotState high)
                e.Blast.SetLift((float)high.HeightPixels * TileSpace.TileSize / 32f);
            return true;
        }
        ShotKind shotKind = ShotLook.KindOf(e.Entity.TypePath);
        bool beam = shotKind == ShotKind.None && BeamSegment.Applies(e.Entity.TypePath);
        if (shotKind != ShotKind.None || beam)
            e.NodePosition = position; // the shot's line is read from the node (LineStart, ShotPlacement); a new node is still at the origin, a level or more under it
        if (shotKind != ShotKind.None)
            return UpdateShot(e, shotKind, now);
        if (beam)
            return UpdateBeam(e, now);
        if (Textures == null || e.Billboard == null && !EnsureBillboard(e))
            return false;
        TableRef own = e.Entity.State.Appearance;
        if (own.IsNone)
        {
            e.Billboard.Shown = false;
            return false;
        }
        // a bedsheet at rest on a bed lies on its mattress, sized to it (MapRenderer.TrySheetOnBed); anywhere else it is an item's picture
        if (PropKinds.IsBedsheet(e.Entity.TypePath) && MapHost is MapRenderer beds)
        {
            if (AtRest(pose, out int sx, out int sy) && beds.TrySheetOnBed(e.Entity.Id, sx, sy, (int)MathF.Round(pose.Z), own))
            {
                e.Billboard.Shown = false;
                return true;
            }
            beds.TakeSheet(e.Entity.Id);
        }
        // M4v slice 2 (D142): the entity's last flick (NetField.Flick) plays its states once from the tick it started in, then its own picture is back
        // The own picture's icon states play from when its icon or icon state last changed (BYOND restarts an animation with a new icon
        // state; a turn, which changes the appearance's dir, or a new overlay does not)
        if (_tables.TryGetAppearance(own, out AppearanceEntry ownEntry) && (ownEntry.Icon, ownEntry.IconState) != e.OwnSeen)
        {
            e.OwnSeen = (ownEntry.Icon, ownEntry.IconState);
            e.OwnSince = now;
        }
        TableRef appearance = own;
        double seconds = now - e.OwnSince;
        if (FlickNow(e, out TableRef flicked, out double age))
        {
            appearance = flicked;
            seconds = age;
        }
        IAppearanceSource tables = _tables;
        if (_insets.Count > 0 && _insets.TryGetValue(e.Entity.Id, out List<Entry> insets) && insets.Count > 0)
        {
            foreach (Entry inset in insets)
            {
                if (Inset(inset, appearance, out TableRef withInset))
                {
                    appearance = withInset;
                    tables = _insetLooks;
                }
            }
        }
        if (e.InModel)
        {
            appearance = e.InTank ? _insetLooks.Blank(appearance) : _insetLooks.WithoutIcon(appearance);
            tables = _insetLooks;
            if (e.InTank && _insets.TryGetValue(e.Entity.VisHost, out List<Entry> tank))
            {
                foreach (Entry inset in tank)
                {
                    if (Inset(inset, appearance, out TableRef withInset))
                        appearance = withInset;
                }
            }
        }
        bool lying = PostureBits.IsLying(pose.Posture);
        // The type's own look (WorldLooks, the dev menu's world things): standing or flat, its size, its move. A thing of the floor's layers lies flat
        // as the batch draws it (a gib that slid off its tile was handed here and stood up as a billboard).
        WorldLook look = e.IsVisual || e.OnSlot ? default : WorldLooks.Active.Find(e.Entity.TypePath);
        // DV1103: vines stay at the floor. Loose items settle on the resolved support after all pictures are known.
        float groundDepth = e.Ground.RestingDepth(look.Mode, e.IsVisual || e.InModel, e.OnSlot, e.GroundInFlight, e.Entity.State);
        float flatLift = groundDepth == 0f ? FloorLayers.TunedLift : e.Ground.OnFloor ? GroundSettling.Contact : 0f;
        bool liesFlat = groundDepth > 0f || !e.GroundInFlight && !e.IsVisual && !e.OnSlot
            && (look.Mode == WorldLookMode.Floor || look.Mode == WorldLookMode.Auto && !e.Entity.IsMob()
                && _tables.TryGetAppearance(own, out AppearanceEntry layers) && FloorLayers.TryLift(layers.Plane, layers.Layer, e.Entity.TypePath, out flatLift));
        // DEVIATION(DV1082): a dead basic mob lies on its side when its pose says so (PoseSource.DrawnPosture: taller than wide, else unturned); its picture is turned by the posture's angle here
        TableRef turned = BasicMobLying.TurnedLook(_insetLooks, tables, appearance, e.Entity.TypePath, pose.Posture, e.Entity.IsMob() && !liesFlat);
        if (turned != appearance)
        {
            appearance = turned;
            tables = _insetLooks;
        }
        byte dir;
        // A lying mob is drawn like a standing one from the side it is seen from (its facing is the way it crawls, or the side it lies on).
        // The replicated yaw is the player's look: a body on the floor keeps the way it fell (LyingFacing). A conscious one lies face down (its back
        // is seen), a limp one front or back by the viewer's side (BillboardMath.ChooseLyingDir). Slice T4c: one turned over shows the side it was turned
        // to, one buckled to a bed or a table its front, from every side (the replicated posture's bits: the own pose re-encodes only lying and limp).
        bool lyingBuckled = PostureBits.IsBuckled(e.Entity.State.Posture);
        // DV1721: a body that crawled backward lies on its back (LyingFacing.OnBack) until someone turns it over
        bool? turnedFaceUp = PostureBits.TurnedFaceUp(e.Entity.State.Posture) ?? (lying && e.Facing.OnBack ? true : null);
        byte yaw = e.Entity.IsMob() ? e.Facing.Update(lying, pose.Yaw, held: (pose.Posture & (PostureBits.Limp | PostureBits.Buckled)) != 0) : pose.Yaw;
        // DEVIATION(DV127): resolve the human picture once for its frame, mesh and matching pick shape.
        bool playerBody = !e.IsVisual && e.Mount == null && PlayerSpritePose.IsHuman(e.Entity.TypePath, pose.Posture, e.Entity.State.Posture);
        // DEVIATION(DV1721): every lying mob on the floor or a bed's top (not carried, not in flight) is a card along its body, rolled toward the eye
        bool prone = lying && e.Entity.IsMob() && !e.IsVisual && e.Mount == null && !liesFlat && e.CanRest && (e.LiesOnTop || !lyingBuckled)
            && !PostureBits.IsIncorporeal(pose.Posture);
        int lyingAngle = PostureBits.LyingAngle(pose.Posture);
        if (prone)
        {
            LyingFrame card = SolveCard(e, position, yaw, playerBody);
            e.LyingSide = card.Side;
            bool faceUp = turnedFaceUp ?? (e.LiesOnTop || PostureBits.IsLimp(pose.Posture));
            dir = !playerBody
                ? BillboardMath.ChooseLyingDir(yaw, pose.X, pose.Y, viewerX, viewerY, Textures.Directions(tables, appearance), PostureBits.IsLimp(pose.Posture), lyingBuckled, turnedFaceUp)
                : Textures.Directions(tables, appearance) > 1 ? LyingPose.DirOf(card, lyingAngle, faceUp) : ByondDir.South;
        }
        else if (liesFlat || (!e.Entity.HasPos && !e.Entity.IsMob()) || !hasViewer) // a mob with an AI has no capsule, only its dir, and is seen from each side too (its yaw is the dir's)
            dir = pose.Dir == 0 ? ByondDir.South : pose.Dir;
        else if (lying && e.Mount == null) // DV890: a body carried over the shoulders shows the side its carrier shows (tg turns it to his dir)
            dir = BillboardMath.ChooseLyingDir(yaw, pose.X, pose.Y, viewerX, viewerY, Textures.Directions(tables, appearance), PostureBits.IsLimp(pose.Posture), lyingBuckled, turnedFaceUp);
        else if (PropKinds.IsItem(e.Entity.TypePath))
            dir = BillboardMath.ChooseSideDir(yaw, pose.X, pose.Y, viewerX, viewerY, Textures.Directions(tables, appearance));
        else
            dir = BillboardMath.ChooseDir(yaw, pose.X, pose.Y, viewerX, viewerY, Textures.Directions(tables, appearance));
        // Version 26 (D156): its filters' animate() chains (tg's high gravity blurs a mob, life.dm:129) recompose the picture as they play.
        Dictionary<AppearanceEntry, IReadOnlyList<FilterEntry>> filterLooks = null;
        if (e.Entity.Animation != null)
            FilterPlayback.TryEvaluate(tables, appearance, e.Entity.Animation,
                FilterPlayback.SteppedTick(_renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, e.Entity.Id), Anomaly.Core.Motion.MotionMath.TicksPerSecond, out filterLooks);
        int loadingBefore = Textures.Library.PendingMisses;
        if (!Textures.TryGet(tables, appearance, dir, seconds, out ComposedRaster raster, out GodotPicture picture, rootOpaque: e.IsVisual, filterLooks: filterLooks))
        {
            // a new look whose icon sheet still loads in the background (IconLibrary.Background) keeps the picture drawn before until it is in,
            // rather than nothing for those frames (a chameleon item scrambled by an EMP every second blinked out at each new look)
            if (e.Billboard.Shown && Textures.Library.PendingMisses != loadingBefore)
                return true;
            e.Billboard.Shown = false;
            // BYOND draws nothing for an icon state its icon lacks (with no default state): tg's trail particles blank themselves so after their
            // flick (effects_trail.dm:72). Such an entity has no placeholder either; only a missing icon file keeps it.
            return Textures.Compositor.IsBlank(tables, appearance, dir, rootOpaque: e.IsVisual);
        }
        // DV46: a particle effect fades out near the own eye (NearEyeFade).
        e.EyeFade = hasViewer && NearEyeFade.Applies(e.Entity.TypePath) ? NearEyeFade.Alpha(pose.X - (float)viewerX, pose.Y - (float)viewerY) : 1f;
        // DV1442: a standing picture at the camera fades out (LookDown.NearFade). Not what is seen on the floor (a decal, an item, a lying body:
        // they face the eye from below), the own mob the first person leaves out (LookDown.ShowsOwnBody), a visual on its host, a point arrow
        // or a particle (faded above).
        bool onFloor = liesFlat || e.IsVisual || e.InModel || e.OnSlot || !e.Entity.IsMob() && PropKinds.IsItem(e.Entity.TypePath)
            || lying && e.Entity.IsMob() && e.Mount == null;
        double nearAhead = (position.X - _nearX) * _nearAheadX + (position.Z - _nearZ) * _nearAheadZ;
        double nearSide = (position.X - _nearX) * -_nearAheadZ + (position.Z - _nearZ) * _nearAheadX;
        bool nearApplies = _nearCamera && !onFloor && !(e.Entity.Id == _ownId && _hideOwn) && !NearEyeFade.Applies(e.Entity.TypePath)
            && e.Entity.TypePath?.StartsWith(PointArrowType, StringComparison.Ordinal) != true;
        e.NearFade = nearApplies ? LookDown.NearFade(nearAhead, nearSide, NearView.Pitch, NearView.FovDegrees, _nearPlane, NearView.EyeMetres, NearView.FirstPerson) : 1f;
        if (nearApplies && e.Entity.Id == _ownId && !NearView.FirstPerson)
            e.NearFade = Math.Max(e.NearFade, LookDown.OwnBodyNearAlpha); // the third person's own body never vanishes under the camera
        bool latched = nearApplies && NearView.FirstPerson && _hideOwn && e.Mount != null && e.Mount.Entity.Id == _ownId && LookDown.Latches(e.Entity.TypePath);
        if (latched)
            e.NearFade = LookDown.LatchedAlpha;
        // its name tag stands over the eye: not drawn while it is near, even looked down at (the own body has none either)
        e.NearCamera = nearApplies && LookDown.IsNear(nearAhead, nearSide);
        e.EyeFade *= e.NearFade;
        if (e.EyeFade <= 0f)
        {
            e.Billboard.Shown = false;
            return true;
        }
        // D121: even a tile-sized plant rests on its bottom pixels, like the static items of the map renderer.
        bool pointArrow = e.Entity.TypePath != null && e.Entity.TypePath.StartsWith(PointArrowType, StringComparison.Ordinal);
        bool item = (!e.Entity.IsMob() && PropKinds.IsItem(e.Entity.TypePath)) || pointArrow;
        // tg turns a lying body's appearance (living_update_icons.dm): what slides into a morgue turned is a body, unturned, a bag
        float turn = e.Ground.Bulky && ownEntry?.Transform is { Length: >= 6 } m6 && MathF.Abs(m6[1]) > 0.5f ? MathF.Atan2(m6[1], m6[4]) : 0f;
        float scale = item ? PropKinds.ItemPictureScale(e.Entity.TypePath) : e.Entity.IsMob() ? e.MobScale = MobScaleOf(e, pose, now) : e.Ground.Bulky ? WorldScale.MobScale : 1f; // (a bag is as long as the body in it)
        if (groundDepth == 0f && !item && !lying && !e.Entity.IsMob() && !e.IsVisual && !PropKinds.Is(e.Entity.TypePath, "/obj/structure") && !PropKinds.Is(e.Entity.TypePath, "/obj/machinery"))
        {
            scale = TallFit(e, raster, own); // (furniture and machines keep the size the batch drew them at before they were moved)
            item = scale != 1f; // drawn about the bottom centre of its drawn pixels, as an item
        }
        if (e.IsVisual)
        {
            // M4v slice 3: a visual takes its host's scale (VisualAnchor): a pickup image on the floor is drawn as the item lay there (a photo's card at the
            // size the hand holds it, ViewModel.Shrink, as the floor's tuning draws it)
            scale = e.VisualScale;
            if (_tables.TryGetAppearance(appearance, out AppearanceEntry shown))
                scale *= Hud.ViewModel.Shrink(_tables.ResolveResource(shown.Icon) ?? _tables.ResolveString(shown.Icon), _tables.ResolveString(shown.IconState), raster.Image.Width, raster.Image.Height);
            item = scale != 1f;
        }
        scale *= look.Size;
        (float Across, float Up) made = BodyEyes.SizeOf(ownEntry);
        e.BodySize = made.Up * (e.Entity.IsMob() ? e.Room : 1f);
        bool miningPing = e.Entity.TypePath == StaticPropRule.MiningPingType;
        e.Billboard.OnTop = pointArrow || miningPing; // DV232: tg's POINT_PLANE; DV250: a mining scanner's ping shows through the rock it stands in
        if (miningPing)
            e.Billboard.Fullbright = 1f; // (the inside of a rock has no light)
        e.Billboard.LiesFlat = liesFlat || prone;
        e.Billboard.FlatThin = liesFlat && !prone && groundDepth == 0f && look.Mode != WorldLookMode.Floor && !e.Entity.IsMob() && !PropKinds.IsItem(e.Entity.TypePath); // as MapRenderer's floor decals; a tuned floor look keeps its thickness
        e.Billboard.FlatYaw = prone ? PlayerSpritePose.Yaw(pose.Posture, yaw, e.Support.Model, e.Support.Yaw)
            : e.Ground.Bulky ? PlayerSpritePose.BagYaw(e.Support.Model, e.Support.Yaw, turn) : 0f;
        if (!prone)
            e.Billboard.LieBasis = default;
        e.LyingShadowWanted = prone;
        e.Billboard.SpriteDepth = playerBody || turn != 0f ? Billboard.BodyDepth : groundDepth;
        // an exosuit stands on its icon's bottom edge, one that is made larger or smaller on its lowest drawn pixels, as a creature does
        bool resized = e.Entity.IsExosuit() && made != (1f, 1f);
        e.Billboard.SetPicture(raster, picture, lying, scale, e.IsVisual ? e.HostTrim : pointArrow ? PointArrowTrim : e.Entity.IsExosuit() && !resized ? 0 : null,
            restAtTileScale: resized || !e.IsVisual && item && PropKinds.IsPottedPlant(e.Entity.TypePath));
        // The mirrors' reflection (MirrorPass.cs): a mob or an item often faces a different side there than the main camera sees (the owner,
        // 2026-11-13), so it gets its own picture, chosen with the mirror's own eye instead of the real one. The own hidden body's whole
        // computation above already used it (nothing else sees that body), so its main picture is reused as is; everything else that reflects
        // needs a second lookup. A point arrow, a mining ping and a visual keep the one side (a small, transient effect of little weight).
        bool isOwnMob = e.Entity.Id == _ownId;
        if (isOwnMob && _hideOwn)
            NoteSelfSides(tables, appearance, seconds, filterLooks, raster, lying, yaw);
        bool reflectable = (e.Entity.IsMob() || PropKinds.IsItem(e.Entity.TypePath)) && !e.IsVisual && !pointArrow && !miningPing;
        if (MirrorViewer is Vector2 mirrorEye && reflectable
            && MathF.Abs(mirrorEye.X - pose.X) <= MirrorReflectRangeTiles && MathF.Abs(mirrorEye.Y - pose.Y) <= MirrorReflectRangeTiles)
        {
            if (prone || groundDepth > 0f || isOwnMob && _hideOwn && !OwnBodyInView)
                e.Billboard.SetReflection(picture);
            else
            {
                byte mirrorDir = lying ? BillboardMath.ChooseLyingDir(yaw, pose.X, pose.Y, mirrorEye.X, mirrorEye.Y, Textures.Directions(tables, appearance), PostureBits.IsLimp(pose.Posture), lyingBuckled, turnedFaceUp)
                    : PropKinds.IsItem(e.Entity.TypePath) ? BillboardMath.ChooseSideDir(yaw, pose.X, pose.Y, mirrorEye.X, mirrorEye.Y, Textures.Directions(tables, appearance))
                    : BillboardMath.ChooseDir(yaw, pose.X, pose.Y, mirrorEye.X, mirrorEye.Y, Textures.Directions(tables, appearance));
                e.Billboard.SetReflection(Textures.TryGet(tables, appearance, mirrorDir, seconds, out _, out GodotPicture mirrorPicture, rootOpaque: false, filterLooks: filterLooks)
                    ? mirrorPicture : null);
            }
        }
        else
            e.Billboard.SetReflection(null);
        // A mob over the things on its tile (tg's MOB_LAYER), seen from every side; a visual over its host, on the host's anchor
        bool onMob = e.IsVisual ? _entries.TryGetValue(e.Entity.VisHost, out Entry visHost) && visHost.Entity.IsMob() : e.Entity.IsMob();
        // D329: an item lies at its own point on the tile (put down anywhere, landed from a throw): its depth is its own, not its tile centre's
        // (pushed back along the eye's ray to the centre's depth, an item nearer than the centre sank into the floor or the table)
        bool looseItem = !e.IsVisual && !e.Entity.IsMob() && PropKinds.IsItem(e.Entity.TypePath);
        // A flat thing is ordered by its height over the floor (flatLift), as the batch's floor decals are: the rank's pull toward the eye would lift
        // it over the items and mobs on its tile (a floor-plane layer such as the alien weeds' ranks highest of all), by an amount that changes with the view
        if (liesFlat || playerBody)
            e.Billboard.SetDepthRank(0f, false);
        else if (!e.IsVisual && PoseSource.IsFreeRide(e.Entity))
        {
            // DV1719: a free vehicle is ordered at its own point (it stands anywhere on its tile, its rider at that point too). tg draws the
            // vehicle under its rider and its ABOVE_MOB overlay (a wheelchair's backrest seen from behind, its armrests) over them; one picture
            // holds both here, so it stands before the rider where its back is shown (the north frame) and behind them elsewhere
            e.Billboard.SetDepthRank(dir == ByondDir.North ? RideOverRider : -RideOverRider, false);
        }
        else
            e.Billboard.SetDepthRank(e.IsVisual ? DepthRank.Of(float.PositiveInfinity, e.Entity.Id) : DepthRank.Of(_tables.TryGetAppearance(own, out AppearanceEntry layered) ? layered.Layer : 0f, e.Entity.Id), !onMob && !looseItem);
        // the owner (2026-11-20): a lying body faces the eye as an item does, tilted back about its lowest pixels; a standing one turns about the vertical
        // A loose item stands upright on its surface, turned about the vertical as a standing billboard is (thick pictures show its sides from above)
        e.Billboard.FacesEye = Billboard.FaceEyeEverywhere || lying && !prone && e.Entity.IsMob() && !e.IsVisual && e.Mount == null; // DV890: a carried body stands in its carrier's plane
        e.DrawnDir = dir;
        e.Billboard.Shown = true;
        SyncTexts(e, raster, !lying && !e.IsVisual && !e.Entity.IsMob() && !e.Billboard.OnTop);
        // The root appearance's own pixel_x and pixel_y are not in the picture (M3 R2): they are the ground offset of the node's picture, east = +x,
        // north = -z, 32 pixels a tile (the same reading as the planner's for a static prop), so a held or dropped thing with a small offset sits
        // where tg draws it and is moved once.
        Vector3 ground = Vector3.Zero;
        bool hasRoot = _tables.TryGetAppearance(own, out AppearanceEntry root);
        // D329: an item's offset is where tg put it on its tile (a table's placing at the clicked pixel, the drop key's point), not scaled with
        // its picture; an item on a flight's arc or at its rest point is drawn at that point (DV416), its offset not added (a bigger thing's arc is its tile's)
        float offsetScale = e.Ground.Bulky || !e.IsVisual && !e.Entity.IsMob() && PropKinds.IsItem(e.Entity.TypePath) ? 1f : scale;
        // a body on a bed or a table lies across its top's middle: tg's lying pixel_y (-6, living.dm:750) pulls the 2D sprite onto the
        // table's drawn top, in 3D it put the body on the table's south edge
        int groundY = e.LiesOnTop ? 0 : root.PixelY;
        if (hasRoot && (root.PixelX != 0 || groundY != 0) && !e.OffTile)
            ground = new Vector3(root.PixelX * (TileSpace.TileSize / 32f) * offsetScale, 0f, -groundY * (TileSpace.TileSize / 32f) * offsetScale);
        if (e.VisualFlat)
        {
            // A visual on a wall decal lies in the decal's plane, centred on its face point; its pixel offsets move it along the wall and up.
            SpriteRect flat = e.Billboard.Rect;
            float m = TileSpace.TileSize / 32f;
            ground = new Vector3(-(float)(flat.Left + flat.Right) / 2f + (hasRoot ? root.PixelX * m : 0f), -(float)(flat.Bottom + flat.Top) / 2f + (hasRoot ? root.PixelY * m : 0f), 0f);
        }
        float across = 0f;
        if (!e.VisualFlat && !liesFlat && hasRoot && !item && !lying && e.Billboard.Rect.IsCentredBigIcon(root.PixelX, root.PixelY))
        {
            // DV49: a big icon centred by its own offsets (tg's explosion, the singularity) stands centred on its tile, its pixel_y read as height
            // and its pixel_x moving the picture across the view (the picture turns to the camera; a ground offset east would put it off its
            // tile seen from any side but the south, and four tiles off seen from the north: the owner's play test, 2026-10-16)
            float m = TileSpace.TileSize / 32f;
            ground = new Vector3(0f, root.PixelY * m, 0f);
            across = root.PixelX * m;
        }
        else if (!e.VisualFlat && !liesFlat && hasRoot && !lying && !e.IsVisual && !pointArrow && (e.Entity.IsMob() || !PropKinds.IsItem(e.Entity.TypePath))
                 && e.Billboard.Rect.IsCentredWide(root.PixelX))
        {
            // DV49: a wide picture standing on the floor that tg centres by its pixel_x alone (the colossus, a tree): that pixel_x moves it
            // across the view, at its drawn scale; its pixel_y stays a ground offset
            ground.X = 0f;
            across = root.PixelX * (TileSpace.TileSize / 32f) * scale;
        }
        e.RiderLift = 0f;
        if (e.Mount != null && hasRoot && !e.IsVisual)
        {
            // DEVIATION(DV890): a rider on a mob: its frame raised as tg raises it over the carrier's, on a human behind him (RiderPose)
            float m = TileSpace.TileSize / 32f * scale;
            (float east, float north) = RiderPose.OnBack(e.Mount.Entity.TypePath) ? RiderPose.Back(pose.Dir, lying) : (root.PixelX, 0f);
            int lift = RiderPose.LiftPixels(e.Billboard.BottomTrim, e.Mount.Billboard?.BottomTrim ?? 0, root.PixelY, root.PixelZ);
            e.RiderLift = lift * m;
            ground = new Vector3(east * m, e.RiderLift, -north * m);
            if (latched)
            {
                // DV1442: before the own eye, which stands where the picture would
                float height = PictureTop(e, natural: true);
                ground = new Vector3((float)(_nearX + _nearAheadX * LookDown.LatchedAheadMetres) - position.X, LookDown.LatchedLift(NearView.EyeMetres, height),
                    (float)(_nearZ + _nearAheadZ * LookDown.LatchedAheadMetres) - position.Z);
            }
            across = 0f;
        }
        // a standing mob's own pixel_z (a stool's sitter, chair.dm:336) is height: the picture's drop to the floor would take it away
        e.SeatLift = 0f;
        if (hasRoot && e.Mount == null && !e.IsVisual && !lying && e.Entity.IsMob() && root.PixelZ > 0)
        {
            e.SeatLift = RiderPose.SeatLiftPixels(root.PixelZ, e.Billboard.BottomTrim) * (TileSpace.TileSize / 32f) * scale;
            ground.Y += e.SeatLift;
        }
        // DEVIATION(DV1743): a small flyer hovers
        if (hasRoot && e.Mount == null && !e.IsVisual && e.Entity.IsMob())
        {
            float hover = 0f;
            if (!lying && !PostureBits.IsBuckled(pose.Posture))
            {
                hover = FlyerHeights.Of(e.Entity.TypePath, _tables.ResolveString(root.IconState), PictureTop(e, natural: true));
            }
            e.Hover = e.HoverAt > 0 && !lying ? Mathf.MoveToward(e.Hover, hover, (float)(now - e.HoverAt) * FlyerHeights.ClimbSpeed) : hover;
            e.HoverAt = now;
            ground.Y += e.Hover;
        }
        e.Billboard.ShiftAcross(across);
        if (e.Entity.IsMob())
        {
            // on a table under a ceiling the body is drawn from the table's top to the ceiling, whatever its height (the own pose does not say that it goes through walls)
            (float fit, float sink) = e.StandsAt > 0f && BodyEyes.StaysUnderCeilings(e.Entity, (byte)(pose.Posture | e.Entity.State.Posture))
                ? BodyEyes.CeilingFit(ground.Y + PictureTop(e, natural: true), BodyEyes.TallOf(e.Entity.State), e.StandsAt, !e.GroundInFlight,
                    BodyEyes.Covered(_replica, (int)Math.Round(pose.X), (int)Math.Round(pose.Y), pose.Z)) : (1f, 0f);
            e.Billboard.HeightShare = fit;
            ground.Y = ground.Y * fit - sink;
            e.RiderLift *= fit;
            e.SeatLift *= fit;
        }
        if (prone)
        {
            e.DrawnProne = true;
            // Use the body mask so equipment and clear icon padding cannot shift the patient.
            Raster body = BodyMaskOf(e) ?? raster.Image;
            if (e.CentredBody != body || e.CentredRect != e.Billboard.Rect)
            {
                e.CentredBody = body;
                e.CentredRect = e.Billboard.Rect;
                e.BodyCentre = PlayerSpritePose.Centre(body, e.CentredRect, out e.BodyHalfSize);
            }
            float clearance = PlayerSpritePose.Clearance(e.Support.Model);
            // DV1721: the card through the body's middle, solved again with this picture's size
            LyingFrame card = SolveCard(e, position, yaw, playerBody);
            (Vec3 right, Vec3 up) = PlayerSpritePose.CardBasis(card, lyingAngle);
            var cardRight = new Vector3((float)right.X, (float)right.Y, (float)right.Z);
            var cardUp = new Vector3((float)up.X, (float)up.Y, (float)up.Z);
            e.Billboard.LieBasis = (cardRight, cardUp);
            Vec3 middle = PlayerSpritePose.Shader(card.Centre);
            ground = new Vector3((float)middle.X, (float)middle.Y, (float)middle.Z) - cardRight * e.BodyCentre.X - cardUp * e.BodyCentre.Y - position;
            Vec3 along = PlayerSpritePose.Shader(card.Axis);
            e.LiesAt = (new Vector3((float)middle.X, position.Y + (e.LiesOnTop ? e.Support.Offset.Y : 0f), (float)middle.Z), new Vector3((float)along.X, 0f, (float)along.Z).Normalized());
            PlaceLyingShadow(e, card, position.Y + (e.LiesOnTop ? e.Support.Offset.Y : 0f));
            e.LyingHead = PlayerSpritePose.Shader(card.Head(e.BodyHalfSize.Length, isOwnMob && e.LiesOnTop ? LyingTuning.BedEyeShare : LyingTuning.HeadShare));
            if (isOwnMob)
            {
                OwnLyingHead = new Vector3((float)e.LyingHead.X, (float)e.LyingHead.Y, (float)e.LyingHead.Z);
                OwnOnBed = e.LiesOnTop;
            }
            if (isOwnMob && !_hideOwn)
            {
                // DV1721: the third-person view centres a little past the head and over it, not on the body's middle
                Vec3 orbitHead = PlayerSpritePose.Shader(card.Head(e.BodyHalfSize.Length > 0f ? e.BodyHalfSize.Length : 0.8f, LyingTuning.OrbitHeadShare));
                Vector3 anchor = position + e.Support.Offset;
                anchor = new Vector3((float)orbitHead.X, anchor.Y + (float)LyingTuning.OrbitRiseMetres, (float)orbitHead.Z);
                ProneOrbitAnchor = (anchor, new ProneOrbit(position.Y - TileSpace.WorldY(pose.Z),
                    e.Billboard.FlatYaw, e.BodyHalfSize, clearance + e.Billboard.SpriteDepth));
            }
        }
        else if (liesFlat)
            ground.Y = flatLift + FloorLayers.Tie(e.Entity.Id, e.Entity.TypePath);
        ground += new Vector3(look.X, look.Y, -look.Z);
        // protocol version 34: an impact a shot left stands with its picture's middle at the shot's height there
        if (e.Entity.Shot is ShotState impact && !e.OnSlot)
            ground.Y = (float)(impact.HeightPixels * TileSpace.TileSize / 32.0) - (float)(e.Billboard.Rect.Bottom + e.Billboard.Rect.Top) / 2f;
        if (pointArrow)
        {
            // DEVIATION(DV159, D237, DV232): tg's point arrow (POINT_PLANE, over everything) is drawn at a third of the item scale with its tip on the
            // aimed point (without one, at chest height over the pointed thing's tile), glowing in the dark, after its 0.17 s slide from the pointer
            ground = e.PointSpot != null ? Vector3.Zero : new Vector3(0f, PointArrowLift / PointArrowScale, 0f); // (the node's scale shrinks the lift too)
            e.Billboard.Fullbright = 1f;
            if (e.PointSpot == null)
                e.Node.Scale = Vector3.One * PointArrowScale; // the owner (2026-10-31): a third of the item scale
        }
        e.Billboard.At = e.OnSlot ? Vector3.Zero : ground;
        if (e.MeleeVisual)
            e.Billboard.At = new Vector3(0, -(float)(e.Billboard.Rect.Bottom + e.Billboard.Rect.Top) / 2f, 0);
        if (e.Entity.IsMob() && now - e.HitStart < 0.3)
            e.Billboard.At += Vector3.Right * (float)(Math.Sin((now - e.HitStart) * 65) * 0.1 * Math.Exp(-(now - e.HitStart) * 12));
        if (IsSingularity(e.Entity.TypePath))
        {
            // DV50: the singularity's lensing disc, behind its picture's middle
            SpriteRect drawn = e.Billboard.Rect;
            e.Lens ??= SingularityLens.Create(e.Node);
            // (centred across the view: the picture's own pixel_x shift is ShiftAcross's, so the disc sits on the node's vertical line)
            Vector3 middle = new(ground.X, ground.Y + (float)(drawn.Bottom + drawn.Top) / 2f, ground.Z);
            e.Lens.Set(middle, (float)drawn.Width);
            // DV67: drawn above the lighting (tg's ABOVE_LIGHTING_PLANE), and its light in its own colours, seen from afar
            e.Billboard.Fullbright = SingularityGlow.PictureGain;
            e.Glow ??= SingularityGlow.Create(e.Node, e.Entity.Id);
            if (e.Glow.Set(middle, raster.Image))
                e.Lens.SetHalo(e.Glow.LightColor);
        }
        e.Billboard.PickTransform = Affine.Identity;
        e.Billboard.PickUsesSpin = false;
        e.Billboard.PickOpacity = 1f;
        ApplyThrow(e, picture, lying, now);
        ApplyLunge(e, picture, lying, scale, now);
        if (!pointArrow && !e.InTank) // (the tank's picture has each helper's chain drawn into it already)
            ApplyAnimation(e, picture, lying, item, scale, e.LiesOnTop ? 1f : offsetScale, hasRoot ? root : null);
        ApplyHit(e, now);
        UpdateParticles(e, tables, appearance, ground + new Vector3(0, (float)(e.Billboard.Rect.Bottom + e.Billboard.Rect.Top) / 2f, 0));
        return true;
    }

    // DV687 (protocol versions 99 and 102): the BYOND particles of the picture (its own, or those of the particle holders among its overlays:
    // a cigarette's smoke on the smoker, the burning smoke of a badly burnt body), an emitter each at the picture's middle.
    private void UpdateParticles(Entry e, IAppearanceSource tables, TableRef appearance, Vector3 middle)
    {
        IReadOnlyList<ParticleSource> sources = _particleSources.Find(tables, appearance);
        if (sources.Count == 0 && e.Particles == null)
            return;
        (e.Particles ??= new ParticleGroup()).Sync(e.Node, sources, middle, Textures, e.Entity.Id,
            (_map ??= GetParent()?.GetNodeOrNull<MapRenderer>("Map")) is { } map ? map.CeilingOver : null);
    }

    // DV122: an effect's standing picture taller than the walls is drawn at the scale that ends its drawn pixels under the ceiling;
    // a big icon tg centres on its tile (DV49) keeps its size. Found once per picture.
    private float TallFit(Entry e, ComposedRaster raster, TableRef own)
    {
        if (ReferenceEquals(raster, e.FitRaster))
            return e.FitScale;
        e.FitRaster = raster;
        e.FitScale = 1f;
        AtlasBuilder.TrimBounds(raster.Image, out _, out int top, out _, out int drawnRows);
        if (drawnRows == 0 || raster.Image.Height <= 32)
            return e.FitScale;
        if (_tables.TryGetAppearance(own, out AppearanceEntry root) && AtlasBuilder.PictureRect(raster, false, 1, null, out _).IsCentredBigIcon(root.PixelX, root.PixelY))
            return e.FitScale;
        float drawnTop = (raster.Image.Height - top - raster.OriginY) * (TileSpace.TileSize / 32f);
        e.FitScale = WorldScale.FitUnderCeiling(drawnTop, WorldScale.WallHeight);
        return e.FitScale;
    }

    // The flick that plays on the entity at the render tick (FlickPlayback) and the seconds into it. Its length (the flicked states played
    // once) is found once per flick; while an icon is missing or loading it is looked for again.
    private bool FlickNow(Entry e, out TableRef flicked, out double seconds)
    {
        EntityState s = e.Entity.State;
        flicked = s.FlickAppearance;
        seconds = 0;
        if (flicked.IsNone)
            return false;
        if (flicked != e.FlickSeen || s.FlickTick != e.FlickSeenTick || e.FlickLength <= 0)
        {
            e.FlickSeen = flicked;
            e.FlickSeenTick = s.FlickTick;
            e.FlickLength = Textures.Compositor.TryCompose(_tables, flicked, ByondDir.South, 0, out _)
                ? FlickPlayback.LengthOf(Textures.Compositor.AnimatedStates(_tables, flicked, ByondDir.South))
                : 0;
        }
        return FlickPlayback.TryAge(s.FlickTick, _renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, e.FlickLength, out seconds);
    }

    // M4v slice 1 (protocol version 9, D143): tg's animate() chains (the entity's Animation) over the composed picture, as
    // AnimationPlayback reads them: pixel_x and pixel_y move the picture on the ground (as the placement reads the appearance's own),
    // pixel_z up (up the screen is up for a standing picture), pixel_w to the side in its plane; color and alpha scale its colour; the
    // transform turns and scales it in its plane after its own, about the icon's centre (an item's or a lying mob's: its picture's middle).
    // The lunge and the throw own the material while they play.
    private void ApplyAnimation(Entry e, GodotPicture picture, bool lying, bool item, float scale, float groundScale, AppearanceEntry root)
    {
        MeshInstance3D quad = e.Billboard.Quad;
        EntityAnimation animation = e.Entity.Animation;
        AnimatedLook look = AnimatedLook.None;
        // A short-lived visual's picture is composed opaque (its chain ends at alpha 0: tg's pickup and attack images), so its alpha is
        // the look's own over 255, and it keeps the animation's material (its alpha; a wall face's flat plane) when no chain plays.
        // (M4v slice 4: the chain is played against the appearance's own alpha and its shown alpha taken over the opaque picture; a base of 255
        // added the chain's way down to 255, which clamped to no change, so a visual never faded.)
        AnimatedBase start = root == null ? default : AnimatedBase.Of(root);
        bool playing = animation != null && root != null
            && AnimationPlayback.TryEvaluate(animation, _renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, start, out look, e.IsVisual ? 255 : double.NaN)
            && (e.IsVisual || !look.IsNone); // a visual's picture is opaque: a look of no change (a chain not started yet) is not its end alpha
        if (!playing && e.IsVisual && root != null && (root.Alpha < 255 || e.VisualFlat))
        {
            look = AnimatedLook.None with { Alpha = root.Alpha / 255.0 };
            playing = true;
        }
        // A fade alone keeps the rest material, which dithers it itself (picture_billboard.gdshader's fade): the animation's material is flat, so a
        // body faded near the camera turned into a flat card.
        bool restFade = !playing && e.EyeFade < 1f && !e.Spinning && !e.Lunging && !e.Billboard.Translucent && !e.Billboard.OnTop;
        float fade = restFade ? e.EyeFade : 1f;
        if (fade != e.RestFade && quad != null)
        {
            quad.SetInstanceShaderParameter("fade", fade);
            e.RestFade = fade;
        }
        if (e.EyeFade < 1f && !restFade)
        {
            // DV46: the fade near the own eye scales whatever alpha the picture is drawn with.
            look = (playing ? look : AnimatedLook.None) with { Alpha = (playing ? look.Alpha : 1.0) * e.EyeFade };
            playing = true;
        }
        if (!playing)
        {
            if (e.Animating && !e.Spinning && !e.Lunging && quad != null)
                e.Billboard.SetQuadMaterial(e.Billboard.PictureMaterial); // the rest material: zoned while the focus shows the zones
            e.Animating = false;
            return;
        }
        float metresPerPixel = TileSpace.TileSize / 32f * scale;
        // DEVIATION(DV2035): what flies is drawn on its way. A thrown thing also plays tg's drop, which slides in from a side picked at random, up to three quarters of a metre off
        float onGround = e.OffTile && !e.Entity.IsMob() && e.Entity.FlightAt(_renderTick).IsMoving ? 0f : TileSpace.TileSize / 32f * groundScale;
        if (!e.MeleeVisual && e.Entity.TypePath?.StartsWith(PointArrowType, StringComparison.Ordinal) != true)
            e.Billboard.At += e.VisualFlat
                ? new Vector3((float)look.PixelX * metresPerPixel, (float)(look.PixelY + look.PixelZ) * metresPerPixel, 0f)
                : new Vector3((float)look.PixelX * onGround, (float)look.PixelZ * metresPerPixel, -(float)look.PixelY * onGround);
        if (e.Spinning || e.Lunging || quad == null)
            return;
        _animateShader ??= GD.Load<Shader>("res://shaders/picture_billboard_animate.gdshader");
        e.AnimateMaterial ??= new ShaderMaterial { Shader = _animateShader };
        // A see-through picture keeps its blended material while it animates (the water puff's fade, effects_water.dm:59).
        Shader shader = picture.Translucent ? GodotPicture.TranslucentShader : _animateShader;
        if (e.AnimateMaterial.Shader != shader)
            e.AnimateMaterial.Shader = shader;
        ShaderMaterial source = picture.Standing;
        e.AnimateMaterial.SetShaderParameter("picture", e.Billboard.DrawnTexture);
        e.AnimateMaterial.SetShaderParameter("scissor", source.GetShaderParameter("scissor"));
        picture.ApplyEmission(e.AnimateMaterial);
        Affine t = look.Transform;
        e.AnimateMaterial.SetShaderParameter("affine", new Vector4((float)t.A, (float)t.B, (float)t.D, (float)t.E));
        Vector2 offset = e.MeleeVisual ? Vector2.Zero : new Vector2((float)(t.C + look.PixelW) * metresPerPixel, (float)t.F * metresPerPixel);
        e.AnimateMaterial.SetShaderParameter("offset", offset);
        SpriteRect rect = e.Billboard.Rect;
        Vector2 pivot = lying || item || e.VisualFlat
            ? new Vector2((float)(rect.Left + rect.Right) / 2f, (float)(rect.Bottom + rect.Top) / 2f)
            : new Vector2(0f, TileSpace.TileSize / 2f);
        e.AnimateMaterial.SetShaderParameter("pivot", pivot);
        e.Billboard.PickTransform = Affine.Translate(-pivot.X, -pivot.Y).Then(new Affine(t.A, t.B, 0, t.D, t.E, 0))
            .Then(Affine.Translate(pivot.X + offset.X, pivot.Y + offset.Y));
        e.Billboard.PickOpacity = (float)Math.Min(look.Alpha, 1.0);
        e.AnimateMaterial.SetShaderParameter("fixed_plane", e.VisualFlat);
        e.AnimateMaterial.SetShaderParameter("modulate", new Vector4((float)look.Red, (float)look.Green, (float)look.Blue, (float)Math.Min(look.Alpha, 1.0)));
        e.Billboard.SetQuadMaterial(e.AnimateMaterial);
        e.Animating = true;
    }

    /// <summary>M8x (D210): tg's visual helpers (the cryo cell's occupant), drawn into their holder's picture (<see cref="VisInsets"/>).</summary>
    public const string VisualHelperType = "/atom/movable/visual";

    /// <summary>M8y: a unique vis overlay (tg's <c>SSvis_overlays</c>: the stasis bed's mattress, which fades in and out), drawn into its holder's picture as a helper is.</summary>
    public const string VisOverlayType = "/obj/effect/overlay/vis";

    /// <summary>M10x: tg's eyelid effects (the blink: alpha 255 for a moment, then 0 again), drawn into the human's picture as a helper is.</summary>
    public const string EyelidType = "/obj/effect/abstract/eyelid_effect";

    /// <summary>E16: the big manipulator's arm (the claw, turned toward its task's tile), drawn into the manipulator's picture as a helper is.</summary>
    public const string ManipulatorArmType = "/obj/effect/big_manipulator_arm";

    /// <summary>tg's aquarium visuals (a fish or a prop in an aquarium or a fish tank: the fish swims by its chain's pixel_w and pixel_z and turns by its transform), drawn into the aquarium's picture as a helper is.</summary>
    public const string AquariumVisualType = "/obj/effect/aquarium";

    private static bool IsVisualHelper(string type) => IsPath(type, VisualHelperType) || IsPath(type, VisOverlayType) || IsPath(type, EyelidType) || IsPath(type, ManipulatorArmType)
        || IsPath(type, AquariumVisualType);

    private static bool IsPath(string type, string path)
        => type != null && type.StartsWith(path, StringComparison.Ordinal) && (type.Length == path.Length || type[path.Length] == '/');

    // M8x (D210): each frame, the visual helpers by their hosts; a host the map renderer batches is handed to the layer, which composes it
    // with the helper as the helper's chain moves it (tg's cryo occupant bobs 2 pixels).
    private void FindInsets()
    {
        if (_insets.Count > 0)
        {
            // the lists are kept for the next frame (a human's two eyelids every frame); a host left with none is dropped
            _emptyHosts.Clear();
            foreach ((long host, List<Entry> list) in _insets)
            {
                if (list.Count == 0)
                    _emptyHosts.Add(host);
                list.Clear();
            }
            foreach (long host in _emptyHosts)
                _insets.Remove(host);
        }
        if (_visuals.Count == 0)
            return;
        foreach (Entry v in _visuals.Values)
        {
            long host = v.Entity.VisHost;
            if (!IsVisualHelper(v.Entity.TypePath) || host == 0)
                continue;
            if (!_insets.TryGetValue(host, out List<Entry> insets))
                _insets[host] = insets = new List<Entry>();
            insets.Add(v);
            if (!_entries.ContainsKey(host))
                (_host as MapRenderer)?.HandOver(host);
        }
    }

    /// <summary>How near the eye (metres, across the floor) the patient in a cell's model is not drawn: the patient's own first-person eye in the tube.</summary>
    private const float OccupantEyeClearance = 0.5f;

    // DV921: the cryo occupant visual of a cell drawn as a model is a billboard of its own at the model's occupant point, at the mob scale: tg's
    // 22-pixel lift onto the sprite's floor is the point's height, and its chain's bob (22 <-> 24 while the cell is on) lifts it from there.
    // DV1440: an aquarium drawn as a model: its fish and props are tg's picture of the tank's inside (the helpers drawn into one picture, each where its chain
    // swims it now, Inset), shown by its first helper standing at the tank's point and turned to the eye; the others draw nothing.
    private bool UpdateOccupant(Entry e, Vector3 feet, float scale, Vector3 eye, double now)
    {
        if (_hideOwn && new Vector2(eye.X - feet.X, eye.Z - feet.Z).Length() < OccupantEyeClearance)
            return false;
        e.InTank = IsPath(e.Entity.TypePath, AquariumVisualType);
        if (e.InTank && (!_insets.TryGetValue(e.Entity.VisHost, out List<Entry> tank) || tank.Min(i => i.Entity.Id) != e.Entity.Id))
            return false;
        EntityState state = e.Entity.State;
        e.NodePosition = feet;
        e.Node.Rotation = Vector3.Zero;
        e.VisualFlat = false;
        e.VisualScale = scale;
        e.HostTrim = e.InTank ? 0 : null; // the tank's picture stands on its frame's bottom row, as tg's sprite on the tank's, not on its lowest drawn pixel
        e.InModel = true;
        if (!UpdateVisual(e, new RenderPose(state.X, state.Y, state.Z, state.Dir, 0, 0), feet, now, false, 0, 0))
            return false;
        if (e.InTank)
        {
            e.Billboard.At = Vector3.Zero;
            return true;
        }
        double bob = 0;
        if (e.Entity.Animation != null && _tables.TryGetAppearance(state.Appearance, out AppearanceEntry root)
            && AnimationPlayback.TryEvaluate(e.Entity.Animation, _renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, AnimatedBase.Of(root), out AnimatedLook moved, 255))
            bob = moved.PixelY;
        e.Billboard.At = new Vector3(0f, (float)bob * TileSpace.TileSize / 32f * WorldScale.MobScale, 0f);
        return true;
    }

    // The holder's picture with the helper in it: the helper's own pixel offsets plus its chain's now, in whole pixels (as BYOND draws them
    // at the map's scale), and its chain's alpha now (M8y: the stasis bed's mattress fades over 5 s); false while its appearance is unknown.
    private bool Inset(Entry inset, TableRef host, out TableRef composed)
    {
        composed = host;
        TableRef look = inset.Entity.State.Appearance;
        if (look.IsNone || !_tables.TryGetAppearance(look, out AppearanceEntry root))
            return false;
        double dx = 0, dy = 0;
        int alpha = root.Alpha;
        int? w = null, z = null;
        float[] transform = null;
        if (inset.Entity.Animation != null
            && AnimationPlayback.TryEvaluate(inset.Entity.Animation, _renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, AnimatedBase.Of(root), out AnimatedLook moved, 255))
        {
            dx = moved.PixelX;
            dy = moved.PixelY;
            alpha = (int)Math.Round(Math.Clamp(moved.Alpha, 0, 1) * 255);
            // an aquarium's fish swims by pixel_w and pixel_z and turns by its transform (tg's swim_animation)
            if (moved.PixelW != 0 || moved.PixelZ != 0)
            {
                w = root.PixelW + (int)Math.Round(moved.PixelW);
                z = root.PixelZ + (int)Math.Round(moved.PixelZ);
            }
            if (!moved.Transform.IsIdentity)
            {
                Affine now = Affine.FromMatrix(root.Transform).Then(moved.Transform);
                transform = new[] { (float)now.A, (float)now.B, (float)now.C, (float)now.D, (float)now.E, (float)now.F };
            }
        }
        if (alpha == 0)
            return false; // an invisible helper changes nothing (an eyelid between blinks)
        composed = _insetLooks.With(host, look, root.PixelX + (int)Math.Round(dx), root.PixelY + (int)Math.Round(dy), alpha, transform, w, z);
        return true;
    }

    // M4v slice 3 (protocol version 10): tg's short-lived visuals (flick_overlay_view: a flick visual in another atom's vis_contents) are drawn
    // over their host as VisualAnchor places them: on a moving entity's node, on a static prop of the map renderer (a wall decal's face, a
    // billboard's resting point), or on the turf's floor; each with its own appearance, flick and animate() chain, until the server deletes it.
    /// <summary>DV356: the own client has T-ray copies now, so the pick looks into the walls (<see cref="WorldPicker.SeeIntoWalls"/>).</summary>
    public bool TRayShown { get; private set; }

    /// <summary>DV96: tg's smart SMG lock reticle, drawn on the mob it locks onto (its host), this far toward the viewer (metres).</summary>
    private const string SmartLockType = "/obj/effect/temp_visual/smartgun_target";

    /// <summary>DV659: how far under the ceiling a raised image over a mob stops (metres).</summary>
    private const float CeilingClearance = 0.05f;
    private const float SmartLockLift = 0.4f;

    private void UpdateVisuals(double now, Camera3D camera)
    {
        TRayShown = false;
        DataHuds.Clear();
        if (_visuals.Count == 0)
            return;
        Vector3 eye = camera != null ? camera.GlobalPosition : Vector3.Zero;
        var viewer = new System.Numerics.Vector3(eye.X, eye.Y, eye.Z);
        // Version 35 (DV114): an override image (tg's delusions, an unseen effect) is drawn in place of the entity it hangs on: the entity's own
        // picture is not drawn while the image lives, and the image is drawn as a billboard where the entity stands.
        foreach (Entry o in _visuals.Values)
        {
            if (o.Entity.IsOverride && o.Entity.VisHost != 0 && _entries.TryGetValue(o.Entity.VisHost, out Entry replaced))
                replaced.NodeVisible = false;
        }
        MapRenderer map = _host as MapRenderer ?? (_map ??= GetParent()?.GetNodeOrNull<MapRenderer>("Map"));
        foreach (Entry e in _visuals.Values)
        {
            ReplicaEntity v = e.Entity;
            EntityState state = v.State;
            long host = v.VisHost;
            if (IsVisualHelper(v.TypePath))
            {
                // drawn into its host's picture (FindInsets); a host drawn as a model has no picture: the cryo cell's patient stands at its model's point,
                // an aquarium's fish and props are drawn together in its tank (UpdateOccupant)
                e.NodeVisible = host != 0 && map != null && !_entries.ContainsKey(host) && map.TryOccupantPoint(host, out Vector3 feet, out float scale)
                    && UpdateOccupant(e, feet, scale, eye, now);
                continue;
            }
            // DV900: in the echolocation's view tg's colour matrix turns every private image on the game planes black (the view draws
            // the echoes of their tiles instead: Render/EcholocationPass.cs)
            if (v.Id < 0 && HideImages)
            {
                e.NodeVisible = false;
                continue;
            }
            // Version 30 (DV75): a T-ray image (the replica numbers it below zero) of something that lies on the floor lies on its tile.
            if (v.Id < 0 && host == 0 && UpdateFlatImage(e, now))
                continue;
            // A private image on a thing the map renderer draws (the reconnaissance platform's hologram) stands where a public visual on it would
            // DEVIATION(DV1723): a data HUD image is drawn on the screen over its host (Hud/DataHudView), not in the world: its picture is composed
            // here, its node stays hidden
            if (v.Id < 0 && host != 0 && IsDataHudImage(state))
            {
                e.NodeVisible = false;
                if (DataHudAnchor(host, eye, out Vector3 anchor, out EntityState hostState)
                    && UpdateVisual(e, new RenderPose(hostState.X, hostState.Y, hostState.Z, hostState.Dir, 0, 0), e.NodePosition, now, false, 0, 0)
                    && e.Billboard?.Raster is ComposedRaster hud && _tables.TryGetAppearance(state.Appearance, out AppearanceEntry hudLook)
                    && DataHudPlacement.Piece(host, new System.Numerics.Vector3(anchor.X, anchor.Y, anchor.Z), hud, hudLook.PixelW, hudLook.PixelZ) is DataHudPiece piece)
                    DataHuds.Add(piece);
                continue;
            }
            if (v.Id < 0 && VisualAnchor.OnMapDrawnHost(v.Id, host, v.IsOverride, _entries.ContainsKey(host)) && map != null && map.TryVisualAnchor(host, eye, out VisualPlacement onProp)
                && _replica != null && _replica.TryGet(host, out ReplicaEntity prop))
            {
                e.NodeVisible = PlaceVisual(e, onProp, now, prop.State.X, prop.State.Y, prop.State.Z); // the image has no tile of its own: in sight where its thing is
                continue;
            }
            // M8 slice F (D185): any other private image on a mob (the replica numbers it below zero and names the mob as its host) is drawn over that
            // mob as a billboard, at the mob's scale and the image's own pixel offsets, where the mob is seen; on the own body only where it is
            // drawn (third person): tg's delusion and fake-shock images override the own picture, which had hidden the body with nothing in its place
            if (v.Id < 0 && host != 0)
            {
                if (host == _ownId && _hideOwn || !_entries.TryGetValue(host, out Entry hostEntry) || !hostEntry.HasPose)
                {
                    e.NodeVisible = false;
                    continue;
                }
                EntityState at = hostEntry.Entity.State;
                Vector3 feet = hostEntry.NodePosition;
                float scale = hostEntry.Entity.IsMob() ? hostEntry.DrawnMobScale : PropKinds.IsItem(hostEntry.Entity.TypePath) ? PropKinds.ItemPictureScale(hostEntry.Entity.TypePath) : 1f;
                VisualPlacement spot = VisualAnchor.OnBillboard(new System.Numerics.Vector3(feet.X, feet.Y, feet.Z), scale, viewer);
                e.VisualScale = spot.Scale;
                e.VisualFlat = false;
                e.HostTrim = hostEntry.Billboard?.BottomTrim ?? 0; // tg draws it in the mob's cell: its rows over the head stay there
                e.NodePosition = new Vector3(spot.Origin.X, spot.Origin.Y, spot.Origin.Z);
                e.Node.Rotation = Vector3.Zero;
                bool pic = UpdateVisual(e, new RenderPose(at.X, at.Y, at.Z, at.Dir, 0, 0), e.NodePosition, now, false, 0, 0);
                if (e.Billboard != null)
                    e.Billboard.HeightShare = hostEntry.Billboard?.HeightShare ?? 1f; // shortened with its mob
                bool drawn = pic && (InSight == null || InSight(at.X, at.Y, at.Z));
                if (drawn && e.Billboard?.Raster != null && _tables.TryGetAppearance(v.State.Appearance, out AppearanceEntry look))
                {
                    float m = TileSpace.TileSize / 32f * spot.Scale;
                    // the image's own pixel_w and pixel_z are already in its picture (AppearanceCompositor gives the root its post offsets);
                    // it drops its host's clear rows, its sitter's lift among them: it is raised with the host
                    e.Billboard.At += new Vector3(0f, hostEntry.SeatLift, 0f);
                    // DEVIATION(DV659): an image tg lifts a whole tile over its mob (a robot customer's thought bubble, _venue.dm:93) would stand in
                    // the ceiling in 3D: it is lowered to stay under the level's ceiling, never below its own place in the mob's cell
                    float over = e.Billboard.ToGlobal(new Vector3(0f, (float)e.Billboard.Rect.Top, 0f)).Y - (TileSpace.WorldY(at.Z) + WorldScale.WallHeight - CeilingClearance);
                    if (over > 0f && look.PixelZ > 0)
                        e.Billboard.At -= new Vector3(0f, Math.Min(over, look.PixelZ * m), 0f);
                }
                e.NodeVisible = drawn;
                continue;
            }
            // DV1437: the mark of a mob throwing up is no picture: a stream pours from the mob's mouth once
            if (v.TypePath == VomitType)
            {
                e.NodeVisible = false;
                if (!e.Poured)
                {
                    e.Poured = true;
                    PourVomit(host, v);
                }
                continue;
            }
            // A thing a model draws with this overlay as a variant of it (a button's success light): the model shows it, not a picture of its own.
            if (v.TypePath == "/atom/movable/flick_visual" && state.Shot is ShotState melee)
            {
                e.MeleeVisual = true;
                if (e.MeleeStart < 0) e.MeleeStart = now;
                Vector3 start = new(TileSpace.WorldX((float)(melee.OriginX / 32.0)), TileSpace.WorldY(state.Z) + (float)melee.HeightPixels * TileSpace.TileSize / 32f,
                    TileSpace.WorldZ((float)(melee.OriginY / 32.0)));
                Vector3 end = new(TileSpace.WorldX(state.X), TileSpace.WorldY(state.Z) + (float)melee.HeightAt(state.X * 32, state.Y * 32) * TileSpace.TileSize / 32f, TileSpace.WorldZ(state.Y));
                // first person: the own attack's image is not drawn, the view model's clip shows the hit (others and the third person see it)
                if (_hideOwn && IsOwnAttack(host, start, now))
                {
                    e.NodeVisible = false;
                    continue;
                }
                if (host != 0 && _aimedMelee.TryGetValue(host, out var aimed) && now - aimed.At <= AimedHitSeconds)
                    end = aimed.Point;
                else if (host != 0 && map != null && map.TryVisualAnchor(host, eye, out VisualPlacement anchor))
                    end = new Vector3(anchor.Origin.X, end.Y, anchor.Origin.Z);
                float progress = Mathf.Clamp((float)((now - e.MeleeStart) / 0.18), 0f, 1f);
                e.NodePosition = start.Lerp(end, progress);
                e.Node.Rotation = Vector3.Zero;
                e.VisualFlat = false;
                e.VisualScale = WorldScale.ItemScale;
                e.NodeVisible = UpdateVisual(e, new RenderPose(state.X, state.Y, state.Z, state.Dir, 0, 0), e.NodePosition, now, false, 0, 0)
                    && (InSight == null || InSight(state.X, state.Y, state.Z));
                continue;
            }
            if (host != 0 && map != null && !_entries.ContainsKey(host) && map.TryAbsorbVisual(host, v.Id, state.Appearance))
            {
                e.AbsorbedBy = host;
                e.NodeVisible = false;
                continue;
            }
            VisualPlacement place;
            if (host != 0 && _entries.TryGetValue(host, out Entry h) && h.HasPose)
            {
                Vector3 feet = h.NodePosition;
                float hostScale = h.Entity.IsMob() ? h.DrawnMobScale : PropKinds.IsItem(h.Entity.TypePath) ? PropKinds.ItemPictureScale(h.Entity.TypePath) : 1f;
                place = VisualAnchor.OnBillboard(new System.Numerics.Vector3(feet.X, feet.Y, feet.Z), hostScale, viewer);
                // DV96: the smart SMG's lock reticle stands well in front of the mob its bullets home on, so the body never hides it
                if (v.TypePath == SmartLockType)
                    place = place with { Origin = place.Origin + VisualAnchor.TowardViewer(place.Origin, viewer) * SmartLockLift };
            }
            else if (host == 0 || map == null || !map.TryVisualAnchor(host, eye, out place))
            {
                place = VisualAnchor.OnTurf(state.X, state.Y, state.Z, WorldScale.ItemScale, viewer);
            }
            e.NodeVisible = PlaceVisual(e, place, now, state.X, state.Y, state.Z);
        }
    }

    // A visual at its placement (a billboard, or flat on a wall's face), drawn when it has a picture and its tile is in sight.
    private bool PlaceVisual(Entry e, VisualPlacement place, double now, int x, int y, int z)
    {
        e.VisualScale = place.Scale;
        e.VisualFlat = place.Surface == VisualSurface.WallFace;
        e.NodePosition = new Vector3(place.Origin.X, place.Origin.Y, place.Origin.Z);
        e.Node.Rotation = e.VisualFlat ? new Vector3(0f, place.Yaw, 0f) : Vector3.Zero;
        var pose = new RenderPose(x, y, z, e.Entity.State.Dir, 0, 0);
        return UpdateVisual(e, pose, e.NodePosition, now, false, 0, 0) && (InSight == null || InSight(x, y, z));
    }

    // Version 30 (DV75): tg's T-ray pulse (t_scanner.dm:50) shows a copy of each hidden cable, pipe and disposal pipe at alpha 128 at its tile (and the engineering goggles'
    // thermal overlay and pipe connection arrows, D170, are images of the floor's layers too). Their
    // layers say they lie on the floor (FloorLayers), so the copy is a flat picture on the tile, a hair above the floor tile that hides the thing,
    // at the copy's alpha; anything else (a hidden box) stays a visual standing there. False: draw it as a visual.
    private bool UpdateFlatImage(Entry e, double now)
    {
        EntityState s = e.Entity.State;
        if (Textures == null || s.Appearance.IsNone || !_tables.TryGetAppearance(s.Appearance, out AppearanceEntry root) || !FloorLayers.TryImageLift(root.Plane, root.Layer, out float lift))
            return false;
        byte dir = s.Dir == 0 ? ByondDir.South : s.Dir;
        if (!Textures.TryGet(_tables, s.Appearance, dir, now, out ComposedRaster raster, out GodotPicture picture, rootOpaque: true))
        {
            e.NodeVisible = false;
            return true;
        }
        bool tRay = root.Alpha == TRayPulse.ImageAlpha;
        TRayShown |= tRay;
        bool line = !tRay && IsNavigationLine(root); // DV1345: the Navigate path line shines
        if (e.Flat == null)
        {
            e.Flat = new MeshInstance3D { Name = "Flat", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            e.Node.AddChild(e.Flat);
        }
        // D289: the walls' occluders would cull a copy behind them before its see-through material is drawn
        e.Flat.IgnoreOcclusionCulling = tRay;
        if (!ReferenceEquals(raster, e.FlatRaster))
        {
            e.FlatRaster = raster;
            float metres = TileSpace.TileSize / 32f;
            e.Flat.Mesh = new QuadMesh { Size = new Vector2(raster.Image.Width * metres, raster.Image.Height * metres), Orientation = PlaneMesh.OrientationEnum.Y };
            // D289: a T-ray copy shows through the wall over its tile (the cables and pipes under the walls), but not over the things in the hands
            e.Flat.MaterialOverride = tRay
                ? Render.MesonLayer.SeeThrough(new Color(1f, 1f, 1f, root.Alpha / 255f), picture.Texture)
                : line ? NavigationLineMaterial(picture.Texture)
                : new StandardMaterial3D
                {
                    AlbedoTexture = picture.Texture,
                    AlbedoColor = new Color(1f, 1f, 1f, root.Alpha / 255f),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                };
        }
        if (tRay)
            ((ShaderMaterial)e.Flat.MaterialOverride).SetShaderParameter("tint", new Color(1f, 1f, 1f, root.Alpha / 255f * TRayPulse.Opacity(now)));
        else if (line && e.Flat.MaterialOverride is ShaderMaterial lineMaterial)
            ShineNavigationLine(e.Entity.Id, lineMaterial, now);
        // The copy's own pixel offsets move it on its tile (east = +x, north = -z): the engineering goggles' pipe connection arrows sit on their pipe's layer (PIPING_LAYER_DOUBLE_SHIFT).
        float offset = TileSpace.TileSize / 32f;
        e.NodePosition = new Vector3(TileSpace.WorldX(s.X) + root.PixelX * offset, TileSpace.WorldY(s.Z) + lift + 0.03f, TileSpace.WorldZ(s.Y) - root.PixelY * offset);
        e.Node.Rotation = Vector3.Zero;
        // D289: a T-ray copy is seen through the walls, so the third-person sight does not hide it (the tiles under and behind the walls are out of sight)
        e.NodeVisible = tRay || InSight == null || InSight(s.X, s.Y, s.Z);
        return true;
    }

    private void AddVisual(ReplicaEntity entity)
    {
        if (_visuals.Remove(entity.Id, out Entry old))
            old.Node.QueueFree();
        var root = new Node3D { Name = "V" + entity.Id };
        AddChild(root);
        _visuals[entity.Id] = new Entry { Entity = entity, Node = root, IsVisual = true, VisualScale = 1f };
    }

    // The M7 zaps slice (DV77): a beam segment (a tesla zap's lightning) is a quad along its way at a sprite's middle height, turned to
    // the camera; its picture is its appearance without the transform, placed by its pixel offsets (east = +x, north = -z). The M7
    // projectiles slice: a projectile's tracer (as long as its transform's scale), muzzle and impact, and the projectile itself (DV78).
    /// <summary>How big a flying projectile drawn from tg's picture is: its 32-pixel frame this many tiles across (the owner, 2026-11-20: a whole tile was 2 to 3 times too big).</summary>
    private const float ProjectilePictureTiles = 0.4f;

    private bool UpdateBeam(Entry e, double now)
    {
        if (Textures == null)
            return false;
        if (e.Billboard != null)
            e.Billboard.Shown = false;
        TableRef own = e.Entity.State.Appearance;
        if (own.IsNone || !_tables.TryGetAppearance(own, out AppearanceEntry root))
            return false;
        var unturned = new BeamSegment.Unturned(_tables, own);
        if (!Textures.TryGet(unturned, own, ByondDir.South, now - e.OwnSince, out _, out GodotPicture picture))
        {
            // BYOND shows nothing of a state its icon lacks (no placeholder box)
            bool blank = Textures.Compositor.IsBlank(unturned, own, ByondDir.South, rootOpaque: e.IsVisual);
            if (blank && e.Beam != null)
                e.Beam.Visible = false;
            return blank;
        }
        e.Beam ??= BeamSegment.Create(e.Node);
        e.Beam.Visible = true;
        float m = TileSpace.TileSize / 32f;
        bool projectile = e.Entity.TypePath.StartsWith(BeamSegment.ProjectileType, StringComparison.Ordinal);
        Vector3 way = BeamSegment.WayOf(root.Transform);
        if (projectile)
        {
            // The owner (2026-11-20): a projectile drawn from tg's picture flies as the 3D shots do (ShotFlight: the server's exact places, out
            // of the gun), its picture facing the eye at ProjectilePictureTiles (a 40mm grenade's shell among them).
            Vector3 at = Vector3.Zero;
            bool shown = true;
            if (e.Entity.Shot is ShotState flown)
            {
                shown = ShotFlight(e, flown, ref way, out Vector3 body, out _, out _);
                at = body - e.Node.GlobalPosition;
            }
            e.Beam.Visible = shown;
            bool shell = ShotLook.IsShell(e.Entity.TypePath);
            e.Beam.SetFacing(picture.Texture, at, way, ProjectilePictureTiles * (shell ? ShotLook.ShellSizeShare : 1f), root.Alpha / 255f);
            if (shell)
            {
                // the owner (2026-11-21): a launcher's shell trails fire
                e.ShellTrail ??= ShellTrail.Create(e.Node);
                e.ShellTrail.Follow(at, way, shown);
            }
            return true;
        }
        var middle = new Vector3(root.PixelX * m, 16 * m, -root.PixelY * m);
        float length = BeamSegment.LengthOf(root.Transform);
        if (e.Entity.Shot is ShotState shot)
            (middle, way, length) = ShotPlacement(e, shot, middle, way, length, false);
        e.Beam.Set(picture.Texture, middle, way, length, root.Alpha / 255f);
        return true;
    }

    /// <summary>The owner (2026-11-20): the own shot's light in the world: how far ahead of the eye and below it, its reach (metres), energy and life.</summary>
    private const float OwnFlashAhead = 1f, OwnFlashBelow = 0.5f, OwnFlashRange = 3f, OwnFlashEnergy = 2.5f;
    private const double OwnFlashSeconds = 0.12;

    /// <summary>D176: a muzzle flash's size and its pixels' (metres, as those of a drawn body) and its light's reach (tiles) and energy; the hand's height of a shooter's flash.</summary>
    private const float FlashMetres = 0.7f, FlashPixel = 0.05f, FlashLightTiles = 1.5f, FlashEnergy = 1.5f, ImpactLightTiles = 1.5f, ImpactEnergy = 3f, ImpactStarMetres = 0.35f, HandHeight = 0.9f, HandReach = 0.45f, HandSide = 0.22f;

    // D176: tg's projectiles and their effects are the client's own 3D shots (ShotLook's kinds): a projectile or a tracer is a ShotVisual on the
    // shot's 3D line (ShotPlacement, DV78), a muzzle flash, a firing effect or an impact a ShotFlash (and an impact's HitBurst) once where it
    // appears; the own gun's firing effect kicks and flashes the first-person gun instead (OwnFired). tg's sprite of them is not drawn.
    private bool UpdateShot(Entry e, ShotKind kind, double now)
    {
        if (Textures == null)
            return false;
        if (e.Billboard != null)
            e.Billboard.Shown = false;
        TableRef own = e.Entity.State.Appearance;
        if (own.IsNone || !_tables.TryGetAppearance(own, out AppearanceEntry root))
            return false;
        if (!e.ShotColoured)
        {
            // tg's picture gives the colour when the shot has neither a light nor a colour; one tg draws nothing of (the emitter's hitscan) stays unseen
            var unturned = new BeamSegment.Unturned(_tables, own);
            if (!Textures.TryGet(unturned, own, ByondDir.South, 0, out ComposedRaster raster, out _))
                return Textures.Compositor.IsBlank(unturned, own, ByondDir.South, rootOpaque: e.IsVisual);
            (float r, float g, float b) = ShotLook.Colour(e.Entity.State.Light, root.Rgba, raster.Image.Pixels);
            e.ShotColour = new Color(r, g, b);
            e.ShotColoured = true;
            if (kind is not (ShotKind.Muzzle or ShotKind.Impact or ShotKind.Firing) && e.Entity.Shot is ShotState fired)
                ShotColoured(LineStart(e, fired), e.ShotColour);
        }
        float m = TileSpace.TileSize / 32f;
        bool projectile = ShotLook.IsProjectile(kind);
        var middle = projectile ? new Vector3(0f, 16 * m, 0f) : new Vector3(root.PixelX * m, 16 * m, -root.PixelY * m);
        Vector3 way = BeamSegment.WayOf(root.Transform);
        float length = BeamSegment.LengthOf(root.Transform);
        if (kind is ShotKind.Muzzle or ShotKind.Impact or ShotKind.Firing)
        {
            // an impact bursts when the render tick reaches its tick, where the shot drawn then lands (on arrival it burst before the shot got there)
            if (kind == ShotKind.Impact && e.Entity.SampleCount > 0 && _renderTick < e.Entity.Sample(e.Entity.SampleCount - 1).Tick)
                return true;
            if (!e.ShotFlashed)
            {
                e.ShotFlashed = true;
                Flash(e, kind, root, middle, way, length);
            }
            return true;
        }
        float metres = length * TileSpace.TileSize;
        ShotState? line = e.Entity.Shot;
        float calibre = ShotLook.Calibre(e.Entity.TypePath);
        if (line is ShotState shot)
        {
            (middle, way, length) = ShotPlacement(e, shot, middle, way, length, projectile);
            metres = length * TileSpace.TileSize;
            if (projectile)
                return FlyShot(e, kind, shot, way, root, calibre);
            if (kind == ShotKind.Tracer)
                (middle, way, metres) = TracerFromGun(e, shot, middle, way, metres);
        }
        e.Shot ??= ShotVisual.Create(e.Node, kind);
        e.Shot.Calibre = calibre;
        e.Shot.Set(e.ShotColour, middle, way, metres, root.Alpha / 255f, e.Entity.State.Light);
        return true;
    }

    // A projectile on its line (ShotFlight), with its tracer from the muzzle (D285, ShotTrace).
    private bool FlyShot(Entry e, ShotKind kind, ShotState shot, Vector3 way, AppearanceEntry root, float calibre)
    {
        e.Shot ??= ShotVisual.Create(e.Node, kind);
        e.Shot.Calibre = calibre;
        bool shown = ShotFlight(e, shot, ref way, out Vector3 body, out float drawn, out float newest);
        e.Shot.Visible = shown;
        if (!shown)
            return true;
        e.Shot.Set(e.ShotColour, body - e.Node.GlobalPosition, way, 0f, root.Alpha / 255f, e.Entity.State.Light);
        // D285: the shot's tracer, a world effect of its own from the gun's muzzle to the head, which outlives the shot (ShotTrace)
        Vector3 start = LineStart(e, shot), ahead = Ahead(shot);
        Vector3 head = body + way * (ShotLook.Size(kind).Length * calibre / 2f);
        (float wide, float fade) = ShotLook.Trail(kind);
        e.Trace ??= ShotTrace.Create(this, e.Node, e.ShotTraceFrom ?? start + e.ShotFromMuzzle, start, ahead, e.ShotColour, wide * calibre, fade);
        // the server's newest place of the shot: where the tracer ends if the shot goes with no hit effect
        e.Trace.Follow(head, start + ahead * Math.Max(newest, drawn));
        return true;
    }

    // Where a projectile on its line is drawn at the render tick (world space, its body): where the server's exact places of it put it
    // (ShotLook.AlongAt: an even flight, not the tiles' stand-and-jump nor a pace guessed from them), coming out of the gun (MuzzleOffset); its
    // way there; how far along the line it is drawn and the server's newest place, metres. False while it is not drawn: its first metres (the
    // muzzle flash is there) and before its places give its pace.
    private bool ShotFlight(Entry e, ShotState shot, ref Vector3 way, out Vector3 body, out float drawn, out float newest)
    {
        Vector3 start = LineStart(e, shot), ahead = Ahead(shot);
        // The shot turned in flight (a ricochet, a reflection: the server starts its line again there, set_angle): its tracer ends at the
        // turn and a new one starts from it, and the shot is no longer drawn as leaving the gun. (A line that only changed its height
        // passed into another level and is the same line.)
        if (e.ShotLine is ShotState was && (was.OriginX != shot.OriginX || was.OriginY != shot.OriginY || was.Angle != shot.Angle))
        {
            // A homing shot's line turns a little every tick (DV96) and starts at its newest place, ahead of where it is drawn: its tracer goes
            // on from its drawn body (a chain along the arc), its places before keep giving the pace, and it is drawn along its own points.
            bool homing = ShotLook.SameFlight(was.AngleDegrees, shot.AngleDegrees);
            Vector3 turnAt = homing && e.ShotDrawnAt is Vector3 drawnAt ? drawnAt : start;
            e.Trace?.Finish(turnAt);
            e.Trace = null;
            e.ShotTraceFrom = turnAt;
            e.ShotTurned = true;
            if (homing)
            {
                e.ShotHoming = true;
                e.ShotFlownBefore += start.DistanceTo(LineStart(e, was));
            }
            else
            {
                e.ShotHoming = false;
                e.ShotFromMuzzle = Vector3.Zero;
                e.ShotFlownBefore = 0f;
                e.ShotPath?.Clear();
                e.ShotLineTick = e.Entity.Sample(0).Tick;
            }
        }
        e.ShotLine = shot;
        FindGun(e, shot, start);
        double slope = shot.SlopeValue, a = shot.AngleDegrees * Math.PI / 180.0, ux = Math.Sin(a), uy = Math.Cos(a);
        float perPixel = (float)(TileSpace.TileSize / 32.0 * Math.Sqrt(1 + slope * slope)); // metres along the 3D line per pixel along the map
        int count = 0;
        Span<(double, double)> samples = stackalloc (double, double)[e.Entity.SampleCount];
        for (int age = e.Entity.SampleCount - 1; age >= 0; age--)
        {
            EntitySample s = e.Entity.Sample(age);
            if (s.Tick < e.ShotLineTick || count > 0 && s.Tick == samples[count - 1].Item1)
                continue;
            _tables.TryGetAppearance(s.Appearance, out AppearanceEntry look);
            double px = s.X * 32.0 + (look?.PixelX ?? 0f), py = s.Y * 32.0 + (look?.PixelY ?? 0f);
            samples[count++] = (s.Tick, (px - shot.OriginX) * ux + (py - shot.OriginY) * uy);
        }
        double? along = ShotLook.AlongAt(samples[..count], _renderTick);
        drawn = along is double d ? (float)ShotLook.ClampAlong(d, shot.HeightPixels, slope) * perPixel : 0f;
        newest = count > 0 ? (float)ShotLook.ClampAlong(samples[count - 1].Item2, shot.HeightPixels, slope) * perPixel : 0f;
        float flown = e.ShotFlownBefore + drawn;
        body = start + ahead * drawn + MuzzleOffset(e, flown);
        if (flown < e.ShotJoin) // still on its way from the muzzle to its line
            way = (ahead - e.ShotFromMuzzle / e.ShotJoin).Normalized();
        if (count > 0)
            RememberShotPoint(e, samples[count - 1].Item1, start + ahead * newest + MuzzleOffset(e, e.ShotFlownBefore + newest));
        if (e.ShotHoming && ShotPathAt(e.ShotPath, _renderTick, out Vector3 onPath, out Vector3 pathWay))
        {
            body = onPath;
            if (pathWay != Vector3.Zero)
                way = pathWay;
        }
        e.ShotDrawnAt = body;
        double exit = ShotLook.ClampAlong(double.MaxValue, shot.HeightPixels, slope) * perPixel; // where the line leaves the level (its ceiling, its floor)
        return along != null && (e.ShotTurned || drawn >= ShotLook.HiddenNear(exit)); // a turned shot is far from the muzzle flash
    }

    // A hitscan's first tracer starts at its shooter's eye (DV94): seen from that eye it was a dot where it ended, as if it came from far ahead
    // (the owner, 2026-11-20); its tail is drawn at the gun (GunPoint, found once as for a bolt) instead.
    private (Vector3 Middle, Vector3 Way, float Metres) TracerFromGun(Entry e, ShotState shot, Vector3 middle, Vector3 way, float metres)
    {
        Vector3 node = e.Node.GlobalPosition, start = LineStart(e, shot);
        Vector3 a = node + middle - way * (metres / 2f), b = node + middle + way * (metres / 2f);
        (Vector3 tail, Vector3 head) = a.DistanceSquaredTo(start) <= b.DistanceSquaredTo(start) ? (a, b) : (b, a);
        if (tail.DistanceTo(start) > TracerAtEyeMetres)
            return (middle, way, metres);
        FindGun(e, shot, start);
        tail = start + e.ShotFromMuzzle;
        Vector3 span = head - tail;
        float length = span.Length();
        return length < 1e-3f ? (middle, way, metres) : ((head + tail) / 2f - node, span / length, length);
    }

    private const float TracerAtEyeMetres = 1f;

    // D285: a bolt's line starts at its shooter's gun (DV2047) or eye (DV94); it is drawn coming out of the gun (GunPoint: the own first-person muzzle, else the
    // hand that holds the shooter's gun), on a straight way from the muzzle to where its true line meets the first thing (ShotReach), so it lands
    // where the crosshair was; one that meets nothing sooner joins its line BoltBlendMetres out (over 6 m the bend was visible).
    // Found once, as the shot is first drawn.
    private void FindGun(Entry e, ShotState shot, Vector3 start)
    {
        if (e.ShotMuzzleKnown)
            return;
        e.ShotMuzzleKnown = true;
        if (!GunPoint(shot.AngleDegrees, start, out Vector3 gun, out long shooter))
            return;
        e.ShotFromMuzzle = gun - start;
        if (ShotReach != null)
            e.ShotJoin = Mathf.Clamp(ShotReach(e.Entity, start, Ahead(shot), shooter), 0.1f, BoltBlendMetres);
    }

    // A shot's place at its newest tick, on the line it had then (a homing shot's line changes every tick: ShotPathAt draws it between them).
    private static void RememberShotPoint(Entry e, double tick, Vector3 at)
    {
        List<(double Tick, Vector3 At)> path = e.ShotPath ??= new List<(double, Vector3)>();
        if (path.Count > 0 && path[^1].Tick >= tick)
            return;
        path.Add((tick, at));
        if (path.Count > ShotPathPoints)
            path.RemoveAt(0);
    }

    private const int ShotPathPoints = 8;

    // A homing shot's body at the render tick: between its ticks' own points (ShotLook.AlongAt on each axis), so it flies its arc evenly instead
    // of jumping to each new line's start; its way is along the arc there.
    private static bool ShotPathAt(List<(double Tick, Vector3 At)> path, double renderTick, out Vector3 at, out Vector3 way)
    {
        at = way = Vector3.Zero;
        if (path == null || path.Count == 0)
            return false;
        Span<(double, double)> xs = stackalloc (double, double)[path.Count], ys = stackalloc (double, double)[path.Count], zs = stackalloc (double, double)[path.Count];
        for (int i = 0; i < path.Count; i++)
            (xs[i], ys[i], zs[i]) = ((path[i].Tick, path[i].At.X), (path[i].Tick, path[i].At.Y), (path[i].Tick, path[i].At.Z));
        Vector3? Point(double tick, Span<(double, double)> x, Span<(double, double)> y, Span<(double, double)> z)
            => ShotLook.AlongAt(x, tick) is double px ? new Vector3((float)px, (float)ShotLook.AlongAt(y, tick)!, (float)ShotLook.AlongAt(z, tick)!) : null;
        if (Point(renderTick, xs, ys, zs) is not Vector3 now)
            return false;
        at = now;
        if (Point(renderTick - 0.5, xs, ys, zs) is Vector3 before && Point(renderTick + 0.5, xs, ys, zs) is Vector3 after && after.DistanceSquaredTo(before) > 1e-6f)
            way = (after - before).Normalized();
        return true;
    }

    private static Vector3 MuzzleOffset(Entry e, float flown) => e.ShotFromMuzzle * Mathf.Clamp(1f - flown / e.ShotJoin, 0f, 1f);

    /// <summary>The farthest from the gun that a shot joins its line, metres.</summary>
    public const float BoltBlendMetres = 20f;

    // A shot's way ahead in 3D (its heading and its slope).
    private static Vector3 Ahead(ShotState shot)
    {
        float a = (float)(shot.AngleDegrees * Math.PI / 180.0);
        return new Vector3(Mathf.Sin(a), (float)shot.SlopeValue, -Mathf.Cos(a)).Normalized();
    }

    // Where a shot's line starts in the world (its shooter's gun or eye for an aimed shot).
    private static Vector3 LineStart(Entry e, ShotState shot)
    {
        const float m = TileSpace.TileSize / 32f;
        return new Vector3((shot.OriginX - 16) * m, e.Node.GlobalPosition.Y + (float)(shot.HeightPixels * m), -(shot.OriginY - 16) * m);
    }

    // D285: a shot was coloured: the flashes of its firing take its colour, and a flash that comes after it finds it (FiringColour)
    private void ShotColoured(Vector3 origin, Color colour)
    {
        double now = _lastUpdateAt;
        _recentShots.RemoveAll(s => now - s.Time > SameFiringSeconds);
        _recentShots.Add((origin, colour, now));
        _recentFlashes.RemoveAll(f => now - f.Time > SameFiringSeconds || !IsInstanceValid(f.Flash));
        foreach ((ShotFlash flash, Vector3 at, _) in _recentFlashes)
        {
            if (at.DistanceTo(origin) < SameFiringMetres)
                flash.Recolour(FlashColour(colour));
        }
    }

    // The colour of the shot fired with a flash at the point: the shot's when it came first, else the flash's own (ShotColoured fixes it later).
    private Color FiringColour(Vector3 at, Color own)
    {
        double now = _lastUpdateAt;
        for (int i = _recentShots.Count - 1; i >= 0; i--)
        {
            if (now - _recentShots[i].Time <= SameFiringSeconds && _recentShots[i].Origin.DistanceTo(at) < SameFiringMetres)
                return FlashColour(_recentShots[i].Colour);
        }
        return FlashColour(own);
    }

    private static Color FlashColour(Color shot)
    {
        (float r, float g, float b) = ShotLook.FlashColour(shot.R, shot.G, shot.B);
        return new Color(r, g, b);
    }

    private void Remember(ShotFlash flash, Vector3 at)
    {
        if (flash != null)
            _recentFlashes.Add((flash, at, _lastUpdateAt));
    }

    // Where a bolt from the line's start comes out of a gun: the own first-person muzzle, else the gun hand of the mob whose eye or gun it starts at.
    private bool GunPoint(double angleDegrees, Vector3 start, out Vector3 gun, out long shooterId)
    {
        shooterId = _ownId;
        float a = (float)(angleDegrees * Math.PI / 180.0);
        var forward = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
        Vector3 behind = start - forward * (float)GunStart.Ahead; // the shooter's eye, when it starts at the gun
        Entry shooter = null;
        float best = ShooterReach;
        foreach (Entry m in _entries.Values)
        {
            if (!m.HasPose || !m.Entity.IsMob() || m.Entity.Id == _ownId && _hideOwn)
                continue;
            Vector3 p = m.Node.GlobalPosition;
            float d = Math.Min(new Vector2(p.X - start.X, p.Z - start.Z).Length(), new Vector2(p.X - behind.X, p.Z - behind.Z).Length());
            if (d < best)
                (best, shooter) = (d, m);
        }
        // The line of the own shot starts at the eye of the click (DV94) or at the gun beside it (DV2047), which a runner has left by the time the shot is seen: the muzzle
        // is taken as it stands beside the eye now and put beside the start of the line, so the shot leaves along its line, not at an angle from where the gun has got to.
        // It is the own shot when an aim was sent from there, or when the eye is nearer the start than any other mob.
        if (_hideOwn && GetViewport()?.GetCamera3D() is Camera3D eye)
        {
            Vector3 from = eye.GlobalPosition;
            float d = new Vector2(from.X - start.X, from.Z - start.Z).Length();
            Vector3? fired = OwnGunAt?.Invoke(start);
            if (fired != null || d < OwnShotReach && (shooter == null || d < best))
            {
                // no first-person gun with a muzzle shown (none found in its picture, a mech's): below and right of the eye, not from its middle
                if (OwnMuzzle == null || !OwnMuzzle(out gun))
                    gun = from + eye.GlobalBasis * OwnMuzzleFallback;
                gun = start + (gun - from) - eye.GlobalBasis * (fired ?? Vector3.Zero);
                return true;
            }
        }
        gun = default;
        if (shooter == null)
            return false;
        shooterId = shooter.Entity.Id;
        gun = shooter.Entity.IsExosuit() ? ExosuitArm(shooter, forward) : GunHand(shooter, forward);
        return true;
    }

    // A shooter's gun hand, out along the shot on the side of the hand that holds the gun: at the hand's height standing; lying, low over
    // the floor at the drawn body's head (DV1721's card), where a prone shooter holds the gun.
    private Vector3 GunHand(Entry mob, Vector3 forward)
    {
        Vector3 side = forward.Cross(Vector3.Up) * (GunInLeftHand(mob) ? -HandSide : HandSide), feet = mob.Node.GlobalPosition;
        if (!PostureBits.IsLying(mob.Entity.State.Posture))
            return feet + new Vector3(0f, HandHeight, 0f) + forward * HandReach + side;
        Vector3 hand = mob.DrawnProne ? new Vector3((float)mob.LyingHead.X, (float)mob.LyingHead.Y + LyingHandLift, (float)mob.LyingHead.Z)
            : feet + new Vector3(0f, LyingHandHeight, 0f);
        return hand + forward * LyingHandReach + side;
    }

    private const float LyingHandHeight = 0.3f, LyingHandLift = 0.15f, LyingHandReach = 0.25f;

    // DV361: an exosuit's gun arm, higher and wider than a man's hand: the side of the arm that fired is its firing effect's line start
    // (ShotGeometry.MarkArm on the server), the right arm when no such effect is seen
    private const float ExosuitArmHeight = 1.1f, ExosuitArmReach = 0.55f, ExosuitArmSide = 0.6f;

    private Vector3 ExosuitArm(Entry mech, Vector3 forward)
    {
        const float m = TileSpace.TileSize / 32f;
        Vector3 feet = mech.Node.GlobalPosition, right = forward.Cross(Vector3.Up);
        float side = ExosuitArmSide;
        foreach (Entry fx in _entries.Values)
        {
            if (fx.Entity.VisHost != mech.Entity.Id || fx.Entity.Shot is not ShotState line)
                continue;
            var start = new Vector3((line.OriginX - 16) * m, feet.Y, -(line.OriginY - 16) * m);
            side = right.Dot(start - feet) < 0f ? -ExosuitArmSide : ExosuitArmSide;
            break;
        }
        return feet + new Vector3(0f, ExosuitArmHeight, 0f) + forward * ExosuitArmReach + right * side;
    }

    // tg's in-hand pictures of guns (icons/mob/inhands/weapons/guns_lefthand.dmi and _righthand) on the mob: a gun in its left hand only
    private bool GunInLeftHand(Entry mob)
    {
        if (!_tables.TryGetAppearance(mob.Entity.State.Appearance, out AppearanceEntry look))
            return false;
        bool left = false, right = false;
        foreach (TableRef overlay in look.Overlays)
        {
            if (!_tables.TryGetAppearance(overlay, out AppearanceEntry o) || _tables.ResolveResource(o.Icon) is not string icon || !icon.Contains("/guns", StringComparison.Ordinal))
                continue;
            left |= icon.Contains("lefthand", StringComparison.Ordinal);
            right |= icon.Contains("righthand", StringComparison.Ordinal);
        }
        return left && !right;
    }

    /// <summary>The own gun fires with a flash of this colour: the gun in hand kicks and flashes, and the flash lights the world for a moment, a little ahead of the shooter and below the eye.</summary>
    public void OwnFlash(Color colour)
    {
        if (GetViewport()?.GetCamera3D() is not Camera3D camera)
            return;
        colour = FlashColour(colour);
        Vector3 eye = camera.GlobalPosition;
        (double aheadX, double aheadZ) = LookDown.Ahead(camera.GlobalBasis.X.X, camera.GlobalBasis.X.Z); // (the yaw's: T5a)
        var ahead = new Vector3((float)aheadX, 0f, (float)aheadZ);
        ShotFlash flame = OwnFired?.Invoke(colour);
        if (!_hideOwn && _entries.TryGetValue(_ownId, out Entry body) && body.HasPose) // in third person at the hand of the body
        {
            eye = body.Node.GlobalPosition + Vector3.Up * WorldScale.DefaultEyeHeight;
            flame ??= ShotFlash.Flame(this, () => FlashAt(body, -camera.GlobalBasis.Z, ahead), colour, FlashMetres, FlashPixel);
        }
        Remember(flame, eye);
        Vector3 lit = eye + ahead * OwnFlashAhead + Vector3.Down * OwnFlashBelow;
        Remember(ShotFlash.Spawn(this, lit, colour, 0f, OwnFlashRange, OwnFlashEnergy, OwnFlashSeconds), eye);
    }

    // Where a shooter's flash burns now and which way: at the gun in their hand or on their exosuit's arm; null when they are gone.
    private Transform3D? FlashAt(Entry shooter, Vector3 way, Vector3 forward)
        => !IsInstanceValid(shooter.Node) || !shooter.HasPose ? null : Along(shooter.Entity.IsExosuit() ? ExosuitArm(shooter, forward) : GunHand(shooter, forward), way);

    private static Transform3D Along(Vector3 at, Vector3 way) => new(Basis.LookingAt(way, Math.Abs(way.Normalized().Y) > 0.99f ? Vector3.Forward : Vector3.Up), at);

    // D176: the flash of a muzzle, a firing effect or an impact where it appears, if the viewer can see that tile.
    private void Flash(Entry e, ShotKind kind, AppearanceEntry root, Vector3 middle, Vector3 way, float length)
    {
        EntityState state = e.Entity.State;
        long host = e.Entity.VisHost;
        if (kind == ShotKind.Firing && host != 0 && host == _ownId)
        {
            if (OwnFlashShown?.Invoke() != true)
                OwnFlash(FiringColour(GetViewport()?.GetCamera3D()?.GlobalPosition ?? e.Node.GlobalPosition, e.ShotColour));
            return;
        }
        if (InSight != null && !InSight(state.X, state.Y, state.Z))
            return;
        Color colour = e.ShotColour;
        Vector3 at;
        ShotFlash flash;
        switch (kind)
        {
            case ShotKind.Firing:
                // another shooter's gun: at the hand's height, a little out along the shot (the effect's dir: tg's firing_dir)
                Vector3 forward = e.Entity.Shot is ShotState aim
                    ? new Vector3(Mathf.Sin((float)(aim.AngleDegrees * Math.PI / 180)), 0f, -Mathf.Cos((float)(aim.AngleDegrees * Math.PI / 180)))
                    : Vector3.Forward.Rotated(Vector3.Up, TileSpace.DirYaw(state.Dir == 0 ? ByondDir.South : state.Dir));
                Vector3 barrel = forward + Vector3.Up * (float)(e.Entity.Shot?.SlopeValue ?? 0.0);
                Entry holder = host != 0 && _entries.TryGetValue(host, out Entry hostEntry) ? hostEntry : null;
                Transform3D hand = holder != null && FlashAt(holder, barrel, forward) is Transform3D held ? held
                    : Along(e.Node.GlobalPosition + new Vector3(0f, HandHeight, 0f) + forward * HandReach + forward.Cross(Vector3.Up) * HandSide, barrel);
                at = hand.Origin;
                flash = ShotFlash.Flame(this, holder == null ? () => hand : () => FlashAt(holder, barrel, forward) ?? hand, FiringColour(at, colour), FlashMetres, FlashPixel,
                    FlashLightTiles * TileSpace.TileSize, FlashEnergy);
                Remember(flash, at);
                return;
            case ShotKind.Muzzle:
                if (e.Entity.Shot is ShotState line)
                    (middle, _, _) = ShotPlacement(e, line, middle, way, length, false);
                at = e.Node.GlobalPosition + middle;
                LightState light = state.Light;
                float reach = (light.IsNone ? FlashLightTiles : Mathf.Max(light.Range, 1f)) * TileSpace.TileSize, energy = light.IsNone ? FlashEnergy : light.Power;
                Transform3D mouth = Along(at, way);
                // the gun that fired it burns already: only the light is new
                flash = _recentFlashes.Exists(f => _lastUpdateAt - f.Time <= SameFiringSeconds && f.At.DistanceTo(at) < SameFiringMetres)
                    ? ShotFlash.Spawn(this, at, FiringColour(at, colour), 0f, reach, energy, ShotLook.FlashSeconds)
                    : ShotFlash.Flame(this, () => mouth, FiringColour(at, colour), FlashMetres, FlashPixel, reach, energy);
                Remember(flash, at);
                return;
            default:
                // an impact: where the shot's line ended (protocol version 34: its point and its height there), else at its picture's middle
                const float m = TileSpace.TileSize / 32f;
                at = e.Entity.Shot is ShotState end
                    ? new Vector3((float)(end.OriginX / 32.0 - 0.5) * TileSpace.TileSize, TileSpace.WorldY(state.Z) + (float)end.HeightPixels * m,
                        -(float)(end.OriginY / 32.0 - 0.5) * TileSpace.TileSize)
                    : e.Node.GlobalPosition + middle;
                // the owner (2026-10-29): the hit surface's debris (a wall, else a structure on the tile; none off a body) and sparks in the shot's colour
                if (ImpactSurface(state.X, state.Y, state.Z) is { } surface)
                {
                    HitBurst.Spawn(this, at, HitMaterials.Look(surface));
                    // the owner (2026-11-11): the hit stays seen, a bullet's hole (tg's plain impact_effect) or an energy shot's scorch (none on a body)
                    ShotMark.Spawn(this, at, ShotLook.MarkRadius(e.Entity.TypePath == "/obj/effect/temp_visual/impact_effect"));
                }
                HitBurst.Sparks(this, at, colour, 12);
                ShotTrace.Land(at);
                // the star a little toward the eye, out of the face it hit
                Vector3 toEye = (GetViewport()?.GetCamera3D()?.GlobalPosition ?? at) - at;
                Vector3 starAt = at + (toEye.LengthSquared() > 0.01f ? toEye.Normalized() * 0.1f : Vector3.Zero);
                ShotFlash.Spawn(this, starAt, colour, ImpactStarMetres, ImpactLightTiles * TileSpace.TileSize, ImpactEnergy, ShotLook.ImpactLightSeconds);
                return;
        }
    }

    // What a shot's impact on a tile hit (tg puts the impact on the wall's turf, or on the hit thing's): the closed turf, else the first
    // structure or machine there, else nothing when a body is there (its blood is tg's own splatter), else the floor.
    private HitMaterial? ImpactSurface(int x, int y, int z)
    {
        string turf = _replica?.TurfTypeAt(x, y, z);
        if (turf != null && turf.StartsWith("/turf/closed", StringComparison.Ordinal))
            return HitMaterials.OfTurf(turf);
        bool body = false;
        foreach (Entry other in _entries.Values)
        {
            var s = other.Entity.State;
            if (s.X != x || s.Y != y || s.Z != z || other.Entity.TypePath is not string path)
                continue;
            if (path.StartsWith("/obj/structure", StringComparison.Ordinal) || path.StartsWith("/obj/machinery", StringComparison.Ordinal))
                return HitMaterials.OfThing(path);
            body |= other.Entity.IsMob();
        }
        return body ? null : HitMaterials.OfTurf(turf);
    }

    // Protocol version 34 (D177, DV78 revised): a shot's segment at its 3D line's height. A moving projectile's node glides along its tiles
    // (DV67), so its middle is moved onto the true line (the nearest point of the line); a tracer, a muzzle or an impact keeps its own place.
    // The segment's two ends take the line's heights there, so a rising or falling shot is drawn tilted.
    private (Vector3 Middle, Vector3 Way, float Length) ShotPlacement(Entry e, ShotState shot, Vector3 middle, Vector3 way, float length, bool projectile)
    {
        const float m = TileSpace.TileSize / 32f;
        Vector3 node = e.Node.GlobalPosition;
        double px = (node.X + middle.X) / TileSpace.TileSize * 32.0 + 16.0, py = -(node.Z + middle.Z) / TileSpace.TileSize * 32.0 + 16.0;
        double angle = shot.AngleDegrees * Math.PI / 180.0, ux = Math.Sin(angle), uy = Math.Cos(angle);
        if (projectile)
        {
            // (kept ahead of the line's start and under the ceiling: the node's tile is not on the line, ShotLook.ClampAlong)
            double along = ShotLook.ClampAlong((px - shot.OriginX) * ux + (py - shot.OriginY) * uy, shot.HeightPixels, shot.SlopeValue);
            (double lx, double ly) = (shot.OriginX + ux * along, shot.OriginY + uy * along);
            middle += new Vector3((float)((lx - px) * m), 0f, (float)(-(ly - py) * m));
            (px, py) = (lx, ly);
        }
        double half = length * 16.0; // half the segment's length along its way, tile pixels
        double ax = px + way.X * half, ay = py - way.Z * half, bx = px - way.X * half, by = py + way.Z * half;
        // the heights by the signed distance along the heading: an end behind the line's start is lower on a rising shot, not higher
        double ha = shot.HeightPixels + shot.SlopeValue * ((ax - shot.OriginX) * ux + (ay - shot.OriginY) * uy);
        double hb = shot.HeightPixels + shot.SlopeValue * ((bx - shot.OriginX) * ux + (by - shot.OriginY) * uy);
        var span = new Vector3((float)((ax - bx) * m), (float)((ha - hb) * m), (float)(-(ay - by) * m));
        middle.Y = (float)((ha + hb) / 2 * m);
        float spanLength = span.Length();
        return spanLength < 1e-4f ? (middle, way, length) : (middle, span / spanLength, spanLength / TileSpace.TileSize);
    }

    // M4b slice 3 (D18, D334): a hotspot's burning air follows its icon state (tg's fire stage), its light colour (update_color's glow) and its alpha.
    private bool UpdateFire(Entry e)
    {
        e.Fire ??= FireVolume.Create(e.Node);
        string state = null;
        if (_tables.TryGetAppearance(e.Entity.State.Appearance, out AppearanceEntry root))
            state = _tables.ResolveString(root.IconState);
        LightState light = e.Entity.State.Light;
        Color tint = light.IsNone ? FireVolume.DefaultTint : new Color(light.Rgba) { A = 1f };
        e.Fire.Set(FireVolume.StageOf(state), tint, root != null ? root.Alpha / 255f : 1f);
        // a very hot fire's overlays (update_color): sparkles, lightning, fusion
        float sparkle = 0f, fusion = 0f;
        bool lightning = false;
        if (root != null)
        {
            foreach (TableRef overlay in root.Overlays)
            {
                if (!_tables.TryGetAppearance(overlay, out AppearanceEntry o))
                    continue;
                switch (_tables.ResolveString(o.IconState))
                {
                    case "shieldsparkles": sparkle = o.Alpha / 255f; break;
                    case "overcharged": lightning = true; break;
                    case "fusion_gas": fusion = o.Alpha / 255f; break;
                }
            }
        }
        e.Fire.SetExtras(sparkle, lightning, fusion);
        return true;
    }

    // D303: tg's smoke follows its colour and its alpha, which tg's fade_out animates.
    private bool UpdateSmoke(Entry e)
    {
        e.Smoke ??= SmokeVolume.Create(e.Node);
        Color tint = Colors.White;
        float alpha = 1f;
        if (_tables.TryGetAppearance(e.Entity.State.Appearance, out AppearanceEntry root))
        {
            tint = new Color(root.Rgba) { A = 1f };
            alpha = root.Alpha / 255f;
            if (e.Entity.Animation != null
                && AnimationPlayback.TryEvaluate(e.Entity.Animation, _renderTick, Anomaly.Core.Motion.MotionMath.TicksPerSecond, AnimatedBase.Of(root), out AnimatedLook moved, 255))
                alpha = (float)Math.Clamp(moved.Alpha, 0, 1);
        }
        e.Smoke.Set(tint, alpha, SmokeVolume.IsThin(e.Entity.TypePath));
        return true;
    }

    // DV247 (gaps F1): tg's foam and foamed metal as a volume on their tile (Render/FoamVolume.cs), each face the entity's picture now: its own
    // icon state, or the flick that plays (the foam's dissolve), with its colour and alpha.
    private bool UpdateFoam(Entry e, double now)
    {
        if (Textures == null)
            return false;
        TableRef own = e.Entity.State.Appearance;
        if (own.IsNone)
            return false;
        if (_tables.TryGetAppearance(own, out AppearanceEntry ownEntry) && (ownEntry.Icon, ownEntry.IconState) != e.OwnSeen)
        {
            e.OwnSeen = (ownEntry.Icon, ownEntry.IconState);
            e.OwnSince = now;
        }
        TableRef appearance = own;
        double seconds = now - e.OwnSince;
        if (FlickNow(e, out TableRef flicked, out double age))
        {
            appearance = flicked;
            seconds = age;
        }
        if (!Textures.TryGet(_tables, appearance, ByondDir.South, seconds, out ComposedRaster _, out GodotPicture picture))
        {
            if (e.Foam != null)
                e.Foam.Visible = false;
            return Textures.Compositor.IsBlank(_tables, appearance, ByondDir.South, rootOpaque: false);
        }
        e.Foam ??= FoamVolume.Create(e.Node, FoamVolume.IsBlock(e.Entity.TypePath));
        e.Foam.Visible = true;
        e.Foam.Set(picture.Texture, picture.Translucent);
        return true;
    }

    // The owner's play test (2026-10-09): tg showed its attack visual on the entity (EntityFlags.Hit rises for the tick of the
    // attack): a burst of pixel particles, blood red on a mob, grey chips on a thing. It starts where the player's own click
    // met the picture when that click was just now (the owner, 2026-10-10), else from the middle of the picture.
    private void ApplyHit(Entry e, double now)
    {
        bool hit = e.Entity.WasHit;
        if (hit && !e.HitSeen && e.Entity.IsMob() && PostureBits.IsLying(e.Entity.State.Posture))
            JoltLyingHit(e, now);
        if (hit && !e.HitSeen)
        {
            e.HitStart = now;
            Vector3 at;
            if (now - e.AimAt <= AimedHitSeconds)
                at = e.Billboard.GlobalPosition + e.AimOffset;
            else
            {
                SpriteRect rect = e.Billboard.Rect;
                at = e.Billboard.GlobalPosition + new Vector3(0, (float)(rect.Bottom + rect.Top) / 2f, 0);
            }
            e.AimAt = double.NegativeInfinity;
            HitBurst.Spawn(this, at, HitMaterials.Look(HitMaterials.OfThing(e.Entity.TypePath)));
        }
        e.HitSeen = hit;
    }

    // DV1721: a lying body hit lifts the side the blow came from: the way back to the nearest mob lunging this tick (its LungeDir points
    // at the body); a blow from no lunging mob (a shot, a thrown thing) lifts a flank half as much
    private void JoltLyingHit(Entry e, double now)
    {
        Entry from = null;
        double nearest = 2.5 * 2.5; // tiles
        foreach (Entry other in _entries.Values)
        {
            if (other == e || other.Entity.LungeDir == 0 || !other.HasPose || other.Pose.Z != e.Pose.Z)
                continue;
            double dx = other.Pose.X - e.Pose.X, dy = other.Pose.Y - e.Pose.Y, d = dx * dx + dy * dy;
            if (d < nearest)
                (nearest, from) = (d, other);
        }
        e.Jolt ??= new LyingJolt();
        if (from != null)
        {
            byte dir = from.Entity.LungeDir;
            double east = ((dir & 4) != 0 ? 1 : 0) - ((dir & 8) != 0 ? 1 : 0), north = ((dir & 1) != 0 ? 1 : 0) - ((dir & 2) != 0 ? 1 : 0);
            if (east == 0 && north == 0)
                (east, north) = (from.Pose.X - e.Pose.X, from.Pose.Y - e.Pose.Y);
            else
                (east, north) = (-east, -north); // the lunge points at the body; its side toward the attacker is the way back
            e.Jolt.Kick(east, north, now);
            return;
        }
        (double headEast, double headNorth) = PlayerSpritePose.HeadWay(-(float)(e.Facing.Heading is double h && !double.IsNaN(h) ? h * Math.PI / 180 : 0));
        double flank = GD.Randi() % 2 == 0 ? 1 : -1;
        e.Jolt.Kick(headNorth * flank, -headEast * flank, now, 0.5);
    }

    // The owner's play test (2026-10-09): tg's attack lunge (EntityFlags.Lunge rises for the tick of an attack): the picture moves 8 tg pixels
    // toward the target and back over 0.3 s, turning 15 degrees (LungeVisual).
    private void ApplyLunge(Entry e, GodotPicture picture, bool lying, float scale, double now)
    {
        byte dir = e.Entity.LungeDir;
        if (dir != 0 && !e.LungeSeen)
        {
            e.LungeStart = now;
            e.LungeDir = dir;
            e.LungeTurn = LungeVisual.TurnSign(dir, GD.Randi() % 2 == 0);
        }
        e.LungeSeen = dir != 0;
        MeshInstance3D quad = e.Billboard.Quad;
        double age = e.LungeStart < 0 ? LungeVisual.Seconds : now - e.LungeStart;
        if (e.Lunging && (age >= LungeVisual.Seconds || lying && e.Billboard.SpriteDepth > 0f))
        {
            if (!e.Spinning && quad != null)
                e.Billboard.SetQuadMaterial(e.Billboard.PictureMaterial);
            e.Lunging = false;
        }
        if (age >= LungeVisual.Seconds)
        {
            e.LungeStart = -1;
            return;
        }
        (double east, double north) = LungeVisual.Offset(e.LungeDir, age);
        float metresPerPixel = TileSpace.TileSize / 32f * scale;
        e.Billboard.At += new Vector3((float)east * metresPerPixel, 0f, -(float)north * metresPerPixel);
        if (lying || e.Spinning || quad == null)
            return;
        _spinShader ??= GD.Load<Shader>("res://shaders/picture_billboard_spin.gdshader");
        e.SpinMaterial ??= new ShaderMaterial { Shader = _spinShader };
        ShaderMaterial source = picture.Standing;
        e.SpinMaterial.SetShaderParameter("picture", e.Billboard.DrawnTexture);
        e.SpinMaterial.SetShaderParameter("scissor", source.GetShaderParameter("scissor"));
        picture.ApplyEmission(e.SpinMaterial);
        // BYOND turns clockwise; the shader's roll is counter-clockwise in the quad's plane
        float spin = (float)(-LungeVisual.Turn(e.LungeTurn, age) * Math.PI / 180.0);
        e.SpinMaterial.SetShaderParameter("spin", spin);
        SpriteRect rect = e.Billboard.Rect;
        var pivot = new Vector2((float)(rect.Left + rect.Right) / 2f, (float)(rect.Bottom + rect.Top) / 2f);
        e.SpinMaterial.SetShaderParameter("pivot", pivot);
        double c = Math.Cos(spin), s = Math.Sin(spin);
        e.Billboard.PickTransform = Affine.Translate(-pivot.X, -pivot.Y).Then(new Affine(c, -s, 0, s, c, 0)).Then(Affine.Translate(pivot.X, pivot.Y));
        e.Billboard.SetQuadMaterial(e.SpinMaterial);
        e.Billboard.PickUsesSpin = true; // the spin shader applies its own roll without walk sway
        e.Lunging = true;
    }

    // M4a P7 (D127): a thing flagged Thrown rises and falls over a short arc and tumbles; the tiles it crosses and where it lands are the server's.
    private void ApplyThrow(Entry e, GodotPicture picture, bool lying, double now)
    {
        bool thrown = e.Entity.IsThrown && !e.Entity.IsMob();
        double age = _throws.Age(e.Entity.Id, thrown, now);
        MeshInstance3D quad = e.Billboard.Quad;
        if (!thrown)
        {
            if (e.Spinning && quad != null)
                e.Billboard.SetQuadMaterial(e.Billboard.PictureMaterial);
            e.Spinning = false;
            return;
        }
        if (e.Entity.State.Flight.IsNone) // DV416: a free motion's arc is the server's own (in the pose); D127's drawn arc only without one
            e.Billboard.At += new Vector3(0, (float)ThrowVisual.Height(age), 0);
        if (lying || quad == null || !ThrowVisual.Spins(e.Entity.TypePath))
            return;
        _spinShader ??= GD.Load<Shader>("res://shaders/picture_billboard_spin.gdshader");
        e.SpinMaterial ??= new ShaderMaterial { Shader = _spinShader };
        ShaderMaterial source = picture.Standing;
        e.SpinMaterial.SetShaderParameter("picture", e.Billboard.DrawnTexture);
        e.SpinMaterial.SetShaderParameter("scissor", source.GetShaderParameter("scissor"));
        picture.ApplyEmission(e.SpinMaterial);
        e.SpinMaterial.SetShaderParameter("spin", (float)ThrowVisual.Spin(age));
        SpriteRect rect = e.Billboard.Rect;
        e.SpinMaterial.SetShaderParameter("pivot", new Vector2((float)(rect.Left + rect.Right) / 2f, (float)(rect.Bottom + rect.Top) / 2f));
        e.Billboard.SetQuadMaterial(e.SpinMaterial);
        e.Spinning = true;
    }

    /// <summary>
    /// DV30 (the owner's play test, 2026-10-09): the body zone of entity <paramref name="id"/>'s picture, as it is drawn now, under tg's
    /// (<paramref name="iconX"/>, <paramref name="iconY"/>) of a click (<see cref="BodyZoneAim"/>); None for a thing that is not a mob or has no body part there
    /// (package T, slice T1: a mob built from body parts is picked on its body alone, <see cref="CollectPickShapes"/>, so a click on it has one).
    /// </summary>
    public AimZone AimZoneAt(long id, byte iconX, byte iconY, (int X, int Y)? picture = null)
    {
        if (Textures == null || _tables == null)
            return AimZone.None;
        foreach (Entry e in _list)
        {
            if (e.Entity.Id != id)
                continue;
            if (!e.Entity.IsMob() || e.Billboard == null || !e.Billboard.Shown)
                return AimZone.None;
            // the pick's unclamped pixel when it has one: a giant's or a lying body's parts reach past the icon square the click's pixel is clamped to;
            // package T, slice T4a: a lookup in the frame's cached zone map (ZoneMapOf)
            (int X, int Y)? at = picture;
            if (at == null && iconX != 0 && iconY != 0)
                at = (iconX, iconY);
            return at is (int x, int y) ? BodyZoneAim.ZoneAtPixel(_tables, Textures.Compositor, e.Entity.State.Appearance, ZoneMapOf(e), x, y) : AimZone.None;
        }
        return AimZone.None;
    }

    /// <summary>
    /// M4a P7 (interaction.md 4.1): the pick shapes of everything this layer draws as a node (mobs, items that moved, thrown things): a picture as a
    /// standing or flat quad on its opaque pixels, a placeholder as a box. <paramref name="exclude"/> is the own mob.
    /// </summary>
    /// <summary>Whether <see cref="ClickThrough"/>'s types are left out of the pick shapes (the game: yes; the map editor, which places and selects them: no).</summary>
    public bool EffectsClickThrough { get; set; } = true;

    public void CollectPickShapes(List<PickShape> into, long exclude)
    {
        foreach (Entry e in _list)
        {
            if (e.Entity.Id == exclude || !e.NodeVisible || !e.HasPose)
                continue;
            // tg's particle effects are mouse-transparent (effect_system.dm:13, effects_water.dm:7: MOUSE_OPACITY_TRANSPARENT): a click goes
            // through a water puff or a trail to what is behind it.
            if (NearEyeFade.Applies(e.Entity.TypePath))
                continue;
            // DV1442: a picture not drawn at the camera is not hit either (the crosshair would hit the body a ghost stands in)
            if (e.NearFade <= 0f)
                continue;
            // tg's short-lived visuals (the attack's flick visual, temp visuals, a shot's effects) are mouse-transparent too (ClickThrough); not for the map editor
            if (EffectsClickThrough && ClickThrough.IsType(e.Entity.TypePath))
                continue;
            int z = e.Pose.Z;
            double floor = TileSpace.WorldY(z);
            int tx = (int)Math.Round(e.Pose.X), ty = (int)Math.Round(e.Pose.Y);
            PickSurface surface = PickSurface.Billboard;
            // DV247: a foamed metal wall drawn as a block is clicked anywhere on its tile's block (tg's 32-pixel opaque tile)
            if (e.Foam != null && e.Foam.Visible && FoamVolume.IsBlock(e.Entity.TypePath))
            {
                Vector3 centre = e.NodePosition;
                double halfTile = TileSpace.TileSize / 2.0;
                into.Add(PickShape.BoxOf(e.Entity.Id, surface, tx, ty, z, centre.X - halfTile, -centre.Z - halfTile, centre.Y - floor, centre.X + halfTile, -centre.Z + halfTile, centre.Y - floor + TileSpace.LevelHeight, WorldScale.WallHeight));
                continue;
            }
            if (e.Billboard != null && e.Billboard.Shown && e.Billboard.Raster != null)
            {
                if (e.Billboard.LiesFlat && !e.Entity.IsMob() && !DrawnFlatLayer(e, out _))
                    continue;
                Vector3 at = e.Billboard.GlobalPosition;
                ComposedRaster raster = e.Billboard.Raster;
                PickShape picture = e.Billboard.LiesFlat
                    ? PickShape.FlatPicture(e.Entity.Id, surface, tx, ty, z, at.X, -at.Z, at.Y - floor, e.Billboard.Rect, raster.Image, raster.OriginX, raster.OriginY, e.Billboard.FlatYaw, e.Billboard.SpriteDepth)
                    : PickShape.StandingPicture(e.Entity.Id, surface, tx, ty, z, at.X, -at.Z, at.Y - floor, e.Billboard.Rect, raster.Image, raster.OriginX, raster.OriginY);
                e.Billboard.SetPickGeometry(picture);
                // A table must not yield to a vine or a live floor decal underneath it.
                picture.OnFloor = e.Billboard.LiesFlat && !e.Billboard.LiesAlong && (e.Ground.OnFloor || e.Billboard.SpriteDepth == 0f && e.NodePosition.Y == floor);
                picture.OnTop = e.OnSlot; // a thing put on a rack's shelf is clicked over the rack (PickShape.OnTop)
                picture.FacesEye = e.Billboard.FacesEye;
                picture.FacesBack = e.Billboard.FacesBack;
                picture.HitMask = e.Entity.IsMob() ? BodyMaskOf(e) : null; // package T, slice T1: a carbon is hit on its body, not its clothes or carried things
                into.Add(picture);
                continue;
            }
            if (e.Placeholder != null && !e.Placeholder.Visible)
                continue; // drawn as nothing (a blank picture)
            // A placeholder: the box around the feet.
            Vector3 feet = e.NodePosition;
            bool mob = e.Entity.IsMob();
            double half = mob ? TileSpace.CapsuleRadius : 0.3, height = mob ? TileSpace.CapsuleHeight : 0.5;
            into.Add(PickShape.BoxOf(e.Entity.Id, surface, tx, ty, z, feet.X - half, -feet.Z - half, feet.Y - floor, feet.X + half, -feet.Z + half, feet.Y - floor + height, WorldScale.WallHeight));
        }
        // DV114: an override image (a delusion) is drawn in place of its entity, which is hidden; BYOND sends a click on the image's pixels to the
        // atom it hangs on, so the image's picture is that entity's pick shape
        foreach (Entry o in _visuals.Values)
        {
            long host = o.Entity.VisHost;
            if (!o.Entity.IsOverride || host == 0 || host == exclude || !o.NodeVisible || o.Billboard == null || !o.Billboard.Shown || o.Billboard.Raster == null
                || !_entries.TryGetValue(host, out Entry hidden) || !hidden.HasPose)
                continue;
            int z = hidden.Pose.Z;
            Vector3 at = o.Billboard.GlobalPosition;
            into.Add(PickShape.StandingPicture(host, PickSurface.Billboard, (int)Math.Round(hidden.Pose.X), (int)Math.Round(hidden.Pose.Y), z, at.X, -at.Z, at.Y - TileSpace.WorldY(z),
                o.Billboard.Rect, o.Billboard.Raster.Image, o.Billboard.Raster.OriginX, o.Billboard.Raster.OriginY));
        }
    }

    /// <summary>
    /// The bodies that lie, where they are drawn and as large as the server has them (the dev menu's bodies, <c>PhysicsView</c>): the point under the middle, the way the head points, and
    /// the size (<see cref="Anomaly.Shapes.BodyPicture.LyingSize"/>).
    /// </summary>
    public void CollectLying(List<(long Id, Vector3 Under, Vector3 Along, (float Length, float Width, float Height) Size)> into)
    {
        foreach (Entry e in _list)
            if (e.NodeVisible && e.DrawnProne && e.Entity.State.Tall != 0)
                into.Add((e.Entity.Id, e.LiesAt.Under, e.LiesAt.Along, Anomaly.Shapes.BodyPicture.LyingSize((int)(e.Entity.State.Tall * e.Room),
                    e.Entity.TypePath.StartsWith("/mob/living/carbon/", StringComparison.Ordinal) ? null : (2 * e.BodyHalfSize.Length, 2 * e.BodyHalfSize.Width))));
    }

    /// <summary>Where everything that this layer shows is drawn now, a shot at its body (the dev menu's paths, <c>PhysicsView</c>).</summary>
    public void CollectPlaces(List<(long Id, Vector3 At)> into)
    {
        foreach (Entry e in _list)
            if (e.NodeVisible && e.HasPose)
                into.Add((e.Entity.Id, e.ShotDrawnAt ?? e.NodePosition));
    }

    // Package T, slice T1: the body-only hit mask of a mob's drawn picture (BodyZoneAim.BodyMask; null: no body parts, the whole picture is hit), made
    // again only when the picture, the appearance or the frame changed.
    private Raster BodyMaskOf(Entry e)
    {
        if (Textures == null || _tables == null)
            return null; // as before slice T4a: no cached mask without the tables it was made from
        ZoneMapOf(e);
        return e.Mask;
    }

    /// <summary>
    /// ui-overhaul.md section 20 (anatomical focus): the drawn picture of entity <paramref name="id"/> and the body zone of each of its pixels, as it is
    /// drawn now (<see cref="BodyZoneAim.PictureZones"/>). Zones is null for a drawn thing with no body-part map (a simple mob, a silicon, a
    /// xenomorph); null overall for a thing not drawn as a picture.
    /// </summary>
    public FocusPicture FocusOf(long id)
    {
        if (Textures == null || _tables == null || !_entries.TryGetValue(id, out Entry e) || e.Billboard == null || !e.Billboard.Shown)
            return null;
        ComposedRaster raster = e.Billboard.Raster;
        if (raster == null)
            return null;
        if (ZoneMapOf(e) == null)
            return new FocusPicture(e.Billboard, raster, null, null);
        TableRef look = e.Entity.State.Appearance;
        // package 6b: a zone painted or saved on the authored maps makes the picture's zones again (Revision)
        long revision = PaintedZoneMaps.Revision;
        if (!ReferenceEquals(raster, e.FocusRaster) || look != e.FocusLook || e.DrawnDir != e.FocusDir || revision != e.FocusRevision)
        {
            e.FocusZones = BodyZoneAim.PictureZones(_tables, Textures.Compositor, look, raster, e.ZoneMap, out e.FocusMissing);
            (e.FocusRaster, e.FocusLook, e.FocusDir, e.FocusRevision) = (raster, look, e.DrawnDir, revision);
        }
        return new FocusPicture(e.Billboard, raster, e.FocusZones, e.FocusMissing);
    }

    // Package T, slice T4a: the zone map of a mob's drawn frame (BodyZoneAim.ZoneMap: the zone of each pixel, the eyes, mouth and groin included; null: no
    // body parts) and the hit mask made from it, made again only when the picture, the appearance or the frame changed.
    private BodyZoneMap ZoneMapOf(Entry e)
    {
        if (Textures == null || _tables == null)
            return null;
        ComposedRaster raster = e.Billboard?.Raster;
        TableRef look = e.Entity.State.Appearance;
        // package 6b: a zone painted or saved on the authored maps makes the frame's map and hit mask again (Revision)
        long revision = PaintedZoneMaps.Revision;
        if (!ReferenceEquals(raster, e.MaskRaster) || look != e.MaskLook || e.DrawnDir != e.MaskDir || revision != e.MaskRevision)
        {
            e.ZoneMap = BodyZoneAim.ZoneMap(_tables, Textures.Compositor, look, e.DrawnDir);
            e.Mask = BodyZoneAim.BodyMask(_tables, Textures.Compositor, look, raster, e.ZoneMap);
            (e.MaskRaster, e.MaskLook, e.MaskDir, e.MaskRevision) = (raster, look, e.DrawnDir, revision);
        }
        return e.ZoneMap;
    }

    /// <summary>D288: whether the mobs' pictures cast shadows (the preset's character shadows).</summary>
    public bool MobShadows
    {
        get => _mobShadows;
        set
        {
            _mobShadows = value;
            foreach (Entry e in _entries.Values)
                if (e.Billboard != null)
                    e.Billboard.CastsShadow = value && e.Entity.IsMob();
        }
    }

    private bool _mobShadows = true;

    private bool EnsureBillboard(Entry e)
    {
        if (e.Billboard != null)
            return true;
        bool pointArrowType = e.Entity.TypePath != null && e.Entity.TypePath.StartsWith(PointArrowType, StringComparison.Ordinal);
        e.Billboard = new Billboard
        {
            Name = "Picture", Shown = false, CastsShadow = MobShadows && e.Entity.IsMob(),
            Reflects = e.Entity.IsMob() || (PropKinds.IsItem(e.Entity.TypePath) && !pointArrowType),
        };
        e.Node.AddChild(e.Billboard);
        return true;
    }

    // Things that arrive while playing are built over the next frames, nearest first, within SpawnBudgetMs a frame: walking into a new part
    // of the map brings hundreds at once (M10's interest), and building them in one frame was a visible stall. Mobs and visuals come at once.
    public const double SpawnBudgetMs = 4;

    /// <summary>The frame time the queued things may take to be built: <see cref="SpawnBudgetMs"/> in play, more under the loading screen.</summary>
    public double SpawnBudget { get; set; } = SpawnBudgetMs;

    /// <summary>The things queued to be built (<see cref="AddPending"/>) within <paramref name="tiles"/> of a point on the map.</summary>
    public int PendingNear(double x, double y, double tiles)
    {
        int near = 0;
        foreach (ReplicaEntity e in _pending.Values)
        {
            double dx = e.State.X - x, dy = e.State.Y - y;
            if (dx * dx + dy * dy <= tiles * tiles)
                near++;
        }
        return near;
    }
    private readonly Dictionary<long, ReplicaEntity> _pending = new();
    private ReplicaEntity[] _pendingOrder = [];
    private double[] _pendingDistance = [];

    private void Enqueue(ReplicaEntity entity)
    {
        if (entity.IsVisual || entity.IsMob())
            Add(entity);
        else
            _pending[entity.Id] = entity;
    }

    private void AddPending(double viewerX, double viewerY, int viewerZ)
    {
        if (_pending.Count == 0)
            return;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        int count = _pending.Count;
        if (_pendingOrder.Length < count)
        {
            _pendingOrder = new ReplicaEntity[count * 2];
            _pendingDistance = new double[count * 2];
        }
        _pending.Values.CopyTo(_pendingOrder, 0);
        for (int i = 0; i < count; i++)
        {
            EntityState at = _pendingOrder[i].State;
            double dx = at.X - viewerX, dy = at.Y - viewerY, dz = at.Z - viewerZ; // (a level is as high as a tile is wide)
            _pendingDistance[i] = dx * dx + dy * dy + dz * dz;
        }
        // Each distance once and the runtime's key sort: a comparison delegate over a few thousand pending things took the editor's Debug
        // build past the budget alone, so one thing was built a frame and the queue only grew (performance.md section 5).
        Array.Sort(_pendingDistance, _pendingOrder, 0, count);
        for (int i = 0; i < count; i++)
        {
            ReplicaEntity entity = _pendingOrder[i];
            _pending.Remove(entity.Id);
            using (Dev.FrameProbe.Measure("spawn", entity.TypePath))
                Add(entity);
            if (System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds >= SpawnBudget)
                break;
        }
        Array.Clear(_pendingOrder, 0, count); // holds no despawned entity
    }

    private void Add(ReplicaEntity entity)
    {
        if (entity.IsVisual)
        {
            AddVisual(entity);
            return;
        }
        if (_entries.ContainsKey(entity.Id))
            Remove(entity, false);
        if (_host != null && _host.OnSpawned(entity))
            return;
        AddNode(entity);
    }

    private static Shader _placeholderShader;

    // The stand-in shapes take the light grid's term too (M3 I1c): a StandardMaterial3D with no term was black in a lit room (the cameras and canisters the real server sends with no picture).
    private static ShaderMaterial PlaceholderMaterial(Color color)
    {
        _placeholderShader ??= GD.Load<Shader>("res://shaders/placeholder_lit.gdshader");
        var material = new ShaderMaterial { Shader = _placeholderShader };
        material.SetShaderParameter("color", color);
        return material;
    }

    // The node of an entity: a mob, a mover, or a static prop that left the host's batch.
    private void AddNode(ReplicaEntity entity)
    {
        if (_entries.ContainsKey(entity.Id))
            return;
        var root = new Node3D { Name = "E" + entity.Id };
        Color color = Palette[(int)(((entity.Id % Palette.Length) + Palette.Length) % Palette.Length)];
        var material = PlaceholderMaterial(color);
        var placeholder = new Node3D { Name = "Placeholder" };
        if (entity.IsMob())
        {
            placeholder.AddChild(new MeshInstance3D { Mesh = _capsule, MaterialOverride = material, Position = new Vector3(0, TileSpace.CapsuleHeight / 2, 0) });
            // The front of a node is -Z: the nose points the way the mob faces.
            placeholder.AddChild(new MeshInstance3D { Mesh = _nose, MaterialOverride = PlaceholderMaterial(color.Lightened(0.5f)), Position = new Vector3(0, 1.45f, -0.38f) });
            MobCount++;
        }
        else
        {
            var grey = PlaceholderMaterial(new Color(0.62f, 0.55f, 0.42f));
            placeholder.AddChild(new MeshInstance3D { Mesh = _marker, MaterialOverride = grey, Position = new Vector3(0, 0.25f, 0) });
        }
        root.AddChild(placeholder);
        var entry = new Entry { Entity = entity, Node = root, Placeholder = placeholder, Ground = GroundSprite.For(entity.TypePath) };
        if (_namesBuilt)
            AttachLabel(entry);
        AddChild(root);
        _entries[entity.Id] = entry;
        entry.ListIndex = _list.Count;
        _list.Add(entry);
    }

    private readonly List<Entry> _landing = new(); // deleted things still flying to their last place (Remove)

    // The deleted things the render tick reached the last place of go now (one taken over by a new entity of its id is already gone).
    private void DropLanded()
    {
        for (int i = _landing.Count - 1; i >= 0; i--)
        {
            Entry e = _landing[i];
            bool still = _entries.TryGetValue(e.Entity.Id, out Entry same) && same == e;
            if (still && _renderTick < e.LandsAt)
                continue;
            _landing.RemoveAt(i);
            if (!still)
                continue;
            Remove(e.Entity, false);
        }
    }

    private void Remove(ReplicaEntity entity) => Remove(entity, true);

    private void Remove(ReplicaEntity entity, bool letLand)
    {
        _pending.Remove(entity.Id);
        if (_visuals.Remove(entity.Id, out Entry visual))
        {
            visual.Node.QueueFree(); // its duration ended: the server deleted it (tg's QDEL_IN_CLIENT_TIME)
            if (visual.AbsorbedBy != 0)
                (_host as MapRenderer ?? _map)?.ReleaseVisual(visual.AbsorbedBy, entity.Id);
            return;
        }
        // What flies is drawn at the render tick, behind its newest place: deleted now it vanished short of what it hit (a shot), or of the black hole
        // that ate it. It flies on to its last place and goes when the render tick reaches it (DropLanded).
        if (letLand && _entries.TryGetValue(entity.Id, out Entry flying) && !entity.IsOwn)
        {
            flying.LandsAt = flying.ShotLine.HasValue && entity.SampleCount > 0 ? entity.Sample(0).Tick : entity.State.Flight.IsMoving && _replica != null ? _replica.Tick : 0;
            if (_renderTick < flying.LandsAt)
            {
                _landing.Add(flying);
                return;
            }
        }
        _throws.Forget(entity.Id);
        using (Dev.FrameProbe.Scope("map/OnDespawned"))
            if (_host != null && !_entries.ContainsKey(entity.Id) && _host.OnDespawned(entity))
                return;
        if (!_entries.Remove(entity.Id, out Entry entry))
            return;
        // the last entry takes its place: a walk's despawns come hundreds at once, and List.Remove scanned the list for each
        Entry last = _list[^1];
        _list[entry.ListIndex] = last;
        last.ListIndex = entry.ListIndex;
        _list.RemoveAt(_list.Count - 1);
        if (entity.IsMob())
            MobCount--;
        if (PropKinds.IsBedsheet(entity.TypePath))
            MapHost?.TakeSheet(entity.Id);
        ReleaseTexts(entry);
        entry.Node.QueueFree();
    }

    private void BuildNameLabels()
    {
        _namesBuilt = true;
        foreach (Entry e in _list)
            AttachLabel(e);
    }

    private static void AttachLabel(Entry e)
    {
        e.Label = new Label3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            PixelSize = 0.005f,
            FontSize = 48,
            OutlineSize = 12,
            Position = new Vector3(0, e.Entity.IsMob() ? 2.15f : 0.85f, 0),
            Visible = false,
        };
        e.Node.AddChild(e.Label);
    }

    /// <summary>D443: the other mobs' names over their heads, the dev menu's admin view (tg draws no names over heads).</summary>
    public bool PlayerNames { get; set; }

    /// <summary>
    /// The third-person view's line of sight (FovMask; null in the other views): a thing whose tile (x, y, z) is out of the own mob's
    /// sight is not drawn, as Space Station 14 hides what is outside the field of view. The own mob is always drawn.
    /// </summary>
    public Func<float, float, int, bool> InSight { get; set; }

    /// <summary>
    /// D383: whether a point the own sight hides is on another level within a map view's eye (Render/MapViewSight.cs): a thing there is drawn
    /// for the map views' cameras alone. Null while no map view looks at another level.
    /// </summary>
    public Func<float, float, int, bool> InMapView { get; set; }

    /// <summary>DV374: the own mob sees the other mobs through the walls (its SEE_MOBS: <see cref="ObserverVision.SeesMobs"/>).</summary>
    public bool SeeMobs { get; set; }

    /// <summary>DV1723: the data HUD images shown this frame, each with its host's anchor, for Hud/DataHudView to draw on the screen.</summary>
    public List<DataHudPiece> DataHuds { get; } = new();

    /// <summary>Whether a cell (x, y, z) is a wall the eye cannot see through (the picker's walls); null: none is.</summary>
    public Func<int, int, int, bool> WallAt { get; set; }

    // tg's data HUD images: their own icon is a HUD file
    private bool IsDataHudImage(EntityState state)
        => _tables.TryGetAppearance(state.Appearance, out AppearanceEntry look) && !look.Icon.IsNone && DataHudPlacement.IsDataHudIcon(_tables.ResolveResource(look.Icon));

    // DV1723: where a host's data HUD stands (over its drawn picture's top) and whether it is shown: the host is drawn and in sight, and no wall
    // stands between the eye and it (a ceiling, a floor or anything else in front of it does not hide the HUD, which is drawn over everything;
    // a mob seen through the walls shows its HUD there too). The own body's only where it is drawn (third person).
    private bool DataHudAnchor(long host, Vector3 eye, out Vector3 anchor, out EntityState hostState)
    {
        anchor = default;
        hostState = default;
        float x, y;
        bool mob = false;
        if (host == _ownId && _hideOwn)
            return false;
        if (_entries.TryGetValue(host, out Entry h) && h.HasPose)
            (hostState, x, y, mob) = (h.Entity.State, h.Pose.X, h.Pose.Y, h.Entity.IsMob());
        else if (_replica != null && _replica.TryGet(host, out ReplicaEntity prop))
            (hostState, x, y) = (prop.State, prop.State.X, prop.State.Y);
        else
            return false;
        if (!TryGetChatPoint(host, out anchor, out bool shown) || !shown || InSight != null && !InSight(x, y, hostState.Z))
            return false;
        if (WallAt == null || mob && SeeMobs || TileSpace.LevelAt(eye.Y) != hostState.Z)
            return true;
        float eyeX = eye.X / TileSpace.TileSize + 0.5f, eyeY = -eye.Z / TileSpace.TileSize + 0.5f, dx = x - eyeX, dy = y - eyeY;
        // up to three quarters of a tile short of the host: its own cell (an airlock's) and one it is entered across are not in the way
        return !RayPicker.WallBetween(eyeX, eyeY, hostState.Z, dx, dy, MathF.Sqrt(dx * dx + dy * dy) - 0.75f, WallAt);
    }

    // A mob's name tag: its replicated name over the head, hidden behind walls (unlike the names overlay's labels, F4). It sits above
    // the top of the drawn picture (the owner's play test, 2026-10-10: at the eye height it covered the head), low over a
    // lying mob, at the old height over a placeholder.
    private static void UpdateNameTag(ReplicaWorld world, Entry e, bool show)
    {
        if (!show)
        {
            if (e.NameTag != null)
                e.NameTag.Visible = false;
            return;
        }
        if (e.NameTag == null)
        {
            e.NameTag = new Label3D
            {
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                PixelSize = 0.004f,
                FontSize = 40,
                OutlineSize = 10,
                VerticalAlignment = VerticalAlignment.Bottom,
                Modulate = new Color(1f, 1f, 0.92f),
                Position = new Vector3(0, TileSpace.EyeHeight + 0.45f, 0),
            };
            e.Node.AddChild(e.NameTag);
        }
        float up = TileSpace.EyeHeight + 0.45f;
        if (e.Billboard != null && e.Billboard.Shown && e.Billboard.Raster != null)
        {
            if (!ReferenceEquals(e.NameRaster, e.Billboard.Raster))
            {
                e.NameRaster = e.Billboard.Raster;
                AtlasBuilder.TrimBounds(e.NameRaster.Image, out _, out e.NameTransparentTop, out _, out _);
            }
            float spriteTop = e.Billboard.At.Y + (float)(e.Billboard.Rect.Top - e.NameTransparentTop * e.Billboard.Rect.PixelHeight);
            float ceiling = TileSpace.WorldY(e.Entity.State.Z) + WorldScale.WallHeight - e.NodePosition.Y;
            up = NameTagPlacement.Height(spriteTop, ceiling);
        }
        e.NameTag.Position = new Vector3(0, up, 0);
        string name = Loc.T(Loc.NameOf(world, e.Entity.Id, e.Entity.State.Name));
        e.NameTag.Visible = !string.IsNullOrEmpty(name);
        if (e.NameTag.Text != name)
            e.NameTag.Text = name ?? string.Empty;
    }

    private static string LabelText(ReplicaEntity entity, bool own)
    {
        string name = string.IsNullOrEmpty(entity.State.Name) ? "?" : entity.State.Name;
        return own ? $"{name} (you) #{entity.Id}" : $"{name} #{entity.Id}";
    }

    // ApplyAnimation writes PickOpacity after composing the raster. Use it for both clearance and picking.
    private bool DrawnFlatLayer(Entry e, out AppearanceEntry look)
        => _tables.TryGetAppearance(e.Entity.State.Appearance, out look) && !e.Billboard.ShadowOnly
            && GroundSettling.LayerVisible(look.Alpha, e.Billboard.PickOpacity);

    // DV1103: UpdateVisual has rebuilt each position from the pose and pixel offsets. Override images can hide
    // a host in UpdateVisuals, so collect its footprint only now. The picker reads the same billboard transform.
    private void SettlePictures()
    {
        _settling.Clear();
        foreach (Entry e in _flatPictures)
        {
            if (!e.NodeVisible || !DrawnFlatLayer(e, out AppearanceEntry look))
                continue;
            int x = (int)Math.Round(e.Pose.X), y = (int)Math.Round(e.Pose.Y), z = e.Pose.Z;
            float support = e.NodePosition.Y - TileSpace.WorldY(z);
            Billboard board = e.Billboard;
            if (board.SpriteDepth == 0f || e.Ground.OnFloor)
            {
                if (support == 0f)
                    _settling.NoteFloor((x, y, z), board.At.Y + board.SpriteDepth, board.Raster.Image);
                continue;
            }
            Vector3 at = e.NodePosition + board.At;
            _settling.Add(e.Entity.Id, (x, y, z), support, at.X - TileSpace.WorldX(x), TileSpace.WorldZ(y) - at.Z,
                board.Rect, board.Raster.Image, board.SpriteDepth, look.Layer);
        }
        _decalHeight ??= cell => MapHost?.GroundDecalHeight(cell) ?? 0f;
        foreach (var offset in _settling.Resolve(_decalHeight))
            _entries[offset.Id].Billboard.At += new Vector3(offset.East, offset.Lift, -offset.North);
    }

    // The map renderer: the host, or the scene's map beside this layer.
    private MapRenderer MapHost => _host as MapRenderer ?? (_map ??= GetParent()?.GetNodeOrNull<MapRenderer>("Map"));

    // The same drawn tile as CollectPickShapes and SettlePictures, even between tile centres.
    private static bool AtRest(RenderPose pose, out int x, out int y)
    {
        x = (int)MathF.Round(pose.X);
        y = (int)MathF.Round(pose.Y);
        return MathF.Abs(pose.X - x) < 0.02f && MathF.Abs(pose.Y - y) < 0.02f;
    }

    private sealed class Entry
    {
        public float StandsAt; // how far over the floor its feet are, metres
        public float MobScale; // the scale its mob picture was last drawn at (MobScaleOf), 0 before the first
        public float DrawnMobScale => MobScale > 0f ? MobScale : Entity.MobDrawScale();
        public float Room; // the share of its size that the room leaves its body (MobScaleOf), and when it was asked last
        public double RoomAt;
        public float BodySize = 1f; // how many times as high as by nature it is drawn
        public (Vector3 Under, Vector3 Along) LiesAt; // the point under its middle and the way its head points, while DrawnProne
        public float Hover; // DV1743: how high a flyer's picture is over the floor now, metres
        public double HoverAt;
        public int ListIndex; // where it is in _list
        public List<WorldTextQuad> Texts; // its maptext on its card (EntityLayer.Maptext.cs) and what they were made for
        public TableRef TextLook;
        public SpriteRect TextRect;
        /// <summary>Drawn on a resting slot (a closet's shelf): its own pixel offset is not used.</summary>
        public bool OnSlot;
        public GroundSprite Ground;
        public bool GroundInFlight;
        public bool OffTile; // an item or a mob drawn along a free motion or where one left it (DV416), an item at a place of its own (DV2023)
        public (string Model, float Yaw, Vector3 Offset) Support;
        public Raster CentredBody;
        public SpriteRect CentredRect;
        public (float X, float Y) BodyCentre;
        public (float Length, float Width) BodyHalfSize;
        public bool DrawnProne;
        public bool CanRest;
        public bool LiesOnTop; // lying on a bed's or a table's top (DV127): tg's lying pixel_y is not its ground offset
        public Entry Mount; // DV890: the mob it rides this frame (version 103), null for none
        public float RiderLift; // DV890: how far its picture is raised on its mount (metres), 0 for none
        public float SeatLift; // how far a standing mob's picture is raised by its own pixel_z (metres; a stool's sitter), 0 for none

        public ReplicaEntity Entity;
        public Node3D Node;

        // The node's visibility and place as last set here: every entity sets both every frame, and asking the engine or telling it
        // what it already has is a call into it each time.
        private Node3D _nodeSeen;
        private bool _nodeVisible;
        private Vector3 _nodePosition;

        private void SeeNode()
        {
            if (ReferenceEquals(_nodeSeen, Node))
                return;
            _nodeSeen = Node;
            _nodeVisible = Node.Visible;
            _nodePosition = Node.Position;
        }

        public bool NodeVisible
        {
            get { SeeNode(); return _nodeVisible; }
            set
            {
                SeeNode();
                if (_nodeVisible == value)
                    return;
                _nodeVisible = value;
                Node.Visible = value;
            }
        }

        public Vector3 NodePosition
        {
            get { SeeNode(); return _nodePosition; }
            set
            {
                SeeNode();
                if (_nodePosition == value)
                    return;
                _nodePosition = value;
                Node.Position = value;
            }
        }
        public bool ViewOnly; // D383: drawn now for the map views alone (InMapView)
        public Node3D Placeholder;
        public Billboard Billboard;
        public ParticleGroup Particles; // DV687: the picture's BYOND particles
        public Label3D Label;
        public Label3D NameTag;
        public ComposedRaster NameRaster;
        public int NameTransparentTop;
        public ComposedRaster TopRaster; // D346: the picture TryGetPictureTop last measured, and its transparent rows on top
        public int TopTransparent;
        public ComposedRaster BodyTopRaster; // the picture TryGetBodyTop last measured, and its rows clear of the body on top
        public int BodyTransparent;
        public EntityPose Pose;
        public bool HasPose;
        public bool HasLast;
        public Vector3 LastPosition;
        public float StartX, StartY;
        public bool Spinning;
        public ShaderMaterial SpinMaterial;
        public byte DrawnDir;
        public BodyZoneMap ZoneMap; // ZoneMapOf's cache (with Mask) and what it was made for
        public Raster Mask;
        public ComposedRaster MaskRaster;
        public TableRef MaskLook;
        public byte MaskDir;
        public long MaskRevision; // PaintedZoneMaps.Revision the map was made at
        public AimZone[] FocusZones; // FocusOf's cache: the zone of each pixel of FocusRaster, made for FocusLook in FocusDir
        public bool[] FocusMissing; // the same cache: the pixels of a lost body part's area
        public ComposedRaster FocusRaster;
        public TableRef FocusLook;
        public byte FocusDir;
        public long FocusRevision; // PaintedZoneMaps.Revision the zones were made at
        public bool HitSeen;
        public double HitStart = double.NegativeInfinity;
        public WalkSway Walk;
        public CrawlSway Crawl; // DV1721: a lying body's crawl
        public bool LyingSide; // DV1721: its card showed the side frame last (the switch's hysteresis)
        public LyingJolt Jolt; // DV1721: a lying body's side lifted by a hit or by being carried off
        public double LyingSpeed; // DV1721: a lying body's eased speed (metres a second)
        public float LastLieHeight; // the bed it last lay on, kept a moment while its bed is carried
        public (string Model, float Yaw, Vector3 Offset) LastSupport;
        public double LastLieAt = double.NegativeInfinity;
        public bool Thrown; // DV1721: a lying body's throw already jolted it
        public MeshInstance3D LyingShadow; // DV1721: the soft oval under a lying body, made the first time it lies
        public bool LyingShadowWanted;
        public Vec3 LyingHead; // DV1721: the head point of its card (the own lying eye)
        public bool MeleeVisual;
        public double MeleeStart = -1;
        public bool Poured; // DV1437: this vomit mark's stream has started
        public Vector3 AimOffset;
        public Vector3? PointSpot; // DV232: the arrow's aimed point (from the followed thing when PointFollow is set)
        public long PointFollow;
        public Vector3 PointStart; // DV232: where tg's slide starts (the pointer's tile, the hand's height) and when the arrow came
        public double PointBorn;
        public double AimAt = double.NegativeInfinity;
        public bool LungeSeen;
        public double LungeStart = -1;
        public byte LungeDir;
        public int LungeTurn;
        public bool Lunging;
        public bool Animating;
        public ShaderMaterial AnimateMaterial;
        public FireVolume Fire;
        public SmokeVolume Smoke;
        public FoamVolume Foam; // DV247: tg's foam or foamed metal drawn as a volume
        public BlastVolume Blast;
        public BeamSegment Beam;
        public ShotVisual Shot; // D176: a projectile or a tracer drawn in 3D
        public ShotTrace Trace; // D285: a bullet's tracer, a world effect that outlives it
        public ShellTrail ShellTrail; // the owner (2026-11-21): a launcher shell's fire trail
        public bool ShotFlashed; // D176: its muzzle flash or impact was shown (once)
        public bool ShotColoured;
        public Color ShotColour;
        public long ShotLineTick; // the tick the shot's line last turned (a ricochet): its places before it are on the old line (FlyShot)
        public ShotState? ShotLine; // the line the shot was last drawn on: a new one is a turn in flight (a ricochet)
        public double LandsAt; // a deleted flying thing's last tick: it is drawn flying until the render tick reaches it
        public Vector3 ShotFromMuzzle; // D285: an own bolt's start, from its line's start to the first-person muzzle
        public bool ShotMuzzleKnown; // ShotFromMuzzle was found (once, when the shot is first drawn)
        public float ShotJoin = BoltBlendMetres; // how far along its line the drawn shot has come from the muzzle onto it, metres
        public bool ShotTurned; // the shot's line turned in flight (ShotFlight)
        public bool ShotHoming; // its line turns a little every tick (a homing shot, DV96): drawn along ShotPath
        public List<(double Tick, Vector3 At)> ShotPath; // the shot's places at its last ticks, each on the line it had then (ShotPathAt)
        public float ShotFlownBefore; // metres a homing shot flew on its earlier lines: its muzzle offset fades over all of them
        public Vector3? ShotDrawnAt; // where its body was last drawn (a homing turn's tracer goes on from there)
        public Vector3? ShotTraceFrom; // where its next tracer starts after a turn, instead of the muzzle
        public SingularityLens Lens;
        public SingularityGlow Glow;
        public (TableRef Icon, TableRef State) OwnSeen;
        public double OwnSince;
        public TableRef FlickSeen;
        public long FlickSeenTick;
        public double FlickLength;
        public LyingFacing Facing = new();
        public bool IsVisual; // M4v slice 3: a short-lived visual (NetField.VisHost), drawn by UpdateVisuals
        public ComposedRaster FitRaster; // DV122: the picture TallFit last measured, and its scale
        public float FitScale = 1f;
        public MeshInstance3D Flat; // version 30: a T-ray image that lies on the floor (UpdateFlatImage)
        public ComposedRaster FlatRaster; // the picture the flat quad shows now
        public float VisualScale = 1f; // its host's scale (VisualAnchor)
        public int? HostTrim; // a data HUD image: its mob's dropped rows (Billboard.BottomTrim), so it keeps its rows in the mob's cell
        public bool InModel; // a visual helper drawn on its own in its host's model (UpdateOccupant), without its own icon
        public bool InTank; // an aquarium's first helper drawn in its tank's model: the picture of every helper in it (UpdateOccupant)
        public long AbsorbedBy; // the static thing whose model draws this visual as its overlay (MapRenderer.TryAbsorbVisual), else 0
        public bool VisualFlat; // on a wall decal's face, not turned to the viewer
        public float EyeFade = 1f; // DV46: a particle effect's alpha near the own eye (NearEyeFade); with DV1442's NearFade
        public float NearFade = 1f; // DV1442: a standing picture's alpha at the camera (LookDown.NearFade)
        public float RestFade = 1f; // the fade the rest material dithers (picture_billboard.gdshader's fade), as last set on the quad
        public bool NearCamera; // DV1442: within LookDown.NearShownMetres of the camera: no name tag
        public bool ShiftKnown; // DV46: a particle of the own body is drawn from the drawn body (NearEyeFade.OwnShift), fixed when it appears
        public float ShiftX, ShiftY;
    }
}
