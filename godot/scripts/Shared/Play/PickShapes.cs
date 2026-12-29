using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using Anomaly.Shapes;

namespace Anomaly.Client.Shared;

// Owner: M4a P7 (client interaction). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// docs/ai/specs/interaction.md 4.1-4.2: the shapes the world pick tests a ray against, in the pick's own frame: metres east, north
// and up from the floor of the level (a tile (x, y) spans east (x - 1) * 2 .. x * 2, north (y - 1) * 2 .. y * 2).

/// <summary>What a <see cref="PickShape"/> is.</summary>
public enum PickShapeKind : byte
{
    /// <summary>A picture on a vertical quad that is turned to the viewer about the vertical axis (a mob, an item, a static prop): the opaque pixel counts.</summary>
    Standing = 0,

    /// <summary>A picture lying flat at a height, its up pointing north (a lying mob).</summary>
    Flat = 1,

    /// <summary>An axis-aligned box (a D113 piece: a door's panels, a window's slab, a table top, a decal's slab).</summary>
    Box = 2,
}

/// <summary>The tile (x, y) a point of the pick's frame is in.</summary>
public static class PickGrid
{
    /// <summary>Metres per tile.</summary>
    public const double Tile = 2.0;

    public static int CellOf(double metres) => (int)Math.Floor(metres / Tile) + 1;

    /// <summary>tg's icon pixel (1 to 32) of a position within a tile: <paramref name="metres"/> from the tile's west or south edge, rounded up.</summary>
    public static byte Pixel(double metresFromEdge) => (byte)Math.Clamp((int)Math.Ceiling(metresFromEdge / Tile * 32.0), 1, 32);

    /// <summary>tg's icon pixel of an absolute coordinate within tile <paramref name="cell"/>.</summary>
    public static byte PixelIn(double metres, int cell) => Pixel(metres - (cell - 1) * Tile);

    /// <summary>
    /// The cell just in front of the face <paramref name="hit"/> struck, a step back along the ray (east, north, up): the cell over a top, the one beside a
    /// side, the one under a ceiling (or under the floor of the level above), a floor's own. Its level may be past the map's (over the top level): the caller checks.
    /// </summary>
    public static (int X, int Y, int Z) InFront(in PickHit hit, double dirEast, double dirNorth, double dirUp, double levelHeight)
    {
        const double back = 0.05;
        double up = hit.HitUp - dirUp * back;
        return (CellOf(hit.HitEast - dirEast * back), CellOf(hit.HitNorth - dirNorth * back), hit.Z + (int)Math.Floor(up / levelHeight));
    }
}

/// <summary>
/// A thing the world pick can hit, made by the renderers' adapters from what they draw (the pick itself stays engine-free):
/// a billboard's picture, a static prop's quad, a piece's box. Mutable so that an adapter keeps one per thing.
/// </summary>
public sealed class PickShape
{
    /// <summary>The entity a hit names.</summary>
    public long EntityId;

    /// <summary>What a hit is (<see cref="PickSurface.Billboard"/>, <see cref="PickSurface.StaticProp"/> or <see cref="PickSurface.Piece"/>).</summary>
    public PickSurface Surface;

    public PickShapeKind Kind;

    // DEVIATION(DV983): a full powder pile takes the underlying floor or fitting even through a transparent sprite pixel.
    public bool CoversFloor, BelowPowder;

    // DV127: dimensions and animation of the mesh in its own plane. Zero depth keeps the original picture tests.
    public double FlatYaw, SpriteDepth, SpriteSway;

    /// <summary>
    /// DEVIATION(DV1721): a lying body's card (Flat with a basis): the picture's right and up in the shaders' frame (x east, y up, z south),
    /// used instead of <see cref="FlatYaw"/>'s when <see cref="LieUp"/> is not zero; <see cref="East"/>, <see cref="North"/> and <see cref="Up"/> are its origin.
    /// </summary>
    public Vec3 LieRight, LieUp;

    private bool HasLieBasis => LieUp.Length > 0.5;
    public Affine SpriteTransform = Affine.Identity;
    public float SpriteOpacity = 1f;
    public bool SpriteBlended;

