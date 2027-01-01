using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// How large a body is (docs/ai/specs/real-3d-bodies.md, part B). DEVIATION(DV2030): one rule for everybody. By nature a body is as large as its picture, with whatever makes
// the picture larger, smaller or flat (every such effect sets the matrix). Where the ceiling is too low for it, it is smaller (MotionStep.Fitted): the way it moves, what it
// is in the way of, how it is drawn, what hits it and what reaches it all go by that.
public static partial class LocomotionSeam
{
    /// <summary>The narrowest and the widest body by its picture, tiles (0.2 and 0.9 m): the widest still passes a door.</summary>
    internal const float Narrowest = 0.1f, Widest = 0.45f;

    // The narrowest that an effect makes of one.
    private const float Least = 0.02f;

    // A body's half width as a share of its picture's width, from the front and from the side together: limbs, wings and a tail are in the picture and stop nobody.
    private const float PictureShare = 0.35f;

    // The rows of a person's picture: 29 of the body and one of hair; a monkey has 28. A row is 5 cm, and a picture has 32 of them.
    private const int PersonRows = 30, MonkeyRows = 28, MostRows = 32;

    private const float RowMetres = TileSpace.TileSize / 32f * ShotGeometry.MobScale;

    /// <summary>How large a body is by nature, under an open sky, and what it was measured by.</summary>
    internal struct Build
    {
        /// <summary>Half its width, tiles; 0 before it is measured.</summary>
        internal float Radius;

        /// <summary>Its height over its feet, subunits.</summary>
        internal short Tall;

        /// <summary>Half its width where it was when it last looked for its way (<see cref="WidthHere"/>).</summary>
        internal float Here;

        // Without the matrix: half the width, tiles, and the picture's height, metres. The icon and its state, and whether it lay there or was dead (its picture is another one then).
        internal float Wide, High;
        internal object Icon, State, Matrix;
        internal bool Down;
    }

    // Measures a body when it looks other than it did: another picture, a person built otherwise, another matrix.
    private static void Measure(atom_movable body, ref Build b)
    {
        (float wide, float high) = (b.Wide, b.High);
        if (body is mob_living_carbon_human human)
            (wide, high) = (MotionMath.DefaultRadius, Math.Min(RowsOf(human), MostRows) * RowMetres);
        else
        {
            bool down = body is mob_living living && (DeadBasicLying.Lies(living) || Dm.num(living.stat) == DEAD);
            if (b.Radius == 0f || !Dm.eq(b.Icon, body.icon) || !down && (b.Down || !Dm.eq(b.State, body.icon_state)))
            {
                (b.Icon, b.State, b.Down) = (body.icon, body.icon_state, down);
                (float Wide, float High)? seen = null;
                if (Bodies.ModelOf(body) is { } model)
                    seen = (Math.Clamp(model.Wide / TileSpace.TileSize, Narrowest, Widest), model.High);
                else if (Bodies.PlainOf(body, MotionDir.South) is { Width: > 0f } front && Bodies.PlainOf(body, MotionDir.East) is { Width: > 0f } side)
                    seen = (Math.Clamp(PictureShare * MathF.Sqrt(front.Width * side.Width) / 2f, Narrowest, Widest), front.Height); // (tiles of 2 m)
                if (seen != null || b.Radius == 0f) // (dressed-up people have no picture here: they are a person's size)
                    (wide, high) = seen ?? (MotionMath.DefaultRadius, (body is mob ? MotionStep.BodyHeight : MotionStep.StoopHeight) / 128f);
                if (body is obj_vehicle_sealed_mecha)
                    wide = MotionMath.MechRadius;
                else if (body is mob_living { mob_size: MOB_SIZE_TINY })
                    wide = Narrowest;
            }
        }
        object matrix = ((IDmAppearance)body).transform;
        if (b.Radius > 0f && (wide, high) == (b.Wide, b.High) && ReferenceEquals(matrix, b.Matrix))
            return;
        (b.Wide, b.High, b.Matrix) = (wide, high, matrix);
        (float across, float up) = AtomShapes.SizeOf(matrix as matrix);
        high *= up;
        (b.Radius, b.Tall) = (Math.Clamp(wide * across, Least, Widest), MotionMath.Tall(FlyerHeights.Of(AtomShapes.PathOf(body), AtomShapes.StateOf(body), high) + high)); // (one that hovers is a body from the floor on)
    }

    // tg's height filters (human_update_icons.cs) take rows out of a person's torso and legs, or put some in.
    private static int RowsOf(mob_living_carbon_human human)
    {
        bool monkey = ismonkey(human);
        return (monkey ? MonkeyRows : PersonRows) + (int)human.mob_height switch
        {
            MONKEY_HEIGHT_DWARF => -7,
            MONKEY_HEIGHT_MEDIUM => -6,
            DwarfDefines.HUMAN_HEIGHT_DWARF_DWARFISM => -10,
            HUMAN_HEIGHT_DWARF => monkey ? -2 : -5,
            HUMAN_HEIGHT_SHORTEST => -2,
            HUMAN_HEIGHT_SHORT => -1,
            HUMAN_HEIGHT_TALL => 1,
            HUMAN_HEIGHT_TALLER => 2,
            HUMAN_HEIGHT_TALLEST => 3,
            _ => 0,
        };
    }

    /// <summary>Half a body's width by nature, tiles, after a look at it: every body that moves is looked at each tick, one that rests twice a second.</summary>
    internal static float RadiusOf(Capsule c)
    {
        Measure(c.Mob, ref c.Size);
        return c.Size.Radius;
    }

