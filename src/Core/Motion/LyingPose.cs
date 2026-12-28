using System;

namespace Anomaly.Core.Motion;

// DEVIATION(DV1721): tg draws a lying mob as its sprite turned a quarter in the screen's plane. In first person that picture is a card, so a
// lying body is drawn as a card laid along the body's own axis on the floor that rolls about that axis toward the viewer: flat seen from
// above, upright seen from the side, so it neither looks paper-flat nor turns with the camera. The client draws it with this pose and the
// server tests a shot against the same card turned toward the shooter, so both use this one engine-free solver.

/// <summary>A point or a direction in metres: east, north and up.</summary>
public readonly record struct LyingVec(double East, double North, double Up)
{
    public static LyingVec operator +(LyingVec a, LyingVec b) => new(a.East + b.East, a.North + b.North, a.Up + b.Up);
    public static LyingVec operator -(LyingVec a, LyingVec b) => new(a.East - b.East, a.North - b.North, a.Up - b.Up);
    public static LyingVec operator *(LyingVec a, double k) => new(a.East * k, a.North * k, a.Up * k);
    public double Dot(LyingVec b) => East * b.East + North * b.North + Up * b.Up;
    public LyingVec Cross(LyingVec b) => new(North * b.Up - Up * b.North, Up * b.East - East * b.Up, East * b.North - North * b.East);
    public double Length => Math.Sqrt(Dot(this));
    public LyingVec Normalized() => Length < 1e-12 ? this : this * (1 / Length);
    public static readonly LyingVec Upward = new(0, 0, 1);
}

/// <summary>Which roll limit a lying mob takes (<see cref="LyingTuning"/>).</summary>
public enum LyingKind : byte
{
    /// <summary>A body with its own side view (tg's human and its species): it stands upright once seen from the side.</summary>
    Humanoid,
    /// <summary>A xenomorph: a big curled picture that only leans a little toward the viewer.</summary>
    Xeno,
    /// <summary>Any other mob: its one lying picture leans toward the viewer up to the other creatures' limit.</summary>
    Other,
}

/// <summary>What <see cref="LyingPose.Solve"/> needs.</summary>
public struct LyingInput
{
    /// <summary>The point under the body's middle (its support's top: the floor, a bed's mattress), metres.</summary>
    public LyingVec Ground;
    /// <summary>The horizontal way the head points (normalized by the solver).</summary>
    public double HeadEast, HeadNorth;
    /// <summary>The viewer's eye (the camera, or a shot's start).</summary>
    public LyingVec Eye;
    /// <summary>Half the drawn body's length along its axis and half its width across it, metres.</summary>
    public double HalfLength, HalfWidth;
    public LyingKind Kind;
    /// <summary>On a bed, a stretcher or a table: its model's tuning (<see cref="LyingTuning.Bed"/>) applies and the body flattens when near.</summary>
    public bool OnBed;
    public string BedModel;
    /// <summary>The crawl's phase (radians, a step every pi) and its strength now (0 still, 1 crawling: <see cref="CrawlSway"/>).</summary>
    public double CrawlPhase, CrawlAmount;
    /// <summary>The last frame's <see cref="LyingFrame.Side"/>, for the hysteresis.</summary>
    public bool WasSide;
    /// <summary>A jolt (a hit, a shove, being carried off) lifts the body's side toward (JoltEast, JoltNorth), by JoltAmount (0 to 1) of LyingTuning.JoltDegrees.</summary>
    public double JoltEast, JoltNorth, JoltAmount;
}

/// <summary>Where the lying card is: its middle, its axis (feet to head) and its face's normal (toward the viewer).</summary>
public readonly record struct LyingFrame(LyingVec Centre, LyingVec Axis, LyingVec Normal, double Roll, bool Side)
{
    /// <summary>The card's direction across the body, in its plane: Normal x Axis.</summary>
    public LyingVec Across => Normal.Cross(Axis);

    /// <summary>The point at the head (<see cref="LyingTuning.HeadShare"/> of the half length ahead of the middle), where a lying player's eye is.</summary>
    public LyingVec Head(double halfLength, double share) => Centre + Axis * (halfLength * share);
}