    // Apply the appearance animation before walking sway, as in the vertex shaders.
    public Affine SpritePlacement
    {
        get
        {
            if (SpriteSway == 0)
                return SpriteTransform;
            double c = Math.Cos(SpriteSway), s = Math.Sin(SpriteSway);
            return SpriteTransform.Then(new Affine(c, -s, 0, s, c, 0));
        }
    }

    /// <summary>The entity's tile (what a hit reports as its cell).</summary>
    public int TileX, TileY, TileZ;

    /// <summary>Standing: the foot centre of the picture's icon square; Flat: the square's centre (east, north) at height <see cref="Up"/>.</summary>
    public double East, North, Up;

    /// <summary>The picture's rectangle in metres around <see cref="East"/>/<see cref="North"/> (<see cref="SpriteRect.Of"/>, <see cref="SpriteRect.OfFlat"/>, <see cref="SpriteRect.AsItem"/>).</summary>
    public SpriteRect Rect;

    /// <summary>The picture (its alpha decides a hit); null: the whole rectangle counts.</summary>
    public Raster Image;

    /// <summary>
    /// Package T, slice T1: a raster of <see cref="Image"/>'s size whose alpha decides a hit instead of the picture's (a mob built from body parts: its
    /// body alone, <see cref="BodyZoneAim.BodyMask"/>); null: the picture's. The picture still is what is drawn and highlighted.
    /// </summary>
    public Raster HitMask;

    /// <summary>Where the atom's own 32 x 32 icon square sits in <see cref="Image"/>, from the lower left (pixels): tg's icon-x and icon-y count from it.</summary>
    public int OriginX, OriginY;

    /// <summary>The box, for <see cref="PickShapeKind.Box"/>.</summary>
    public double MinEast, MinNorth, MinUp, MaxEast, MaxNorth, MaxUp;

    /// <summary>The solid parts of a thing drawn by a 3D model, in its level's frame: the ray must meet one of them, and the box is only their bounds.</summary>
    public IReadOnlyList<ShapePart> Parts;

    /// <summary>
    /// Drawn over its cell's other things (an item on a rack's shelf, tg's item layer over the rack's): a hit on it wins against a nearer hit on a picture or
    /// a model of its own tile that is not so (never a piece: a door, a window), as BYOND gives a click to the top layer's opaque pixel.
    /// </summary>
    public bool OnTop;

    /// <summary>
    /// A 3D model's box (a chair, a table, a machine): it holds more than its model, so any other thing of its tile but a piece that the ray meets (a mob sitting on the
    /// chair, an item on the table) takes the click from it, as BYOND's layers give it to what is drawn over the structure.
    /// </summary>
    public bool Yields;

    /// <summary>A thing lying on the floor's layers (a pipe, a cable, a blood pool): drawn under the tile's objects, so a model's box never yields to it.</summary>
    public bool OnFloor;

    /// <summary>Hung on a wall face of its tile (a sign, a wall console, a lamp): never under a seat of its tile, so a seat around the eye does not keep the click from it.</summary>
    public bool OnWall;

    /// <summary>The height of the level's walls (a box's vertical icon pixels are its share of it).</summary>
    public double WallHeight = 2.0;

    /// <summary>A standing picture that faces the eye fully (an item: tilted back about its feet, its up the camera's up), not turned about the vertical axis only.</summary>
    public bool FacesEye;

    /// <summary>T5a: a standing picture laid out along the view's left (the own body for its own eye, Billboard.FacesBack), not its right.</summary>
    public bool FacesBack;

    /// <summary>How much nearer the eye a picture that faces it is picked (metres along the view): an item's draw-order lift (DepthRank.LayerStep at its layer).</summary>
    public const double FacingLift = 0.05;

    /// <summary>A standing picture.</summary>
    public static PickShape StandingPicture(long id, PickSurface surface, int tileX, int tileY, int z, double east, double north, double up, SpriteRect rect, Raster image, int originX, int originY)
        => new() { EntityId = id, Surface = surface, Kind = PickShapeKind.Standing, TileX = tileX, TileY = tileY, TileZ = z, East = east, North = north, Up = up, Rect = rect, Image = image, OriginX = originX, OriginY = originY };

