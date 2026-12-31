using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Where somebody comes to who stops going through walls and floors.
public static partial class LocomotionSeam
{
    private const int StandingEye = (int)(ShotGeometry.StandingEyePixels * MotionMath.SubunitsPerTile / ShotGeometry.PixelsPerTile);
    private const int LyingEye = (int)(ShotGeometry.LyingEyePixels * MotionMath.SubunitsPerTile / ShotGeometry.PixelsPerTile);

    /// <summary>
    /// The tile that somebody who goes through floors is in by their eyes: the one over their own if its floor is between their feet and their eyes, else their own. A wall there
    /// has no room for them.
    /// </summary>
    internal static turf LooksFrom(World world, mob who)
    {
        turf here = get_turf(who);
        if (here == null || !TryGetState(world, who.dm_id, out MotionState state, out _))
            return here;
        ICollisionView view = Seam.Of(world).View;
        (int x, int y, int over) = ((int)here.x, (int)here.y, (int)here.z + 1);
        bool above = state.Height + (state.Posture == Posture.Lying ? LyingEye : StandingEye) > view.LevelHeight
            && view.IsLinkedBelow(over) && !view.ShapeAt(x, y, over).Through && !view.IsSolid(x, y, over);
        return above ? MapView.TurfAt(world, x, y, over) ?? here : here;
    }

    // Flying through the floors one stops with the feet a little under one and the eyes over it: one is where one looks from, and stands on it. Left below, the body would be
    // pressed under that floor, and at the lowest one of a station hang in space.
    private static async DmTask StandWhereItLooks(World world, Seam seam, Capsule c)
    {
        mob_living mob = c.Mob;
        if (Dm.truthy(mob.buckled) || LooksFrom(world, mob) is not { } stand || ReferenceEquals(stand, mob.loc))
            return;
        await mob.forceMove(stand);
        if (QDELETED(mob) || !ReferenceEquals(mob.loc, stand))
            return;
        Follow(seam, c);
        (c.State.Height, c.State.VelH) = (MotionStep.RestHeight(seam.View, c.State.X, c.State.Y, c.State.Z, BodyOf(c), c.State.Posture == Posture.Lying), 0);
    }
}
