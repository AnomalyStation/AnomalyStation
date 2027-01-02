using System.Collections.Generic;
using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

/// <summary>
/// The static-versus-moving rule (docs/ai/specs/m3-ownership.md, "Things every package should know"): an entity that is not a mob, has
/// no capsule and has received no x, y or z change since it spawned is a <b>static prop</b>, drawn in its chunk's batched MultiMesh;
/// the first position change (or a despawn and respawn) takes it out of the batch for good, as a node of the <see cref="EntityLayer"/>.
/// Mobs are always nodes.
/// </summary>
public interface IStaticPropHost
{
    /// <summary>An entity spawned (or exists at the start). True: the host draws it, the layer makes no node.</summary>
    bool OnSpawned(ReplicaEntity entity);

    /// <summary>An entity despawned. True: it was the host's.</summary>
    bool OnDespawned(ReplicaEntity entity);

    /// <summary>An entity left the batch because it moved: the layer makes a node for it now.</summary>
    event Action<ReplicaEntity> PropMoved;
}

/// <summary>One instance of a chunk's MultiMesh: its transform, colour and custom data (the prop shader's inputs).</summary>
internal sealed class PropInstance
{
    public Transform3D Transform;
    public Color Color;
    public Color Custom;
    public int Index;

    /// <summary>The model mesh this instance draws (<see cref="ModelLibrary"/>), or -1 for a picture quad or a shaped piece.</summary>
    public int Mesh = -1;

    /// <summary>It casts every lamp's shadow, as a wall does (D288: an airlock or a blast door, which shut is opaque in tg); the other pieces and models are things.</summary>
    public bool Wall;

    /// <summary>It is left out of the shadows: a shape casts them for it (<see cref="ShadowOnly"/>), or it would cast none (a lamp's fitting, thin glass, an arc).</summary>
    public bool NoShadow;

    /// <summary>It is a shape that casts the shadow of the thing's still, solid pieces (ModelLibrary.ShapeOf) and is not seen itself.</summary>
    public bool ShadowOnly;
}

/// <summary>One static entity the renderer draws as part of the world.</summary>
internal sealed class StaticRecord
{
    public ReplicaEntity Entity;
    public Placed Placed;
    public ChunkBatch Batch;
    public (int X, int Y, int Z) Cell;
    public TableRef SeenAppearance;

    /// <summary>The dir the entity had when its instances were last built (M3 R5: a flat thing is turned by it, and smart pipes change theirs when the atmos init gives them their connections).</summary>
    public byte SeenDir;
    public bool SeenSolid;
    /// <summary>A lamp: whether it was lit when its instances were last built (its picture is tg's glow then, D142).</summary>
    public bool SeenLit;
    /// <summary>A lamp: its box's half width and height as drawn (metres), for the pick box.</summary>
    public float LampHalfWidth = WorldGeometry.LampHalfWidth, LampHalfHeight = WorldGeometry.LampHalfHeight;
    public bool PictureIsFallback;
    /// <summary>A piece whose picture is its own appearance (M4v slice 2: a flick plays on it; not a swatch, a counterpart or a fallback).</summary>
    public bool PieceOwnPicture;
    // D142: the icon state animation of the picture (null: still), when it started (BYOND restarts it with a new icon state), and the
    // last flick: its one-shot animation, its start on the renderer's clock and the server tick it carried; the picture shown now.
    public AtlasAnimation Animation;
    public double AnimationStart;
    public AtlasAnimation Flick;
    public double FlickStart;
    public long SeenFlickTick;
    public int ShownId = -1;
    // M4v slice 1 (protocol version 9): the animate() chains last seen on the entity, and the instance they move with its resting transform.
    public EntityAnimation SeenAnimation;
    public PropInstance LookInstance;
    // Protocol version 102 (DV822): the quads of a pipe's gas overlays, the gas colour last seen and the tint shown, fading from GasFrom since GasFadeStart.
    public List<PropInstance> GasInstances = new();
    public uint SeenGasColour;
    public Godot.Color GasShown, GasFrom;
    public double GasFadeStart;
    public Transform3D LookRest;
    public int PictureId = -1;
    public int Frames = 1;
    public List<PropInstance> Instances = new();
    public bool IsDoor;
    public DoorAnimState Door;

    /// <summary>The opening or closing state a door flicked (a material door's <c>metalopening</c>) until its own state follows; null when none.</summary>
    public string DoorFlick;

