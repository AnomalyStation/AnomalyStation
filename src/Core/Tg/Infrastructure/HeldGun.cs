using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2047): the shot of a gun that a player holds starts at the gun and flies to the point under the crosshair. tg's leaves from the middle of the shooter's tile, and
/// from the eye it was drawn flying through what stood beside the shooter without touching it.
/// </summary>
internal static class HeldGun
{
    // One stands this close to another before the gun is in them: a little more than the body is wide (metres).
    private const double Beside = 0.05;

    /// <summary>
    /// Moves the start of a shot from the shooter's eye (tile pixels, <paramref name="up"/> over the floor of the shooter's level) to the gun in their hand, and turns it (degrees) to
    /// the point <paramref name="far"/> metres along the crosshair. Nothing changes when no hand holds the gun, when the client did not say how far that point is (0), or when
    /// something is between the eye and the gun: a wall, a crate or a person right beside the shooter.
    /// </summary>
    internal static void Aim(obj_projectile p, atom source, double far, ref double east, ref double north, ref double up, ref double yaw, ref double pitch)
    {
        const double pixels = ShotGeometry.PixelsPerTile / TileSpace.TileSize;
        if (far <= 0 || source is not mob { loc: turf on } shooter || p.fired_from is not obj_item gun)
            return;
        int hand = (int)Dm.num(shooter.get_held_index_of_item(gun));
        if (hand == 0)
            return;
        (double dx, double dy, double dh) = GunStart.FromEye(yaw, pitch, far, up / pixels, left: IS_LEFT_INDEX(hand));
        (double x, double y, double h) = (east + dx * pixels, north + dy * pixels, up + dh * pixels);
        if (!IsFree(World.Current, shooter, (int)on.z, east, north, up, x, y, h))
            return;
        (double sin, double cos) = Math.SinCos(pitch * Math.PI / 180);
        (double wayX, double wayY) = ShotGeometry.Heading(yaw);
        double toX = east + wayX * cos * far * pixels - x, toY = north + wayY * cos * far * pixels - y, toH = up + sin * far * pixels - h;
        (east, north, up) = (x, y, h);
        yaw = Math.Atan2(toX, toY) * 180 / Math.PI;
        if (yaw < 0)
            yaw += 360;
        pitch = Math.Atan2(toH, Math.Sqrt(toX * toX + toY * toY)) * 180 / Math.PI;
    }

    // Whether nothing at all is between the eye and the gun, less than a tile apart.
    private static bool IsFree(World world, mob shooter, int z, double x, double y, double h, double toX, double toY, double toH)
    {
        double dx = toX - x, dy = toY - y, most = Math.Sqrt(dx * dx + dy * dy);
        if (most < 0.01 || !Reach.Straight(world, shooter, null, z, ShotGeometry.ToMetres(x, y, h), ShotGeometry.ToMetres(toX, toY, toH)))
            return false;
        var line = new ShotLine.Line(x, y, h, dx / most, dy / most, (toH - h) / most, 0);
        double high = ShotGeometry.CeilingPixels;
        const double tile = ShotGeometry.PixelsPerTile, edge = 6; // (what hangs on a wall reaches a little over its tile's border)
        static int Tile(double at) => (int)Math.Floor(at / tile + 0.5);
        var met = new List<ShotLine.Met>();
        for (int over = (int)Math.Floor(Math.Min(h, toH) / high); over <= (int)Math.Floor(Math.Max(h, toH) / high); over++)
            for (int cx = Tile(Math.Min(x, toX) - edge); cx <= Tile(Math.Max(x, toX) + edge); cx++)
                for (int cy = Tile(Math.Min(y, toY) - edge); cy <= Tile(Math.Max(y, toY) + edge); cy++)
                    foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At(cx, cy, z + over))
                        if (solid.Thing != shooter.buckled)
                            ShotLine.Test(solid, line with { H = h - over * high }, most, met);
        if (met.Count > 0)
            return false;
        (int from, int to) = Bodies.LevelsAround(world, z);
        for (int level = from; level <= to; level++)
            foreach (Bodies.Body body in Bodies.Of(world).On(level))
            {
                if (body.Thing == shooter || body.Thing == shooter.buckled || body.Thing.loc is not turf || Math.Abs(body.X - x) > 4 * tile || Math.Abs(body.Y - y) > 4 * tile)
                    continue;
                CapsuleObstacle size = LocomotionSeam.BodyAt(world, body.Thing, out _, out _);
                double along = Math.Clamp((body.X - x) * line.Ux + (body.Y - y) * line.Uy, 0, most), feet = size.Height / 8.0 + (level - z) * high, at = h + line.Slope * along;
                double east = x + line.Ux * along - body.X, north = y + line.Uy * along - body.Y, wide = size.Radius * tile + Beside * tile / TileSpace.TileSize;
                if (east * east + north * north < wide * wide && at > feet && at < feet + size.Tall / 8.0)
                    return false;
            }
        return true;
    }
}
