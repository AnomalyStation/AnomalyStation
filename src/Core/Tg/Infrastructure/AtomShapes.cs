using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Shapes;

namespace Anomaly.Core.Tg;

/// <summary>
/// The hit shapes of the world's atoms (docs/ai/specs/real-3d.md, section 5.1): what the shapes library asks about a thing, read from the atom as the replicator
/// sends it to the clients, so that both sides get the same shape.
/// </summary>
public static class AtomShapes
{
    private const int MostNested = 4; // (the replicator's depth)

    /// <summary>
    /// Adds the solid parts of a thing that stands on a turf, in its level's frame (metres east, up from the floor, south), and says how it is drawn; one drawn as a
    /// flat picture has none.
    /// </summary>
    public static DrawnAs Hit(World world, atom_movable thing, List<ShapePart> into) => Hit(world, thing, ProbeOf(world), Around(world), into);

    /// <summary>The same for many things in a row: <paramref name="probe"/> (<see cref="ProbeOf"/>) keeps what it saw, so it serves only while nothing changes.</summary>
    internal static DrawnAs Hit(World world, atom_movable thing, PlanProbe probe, ModelPose.Surroundings around, List<ShapePart> into)
    {
        if (thing.dm_loc_raw is not turf)
            return DrawnAs.Picture;
        PlanEntity plan = PlanOf(thing);
        return ThingShapes.Hit(plan, LookOf(thing), LocomotionSeam.IsSolidByFixed(world, plan.X, plan.Y, plan.Z), probe, around, into);
    }

    internal static PlanProbe ProbeOf(World world) => new Cells(world).Probe;

    /// <summary>A probe for one who asks again and again, and the way to make it forget what it saw.</summary>
    internal static (PlanProbe Probe, Action Forget) LastingProbeOf(World world)
    {
        var cells = new Cells(world);
        return (cells.Probe, cells.Forget);
    }

    /// <summary>
    /// Adds what moving bodies bump into where a thing stands (<see cref="WalkShapes"/>) and says whom it stops. A mob, a mech and a ridden vehicle are bodies
    /// themselves and have none.
    /// </summary>
    public static Stops Walk(World world, atom_movable thing, List<ShapeBox> into)
    {
        if (thing is mob or obj_vehicle_sealed_mecha || LocomotionSeam.RidesFree(thing) || thing.dm_loc_raw is not turf on)
            return Stops.Nobody;
        var hit = new List<ShapePart>();
        PlanProbe probe = ProbeOf(world);
        ModelPose.Surroundings around = Around(world);
        return Walk(new ShapeIndex.Solid(thing) { On = on, Drawn = Hit(world, thing, probe, around, hit), Hit = hit, Kind = PropKinds.Classify(PathOf(thing), StateOf(thing)), Density = thing.density }, probe, around, into);
    }

    /// <summary>DEVIATION(DV2010): the dir of plastic flaps that hang across the passage they are in, as a door would stand there (<see cref="DoorAxis"/>): SOUTH or EAST. More of them beside go on the row.</summary>
    public static float AcrossPassage(atom flaps)
    {
        World world = World.Current;
        PlanProbe probe = ProbeOf(world);
        CellClass Class(int x, int y, int z)
            => MapView.TurfAt(world, x, y, z) is { } cell && cell.dm_held.Any(t => t is obj_structure_plasticflaps) ? CellClass.Blocking : probe.Classify(x, y, z);
        return DoorAxis.Choose((int)flaps.x, (int)flaps.y, (int)flaps.z, Class, null, Dir(flaps.dir)) == (byte)Dm.EAST ? Dm.EAST : Dm.SOUTH;
    }

    /// <summary>What stays in the way where a door stands once it is open: the ends of its leaves.</summary>
    public static void WalkOpened(World world, obj_machinery_door door, List<ShapeBox> into)
    {
        if (door.dm_loc_raw is turf on)
            Walk(new ShapeIndex.Solid(door) { On = on, Drawn = DrawnAs.Piece }, ProbeOf(world), Around(world), into);
    }