    public static PickShape FloorDecal(in Placed p, double centreEast, double centreNorth, ComposedRaster flat, string typePath, AppearanceEntry appearance)
    {
        SpriteRect rect = SpriteRect.OfFlat(flat.Image.Width, flat.Image.Height, flat.OriginX, flat.OriginY).Times(p.Scale);
        var shape = FlatPicture(p.EntityId, PickSurface.StaticProp, p.X, p.Y, p.Z, centreEast + p.OffsetX, centreNorth + p.OffsetY,
            p.Height + 0.004, rect, flat.Image, flat.OriginX, flat.OriginY);
        shape.OnFloor = true;
        if (appearance != null)
        {
            shape.CoversFloor = typePath == "/obj/effect/decal/cleanable/powder_pile" && (appearance.AppearanceFlags & (ushort)Anomaly.Core.DmShim.Dm.TILE_BOUND) != 0;
            shape.BelowPowder = Anomaly.Core.Tg.PuddleClicks.BelowPile(FloorLayers.TruePlane(appearance.Plane), appearance.Layer);
        }
        return shape;
    }

    /// <summary>A hand-held item faces the eye on its shelf. A potted plant stands upright at the size and height of its foliage.</summary>
    public static PickShape ShelfPicture(in Placed placed, double east, double north, double shelfUp, WorldLook look, SpriteRect rect, ComposedRaster raster)
    {
        if (placed.Kind == PlacedKind.Resting)
        {
            shelfUp += look.Y;
            rect = rect.Times(placed.Scale);
        }
        var shape = StandingPicture(placed.EntityId, PickSurface.StaticProp, placed.X, placed.Y, placed.Z, east, north, shelfUp,
            rect, raster.Image, raster.OriginX, raster.OriginY);
        shape.OnTop = true;
        shape.FacesEye = placed.Kind == PlacedKind.Item;
        return shape;
    }

    /// <summary>A picture lying flat at height <paramref name="up"/>.</summary>
    public static PickShape FlatPicture(long id, PickSurface surface, int tileX, int tileY, int z, double east, double north, double up, SpriteRect rect, Raster image, int originX, int originY, double yaw = 0, double depth = 0)
        => new() { EntityId = id, Surface = surface, Kind = PickShapeKind.Flat, FlatYaw = yaw, SpriteDepth = depth, TileX = tileX, TileY = tileY, TileZ = z, East = east, North = north, Up = up, Rect = rect, Image = image, OriginX = originX, OriginY = originY };

    /// <summary>A thing drawn by a 3D model: a ray between a chair's legs passes.</summary>
    public static PickShape PartsOf(long id, PickSurface surface, int tileX, int tileY, int z, IReadOnlyList<ShapePart> parts, double wallHeight)
    {
        var (min, max) = (new System.Numerics.Vector3(float.MaxValue), new System.Numerics.Vector3(float.MinValue));
        foreach (ShapePart part in parts)
        {
            (System.Numerics.Vector3 low, System.Numerics.Vector3 high) = part.Bounds();
            (min, max) = (System.Numerics.Vector3.Min(min, low), System.Numerics.Vector3.Max(max, high));
        }
        PickShape shape = BoxOf(id, surface, tileX, tileY, z, min.X, -max.Z, min.Y, max.X, -min.Z, max.Y, wallHeight);
        shape.Parts = parts;
        return shape;
    }

    /// <summary>A box.</summary>
    public static PickShape BoxOf(long id, PickSurface surface, int tileX, int tileY, int z, double minEast, double minNorth, double minUp, double maxEast, double maxNorth, double maxUp, double wallHeight)
        => new() { EntityId = id, Surface = surface, Kind = PickShapeKind.Box, TileX = tileX, TileY = tileY, TileZ = z, MinEast = minEast, MinNorth = minNorth, MinUp = minUp, MaxEast = maxEast, MaxNorth = maxNorth, MaxUp = maxUp, WallHeight = wallHeight };

    /// <summary>
    /// Where <paramref name="ray"/> (a unit direction) first hits the shape within <paramref name="maxT"/>: the distance, the point and tg's icon-x and
    /// icon-y of it. A standing picture is turned to the viewer about the vertical axis (its plane is vertical and square to the ray's ground track).
    /// </summary>
    public bool TryHit(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out byte iconX, out byte iconY)
        => TryHit(ray, maxT, out t, out east, out north, out up, out iconX, out iconY, out _, out _);