/// <summary>The lying card's pose (DEVIATION(DV1721)).</summary>
public static class LyingPose
{
    private const double Degree = Math.PI / 180;

    /// <summary>The roll limit (radians) of <paramref name="kind"/>.</summary>
    public static double MaxRoll(LyingKind kind) => (kind switch
    {
        LyingKind.Humanoid => LyingTuning.MaxRollHumanoid,
        LyingKind.Xeno => LyingTuning.MaxRollXeno,
        _ => LyingTuning.MaxRollOther,
    }) * Degree;

    public static LyingFrame Solve(in LyingInput input)
    {
        var head = new LyingVec(input.HeadEast, input.HeadNorth, 0).Normalized();
        if (head.Length < 0.5)
            head = new LyingVec(0, 1, 0);
        LyingVec toEye = input.Eye - input.Ground;
        var flat = new LyingVec(toEye.East, toEye.North, 0);
        double distance = flat.Length;
        var side = new LyingVec(head.North, -head.East, 0); // the head's right
        double sideways = flat.Dot(side);
        // flat seen from straight above, upright seen level from the side
        double roll = toEye.Up <= 0 ? Math.PI / 2 : Math.Atan2(Math.Abs(sideways), toEye.Up);
        double max = MaxRoll(input.Kind);
        roll = Math.Min(roll, max);
        if (input.OnBed || LyingTuning.FlattenOnFloor)
            roll *= Smooth(LyingTuning.FlatNearMetres, LyingTuning.FlatFarMetres, distance);
        double crawl = Math.Clamp(input.CrawlAmount, 0, 1);
        double wave = Math.Sin(input.CrawlPhase) * crawl;
        bool upright = false, standing = false;
        bool snapped = !input.OnBed && LyingTuning.FloorSnap;
        if (snapped)
        {
            // on the floor nothing in between: flat seen from the ends or from above, standing on its side seen from the side
            // its side only seen from the side (the bearing off its axis), from afar and from low; else its back or its front, each held by its hysteresis
            double hold = input.WasSide ? -1 : 1;
            double sideFrom = LyingTuning.FloorSideFromMetres + hold * LyingTuning.FloorSideHysteresisMetres;
            double bearing = Math.Atan2(Math.Abs(sideways), Math.Abs(flat.Dot(head)));
            double elevation = Math.Atan2(Math.Max(toEye.Up, 0), distance);
            double at = (LyingTuning.FloorSideBearingDegrees + hold * LyingTuning.SideHysteresisDegrees) * Degree;
            double highest = (LyingTuning.FloorSideMaxElevationDegrees - hold * LyingTuning.SideHysteresisDegrees) * Degree;
            standing = bearing >= at && distance >= sideFrom && elevation <= highest;
            upright = standing; // (only a humanoid's picture shows its side frame then, DirOf; it alone stands fully upright)
            roll = standing ? (input.Kind == LyingKind.Humanoid ? Math.PI / 2 : max) : 0;
        }
        roll = Math.Clamp(roll + LyingTuning.CrawlRollDegrees * Degree * wave, 0, Math.Max(max, roll));
        if (!snapped && input.Kind == LyingKind.Humanoid)
        {
            double at = (LyingTuning.SideSwitchDegrees + (input.WasSide ? -LyingTuning.SideHysteresisDegrees : LyingTuning.SideHysteresisDegrees)) * Degree;
            upright = roll >= at;
            if (upright && LyingTuning.SnapUpright)
                roll = Math.PI / 2;
        }
        // the far end rises a little seen along the body, so its far half is not foreshortened to nothing
        double along = distance < 1e-6 ? 0 : flat.Dot(head) / distance;
        double raise = LyingTuning.FarRaiseNearDegrees + (LyingTuning.FarRaiseDegrees - LyingTuning.FarRaiseNearDegrees)
            * Smooth(LyingTuning.FarRaiseNearMetres, LyingTuning.FarRaiseFarMetres, distance); // more from afar
        double pitch = standing ? 0 : -Math.Sign(along) * raise * Degree * Math.Pow(Math.Abs(along), LyingTuning.FarRaisePower);
        if (!standing && !input.OnBed)
            pitch += (LyingTuning.CrawlHeadRaiseDegrees * Degree - pitch) * crawl; // crawling, it lifts its head the way it goes
        // a jolt lifts the side it came from: the head or the feet end by the pitch, a flank by a turn about the axis
        double jolt = Math.Clamp(input.JoltAmount, 0, 1) * LyingTuning.JoltDegrees * Degree;
        var joltWay = new LyingVec(input.JoltEast, input.JoltNorth, 0).Normalized();
        double joltRoll = 0;
        if (jolt > 0 && joltWay.Length > 0.5)
        {
            pitch += jolt * joltWay.Dot(head);
            joltRoll = jolt * joltWay.Dot(side);
        }
        double shift = 0, height = LyingTuning.LiftMetres;
        if (input.OnBed)
        {
            BedTuning bed = LyingTuning.Bed(input.BedModel);
            pitch = bed.TiltDegrees * Degree; // the head end up at the pillow
            shift = bed.AlongMetres;
            height = bed.HeightMetres;
        }
        LyingVec toward = side * (sideways < 0 ? -1 : 1);
        LyingVec axis = head * Math.Cos(pitch) + LyingVec.Upward * Math.Sin(pitch);
        LyingVec normal = LyingVec.Upward * Math.Cos(roll) + toward * Math.Sin(roll);
        normal = (normal - axis * normal.Dot(axis)).Normalized();
        if (joltRoll != 0) // turned about the axis so its right side (side) rises by joltRoll
            normal = normal * Math.Cos(joltRoll) - axis.Cross(normal) * Math.Sin(joltRoll);
        // the crawl's sway: the card turns a little in its own plane, as a walking picture tilts (WalkSway)
        double tilt = LyingTuning.CrawlTiltDegrees * Degree * wave;
        if (tilt != 0)
            axis = axis * Math.Cos(tilt) + normal.Cross(axis) * Math.Sin(tilt);
        LyingVec across = normal.Cross(axis);
        // its lowest corner rests on the support, lifted by the tuning
        double rise = height + input.HalfWidth * Math.Abs(across.Up) + input.HalfLength * Math.Abs(axis.Up)
            + LyingTuning.CrawlLiftMetres * Math.Abs(Math.Sin(input.CrawlPhase)) * crawl;
        LyingVec centre = input.Ground + head * shift + LyingVec.Upward * rise;
        return new LyingFrame(centre, axis, normal, roll, upright);
    }

    /// <summary>
    /// The frame a humanoid's card shows (BYOND's dir): its front (south) seen from above when it lies face up, its back (north) when face down, and past the
    /// side switch the side frame whose face (turned by tg's <paramref name="lyingAngle"/>: east's face is the picture's down at 90, its up at 270, west's the other
    /// way) points up for a body face up and down for one face down.
    /// </summary>
    public static byte DirOf(in LyingFrame frame, int lyingAngle, bool faceUp)
    {
        const byte north = 1, south = 2, east = 4, west = 8;
        if (!frame.Side)
            return faceUp ? south : north;
        double upward = frame.Normal.Cross(frame.Axis * (lyingAngle == 270 ? -1 : 1)).Up;
        int faceY = (upward >= 0 ? 1 : -1) * (faceUp ? 1 : -1);
        return (lyingAngle == 270 ? faceY > 0 : faceY < 0) ? east : west;
    }

    private static double Smooth(double from, double to, double x)
    {
        if (to <= from)
            return x >= to ? 1 : 0;
        double t = Math.Clamp((x - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