    // A door's leaves as they stand once it is open, or shut. Bodies go by whether it lets them through (its density), not by how far its picture has slid.
    private static List<ShapePart> LeavesOf(obj_machinery_door door, bool shut, PlanProbe probe, ModelPose.Surroundings around)
    {
        string state = shut ? "closed" : "open";
        ThingLook look = LookOf(door);
        look.State = state;
        var leaves = new List<ShapePart>();
        ThingShapes.Hit(PlanOf(door) with { IconState = state }, look, shut, probe, around, leaves);
        return leaves;
    }

    internal static Stops Walk(ShapeIndex.Solid solid, PlanProbe probe, ModelPose.Surroundings around, List<ShapeBox> into)
    {
        (atom_movable thing, turf on, DrawnAs drawn, IReadOnlyList<ShapePart> hit) = (solid.Thing, solid.On, solid.Drawn, solid.Filled);
        if (thing is obj_structure_fluff_airlock_filler { filled_airlock: not null })
            return Stops.Nobody; // the leaves of its two tiles wide airlock reach over it
        bool dense = solid.Density != 0 || LocomotionSeam.StopsTheStanding(thing);
        if (drawn == DrawnAs.Piece && thing is obj_machinery_door door)
            hit = LeavesOf(door, dense, probe, around);
        else if (hit.Count > 1 && solid.Model is { Rule: ModelRule.Closet }) // an open locker is in the way by its body, not by the door that stands out of it
            hit = [hit[0]];
        ShapeBox covers = hit.Count == 0 && Dm.truthy(Dm.bitand(thing.flags_1, Defines.ON_BORDER_1)) ? WalkShapes.Edge((int)on.x, (int)on.y, Dir(thing.dir)) : CoversOf(thing, on);
        WallLine line = dense && drawn == DrawnAs.Model && Dm.truthy(thing.anchored) ? LineAt((int)on.x, (int)on.y, (int)on.z, probe) : WallLine.None; // (what is loose is as wide in a gap as elsewhere)
        Stops stops = WalkShapes.Of(PathOf(thing), drawn, dense, solid.Hangs, covers, line, hit, into);
        if (stops != Stops.Nobody && drawn != DrawnAs.Piece && LocomotionSeam.IsStoodOn(thing))
            for (int i = 0; i < into.Count; i++)
                into[i] = into[i] with { Y1 = HeightOn(solid, into[i].Y1) };
        return stops;
    }

    /// <summary>
    /// DEVIATION(DV2034): whether two lockers or crates stand in each other, and not merely on one tile, which has room for two: their bodies, the first parts of their models, without
    /// the door or the lid that stands open, overlap by more than a door is thick.
    /// </summary>
    internal static bool StandInEachOther(obj_structure_closet one, obj_structure_closet other)
    {
        const float door = 0.1f;
        ShapeIndex shapes = ShapeIndex.Of(World.Current);
        if (shapes.Find(one)?.Hit is not [var a, ..] || shapes.Find(other)?.Hit is not [var b, ..])
            return one.loc == other.loc;
        ((Vector3 min, Vector3 max), (Vector3 low, Vector3 high)) = (a.Bounds(), b.Bounds());
        return Math.Min(max.X, high.X) - Math.Max(min.X, low.X) > door && Math.Min(max.Z, high.Z) - Math.Max(min.Z, low.Z) > door;
    }

    // How high one stands on a thing: where the middle of its tile meets it from above, on the seat of a bed and not on its headboard, inside an open crate.
    // shortcut: one point for the whole thing, a curved transit tube is higher at its ends; a box for each step of its top once one is to walk along such a thing
    private static int HeightOn(ShapeIndex.Solid solid, int highest)
    {
        const float over = 100f;
        if (solid.Hit.Count == 0)
            return solid.Picture is { } picture ? Math.Min((int)MathF.Round(picture.Height * ShapeBox.UnitsPerMetre), WalkTile.Full - 1) : highest;
        var from = new Vector3((solid.On.x - 0.5f) * TileSpace.TileSize, over, -(solid.On.y - 0.5f) * TileSpace.TileSize);
        float nearest = float.MaxValue;
        foreach (ShapePart part in solid.Hit)
            if (part.Hit(from, -Vector3.UnitY, over, out float t, out _) && t < nearest)
                nearest = t;
        return nearest == float.MaxValue ? highest : Math.Max(0, (int)MathF.Round((over - nearest) * ShapeBox.UnitsPerMetre));
    }