    /// <summary>The tick <see cref="DoorFlick"/> started in.</summary>
    public long DoorFlickTick;

    /// <summary>
    /// The icon states of tg's short-lived visuals on it (flick_overlay_view: a button's success or error light) that its model draws as overlays
    /// (MapRenderer.TryAbsorbVisual), by the visual's id; empty when none.
    /// </summary>
    public readonly Dictionary<long, string> VisualOverlays = new();

    /// <summary>A flick a model of each frame draws (ModelEntry.FlickFrame): its state and icon while it plays, else null; the model that stands in now.</summary>
    public string FlickModelState, FlickModelIcon;
    public Anomaly.Client.Shared.Models.ModelEntry ModelOverride;

    /// <summary>The 3D model that draws the thing (docs/ai/specs/models.md), or null.</summary>
    public Anomaly.Client.Shared.Models.ModelEntry Model;

    /// <summary>A model's origin and yaw as built (a closet's slots and hinge are placed from them).</summary>
    public Vector3 ModelOrigin;
    /// <summary>The owner's play test (2026-10-16): while a thing a model draws is moved (pulled, pushed, blown), how far it is drawn from where it was placed.</summary>
    public Vector3 CarryOffset;
    /// <summary>The transforms its model instances had where it was placed (CarryOffset moves them from these).</summary>
    public List<Transform3D> CarryBase;
    public float ModelYaw;

    /// <summary>
    /// A model's live frames (Anomaly.Client.Shared.Models.ModelFrame): the instances drawn with the thing's own picture, composed for one dir, the state of the frame they
    /// were made from (a flick of another shape is not drawn on them) and that dir. Its animation and flicks step these instances.
    /// </summary>
    public List<PropInstance> LiveFrames = new();
    /// <summary>Overlay surfaces with independent timelines; updated in place without rebuilding chunks.</summary>
    public List<(PropInstance Instance, AtlasAnimation Animation)> OverlayFrames = new();
    public string LiveState;
    public byte LiveDir;
    public bool LiveSquare;

    /// <summary>
    /// A closet or a crate (ModelRule.Closet, ModelRule.Crate): how far its door or lid is open (0 shut .. 1), whether it is opening, whether the open state was ever
    /// seen, and a closet's door state (<c>blue</c> of <c>blue_door</c>).
    /// </summary>
    public float ClosetOpen;
    public bool ClosetOpening, ClosetSeen, ClosetRestOpen, ClosetOverlaySeen;
    public string ClosetDoor;

    /// <summary>
    /// A closet's door or a crate's lid instances: their hinge in the model, its axis, the swing at open fraction 1 (degrees) and the slide (a drawer); a part a
    /// flick moves (ModelPart.Flick, null for none) and its move fitted to the world.
    /// </summary>
    public List<(PropInstance Instance, Vector3 Pivot, Vector3 Axis, float Degrees, Vector3 Move, ModelFlick Flick, Vector3 FlickMove, Vector3 OpenScale)> Hinged = new();

    /// <summary>The flick that moves the parts a flick moves (ModelPart.Flick), when it started on the renderer's clock, and how far they are toward its farthest pose.</summary>
    public AtlasAnimation PartFlick;
    public double PartFlickStart;
    public float FlickOpen;

    /// <summary>A model's turning parts (ModelPart.Spin: a gravity generator's field ring): their pivot, axis and degrees per second.</summary>
    public List<(PropInstance Instance, Vector3 Pivot, Vector3 Axis, float Speed)> Spinning = new();

    /// <summary>A model's parts its state's clip moves (ModelEntry.Clips: a stepladder unfolding): their instances, nodes and pivots; the clip, played from AnimationStart.</summary>
    public List<(PropInstance Instance, string Node, Vector3 Pivot)> ClipParts = new();
    public Anomaly.Client.Shared.Models.ModelClip Clip;
    public bool ClipDone;
    /// <summary>The clip is an overlay's (a lamp flickering): it loops while the overlay shows instead of holding its last frame.</summary>
    public bool ClipLoops;
    /// <summary>
    /// DV1704: a flickering lamp's glow, faded with its light (LampBlink) instead of stepping on and off: its glowing parts with their lit colour
    /// and, while the flicker clip blinks them, the clip's node and pivot (null node: only the colour fades, back to lit after the flicker);
    /// the blink and its level now (1: lit).
    /// </summary>
    public List<(PropInstance Instance, Color Lit, string Node, Vector3 Pivot)> GlowParts = new();
    public Anomaly.Client.Shared.Light.LampBlink GlowBlink;
    public float GlowLevel = 1f;
    public bool GlowOn; // the flicker clip's glow as last shown: a change is the lamp's tick (GlowSwitched)

