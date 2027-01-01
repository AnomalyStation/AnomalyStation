namespace Anomaly.Core.Motion;

public static partial class MotionStep
{
    /// <summary>How far past its own side a body without weight reaches for something to hold on to: 0.65 m, a metre from the middle of a person, in subunits.</summary>
    public const int ArmReach = 83;

    /// <summary>How far over its head and under its feet it reaches: half a metre, in subunits.</summary>
    public const int ArmLift = 64;

    /// <summary>How far under its feet it reaches for a lattice: a metre, in subunits. It pulls itself down to that as it goes along.</summary>
    public const int LatticeReach = MotionMath.SubunitsPerTile / 2;

    /// <summary>How near something has to be to stop a drift by itself: 0.15 m, in subunits.</summary>
    public const int DriftTouch = 19;

    /// <summary>How fast one pulls oneself along by hand, as a share of the walking or running speed.</summary>
    public const float HandPace = 0.5f;

    // A kick along a floor or a ceiling leads at least this steeply off it (its sine; 14 degrees), and one who wants to go more steeply into it than KickInto (30 degrees) cannot kick.
    private const double KickRise = 0.25, KickInto = 0.5;

    // Whoever goes the way of the kick already, this near its speed, does not kick again: with the key held one glides along a ceiling.
    private const double KickGain = 0.75;

    /// <summary>
    /// DEVIATION(DV534): whether a body without weight is near enough to what stands on a tile to hold on to it, by the real distance to its boxes. A lattice is a sheet at the
    /// floor's height. One who <paramref name="drifts"/> stops only at what they all but touch, and at a lattice only once they are over it.
    /// </summary>
    public static bool CanHold(in MotionState state, in MotionParams parameters, WalkTile shape, bool lattice, int tileX, int tileY, bool drifts)
    {
        const int half = MotionMath.SubunitsPerTile / 2;
        int feet = state.Height, head = feet + TallOf(in parameters, state.Posture == Posture.Lying);
        int side = MotionMath.Quantize(parameters.Radius), reach = side + (drifts ? DriftTouch : ArmReach), lift = drifts ? DriftTouch : ArmLift;
        int x = state.X - tileX * MotionMath.SubunitsPerTile, y = state.Y - tileY * MotionMath.SubunitsPerTile;
        if (lattice && feet <= (drifts ? DriftTouch : LatticeReach) && Within(new WalkBox(-half, -half, half, half, 0, 0), x, y, drifts ? 0 : reach, drifts))
            return true;
        if (shape.Boxes.IsEmpty)
            return !lattice && Within(new WalkBox(-half, -half, half, half, 0, 0), x, y, reach, drifts); // (what has no box: the whole of its tile)
        foreach (ref readonly WalkBox box in shape.Boxes)
            if (box.Bottom - head <= lift && (box.Top >= WalkTile.Full || feet - box.Top <= lift) && Within(in box, x, y, reach, drifts))
                return true;
        return false;
    }

    /// <summary>
    /// DEVIATION(DV2051): whether a body without weight that touches a floor with its feet or a ceiling with its head kicks itself off it the way it wants to go. A floor is
    /// nothing to hold on to: the kick is one push, at the full speed of one however short the key was held, and it stops nobody. <paramref name="wish"/> becomes the kick's
    /// way: along the floor it leads off it a little.
    /// </summary>
    public static bool Kicks(in MotionState state, in MotionParams parameters, ICollisionView view, ref MotionInput wish)
    {
        double x = wish.MoveX, y = wish.MoveY, z = wish.MoveZ, flat = Math.Sqrt(x * x + y * y), length = Math.Sqrt(x * x + y * y + z * z);
        if (state.Driver != MotionDriver.ZeroG || parameters.NoClip || !(parameters.InertiaTilesPerTick > 0f) || length == 0)
            return false;
        bool floor = state.Height <= DriftTouch && view.IsFloored(state.TileX, state.TileY, state.Z);
        bool ceiling = state.Height + TallOf(in parameters, state.Posture == Posture.Lying) >= view.LevelHeight - DriftTouch && view.IsCovered(state.TileX, state.TileY, state.Z);
        if (!floor && !ceiling)
            return false;
        double rise = z / length;
        if (floor && ceiling)
            rise = 0; // (no room up or down)
        else
        {
            double off = floor ? rise : -rise;
            if (off < -KickInto)
                return false;
            off = Math.Max(off, KickRise);
            rise = floor ? off : -off;
        }
        double level = flat > 0 ? Math.Sqrt(1 - rise * rise) / flat : 0;
        (x, y, z) = (x * level, y * level, rise);
        if ((x, y, z) == (0, 0, 0)
            || parameters.DriftX * x + parameters.DriftY * y + parameters.DriftZ * z >= KickGain * parameters.InertiaTilesPerTick * MotionMath.SubunitsPerTile * Flow.Unit)
            return false;
        static sbyte Part(double part) => (sbyte)Math.Round(part * MotionInput.MaxMove);
        wish = wish with { MoveX = Part(x), MoveY = Part(y), MoveZ = Part(z) };
        return true;
    }

    // Whether the box is within reach of the point on the floor: an arm goes that far along each axis, so that the wall on either side of a doorway is a hold for who stands before it.
    private static bool Within(in WalkBox box, int x, int y, int reach, bool round)
    {
        int dx = Math.Max(0, Math.Max(box.West - x, x - box.East)), dy = Math.Max(0, Math.Max(box.South - y, y - box.North));
        return round ? dx * dx + dy * dy <= reach * reach : dx <= reach && dy <= reach;
    }
}