    /// <summary>
    /// <see cref="TryHit(in PickRay, double, out double, out double, out double, out double, out byte, out byte)"/>, with the picture's pixel in tg's
    /// icon coordinates before they are clamped into the icon square (<paramref name="pictureX"/>, <paramref name="pictureY"/>: a giant's or a lying
    /// body's picture reaches past it, package T slice T1); a box gives its icon pixel.
    /// </summary>
    public bool TryHit(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out byte iconX, out byte iconY, out int pictureX, out int pictureY)
    {
        if (Kind != PickShapeKind.Standing && Kind != PickShapeKind.Flat)
        {
            bool box = Parts != null ? HitParts(ray, maxT, out t, out east, out north, out up, out iconX, out iconY) : HitBox(ray, maxT, out t, out east, out north, out up, out iconX, out iconY);
            (pictureX, pictureY) = (iconX, iconY);
            return box;
        }
        bool hit = SpriteDepth > 0
            ? HitSpriteVolume(ray, maxT, out t, out east, out north, out up, out pictureX, out pictureY)
            : Kind == PickShapeKind.Standing
            ? HitStanding(ray, maxT, out t, out east, out north, out up, out pictureX, out pictureY)
            : HitFlat(ray, maxT, out t, out east, out north, out up, out pictureX, out pictureY);
        iconX = hit ? (byte)Math.Clamp(pictureX, 1, 32) : (byte)0;
        iconY = hit ? (byte)Math.Clamp(pictureY, 1, 32) : (byte)0;
        return hit;
    }

    private bool HitStanding(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out int pictureX, out int pictureY)
    {
        t = 0;
        east = north = up = 0;
        pictureX = pictureY = 0;
        if (FacesEye)
        {
            // An item faces the eye: its plane is square to the camera's forward f (the ray's view; none: the ray itself, through the screen's middle),
            // its x along the camera's right r on the ground (the ray's; none: square to f's ground track), its up the camera's: back x right, as the shader's.
            bool view = ray.ViewEast != 0 || ray.ViewNorth != 0 || ray.ViewUp != 0;
            double fe = view ? ray.ViewEast : ray.DirEast, fn = view ? ray.ViewNorth : ray.DirNorth, fu = view ? ray.ViewUp : ray.DirUp;
            bool given = ray.RightEast != 0 || ray.RightNorth != 0;
            double re = given ? ray.RightEast : fn, rn = given ? ray.RightNorth : -fe, hr = Math.Sqrt(re * re + rn * rn);
            double facing = ray.DirEast * fe + ray.DirNorth * fn + ray.DirUp * fu;
            if (hr < 1e-9 || facing < 1e-9)
                return false;
            (re, rn) = (re / hr, rn / hr);
            // back x right in Godot's frame (x east, y up, z south), back = -f, right = (re, 0, -rn), read back as east, north, up; past straight down
            // (slice T5a) it would point into the floor, and the picture lies flat on it instead, as the shader draws it
            double ue = fu * rn, un = -fu * re, uu = Math.Max(fn * re - fe * rn, 0), hu = Math.Sqrt(ue * ue + un * un + uu * uu);
            if (hu < 1e-9)
                return false;
            // the picture's plane holds the right and that up: its normal is their cross product (the view f itself while the up is not flattened)
            double normalE = rn * uu, normalN = -re * uu, normalU = re * un - rn * ue;
            double across = ray.DirEast * normalE + ray.DirNorth * normalN + ray.DirUp * normalU;
            if (Math.Abs(across) < 1e-9)
                return false;
            // the plane FacingLift nearer the eye, as the shader draws it (depth_order.gdshaderinc's rank): seen straight down (the editor's top view) the
            // picture lies in the floor's plane, and a pick that stops at the floor lost it there
            t = ((East - fe * FacingLift - ray.OriginEast) * normalE + (North - fn * FacingLift - ray.OriginNorth) * normalN
                + (Up - fu * FacingLift - ray.OriginUp) * normalU) / across;
            if (t <= 0 || t > maxT)
                return false;
            east = ray.OriginEast + ray.DirEast * t;
            north = ray.OriginNorth + ray.DirNorth * t;
            up = ray.OriginUp + ray.DirUp * t;
            double de = east - East + fe * FacingLift, dn = north - North + fn * FacingLift, du = up - Up + fu * FacingLift;
            return Inside(de * re + dn * rn, (de * ue + dn * un + du * uu) / hu, out pictureX, out pictureY);
        }
        double cardRight = Math.Sqrt(ray.RightEast * ray.RightEast + ray.RightNorth * ray.RightNorth);
        if (cardRight > 1e-9)
        {
            // T5a: the card as the shader draws it, along the camera's right on the ground (the other way for FacesBack), its plane square to that
            // right. Past straight down the ray's own ground track points back, and a picture laid out along it would be picked mirrored.
            double ce = ray.RightEast / cardRight * (FacesBack ? -1 : 1), cn = ray.RightNorth / cardRight * (FacesBack ? -1 : 1);
            double crossing = ray.DirEast * -cn + ray.DirNorth * ce; // the ray along the plane's normal (-cn, ce)
            if (Math.Abs(crossing) < 1e-9)
                return false;
            t = ((East - ray.OriginEast) * -cn + (North - ray.OriginNorth) * ce) / crossing;
            if (t <= 0 || t > maxT)
                return false;
            east = ray.OriginEast + ray.DirEast * t;
            north = ray.OriginNorth + ray.DirNorth * t;
            up = ray.OriginUp + ray.DirUp * t;
            return Inside((east - East) * ce + (north - North) * cn, up - Up, out pictureX, out pictureY);
        }
        double h = Math.Sqrt(ray.DirEast * ray.DirEast + ray.DirNorth * ray.DirNorth);
        if (h < 1e-9)
            return false;
        // The plane's normal is the ray's ground track; the picture's x runs along the viewer's right, (north, -east) of the track.
        double ne = ray.DirEast / h, nn = ray.DirNorth / h;
        t =((East - ray.OriginEast) * ne + (North - ray.OriginNorth) * nn) / h;
        if (t <= 0 || t > maxT)
            return false;
        east = ray.OriginEast + ray.DirEast * t;
        north = ray.OriginNorth + ray.DirNorth * t;
        up = ray.OriginUp + ray.DirUp * t;
        double u = ((east - East) * nn + (north - North) * -ne) * (FacesBack ? -1 : 1);
        double v = up - Up;
        return Inside(u, v, out pictureX, out pictureY);
    }