    /// <summary>A solar panel's or tracker's head instances (ModelRule.Sun): their tilt pivot and the catalog's turn of their part; the aim they show.</summary>
    public List<(PropInstance Instance, Vector3 Pivot, float YawOffset)> SunHeads = new();
    public Anomaly.Client.Shared.Models.SunHeadMotion SunMotion;

    /// <summary>A model's blinking parts (ModelPart.BlinkOn: a canister's low-pressure light): their instances, where they stand lit, and their part.</summary>
    public List<(PropInstance Instance, Transform3D At, Anomaly.Client.Shared.Models.ModelPart Part, Color LitColor, Color LitCustom, int OffPicture)> Blinking = new();
    public string SeenState;

    /// <summary>
    /// A model's parts drawn on one frame of its picture's animation (ModelPart.AnimFrame): their instances, where they stand, their frame, their part, and
    /// the state whose frames they follow (null until it is looked up) and whether they are shown now.
    /// </summary>
    public List<FramePart> FrameParts = new();

    /// <summary>The shapes that cast the shadows of its still, solid pieces, each with one of the pieces, where it stands; null when it has none.</summary>
    public List<(PropInstance Shape, PropInstance Of)> ShadowShapes;

    public sealed class FramePart
    {
        public PropInstance Instance;
        public Transform3D At;
        public Anomaly.Client.Shared.Models.ModelPart Part;
        public Anomaly.Client.Shared.Icons.IIconState State;
        public bool? Shown;

        /// <summary>When its mesh holds all the part's pictures (ModelLibrary.ReelOf): each one's place in the atlas by its number, and the one shown now.</summary>
        public Dictionary<int, int> Pictures;
        public int Frame = -1;

        /// <summary>The numbers of those <see cref="Pictures"/> whose outline stands out from the first one's (ModelLibrary.StandingOut); null when none may.</summary>
        public IReadOnlySet<int> PicturesStandingOut;

        /// <summary>Its outline stands out from the first frame's (<see cref="ModelMesh.StandsOut"/>): the lamps around are told as it comes and goes.</summary>
        public bool StandsOut;
    }

    /// <summary>
    /// What the record is drawn as, set aside while its new look is built: a record of its own with the instances and their lists, which this one
    /// starts anew. <see cref="TakeBack"/> undoes it.
    /// </summary>
    public StaticRecord SetAside()
    {
        var before = (StaticRecord)MemberwiseClone();
        Instances = new();
        LiveFrames = new();
        OverlayFrames = new();
        GasInstances = new();
        Hinged = new();
        Spinning = new();
        Blinking = new();
        FrameParts = new();
        ShadowShapes = null;
        SunHeads = new();
        ClipParts = new();
        GlowParts = new();
        Clip = null; // a new look without a clip of its own sets none: a lamp that flickered would go on
        ClipLoops = false;
        return before;
    }

    /// <summary>
    /// Draws the record as <paramref name="before"/> was. What was seen of the entity stays as it is now, so the look is not asked for again until it
    /// changes; so does how far a door or a lid is open: the old look's parts follow it.
    /// </summary>
    public void TakeBack(StaticRecord before)
    {
        Instances = before.Instances;
        LiveFrames = before.LiveFrames;
        OverlayFrames = before.OverlayFrames;
        GasInstances = before.GasInstances;
        Hinged = before.Hinged;
        Spinning = before.Spinning;
        Blinking = before.Blinking;
        FrameParts = before.FrameParts;
        ShadowShapes = before.ShadowShapes;
        SunHeads = before.SunHeads;
        ClipParts = before.ClipParts;
        GlowParts = before.GlowParts;
        Clip = before.Clip;
        ClipDone = before.ClipDone;
        ClipLoops = before.ClipLoops;
        CarryBase = before.CarryBase;
        Model = before.Model;
        ModelOrigin = before.ModelOrigin;
        ModelYaw = before.ModelYaw;
        LiveState = before.LiveState;
        LiveDir = before.LiveDir;
        LiveSquare = before.LiveSquare;
        Animation = before.Animation;
        PictureId = before.PictureId;
        ShownId = before.ShownId;
        Frames = before.Frames;
        PieceOwnPicture = before.PieceOwnPicture;
        PictureIsFallback = before.PictureIsFallback;
        LampHalfWidth = before.LampHalfWidth;
        LampHalfHeight = before.LampHalfHeight;
    }
}