    // Half a body's width where it is, tiles: in a room too low for it it is narrower, finds a way where it would not elsewhere, and comes nearer to others.
    private static float WidthHere(Seam seam, Capsule c)
    {
        RadiusOf(c);
        return c.Size.Here = MotionStep.Fitted(seam.View, NatureOf(c), c.State.Z, out _).Radius;
    }

    // How large it was at the last look.
    private static ref readonly Build SizeOf(Capsule c)
    {
        if (c.Size.Radius == 0f)
            Measure(c.Mob, ref c.Size);
        return ref c.Size;
    }

    private static ref readonly Build SizeOf(MechCapsule m)
    {
        if (m.Size.Radius == 0f)
            Measure(m.Mech, ref m.Size);
        return ref m.Size;
    }

    private static short TallOf(Capsule c) => SizeOf(c).Tall;

    private static int Subunits(float radius) => MotionMath.Quantize(radius);

    /// <summary>How high a mob, an exosuit or a ridden vehicle is by nature over its feet, subunits; 0 for what has no body (a ghost).</summary>
    public static short BodyTall(World world, long id)
    {
        Seam seam = Seam.Of(world);
        return seam.Capsules.TryGetValue(id, out Capsule c) ? SizeOf(c).Tall : seam.Mechs.TryGetValue(id, out MechCapsule m) ? SizeOf(m).Tall
            : seam.Rides.ContainsKey(id) ? MotionMath.VehicleTall : (short)0;
    }

    /// <summary>How wide a mob's, an exosuit's or a ridden vehicle's body is by nature for others, tiles; 0 for one in nobody's way.</summary>
    public static float BodyRadius(World world, long id)
    {
        Seam seam = Seam.Of(world);
        if (seam.Capsules.TryGetValue(id, out Capsule c))
            return c.LetsTo != long.MaxValue ? OwnRadius(c) : 0f;
        return seam.Mechs.TryGetValue(id, out MechCapsule m) ? SizeOf(m).Radius : seam.Rides.ContainsKey(id) ? MotionMath.VehicleRadius : 0f;
    }

    /// <summary>The half width of a mob's body by nature, tiles, in the way of others or not; a person's for one without a body.</summary>
    internal static float WidthOf(World world, atom_movable mob)
        => Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) ? RadiusOf(c) : MotionMath.DefaultRadius;

    // In this tick: one that lets the others through does so from a tick on that the clients know ahead.
    private static float BodyRadius(World world, Capsule c) => world.Tick >= c.LetsFrom && world.Tick < c.LetsTo ? 0f : OwnRadius(c);

    private static float OwnRadius(Capsule c) => Blocks(c.Mob) ? SizeOf(c).Radius : 0f;

    private static CapsuleObstacle NatureOf(Capsule c) => new(c.Id, c.State.X, c.State.Y, SizeOf(c).Radius, c.State.Height, SizeOf(c).Tall);

    private static CapsuleObstacle NatureOf(MechCapsule m) => new(m.Id, m.State.X, m.State.Y, SizeOf(m).Radius, m.State.Height, SizeOf(m).Tall);

    /// <summary>
    /// A body as large as it is where it is; a person's size for one without a body of its own. <paramref name="nature"/>: its height under an open sky, <paramref name="even"/>:
    /// that as the ceiling makes all of it smaller; one who stands on a table under a ceiling is pressed between the two besides.
    /// </summary>
    internal static CapsuleObstacle BodyAt(World world, atom_movable body, out int nature, out int even)
    {
        Seam seam = Seam.Of(world);
        CapsuleObstacle here = new(0, 0, 0, MotionMath.DefaultRadius);
        int z = 0;
        if (seam.Capsules.TryGetValue(body.dm_id, out Capsule c))
            (here, z) = (NatureOf(c), IsNoClip(c.Mob) ? 0 : c.State.Z); // (one who goes through walls goes through ceilings)
        else if (seam.Mechs.TryGetValue(body.dm_id, out MechCapsule m))
            (here, z) = (NatureOf(m), m.State.Z);
        nature = even = here.Tall;
        return z == 0 ? here : MotionStep.Fitted(seam.View, in here, z, out even);
    }

    /// <summary>
    /// Whether something is over a tile that a high body has to fit under: a ceiling of its own, or the floor of the level above (what is not open space, or has a lattice or a catwalk
    /// over it). The client's <c>ReplicaWorld.IsCovered</c> says the same.
    /// </summary>
    public static bool IsCovered(World world, int x, int y, int z)
        => CeilingSystem.Of(world).At(x, y, z).Exists
            || ShapeIndex.Of(world).LinkedBelow(z + 1) && MapView.TurfAt(world, x, y, z + 1) is { } above
                && (above is not (turf_open_openspace or turf_open_space) || Dm.locate_type(typeof(obj_structure_lattice), above) != null);

    /// <summary>Whether a tile has a floor to touch: its own, or the roof of the level below. The client's <c>ReplicaWorld.IsFloored</c> says the same.</summary>
    public static bool IsFloored(World world, int x, int y, int z)
        => MapView.TurfAt(world, x, y, z) is { } turf && turf is not (turf_open_openspace or turf_open_space)
            || HasRoofUnder(world, x, y, z);

    private static bool HasRoofUnder(World world, int x, int y, int z) => CeilingSystem.Of(world).At(x, y, z - 1).Exists && ShapeIndex.Of(world).LinkedBelow(z);
}