    private bool HitFlat(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out int pictureX, out int pictureY)
    {
        t = 0;
        east = north = up = 0;
        pictureX = pictureY = 0;
        if (HasLieBasis)
        {
            Vec3 normal = Cross(LieRight, LieUp);
            var from = new Vec3(ray.OriginEast - East, ray.OriginUp - Up, North - ray.OriginNorth);
            var along = new Vec3(ray.DirEast, ray.DirUp, -ray.DirNorth);
            double facing = along.Dot(normal);
            if (Math.Abs(facing) < 1e-9)
                return false;
            t = -from.Dot(normal) / facing;
            if (t <= 0 || t > maxT)
                return false;
            Vec3 at = from + along * t;
            east = East + at.X;
            up = Up + at.Y;
            north = North - at.Z;
            return Inside(at.Dot(LieRight), at.Dot(LieUp), out pictureX, out pictureY);
        }
        if (Math.Abs(ray.DirUp) < 1e-9)
            return false;
        t = (Up - ray.OriginUp) / ray.DirUp;
        if (t <= 0 || t > maxT)
            return false;
        east = ray.OriginEast + ray.DirEast * t;
        north = ray.OriginNorth + ray.DirNorth * t;
        up = Up;
        double x = east - East, y = north - North;
        double c = Math.Cos(FlatYaw), s = Math.Sin(FlatYaw);
        return Inside(c * x + s * y, c * y - s * x, out pictureX, out pictureY);
    }

