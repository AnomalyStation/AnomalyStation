using System;
using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared;

/// <summary>
/// DEVIATION(DV2047): the way of the next shot of the gun in the own hand, from the gun (<see cref="GunStart"/>) to the point under the crosshair: how far that point is, for the server,
/// and what stands in the way, for the mark at the crosshair.
/// </summary>
public static class GunWay
{
    // What is this much before the point is the thing under the crosshair itself (metres).
    private const double Close = 0.1;

    /// <summary>How far along a ray from the own eye the point under the crosshair is, metres: the hit, or the ray's end without one.</summary>
    public static double Far(in PickRay eye, in PickHit point)
    {
        if (!point.IsHit)
            return eye.MaxMetres;
        double east = point.HitEast - eye.OriginEast, north = point.HitNorth - eye.OriginNorth, up = point.HitUp + (point.Z - eye.Z) * TileSpace.LevelHeight - eye.OriginUp;
        return Math.Sqrt(east * east + north * north + up * up);
    }

    /// <summary>
    /// What a shot from the gun meets before it gets to <paramref name="point"/>, <paramref name="far"/> metres along <paramref name="eye"/>; none when its way is free.
    /// <paramref name="picker"/> sees what stops the shot. With something between the eye and the gun the server starts the shot at the eye, so it does here.
    /// </summary>
    public static PickHit Blocked(IWorldPicker picker, in PickRay eye, double far, in PickHit point, long own, bool left)
    {
        double length = Math.Sqrt(eye.DirEast * eye.DirEast + eye.DirNorth * eye.DirNorth + eye.DirUp * eye.DirUp);
        if (length < 1e-9)
            return PickHit.None;
        (double x, double y, double h) = (eye.DirEast / length, eye.DirNorth / length, eye.DirUp / length);
        (double east, double north, double up) = GunStart.FromEye(Math.Atan2(x, y) * 180 / Math.PI, Math.Asin(Math.Clamp(h, -1, 1)) * 180 / Math.PI, far, eye.OriginUp, left);
        double gun = Math.Sqrt(east * east + north * north + up * up);
        if (gun > 0.01 && picker.Pick(eye with { DirEast = east / gun, DirNorth = north / gun, DirUp = up / gun, MaxMetres = gun }, own).IsHit)
            east = north = up = 0;
        (double toEast, double toNorth, double toUp) = (x * far - east, y * far - north, h * far - up);
        double way = Math.Sqrt(toEast * toEast + toNorth * toNorth + toUp * toUp);
        if (way < 2 * Close)
            return PickHit.None;
        PickHit met = picker.Pick(eye with
        {
            OriginEast = eye.OriginEast + east, OriginNorth = eye.OriginNorth + north, OriginUp = eye.OriginUp + up,
            DirEast = toEast / way, DirNorth = toNorth / way, DirUp = toUp / way, MaxMetres = way - Close,
        }, own);
        return met.Id != 0 && met.Id == point.Id ? PickHit.None : met;
    }
}