    private static WallLine LineAt(int x, int y, int z, PlanProbe probe)
    {
        bool Wall(int cx, int cy) => probe.Connects(cx, cy, z) || probe.IsTable(cx, cy, z);
        return (Wall(x - 1, y) && Wall(x + 1, y) ? WallLine.EastWest : 0) | (Wall(x, y - 1) && Wall(x, y + 1) ? WallLine.NorthSouth : 0);
    }

    // How far from the border a flipped table looks to the back of its top is: a quarter of a metre beyond the middle of its tile.
    private const int BehindFlippedTop = 3 * ShapeBox.UnitsPerMetre / 4;

    private static ShapeBox CoversOf(atom_movable thing, turf on)
    {
        if (IsFlipped(thing)) // one stands behind its top, over its legs, as tg lets one onto its tile
            return WalkShapes.Edge((int)on.x, (int)on.y, Dir(thing.dir), BehindFlippedTop);
        if (thing is obj_machinery_door door && Dm.truthy(door.multi_tile)) // two tiles wide, as get_adjusted_dir says
            return ModelRules.SpansNorth(Dir(door.dir)) ? WalkShapes.Block((int)on.x, (int)on.y, deep: 2) : WalkShapes.Block((int)on.x, (int)on.y, wide: 2);
        int west = (int)MathF.Floor(thing.bound_x / 32f), south = (int)MathF.Floor(thing.bound_y / 32f);
        return WalkShapes.Block((int)on.x + west, (int)on.y + south,
            (int)MathF.Ceiling((thing.bound_x + thing.bound_width) / 32f) - west, (int)MathF.Ceiling((thing.bound_y + thing.bound_height) / 32f) - south);
    }

    /// <summary>
    /// The drawn pixels of an atom drawn as a flat picture: its icon's and its overlays' in the frame that shows <paramref name="dir"/>, at a size of the tile
    /// scale. <paramref name="tall"/>: how much its height is squeezed. <paramref name="plain"/>: as it would be without its matrix. A type's own size and height (<see cref="WorldLooks"/>) count. Null when the table has no pixels of it.
    /// </summary>
    internal static BodyPicture PictureOf(atom_movable thing, byte dir, float scale = 1f, float hover = 0f, float tall = 1f, bool plain = false)
    {
        ThingLook look = LookOf(thing);
        var layers = new List<PictureLayer>();
        void Add(string icon, string state, byte shown, int right, int up)
        {
            if (PictureTable.Default.Find(icon, state) is { } mask)
                layers.Add(new PictureLayer(mask, BodyPicture.FrameOf(mask.Dirs, shown), right, up));
        }
        Add(look.Icon, look.State, dir, 0, 0);
        foreach (OverlayLook over in look.Overlays)
            if (over.Transform == null)
                Add(over.Icon ?? look.Icon, over.State, dir, over.PixelX + over.PixelW, over.PixelY);
        if (layers.Count == 0)
            return null;
        (float across, float up) = plain ? (1f, 1f) : SizeOf(((IDmAppearance)thing).transform as matrix); // a grown, a shrunk or a flat one
        bool edge = (scale == 1f || thing is obj_vehicle_sealed_mecha) && (across, up) == (1f, 1f);
        WorldLook tuned = WorldLooks.Active.Find(PathOf(thing)); // (a size about its feet, and how much higher or lower it is drawn)
        (across, up, hover) = (across * tuned.Size, up * tuned.Size, hover + tuned.Y);
        return new BodyPicture(layers.ToArray(), look.PixelX, look.PixelY, scale, hover, across, up * tall, edge);
    }

    internal static (float Across, float Up) SizeOf(matrix m) => m == null ? (1f, 1f) : BodyPicture.SizeOf(m.a, m.b, m.d, m.e);