    /// <summary>
    /// The picture's own right, up and back (x east, y up, z south) as it is drawn for a camera that looks along <paramref name="ray"/>; false for one that looks straight
    /// along its edge.
    /// </summary>
    public bool TryAxes(in PickRay ray, out Vec3 right, out Vec3 vertical, out Vec3 back)
    {
        right = vertical = back = default;
        if (Kind == PickShapeKind.Flat && HasLieBasis)
        {
            right = LieRight;
            vertical = LieUp;
        }
        else if (Kind == PickShapeKind.Flat)
        {
            double c = Math.Cos(FlatYaw), s = Math.Sin(FlatYaw);
            right = new Vec3(c, 0, -s);
            vertical = new Vec3(-s, 0, -c);
            back = new Vec3(0, 1, 0);
            return true;
        }
        else
        {
            right = new Vec3(ray.RightEast, 0, -ray.RightNorth);
            if (right.Length < 1e-9)
                right = new Vec3(ray.DirNorth, 0, ray.DirEast);
            if (right.Length < 1e-9)
                return false;
            right *= 1 / right.Length;
            vertical = new Vec3(0, 1, 0);
            if (FacesEye)
            {
                bool hasView = ray.ViewEast != 0 || ray.ViewNorth != 0 || ray.ViewUp != 0;
                var cameraBack = hasView
                    ? new Vec3(-ray.ViewEast, -ray.ViewUp, ray.ViewNorth)
                    : new Vec3(-ray.DirEast, -ray.DirUp, ray.DirNorth);
                vertical = Cross(cameraBack, right);
                vertical = vertical with { Y = Math.Max(0, vertical.Y) };
                if (vertical.Length < 1e-9)
                    return false;
                vertical *= 1 / vertical.Length;
            }
            if (FacesBack)
                right *= -1;
        }
        back = Cross(right, vertical);
        return true;
    }

    // The mesh lives in its shader's right/up/back frame. Undo the in-plane animation before
    // intersecting the cap and the same exposed source-pixel edges that build the mesh.
    private bool HitSpriteVolume(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out int pictureX, out int pictureY)
    {
        t = east = north = up = 0;
        pictureX = pictureY = 0;
        if (Image == null || SpriteOpacity * 255 < BillboardMath.PickAlpha || !SpritePlacement.TryInvert(out Affine inverse) || !TryAxes(in ray, out Vec3 right, out Vec3 vertical, out Vec3 back))
            return false;

        var origin = new Vec3(ray.OriginEast - East, ray.OriginUp - Up, North - ray.OriginNorth);
        var direction = new Vec3(ray.DirEast, ray.DirUp, -ray.DirNorth);
        (double u, double v) = inverse.Apply(origin.Dot(right), origin.Dot(vertical));
        double du = inverse.A * direction.Dot(right) + inverse.B * direction.Dot(vertical);
        double dv = inverse.D * direction.Dot(right) + inverse.E * direction.Dot(vertical);
        double w = origin.Dot(back), dw = direction.Dot(back);
        // Most rays miss the entire picture. Reject them before walking the source pixel boundaries.
        double enter = 0, leave = maxT;
        if (!Clip(w, dw, 0, SpriteDepth) || !Clip(u, du, Rect.Left, Rect.Right) || !Clip(v, dv, Rect.Bottom, Rect.Top))
            return false;

        bool Clip(double start, double delta, double min, double max)
        {
            if (Math.Abs(delta) < 1e-9)
                return start >= min && start <= max;
            double a = (min - start) / delta, b = (max - start) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            leave = Math.Min(leave, Math.Max(a, b));
            return enter <= leave;
        }

        double best = double.PositiveInfinity;
        int px = 0, py = 0;

        void Check(double at, int edgeX = 0, int edgeY = 0)
        {
            if (at <= 0 || at > maxT || at >= best)
                return;
            bool side = edgeX != 0 || edgeY != 0;
            double depth = w + dw * at;
            if (side && (depth < 0 || depth > SpriteDepth))
                return;

            double inside = side ? at + 1e-7 : at;
            double x = u + du * inside, y = v + dv * inside;
            int col = (int)Math.Floor((x - Rect.Left) / Rect.PixelSize);
            int row = Image.Height - 1 - (int)Math.Floor((y - Rect.Bottom) / Rect.PixelHeight);
            int source = AlphaAt(row, col);
            if (side && (source < BillboardMath.SpriteEdgeAlpha || AlphaAt(row + edgeY, col + edgeX) >= BillboardMath.SpriteEdgeAlpha))
                return;
            int visible = SpriteBlended || SpriteOpacity < 0.999f ? BillboardMath.PickAlpha : BillboardMath.SpriteEdgeAlpha;
            // Only a body mask can supply an absent zone or DV910's narrow gap. Plain transparent pixels stay clear.
            bool bodyReach = !side && source == 0 && (HitMask != null || FacesBack);
            if ((!bodyReach && source * SpriteOpacity < visible) || !Inside(x, y, out int iconX, out int iconY))
                return;
            (best, px, py) = (at, iconX, iconY);
        }

        if (Math.Abs(dw) > 1e-9)
            Check(((dw < 0 ? SpriteDepth : 0) - w) / dw);
        if (double.IsPositiveInfinity(best))
        {
            if (Math.Abs(du) > 1e-9)
                for (int col = 0; col <= Image.Width; col++)
                    Check((Rect.Left + col * Rect.PixelSize - u) / du, edgeX: -Math.Sign(du));
            if (Math.Abs(dv) > 1e-9)
                for (int row = 0; row <= Image.Height; row++)
                    Check((Rect.Bottom + row * Rect.PixelHeight - v) / dv, edgeY: Math.Sign(dv));
        }
        if (double.IsPositiveInfinity(best))
            return false;
        t = best;
        east = ray.OriginEast + ray.DirEast * t;
        north = ray.OriginNorth + ray.DirNorth * t;
        up = ray.OriginUp + ray.DirUp * t;
        (pictureX, pictureY) = (px, py);
        return true;
    }