/// <summary>
/// The MultiMeshes of one 16 x 16 chunk (scope 2i): the picture quads (static props and wall decals), the shaped pieces, and one per 3D model part the
/// chunk has (docs/ai/specs/models.md: a model part's instances draw only its own vertices). Instances are kept on the CPU and written into the MultiMeshes
/// by <see cref="Rebuild"/> when the chunk changed; a door's animation updates only its instances' colour.
/// </summary>
internal sealed class ChunkBatch
{
    private sealed class ModelGroup
    {
        public readonly List<PropInstance> Instances = new();
        public readonly MultiMeshInstance3D[] Nodes = new MultiMeshInstance3D[4]; // by SlotOf
    }

    // The things and the walls are on layers of their own, and what is left out of the shadows has a node of its own: a node casts for all of its instances or for none.
    private static int SlotOf(PropInstance instance) => (instance.Wall ? 1 : 0) + (instance.NoShadow ? 2 : 0);

    private static readonly string[] SlotNames = { "", "Wall", "NoShadow", "WallNoShadow" };

    /// <summary>
    /// The map editor's far view (docs/ai/specs/map-editor.md 5.6): a model part is not drawn from further than this many times its radius, where it is
    /// a few pixels (470: about four on a screen 1440 pixels high). From high above a station most parts are that small, and each is a draw call
    /// of every chunk that has one. 0, the game's: every part is drawn.
    /// </summary>
    public static float SmallPartRange { get; set; }

    private MultiMeshInstance3D _quads, _pieces, _wallPieces;
    private readonly List<PropInstance> _things = new(), _walls = new();
    private readonly Mesh _quadMesh, _pieceMesh;
    private readonly Func<int, Mesh> _modelMesh;
    private readonly Func<int, Material> _modelMaterial;
    private readonly Material _material, _solid; // with the glass pass and without
    private readonly Dictionary<int, ModelGroup> _models = new();

    public ChunkBatch(ChunkPlan plan, Node3D root, Mesh quadMesh, Mesh pieceMesh, Material material, Material solid, Aabb bounds, Func<int, Mesh> modelMesh = null,
        Func<int, Material> modelMaterial = null)
    {
        Plan = plan;
        Root = root;
        Bounds = bounds;
        _quadMesh = quadMesh;
        _pieceMesh = pieceMesh;
        _material = material;
        _solid = solid;
        _modelMesh = modelMesh;
        _modelMaterial = modelMaterial;
    }

    public ChunkPlan Plan { get; }

    public Node3D Root { get; }

    /// <summary>Whether the chunk is drawn (its root's Visible, kept here: the sight asks every chunk every frame).</summary>
    public bool Shown
    {
        get => _shown;
        set
        {
            if (_shown == value)
                return;
            _shown = value;
            Root.Visible = value;
        }
    }

    private bool _shown = true;

    public Aabb Bounds { get; private set; }

    /// <summary>
    /// DEVIATION(DV403): the box the batch is culled by takes in <paramref name="more"/> (the whole way a tram carries some of its things), so
    /// the carried things are drawn where they ride and not cut with the chunk they were planned in.
    /// </summary>
    public void Reach(Aabb more)
    {
        if (Bounds.Encloses(more))
            return;
        Bounds = Bounds.Merge(more);
        _reached = true;
        foreach (MultiMeshInstance3D node in new[] { _quads, _pieces, _wallPieces }.Concat(_models.Values.SelectMany(g => g.Nodes)))
        {
            if (node == null)
                continue;
            node.CustomAabb = Bounds; // the node's box is the one the frustum culls by
            if (node.Multimesh != null)
            {
                node.Multimesh.CustomAabb = Bounds;
                _boxes[node.Multimesh] = Bounds;
            }
        }
    }

    // A model part's instances are culled by their own box, not the chunk's: a lamp's shadow and the camera draw a part only where it is
    // (a chunk is 16 tiles wide and has hundreds of parts; by the chunk's box each lamp in it drew every one of them on all six sides).
    // A batch whose things are carried out of the chunk (Reach) keeps the chunk's wide box, and so does a part with a shader of its own.
    private bool _reached;
    private readonly Dictionary<MultiMesh, Aabb> _boxes = new();
    private readonly Dictionary<Mesh, Aabb> _meshBoxes = new();
    private const float BoxMargin = 0.1f, BoxGrowth = 0.25f;