    /// <summary>What the placement asks about a thing.</summary>
    public static PlanEntity PlanOf(atom_movable thing)
    {
        bool drawn = thing.icon != null || thing.overlays is { Count: > 0 };
        return new PlanEntity(thing.dm_id, PathOf(thing), (int)Dm.num(thing.x), (int)Dm.num(thing.y), (int)Dm.num(thing.z), Dir(thing.dir),
            drawn ? new TableRef(1, false) : TableRef.None, Short(thing.pixel_x), Short(thing.pixel_y), default, StateOf(thing), Short(thing.plane), thing.layer, IsFlipped(thing));
    }

    internal static bool IsFlipped(atom thing) => thing is obj_structure_table table && Dm.truthy(table.is_flipped);

    /// <summary>What a model's parts depend on.</summary>
    public static ThingLook LookOf(atom thing)
    {
        var look = new ThingLook
        {
            Icon = FileOf(thing.icon), State = StateOf(thing), Transform = Wire(thing.transform), PixelX = Short(thing.pixel_x), PixelY = Short(thing.pixel_y),
        };
        // the underlays that show, then the overlays with their own, then the visuals held in view, as ModelOverlays.All lists them on the client
        if (thing.underlays is { Count: > 0 } under)
            for (int i = 1; i <= under.Count; i++)
                if (under[(float)i] is IDmAppearance { alpha: > 0f } shown)
                    look.Overlays.Add(OverlayOf(shown));
        AddVisuals(look, thing, 1, under: true);
        AddOverlays(look, thing, 1);
        return look;
    }

    private static void AddOverlays(ThingLook look, IDmAppearance holder, int depth)
    {
        if (depth > MostNested)
            return;
        for (int i = 1; i <= (holder.overlays?.Count ?? 0); i++)
        {
            switch (holder.overlays[(float)i])
            {
                case IDmAppearance overlay when !FloorLayers.IsEmissive(Short(overlay.plane)):
                    look.Overlays.Add(OverlayOf(overlay));
                    AddOverlays(look, overlay, depth + 1);
                    break;
                case string { Length: > 0 } state:
                    look.Overlays.Add(new OverlayLook(null, state));
                    break;
                case DmResource file:
                    look.Overlays.Add(new OverlayLook(file.Path, null));
                    break;
                case icon made:
                    look.Overlays.Add(new OverlayLook(made.dm_resource(), made.dm_state is { Length: > 0 } shown ? shown : null));
                    break;
            }
        }
        AddVisuals(look, holder, depth, under: false);
    }

    // The visuals a thing holds in view are part of its picture, but for those the clients draw as things of their own.
    private static void AddVisuals(ThingLook look, IDmAppearance holder, int depth, bool under)
    {
        DmList held = (holder as atom)?.vis_contents ?? (holder as image)?.vis_contents;
        for (int i = 1; i <= (held?.Count ?? 0); i++)
        {
            if (held[(float)i] is not atom child || child is atom_movable own && HeldVisuals.IsOwnThing(own))
                continue;
            int flags = (int)child.vis_flags;
            if ((flags & (int)Dm.VIS_UNDERLAY) != 0 != under || under && child.alpha <= 0f
                || (flags & (int)Dm.VIS_INHERIT_PLANE) == 0 && FloorLayers.IsEmissive(Short(child.plane)))
                continue;
            OverlayLook shown = OverlayOf(child);
            look.Overlays.Add(shown with
            {
                Icon = (flags & (int)Dm.VIS_INHERIT_ICON) != 0 ? FileOf(holder.icon) : shown.Icon,
                State = (flags & (int)Dm.VIS_INHERIT_ICON_STATE) != 0 ? StateOf(holder) : shown.State,
            });
            if (!under)
                AddOverlays(look, child, depth + 1);
        }
    }

    private static OverlayLook OverlayOf(IDmAppearance a)
        => new(FileOf(a.icon), StateOf(a), Dir(a.dir), Short(a.pixel_x), Short(a.pixel_y), Short(a.pixel_w), Wire(a.transform));