    private int AlphaAt(int row, int col)
        => row >= 0 && row < Image.Height && col >= 0 && col < Image.Width ? Image.Pixels[(row * Image.Width + col) * 4 + 3] : 0;

    private static Vec3 Cross(Vec3 a, Vec3 b)
        => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    // (u, v) in metres in the picture's own frame: the rectangle and the picture's opaque pixel decide, and tg's pixel within the icon square follows.
    private bool Inside(double u, double v, out int pictureX, out int pictureY)
    {
        pictureX = pictureY = 0;
        if (u < Rect.Left || u >= Rect.Right || v < Rect.Bottom || v >= Rect.Top)
            return false;
        double pixel = Rect.PixelSize, pixelHeight = Rect.PixelHeight;
        Raster test = HitMask ?? Image;
        if (test != null)
        {
            int col = (int)Math.Floor((u - Rect.Left) / pixel);
            int fromBottom = (int)Math.Floor((v - Rect.Bottom) / pixelHeight);
            if (col < 0 || col >= test.Width || fromBottom < 0 || fromBottom >= test.Height)
                return false;
            int row = test.Height - 1 - fromBottom;
            int found = Opaque(test, row, col) ? col : -1;
            // T5b: the own body for its own eye is met on its middle column only, which falls between the legs facing some ways: the
            // nearest opaque pixel of the row within OwnBodyReach takes the look (the left one first when both are as near)
            for (int step = 1; found < 0 && FacesBack && step <= OwnBodyReach; step++)
                found = Opaque(test, row, col - step) ? col - step : Opaque(test, row, col + step) ? col + step : -1;
            // DEVIATION(DV910): a body's narrow gap (between the legs, between an arm and the chest) is part of the body for the crosshair
            if (found < 0 && !FacesBack && HitMask != null)
                found = InGap(test, row, col);
            if (found < 0)
                return false;
            u += (found - col) * pixel;
        }
        // The icon square's lower left corner is OriginX, OriginY pixels in from the rectangle's.
        double squareLeft = Rect.Left + OriginX * pixel, squareBottom = Rect.Bottom + OriginY * pixelHeight;
        pictureX = (int)Math.Floor((u - squareLeft) / pixel) + 1;
        pictureY = (int)Math.Floor((v - squareBottom) / pixelHeight) + 1;
        return true;
    }

    /// <summary>T5b: how many picture pixels to either side a look at the own body (<see cref="FacesBack"/>) on a clear pixel reaches for its nearest opaque one.</summary>
    public const int OwnBodyReach = 2;

    /// <summary>
    /// DV910: how many pixels to either side a crosshair on a clear pixel of a body (<see cref="HitMask"/>) looks for body pixels on both sides of it
    /// in its row: a gap up to twice this less one wide is met on its nearer side.
    /// </summary>
    public const int BodyGapReach = 2;

