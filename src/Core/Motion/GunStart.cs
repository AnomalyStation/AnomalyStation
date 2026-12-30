using System;

namespace Anomaly.Core.Motion;

/// <summary>
/// DEVIATION(DV2047): where the shot of a gun held in a hand begins, beside, below and ahead of the shooter's eye, about where the first person sees the muzzle. The server starts
/// the shot there and the client finds out with it what stands in the gun's way.
/// </summary>
public static class GunStart
{
    /// <summary>The place in the frame of the view, metres.</summary>
    public const double Aside = 0.2, Below = 0.25, Ahead = 0.5;

    // At a target nearer than Near the shot leaves the eye itself, from Full on it leaves the gun: between them it would turn too far from the crosshair's line.
    private const double Near = 0.6, Full = 2.1;

    // The eye of one who stands, metres over the floor. Whoever lies or is small holds the gun that much closer to the eye.
    private const double StandingEye = 1.3;

    /// <summary>
    /// The way from the eye to that place, metres. <paramref name="yaw"/> (clockwise from north) and <paramref name="pitch"/> are the crosshair's, degrees; <paramref name="far"/> is
    /// how far from the eye the thing under it is, <paramref name="up"/> how high the eye is over the floor, both in metres; <paramref name="left"/>: the left hand holds the gun.
    /// </summary>
    public static (double East, double North, double Up) FromEye(double yaw, double pitch, double far, double up, bool left)
    {
        double share = Math.Clamp((far - Near) / (Full - Near), 0, 1) * Math.Clamp(up / StandingEye, 0, 1);
        (double sinY, double cosY) = Math.SinCos(yaw * Math.PI / 180);
        (double sinP, double cosP) = Math.SinCos(pitch * Math.PI / 180);
        double aside = (left ? -Aside : Aside) * share, below = Below * share, ahead = Ahead * share;
        double level = ahead * cosP + below * sinP; // along the ground, the way one looks
        return (aside * cosY + level * sinY, -aside * sinY + level * cosY, ahead * sinP - below * cosP);
    }
}