    internal static ModelPose.Surroundings Around(World world) => new()
    {
        LevelAbove = z => MapView.LinkedBelow(world, z + 1),
        OpenAbove = (x, y, z) => KindOf(MapView.Ask(world, x, y, z + 1)) == TurfKind.Void && MapView.LinkedBelow(world, z + 1) && !CeilingSystem.Of(world).At(x, y, z).Exists,
        DeckLinked = (e, model, dz) => MapView.TurfAt(world, e.X, e.Y, e.Z + dz) is { } cell && cell.dm_held.Any(t => IsSeen(t) && ThingShapes.ModelOf(LookOf(t)) == model),
        SunTilt = SunTilt,
    };

    /// <summary>
    /// The tilt (degrees from flat) the head of a solar panel or a tracker has at an azimuth: a panel still at the bearing it started at keeps its own
    /// (<c>anomaly_start_tilt</c>); one that something turned, and every tracker, faces the sun's height.
    /// </summary>
    public static float SunTilt(long id, float azimuth, bool panel)
        => panel && MathF.Abs(((azimuth - obj_machinery_power_solar.anomaly_start_azimuth(id)) % 360f + 540f) % 360f - 180f) < 0.1f
            ? obj_machinery_power_solar.anomaly_start_tilt(id) : 90f - ModelRules.SunElevationDegrees;

    private static readonly ConcurrentDictionary<Type, TurfKind> Kinds = new();

    private static TurfKind KindOf(turf cell) => cell == null ? TurfKind.Void : Kinds.GetOrAdd(cell.GetType(), type => TurfStyle.Classify(DmTypes.PathOf(type)));

    /// <summary>What stands on the tiles around a thing, as the client's plan knows it: walls, windows, grilles, doors and tables.</summary>
    private sealed class Cells
    {
        private readonly World _world;
        private readonly Dictionary<(int X, int Y, int Z), ulong> _seen = new(); // a bit for each RenderKind

        public Cells(World world)
        {
            _world = world;
            Probe = new PlanProbe
            {
                IsWall = (x, y, z) => Closed(x, y, z) || Holds(x, y, z, RenderKind.FullWindow),
                MountsOn = (x, y, z, face) => Holds(x, y, z, RenderKind.FalseWall) || Border(x, y, z, face),
                IsTable = (x, y, z) => Holds(x, y, z, RenderKind.Table),
                IsOpen = (x, y, z) => KindOf(MapView.TurfAt(_world, x, y, z)) == TurfKind.Open,
                Classify = Classify,
                Connects = (x, y, z) => Closed(x, y, z) || Holds(x, y, z, RenderKind.FullWindow) || Holds(x, y, z, RenderKind.Grille)
                    || Holds(x, y, z, RenderKind.Airlock) || Holds(x, y, z, RenderKind.PodDoor),
                DoorFace = DoorFace,
                OverOpenSpace = (x, y, z) => z > 1 && KindOf(MapView.Ask(_world, x, y, z)) == TurfKind.Void && MapView.LinkedBelow(_world, z),
                HasCeiling = (x, y, z) => CeilingSystem.Of(_world).At(x, y, z).Exists,
                IsFullWindow = (x, y, z) => Holds(x, y, z, RenderKind.FullWindow),
            };
        }

        public PlanProbe Probe { get; }

        public void Forget() => _seen.Clear();

        private bool Closed(int x, int y, int z) => KindOf(MapView.TurfAt(_world, x, y, z)) == TurfKind.Closed;

        private bool Holds(int x, int y, int z, RenderKind kind) => (At(x, y, z) & 1UL << (int)kind) != 0;

        // The shaped pieces of a tile. What no living mob sees (a cable under its floor) is not in a client's plan either.
        private ulong At(int x, int y, int z)
        {
            if (_seen.TryGetValue((x, y, z), out ulong kinds))
                return kinds;
            if (MapView.TurfAt(_world, x, y, z) is { } cell)
                foreach (atom thing in cell.dm_held)
                    if (IsSeen(thing) && !IsFlipped(thing) && PropKinds.Classify(PathOf(thing), StateOf(thing)) is var kind && kind != RenderKind.Billboard && !(kind == RenderKind.FalseWall && PropKinds.IsMembrane(PathOf(thing))))
                        kinds |= 1UL << (int)kind;
            _seen[(x, y, z)] = kinds;
            return kinds;
        }