    // The part's own box and the way the prop shader slides its vertices (prop_atlas: by UV2, a shutter's sheet by the wall's height).
    private Aabb MeshBox(Mesh mesh)
    {
        if (_meshBoxes.TryGetValue(mesh, out Aabb box))
            return box;
        box = mesh.GetAabb();
        Vector2 slide = mesh.HasMeta(ModelLibrary.SlideMeta) ? mesh.GetMeta(ModelLibrary.SlideMeta).AsVector2() : Vector2.Zero;
        float slideX = slide.X, slideY = slide.Y;
        if (slideY > 0f)
            slideY = Math.Max(slideY, WorldScale.WallHeight); // a shutter's sheet rises by the whole wall
        box = new Aabb(box.Position - new Vector3(slideX + BoxMargin, slideY + BoxMargin, BoxMargin), box.Size + 2f * new Vector3(slideX + BoxMargin, slideY + BoxMargin, BoxMargin));
        return _meshBoxes[mesh] = box;
    }

    private Aabb BoxOf(Mesh mesh, List<PropInstance> list)
    {
        Aabb part = MeshBox(mesh), box = list[0].Transform * part;
        for (int i = 1; i < list.Count; i++)
            box = box.Merge(list[i].Transform * part);
        return box;
    }

    public readonly List<PropInstance> Quads = new();

    public readonly List<PropInstance> Pieces = new();

    public bool Dirty { get; set; }

    /// <summary>Instances now (quads, pieces and model parts), for the statistics.</summary>
    public int InstanceCount => Quads.Count + Pieces.Count + _models.Values.Sum(g => g.Instances.Count);

    /// <summary>Adds an instance of a model part (its <see cref="PropInstance.Mesh"/>).</summary>
    public void AddModel(PropInstance instance)
    {
        if (!_models.TryGetValue(instance.Mesh, out ModelGroup group))
            _models[instance.Mesh] = group = new ModelGroup();
        group.Instances.Add(instance);
    }

    /// <summary>Marks the pictures its instances show as in use at <paramref name="now"/> (seconds).</summary>
    public void MarkPictures(AtlasUse use, double now)
    {
        Mark(Quads);
        Mark(Pieces);
        foreach (ModelGroup group in _models.Values)
            Mark(group.Instances);

        void Mark(List<PropInstance> instances)
        {
            foreach (PropInstance instance in instances)
                use.Mark((int)instance.Custom.R + (int)instance.Custom.G * 2048, now);
        }
    }

    /// <summary>Removes instances of any kind.</summary>
    public void RemoveAll(HashSet<PropInstance> gone)
    {
        Quads.RemoveAll(gone.Contains);
        Pieces.RemoveAll(gone.Contains);
        foreach (int mesh in gone.Where(i => i.Mesh >= 0).Select(i => i.Mesh).Distinct())
        {
            if (_models.TryGetValue(mesh, out ModelGroup group))
                group.Instances.RemoveAll(gone.Contains);
        }
    }

    /// <summary>Writes the instance lists into the MultiMeshes.</summary>
    public void Rebuild()
    {
        Dirty = false;
        Fill(ref _quads, Quads, _quadMesh, "Props", castShadow: false);
        FillShapes(ref _pieces, ref _wallPieces, Pieces, _pieceMesh, "Pieces");
        foreach ((int mesh, ModelGroup group) in _models)
        {
            Material own = _modelMaterial?.Invoke(mesh); // a crystal's own shader, a shadow shape's
            for (int slot = 0; slot < group.Nodes.Length; slot++)
            {
                _things.Clear();
                foreach (PropInstance p in group.Instances)
                    if (SlotOf(p) == slot)
                        _things.Add(p);
                Fill(ref group.Nodes[slot], _things, _modelMesh(mesh), "Model" + mesh + SlotNames[slot], castShadow: true, own, wall: (slot & 1) != 0);
            }
        }
    }

    /// <summary>Whether every piece of a model casts its own shadow, also one that comes to nothing (the dev comparison, for the batches filled from then on).</summary>
    public static bool ShadowsApart { get; set; }

    /// <summary>Whether each picture of a part that plays them has a MultiMesh of its own, all drawn though one shows (the dev comparison; false: they share one).</summary>
    public static bool PicturesApart { get; set; }

