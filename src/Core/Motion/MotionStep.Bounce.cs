using System;

namespace Anomaly.Core.Motion;

// DEVIATION(DV2066): what comes against something at speed where it weighs nothing flies back from it. In tg a drift ends at the first thing in its way.
public static partial class MotionStep
{
    /// <summary>How much of its speed against a surface a body or a thing flies back with.</summary>
    public const double BounceShare = 0.4;

    /// <summary>The slowest that a thing still bounces at, 2 m/s, in subunits a tick; slower ones come to rest where they hit.</summary>
    public const double ThingBounces = 12.8;

    /// <summary>The same for a person, 5 m/s: hands stop whoever is slower, which one is who pushed off from a wall. Who is faster cannot catch hold of anything.</summary>
    public const double BodyBounces = 32;

    // A person flies back at least this fast: out of reach of what they hit within a tick, or their hands would hold them there after all.
    private const double LeastBack = DriftTouch + 1;

    /// <summary>The speed (subunits a tick) that a thing has after it came against something at <paramref name="speed"/>.</summary>
    public static double Bounced(double speed) => Math.Abs(speed) >= ThingBounces ? -speed * BounceShare : 0;

    /// <summary>Whether a body without weight drifts too fast for its hands to hold on to something, by the parameters of its step.</summary>
    public static bool IsTooFastToHold(in MotionParams stepped)
        => Math.Sqrt((double)stepped.DriftX * stepped.DriftX + (double)stepped.DriftY * stepped.DriftY + (double)stepped.DriftZ * stepped.DriftZ) >= BodyBounces * Flow.Unit;

    /// <summary>
    /// Whether a drifting body came against something in its step so hard that it bounces, and what it drifts at then. Not when it got past to one side, round a corner.
    /// </summary>
    public static bool Bounces(in MotionState before, in MotionState after, in MotionParams stepped, int levelHeight, out (short X, short Y, short Z) drift)
    {
        drift = (stepped.DriftX, stepped.DriftY, stepped.DriftZ);
        if (!IsTooFastToHold(in stepped) || before.Driver != MotionDriver.ZeroG || before.Slide.Active || before.Lurch.Active || before.Flow.Active && stepped.Jet.Thrust == 0
            || stepped.NoClip || stepped.Haul != default)
            return false;
        (int flowX, int flowY, int flowZ) = before.Flow.StepOf();
        sbyte partX = before.Fraction.X, partY = before.Fraction.Y, partZ = before.Fraction.Z;
        (int wayX, int wayY, int wayZ) = (Whole(stepped.DriftX, ref partX) + flowX, Whole(stepped.DriftY, ref partY) + flowY, Whole(stepped.DriftZ, ref partZ) + flowZ);
        (int goneX, int goneY, int goneZ) = (after.X - before.X, after.Y - before.Y, after.Height - before.Height + (after.Z - before.Z) * levelHeight);
        static bool Aside(int way, int gone) => Math.Abs(gone) > Math.Abs(way) + 1;
        if (Aside(wayX, goneX) || Aside(wayY, goneY) || Aside(wayZ, goneZ))
            return false;
        bool bounces = false;
        short Left(short own, int way, int gone)
        {
            if (own * way <= 0 || Math.Abs(way) - Math.Sign(way) * gone <= 1)
                return own;
            if (Math.Abs(own) < BodyBounces * Flow.Unit)
                return 0;
            bounces = true;
            return Part(-Math.Sign(own) * Math.Max(Math.Abs(own) * BounceShare, LeastBack * Flow.Unit));
        }
        drift = (Left(drift.X, wayX, goneX), Left(drift.Y, wayY, goneY), Left(drift.Z, wayZ, goneZ));
        return bounces;
    }
}
