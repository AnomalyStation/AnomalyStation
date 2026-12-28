using Anomaly.Core.DmShim;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1451): tg draws a beam (<c>/datum/beam</c>, beam.dm) on the map plane from its origin's tile to its target's; in first person
/// it is a line in the air, and the client drew every segment at a standing picture's middle, so a beam from a floor light ran a metre
/// over the lamp. Each segment carries the beam's 3D line (the replicated shot line of an effect, protocol version 34): from the height
/// its origin is drawn at to the height its target is drawn at, which the client places the segment's two ends on (EntityLayer
/// ShotPlacement). The heights follow the client's placement: a mob's picture's middle (lower lying), a thing of the floor plane on the
/// floor, a wall lamp at its mount height, an item lying on the floor low, a turf's floor, a wall's middle, anything else a standing
/// picture's middle; a thing in another's contents is drawn with its holder.
/// </summary>
public static class BeamGeometry
{
    /// <summary>The middle of a standing tile-scale picture (a machine, a structure): half a tile, as the client's default beam height.</summary>
    public const float StandingMiddlePixels = 16f;

    /// <summary>Just over the floor: a thing of the floor plane (a floor light, a decal) and a floor turf.</summary>
    public const float FloorPixels = 1f;

    /// <summary>The middle of an item lying on the floor (the client's item scale, 0.5, its picture standing on its lowest row).</summary>
    public const float ItemMiddlePixels = 4f;

    /// <summary>The middle of a lying body.</summary>
    public const float LyingMiddlePixels = 4f;

    /// <summary>The client's <c>WorldScale.LampShare</c>: a wall lamp's centre at this share of the level's height.</summary>
    public const float LampShare = 0.925f;

    /// <summary>The height, tile pixels above its level's floor, at which the client draws <paramref name="end"/>'s middle.</summary>
    public static float HeightOf(atom end)
    {
        atom shown = end;
        while (shown is atom_movable carried && carried.loc is atom_movable holder)
            shown = holder;
        return shown switch
        {
            mob_living living => (living.body_position == LYING_DOWN ? LyingMiddlePixels : ShotGeometry.UnaimedHeightPixels) + (float)Bodies.UpOf(Anomaly.Core.Kernel.World.Current, living),
            turf_closed => ShotGeometry.CeilingPixels / 2f,
            turf => FloorPixels,
            _ when shown.plane <= FLOOR_PLANE => FloorPixels,
            obj_machinery_light => LampShare * ShotGeometry.CeilingPixels,
            obj_item => ItemMiddlePixels,
            _ => StandingMiddlePixels,
        };
    }

    /// <summary>
    /// Marks a segment of a beam from <paramref name="origin"/> to <paramref name="target"/> with the beam's 3D line: its start (absolute tile
    /// pixels, the origin's drawn point as tg's Draw computes it), the origin's height, the rise to the target's height over the beam's
    /// <paramref name="length"/> (pixels) and its heading (<paramref name="angle"/>, degrees clockwise from north).
    /// </summary>
    public static void Mark(obj_effect segment, atom origin, atom target, float originX, float originY, float angle, float length)
    {
        if (segment == null || origin == null || target == null)
            return;
        float from = HeightOf(origin);
        float levels = GlobalProcs.get_turf(target) is turf there && GlobalProcs.get_turf(origin) is turf here ? Dm.num(there.z) - Dm.num(here.z) : 0f;
        float to = HeightOf(target) + levels * ShotGeometry.CeilingPixels;
        segment.dm_shot = true;
        segment.dm_origin_x = originX;
        segment.dm_origin_y = originY;
        segment.dm_origin_h = from;
        segment.dm_slope = length >= 1f ? (to - from) / length : 0f;
        segment.dm_shot_angle = angle;
    }
}