    /// <summary>Whether every MultiMesh is drawn a second time for glass, also those without any (the dev comparison; false: only those with glass).</summary>
    public static bool GlassPassForAll { get; set; }

    // the nodes drawn by the props' material, and whether they hold glass
    private readonly Dictionary<MultiMeshInstance3D, bool> _glass = new();

    private static bool IsPane(PropInstance piece) => PieceParts.IsPane(Mathf.RoundToInt(piece.Color.G * 32f), piece.Color.A);

    private void SetGlass(MultiMeshInstance3D node, bool has)
    {
        if (_glass.TryGetValue(node, out bool had) && had == has)
            return;
        _glass[node] = has;
        node.MaterialOverride = has || GlassPassForAll ? _material : _solid;
    }

    /// <summary>After <see cref="GlassPassForAll"/> changed.</summary>
    public void RenewGlass()
    {
        foreach ((MultiMeshInstance3D node, bool has) in _glass)
            node.MaterialOverride = has || GlassPassForAll ? _material : _solid;
    }

    // The things' instances and the walls' (PropInstance.Wall) in their own MultiMeshes, on their own layers.
    private void FillShapes(ref MultiMeshInstance3D things, ref MultiMeshInstance3D walls, List<PropInstance> list, Mesh mesh, string name)
    {
        _things.Clear();
        _walls.Clear();
        foreach (PropInstance p in list)
            (p.Wall ? _walls : _things).Add(p);
        Fill(ref things, _things, mesh, name, castShadow: true);
        Fill(ref walls, _walls, mesh, name + "Wall", castShadow: true, wall: true);
    }

