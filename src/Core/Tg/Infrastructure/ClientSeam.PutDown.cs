using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV418) D329: the drop key puts the held item down where the crosshair is. tg drops at the feet (the drop_item keybinding,
// dropItemToGround) and places on a table at the clicked pixel (table_place_act); in first person the crosshair names the point: on a
// table in reach it is tg's own placing with that point as the click's pixel, on a free floor in reach the item is put there (tg's
// transfer_item_to_turf with the point's pixel offset, as the table's), into an open crate or locker in reach it goes as by a click on that.
// Past the reach, or on something solid, it is put as far that way as the hand gets and it has room; only where there is no such place, or
// without a crosshair, it is tg's drop at the feet.

public static partial class ClientSeam
{
    /// <summary>
    /// Version 82 (D329): the player puts what the active hand holds down at the crosshair's point on <paramref name="target"/>
    /// (<paramref name="params"/>: a left click's with the camera's aim, <see cref="AimParam"/>). Detached, as BYOND starts a verb.
    /// </summary>
    public static void PutDown(client player, atom target, string @params)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        if (player.mob is not mob_living user || iscyborg(user) || target == null || target.gc_destroyed != null)
        {
            PressKeybinding(player, typeof(datum_keybinding_mob_drop_item));
            return;
        }
        World world = World.Current;
        object caller_usr = world.usr;
        try
        {
            world.usr = user;
            Waiting.Detach(PutDownAt(player, user, target, Dm.params2list(@params)));
        }
        finally
        {
            world.usr = caller_usr;
        }
    }

    private static async DmTask PutDownAt(client player, mob_living user, atom target, DmList modifiers)
    {
        if (user.get_active_held_item() is obj_item item && user.loc is turf && get_turf(target) is turf spot && !HAS_TRAIT(user, TRAIT_HANDS_BLOCKED)
            && TryReadAim(modifiers, out double east, out double north, out double up, out double yaw, out double pitch))
        {
            if ((target as obj_structure_closet ?? (target as atom_movable)?.dm_lies_in) is obj_structure_closet closet && LocomotionSeam.Carries(closet) && Dm.truthy(await closet.Adjacent(user)))
            {
                if (Dm.truthy(await user.transfer_item_to_turf(item, spot)))
                    LocomotionSeam.NoteInto(item, closet, put: true); // DV2024
                return;
            }
            up += (user.z - spot.z) * LevelHeight.Pixels(World.Current); // the eye over the floor it looks at
            // the crosshair's point, and whether a hand gets there; on the floor above, which no ray from below comes down to, the edge nearest to the hand
            bool Reaches(double lift, out int x, out int y)
            {
                Vector3 point = Reach.PointOn(spot, user, 4, lift + 1);
                (x, y) = ((int)((point.X + 1) * 16 - spot.x * FlightArc.PixelsPerTile), (int)((1 - point.Z) * 16 - spot.y * FlightArc.PixelsPerTile));
                if (spot.z <= user.z)
                {
                    if (lift == 0 && pitch >= -1) // (it does not come down to the floor)
                    {
                        (x, y) = (0, 0);
                        return false;
                    }
                    (x, y) = PixelOffsetOn(spot, east, north, up, yaw, pitch, lift);
                    point = ShotGeometry.ToMetres(spot.x * FlightArc.PixelsPerTile + x, spot.y * FlightArc.PixelsPerTile + y, lift + 1);
                }
                return Reach.Touches(user, spot, point);
            }
            // tg's placing on a table, its click's pixel the point on the top
            async DmTask PlaceOn(obj_structure_table top, int x, int y)
            {
                modifiers[ICON_X] = (x + 16).ToString(System.Globalization.CultureInfo.InvariantCulture);
                modifiers[ICON_Y] = (y + 16).ToString(System.Globalization.CultureInfo.InvariantCulture);
                await top.table_place_act(user, item, modifiers);
            }
            obj_structure_table table = Dm.locate<obj_structure_table>(spot);
            if (table != null && !Dm.truthy(table.is_flipped) && Reaches(FlightSeam.TableTopPixels, out int ox, out int oy))
            {
                await PlaceOn(table, ox, oy);
                return;
            }
            if (table == null && !Dm.truthy(spot.density) && Reaches(0, out ox, out oy) && !Dm.truthy(await spot.is_blocked_turf(exclude_mobs: TRUE, source_atom: item)))
            {
                await user.transfer_item_to_turf(item, spot, ox, oy);
                return;
            }
            if (Farthest(user, target, new Vector3((float)east, (float)north, (float)up), yaw, pitch) is ({ } on, var x, var y, var top))
            {
                if (top != null)
                    await PlaceOn(top, x, y);
                else
                    await user.transfer_item_to_turf(item, on, x, y);
                return;
            }
        }
        PressKeybinding(player, typeof(datum_keybinding_mob_drop_item));
    }

    // The place farthest along the crosshair, seen from above, that the hand gets to and where a thing has room, no farther than what the crosshair is on: a tile, the pixels from
    // its middle, and the table that stands there. Not over a hole. The eye is in tile pixels, over the floor of the target's level.
    private static (turf On, int X, int Y, obj_structure_table Top)? Farthest(mob_living user, atom target, Vector3 eye, double yaw, double pitch)
    {
        World world = World.Current;
        const float pixels = ShotGeometry.PixelsPerTile / TileSpace.TileSize;
        (double ux, double uy) = ShotGeometry.Heading(yaw);
        double away = Reach.HandOf(world) * pixels;
        if (pitch < 0)
            away = Math.Min(away, eye.Z / Math.Tan(-pitch * Math.PI / 180)); // (there the crosshair is on the floor)
        Vector3 from = ShotGeometry.ToMetres(eye.X, eye.Y, eye.Z);
        if (target is not turf_open && Reach.PointOf(world, target, null, from, yaw, pitch) is { } met)
            away = Math.Min(away, Vector2.Distance(new Vector2(met.X, met.Z), new Vector2(from.X, from.Z)) * pixels - 3);
        for (; away > 0; away--)
        {
            (double x, double y) = (eye.X + ux * away, eye.Y + uy * away);
            if (MapView.TurfAt(world, Bodies.TileOf(x), Bodies.TileOf(y), (int)user.z) is not { } on || Dm.truthy(on.density) || LocomotionSeam.Seam.Of(world).View.ShapeAt((int)on.x, (int)on.y, (int)on.z).Open)
                continue;
            obj_structure_table table = Dm.locate<obj_structure_table>(on);
            if (table != null && Dm.truthy(table.is_flipped))
                table = null;
            (int ox, int oy) = ((int)Math.Round(x - on.x * ShotGeometry.PixelsPerTile), (int)Math.Round(y - on.y * ShotGeometry.PixelsPerTile));
            if (Reach.Touches(user, on, ShotGeometry.ToMetres(x, y, (table != null ? FlightSeam.TableTopPixels : 0) + 1)) && (table != null || OutputSeam.LiesClear(world, x / ShotGeometry.PixelsPerTile, y / ShotGeometry.PixelsPerTile, (int)on.z)))
                return (on, ox, oy, table);
        }
        return null;
    }

    /// <summary>
    /// Where the crosshair's ray (DV94's aim, east and north in tile pixels) meets the plane <paramref name="lift"/> tile pixels over
    /// <paramref name="spot"/>'s floor, as a pixel offset from the tile's middle (tg's 32 a tile, within half a tile); the middle when the
    /// ray does not come down to it.
    /// </summary>
    internal static (int X, int Y) PixelOffsetOn(turf spot, double east, double north, double up, double yawDegrees, double pitchDegrees, double lift)
    {
        if (pitchDegrees >= -1 || up <= lift)
            return (0, 0);
        double along = (up - lift) / Math.Tan(-pitchDegrees * Math.PI / 180);
        double yaw = yawDegrees * Math.PI / 180;
        double x = east + Math.Sin(yaw) * along - Dm.num(spot.x) * FlightArc.PixelsPerTile;
        double y = north + Math.Cos(yaw) * along - Dm.num(spot.y) * FlightArc.PixelsPerTile;
        const int half = 16; // tg: a table's placing clamps within half an icon
        return ((int)Math.Clamp(Math.Round(x), -half, half), (int)Math.Clamp(Math.Round(y), -half, half));
    }
}