        private bool Border(int x, int y, int z, byte face)
            => MapView.TurfAt(_world, x, y, z) is { } cell && cell.dm_held.Any(t => IsSeen(t) && PropKinds.Classify(PathOf(t), StateOf(t)) == RenderKind.DirectionalWindow
                && ChunkPlanner.BorderFace(PlanOf((atom_movable)t)) == face);

        private bool IsDoor(int x, int y, int z) => Holds(x, y, z, RenderKind.Airlock) || Holds(x, y, z, RenderKind.PodDoor) || Holds(x, y, z, RenderKind.Firelock);

        private CellClass Classify(int x, int y, int z)
        {
            if (MapView.TurfAt(_world, x, y, z) is not { } cell)
                return CellClass.Void;
            if (Closed(x, y, z) || Holds(x, y, z, RenderKind.FullWindow) || Holds(x, y, z, RenderKind.Grille) || IsDoor(x, y, z) || LocomotionSeam.IsSolidByFixed(_world, x, y, z))
                return CellClass.Blocking;
            return KindOf(cell) == TurfKind.Open ? CellClass.Open : CellClass.Void;
        }

        // The way a door stands: by its neighbours, and where they leave it open by the doors it stands in a row with (DoorAxis.ResolveAll, which the client asks
        // for the whole map at once; doors that do not touch say nothing to each other).
        private byte DoorFace(int x, int y, int z)
        {
            if (!IsDoor(x, y, z))
                return 0;
            if (Probe.OverOpenSpace(x, y, z) && DoorFace(x, y, z - 1) is var under && under != 0)
                return under;
            byte near = DoorAxis.Near(x, y, z, Classify);
            if (near != 0)
                return near;
            var row = new HashSet<(int X, int Y, int Z)> { (x, y, z) };
            var next = new Queue<(int X, int Y, int Z)>(row);
            while (next.TryDequeue(out (int X, int Y, int Z) at))
                foreach ((int dx, int dy) in Sides)
                    if (IsDoor(at.X + dx, at.Y + dy, z) && row.Add((at.X + dx, at.Y + dy, z)))
                        next.Enqueue((at.X + dx, at.Y + dy, z));
            return DoorAxis.ResolveAll(row, Classify)[(x, y, z)];
        }
    }

    private static readonly ImmutableArray<(int Dx, int Dy)> Sides = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    internal static bool IsSeen(atom thing) => thing is atom_movable and not (obj_effect_mapping_helpers or obj_effect_spawner) && thing.invisibility <= Defines.SEE_INVISIBLE_LIVING;

    private static readonly ConcurrentDictionary<Type, string> Paths = new();

    internal static string PathOf(atom thing) => PathOf(thing.GetType());

    /// <summary>The DM path of a type, or of its nearest ancestor that has one (a C#-only subclass, such as a test fixture): what the clients are told, too.</summary>
    public static string PathOf(Type type) => Paths.GetOrAdd(type, static type =>
    {
        for (Type level = type; level != null; level = level.BaseType)
            if (DmTypes.PathOf(level) is { } path)
                return path;
        return "/datum";
    });

    private static string FileOf(object icon) => icon switch
    {
        DmResource resource => resource.Path,
        icon made => made.dm_resource(),
        string { Length: > 0 } path => path,
        _ => null,
    };

    // (an icon object shows its file's state when the thing names none)
    internal static string StateOf(IDmAppearance a) => a.icon_state is { Length: > 0 } state ? state : a.icon is icon { dm_state: { Length: > 0 } own } ? own : null;

    private static byte Dir(float dir) => dir is 1 or 2 or 4 or 5 or 6 or 8 or 9 or 10 ? (byte)dir : (byte)0;

    private static short Short(float value) => float.IsFinite(value) ? (short)Math.Clamp((int)MathF.Round(value), short.MinValue, short.MaxValue) : (short)0;

    private static float[] Wire(object transform)
        => transform is matrix m && !(m.a == 1f && m.b == 0f && m.c == 0f && m.d == 0f && m.e == 1f && m.f == 0f) ? new[] { m.a, m.b, m.c, m.d, m.e, m.f } : null;
}