    // D288: the 3D shapes (pieces, models) cast the lamps' and the sun's shadows; the flat pictures do not
    private void Fill(ref MultiMeshInstance3D node, List<PropInstance> list, Mesh mesh, string name, bool castShadow, Material material = null, bool wall = false)
    {
        if (list.Count == 0)
        {
            if (node != null)
                node.Visible = false;
            return;
        }
        if (node == null)
        {
            node = new MultiMeshInstance3D
            {
                Name = name,
                MaterialOverride = material, // (none: SetGlass gives it the props')
                CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                Layers = castShadow && !wall ? Anomaly.Client.Light.LightLayer.ThingLayer : 1u, // the nearest lamps' shadows alone hold the things (D288)
                CustomAabb = Bounds,
            };
            Root.AddChild(node);
        }

        bool model = mesh != _quadMesh && mesh != _pieceMesh, shape = list[0].ShadowOnly;
        node.Visible = !shape || !ShadowsApart;
        if (castShadow)
        {
            var cast = shape ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly
                : list[0].NoShadow && !ShadowsApart ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
            if (node.CastShadow != cast)
                node.CastShadow = cast;
        }
        Aabb box = model && (material == null || shape) && !_reached ? BoxOf(mesh, list) : Bounds;
        if (material == null)
            SetGlass(node, model ? mesh.HasMeta(ModelLibrary.GlassMeta) : mesh == _pieceMesh && list.Exists(IsPane));
        if (node.CustomAabb != box)
            node.CustomAabb = box;
        if (SmallPartRange > 0f && model)
            node.VisibilityRangeEnd = SeenFrom(mesh, list, box);
        MultiMesh multi = node.Multimesh;
        if (multi == null)
        {
            // One MultiMesh per node for good, refilled in place: a new one per refill kept its engine RID until the GC freed the old one,
            // and a cascade's crystals, refilling chunks every frame, ran Godot out of them ("Element limit reached", the M7 visual check).
            multi = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                UseCustomData = true,
                Mesh = mesh,
                // its own box (the node's is not enough): without one each buffer upload measures the instances again and tells the lamps
                // around that they changed, so an animation frame anywhere in the chunk redrew their shadows every frame (D288's light)
                CustomAabb = box,
            };
            node.Multimesh = multi;
        }
        multi.InstanceCount = list.Count;
        var buffer = new float[list.Count * MultiMeshBuffer.Stride];
        Span<float> v = stackalloc float[MultiMeshBuffer.Stride];
        for (int i = 0; i < list.Count; i++)
        {
            PropInstance p = list[i];
            p.Index = i;
            Basis b = p.Transform.Basis;
            Vector3 o = p.Transform.Origin;
            Color c = p.Color, u = p.Custom;
            (v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]) = (b.Row0.X, b.Row0.Y, b.Row0.Z, b.Row1.X, b.Row1.Y, b.Row1.Z, b.Row2.X, b.Row2.Y, b.Row2.Z);
            (v[9], v[10], v[11]) = (o.X, o.Y, o.Z);
            (v[12], v[13], v[14], v[15], v[16], v[17], v[18], v[19]) = (c.R, c.G, c.B, c.A, u.R, u.G, u.B, u.A);
            MultiMeshBuffer.Write(buffer, i, v);
        }
        multi.Buffer = buffer;
        multi.CustomAabb = box; // things came or went: the lamps around draw their shadows again
        _boxes[multi] = box;
        _multis[node] = multi;
        _cpu[multi] = buffer;
        _stale.Remove(multi);
        _moved.Remove(multi);
    }

    // How far a model part's instances of this chunk are drawn from (SmallPartRange): by the radius of the largest of them. The engine measures from the
    // middle of the node's box, so the box's own reach is added: a part is always drawn while the camera is that near to it.
    private float SeenFrom(Mesh mesh, List<PropInstance> list, Aabb box)
    {
        float scale = 0f;
        foreach (PropInstance p in list)
        {
            Basis b = p.Transform.Basis;
            scale = Math.Max(scale, Math.Max(b.X.LengthSquared(), Math.Max(b.Y.LengthSquared(), b.Z.LengthSquared())));
        }
        return SmallPartRange * mesh.GetAabb().Size.Length() * 0.5f * MathF.Sqrt(scale) + box.Size.Length() * 0.5f;
    }

    /// <summary>Updates the custom data of one picture quad in place (D142: the next picture of an animation).</summary>
    public void SetQuadCustom(PropInstance instance, Color custom)
    {
        if (instance.Custom == custom)
            return;
        instance.Custom = custom;
        WriteColor(_quads, instance, 16, custom); // a dirty batch is refilled from Custom
    }

    /// <summary>Updates the transform of one picture quad in place (M4v: an animate() chain moves it, and its basis carries the look).</summary>
    public void SetQuadTransform(PropInstance instance, Transform3D transform)
    {
        if (instance.Transform == transform)
            return;
        instance.Transform = transform;
        WriteTransform(_quads, instance, transform);
    }

    /// <summary>Updates the custom data of one piece or model instance in place (M4v slice 2: the next picture of a piece's animation).</summary>
    public void SetPieceCustom(PropInstance instance, Color custom, bool moves = false)
    {
        if (instance.Custom == custom)
            return;
        instance.Custom = custom;
        WriteColor(NodeOf(instance), instance, 16, custom, moves);
    }

    internal MultiMeshInstance3D FocusSource(PropInstance instance) =>
        instance.Mesh < 0 && Mathf.RoundToInt(instance.Color.R * 8) != PieceParts.ModePiece ? _quads : NodeOf(instance);

    // The MultiMesh a piece or model instance is drawn by.
    private MultiMeshInstance3D NodeOf(PropInstance instance)
        => instance.Mesh >= 0 ? (_models.TryGetValue(instance.Mesh, out ModelGroup group) ? group.Nodes[SlotOf(instance)] : null)
            : instance.Wall ? _wallPieces : _pieces;

    /// <summary>
    /// The parts that only play where they are (<see cref="SetModelTransform"/>) have the lamps around draw their shadows again too, as a part that
    /// moves away does: on to compare. A station has a sweeping camera within nearly every lamp's reach, so then hardly a shadow is ever kept.
    /// </summary>
    public static bool PlayingRedrawsShadows { get; set; }

    /// <summary>
    /// Updates the transform of one model instance in place (a closet's door on its hinge). <paramref name="plays"/>: the part only plays where it is
    /// (a camera's sweep, a blinking light, a turning reel), so the lamps around keep the shadows they have, which hold it as it stood when they were drawn.
    /// </summary>
    public void SetModelTransform(PropInstance instance, Transform3D transform, bool plays = false)
    {
        if (instance.Transform == transform)
            return;
        instance.Transform = transform;
        MultiMeshInstance3D node = NodeOf(instance);
        WriteTransform(node, instance, transform, moves: !plays || PlayingRedrawsShadows);
        // a part moved out of its batch's box (a door swung, a carried thing rode on) takes the box with it
        if (!Dirty && !_reached && node != null && _multis.TryGetValue(node, out MultiMesh multi) && _boxes.TryGetValue(multi, out Aabb box) && box != Bounds)
        {
            Aabb now = transform * MeshBox(_modelMesh(instance.Mesh));
            if (!box.Encloses(now))
            {
                _boxes[multi] = box = box.Merge(now.Grow(BoxGrowth));
                node.CustomAabb = box;
            }
        }
    }

    /// <summary>Updates the colour of one piece or model instance in place (a door's open fraction).</summary>
    public void SetPieceColor(PropInstance instance, Color color)
    {
        if (instance.Color == color)
            return;
        // its mode and its open fraction shape it; the rest is its glow
        bool moves = instance.Color.R != color.R || instance.Color.A != color.A || PlayingRedrawsShadows;
        instance.Color = color;
        MultiMeshInstance3D node = NodeOf(instance);
        WriteColor(node, instance, 12, color, moves); // a dirty batch is refilled from Color
        if (node != null && instance.Mesh < 0 && IsPane(instance))
            SetGlass(node, true);
    }

    // In-place updates go to the CPU copy of the buffer and reach the GPU once per frame (UploadPending): Godot's SetInstance* on a
    // MultiMesh whose buffer was just set reads the whole buffer back from the GPU first, a 30+ ms stall each time a chunk refilled.
    private static readonly HashSet<ChunkBatch> Pending = new();
    private readonly Dictionary<MultiMesh, float[]> _cpu = new();
    // each node's MultiMesh, kept here: asking the node is a call into the engine, and an animation asks for every instance it steps
    private readonly Dictionary<MultiMeshInstance3D, MultiMesh> _multis = new();
    private readonly HashSet<MultiMesh> _stale = new();
    // the stale ones whose instances moved or changed shape (a transform, or the colour a door's open fraction rides in): their shadows are
    // drawn again; a new picture of an animation (the custom data) and a part that plays in its place leave the lamps' shadows as they were
    private readonly HashSet<MultiMesh> _moved = new();
    private static int _toldLamps;

    /// <summary>The MultiMeshes that told the lamps around to draw their shadows again since the last call.</summary>
    public static int TakeToldLamps()
    {
        int told = _toldLamps;
        _toldLamps = 0;
        return told;
    }

    private float[] BufferOf(MultiMeshInstance3D node, PropInstance instance, bool moves)
    {
        if (Dirty || node == null || !_multis.TryGetValue(node, out MultiMesh multi) || !_cpu.TryGetValue(multi, out float[] buffer)
            || instance.Index * MultiMeshBuffer.Stride >= buffer.Length)
            return null;
        _stale.Add(multi);
        if (moves)
            _moved.Add(multi);
        Pending.Add(this);
        return buffer;
    }

    private void WriteColor(MultiMeshInstance3D node, PropInstance instance, int offset, Color c, bool moves = false)
    {
        float[] b = BufferOf(node, instance, moves);
        if (b == null)
            return;
        int o = instance.Index * MultiMeshBuffer.Stride + offset;
        (b[o], b[o + 1], b[o + 2], b[o + 3]) = (c.R, c.G, c.B, c.A);
    }

    private void WriteTransform(MultiMeshInstance3D node, PropInstance instance, Transform3D t, bool moves = true)
    {
        float[] b = BufferOf(node, instance, moves);
        if (b == null)
            return;
        int o = instance.Index * MultiMeshBuffer.Stride;
        for (int row = 0; row < 3; row++)
        {
            Vector3 r = row == 0 ? t.Basis.Row0 : row == 1 ? t.Basis.Row1 : t.Basis.Row2;
            (b[o + row * 4], b[o + row * 4 + 1], b[o + row * 4 + 2], b[o + row * 4 + 3]) = (r.X, r.Y, r.Z, t.Origin[row]);
        }
    }

    /// <summary>Sends the frame's in-place updates of every batch to the GPU, one whole buffer per changed MultiMesh.</summary>
    public static void UploadPending()
    {
        foreach (ChunkBatch batch in Pending)
        {
            foreach (MultiMesh multi in batch._stale)
            {
                if (!batch._cpu.TryGetValue(multi, out float[] buffer) || multi.InstanceCount * MultiMeshBuffer.Stride != buffer.Length)
                    continue;
                multi.Buffer = buffer;
                if (batch._moved.Contains(multi))
                {
                    multi.CustomAabb = batch._boxes.GetValueOrDefault(multi, batch.Bounds); // tells the lamps around
                    _toldLamps++;
                }
            }
            batch._stale.Clear();
            batch._moved.Clear();
        }
        Pending.Clear();
    }
}