    // DV910: a clear pixel of the row with body pixels on both sides within BodyGapReach: the nearer one (the left one when both are as near), else -1.
    // First person aims with the screen's middle, which on a mob seen from its front or back is its picture's middle line: tg's human
    // leaves the column left of it clear between the legs, so a crosshair on someone's legs passed between them to the floor behind.
    private static int InGap(Raster test, int row, int col)
    {
        int left = -1, right = -1;
        for (int step = 1; step <= BodyGapReach; step++)
        {
            if (left < 0 && Opaque(test, row, col - step))
                left = col - step;
            if (right < 0 && Opaque(test, row, col + step))
                right = col + step;
        }
        if (left < 0 || right < 0)
            return -1;
        return col - left <= right - col ? left : right;
    }

    private static bool Opaque(Raster test, int row, int col)
        => col >= 0 && col < test.Width && test.Pixels[(row * test.Width + col) * 4 + 3] >= BillboardMath.PickAlpha;

    private bool HitBox(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out byte iconX, out byte iconY)
    {
        t = 0;
        east = north = up = 0;
        iconX = iconY = 0;
        double tMin = 0, tMax = double.MaxValue;
        int axis = -1;
        for (int a = 0; a < 3; a++)
        {
            double o = a == 0 ? ray.OriginEast : a == 1 ? ray.OriginNorth : ray.OriginUp;
            double d = a == 0 ? ray.DirEast : a == 1 ? ray.DirNorth : ray.DirUp;
            double lo = a == 0 ? MinEast : a == 1 ? MinNorth : MinUp;
            double hi = a == 0 ? MaxEast : a == 1 ? MaxNorth : MaxUp;
            if (Math.Abs(d) < 1e-12)
            {
                if (o < lo || o > hi)
                    return false;
                continue;
            }
            double t1 = (lo - o) / d, t2 = (hi - o) / d;
            if (t1 > t2)
                (t1, t2) = (t2, t1);
            if (t1 > tMin)
            {
                tMin = t1;
                axis = a;
            }
            tMax = Math.Min(tMax, t2);
            if (tMin > tMax)
                return false;
        }
        t = tMin;
        if (axis < 0 || tMin <= 1e-6 || t > maxT) // (an eye inside the box looks out of it freely)
            return false;
        east = ray.OriginEast + ray.DirEast * t;
        north = ray.OriginNorth + ray.DirNorth * t;
        up = ray.OriginUp + ray.DirUp * t;
        FacePixel(axis, east, north, up, out iconX, out iconY);
        return true;
    }

    // Where the ray first enters one of the parts (System.Numerics: x east, y up, z south).
    private bool HitParts(in PickRay ray, double maxT, out double t, out double east, out double north, out double up, out byte iconX, out byte iconY)
    {
        var from = new System.Numerics.Vector3((float)ray.OriginEast, (float)ray.OriginUp, (float)-ray.OriginNorth);
        var along = new System.Numerics.Vector3((float)ray.DirEast, (float)ray.DirUp, (float)-ray.DirNorth);
        float nearest = (float)maxT;
        System.Numerics.Vector3 face = default;
        foreach (ShapePart part in Parts)
            if (part.Hit(from, along, nearest, out float at, out System.Numerics.Vector3 normal))
                (nearest, face) = (at, normal);
        t = nearest;
        (east, north, up) = (ray.OriginEast + ray.DirEast * t, ray.OriginNorth + ray.DirNorth * t, ray.OriginUp + ray.DirUp * t);
        System.Numerics.Vector3 size = System.Numerics.Vector3.Abs(face);
        FacePixel(size.Y >= size.X && size.Y >= size.Z ? 2 : size.Z >= size.X ? 1 : 0, east, north, up, out iconX, out iconY);
        return face != default;
    }

    // tg's pixel of the face hit (0: it looks east or west, 1: north or south, 2: up or down): a top or bottom face is the tile-relative point (east is x,
    // north is y); a side face is the position along it and the height.
    private void FacePixel(int axis, double east, double north, double up, out byte iconX, out byte iconY)
    {
        byte height = (byte)Math.Clamp((int)Math.Ceiling(up / WallHeight * 32.0), 1, 32);
        if (axis == 2)
        {
            iconX = PickGrid.PixelIn(east, TileX);
            iconY = PickGrid.PixelIn(north, TileY);
        }
        else if (axis == 1)
        {
            iconX = PickGrid.PixelIn(east, TileX);
            iconY = height;
        }
        else
        {
            iconX = PickGrid.PixelIn(north, TileY);
            iconY = height;
        }
    }
}
