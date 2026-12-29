using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2018): tg's singularity eats what is within its range once a second. What flew at it in between passed through all of it and came out on the other side, until the next
// pull brought it back. Here it eats what moves into it at that moment; the tiles and what rests on them are eaten in tg's time.

public sealed partial class FlightSeam
{
    private void RunHoles(World world)
    {
        if (GLOB.singularities is not { Count: > 0 } all)
            return;
        foreach (datum_component_singularity hole in Dm.each_cast<datum_component_singularity>(all).ToList())
            if (!QDELETED(hole) && hole.parent is atom_movable { dm_loc_raw: turf on } at and not obj_narsie) // (she reaches far beyond her body, in her own time)
                Swallow(world, hole, at, on);
    }

    // It eats whom it touches and what flies, falls or slides into it: a ball as wide as its picture, on every level it reaches.
    private void Swallow(World world, datum_component_singularity hole, atom_movable at, turf on)
    {
        (double x, double y, _) = PointNow(at, world.Tick);
        double range = Math.Min(Dm.num(hole.consume_range), Dm.num(hole.grav_pull));
        var inside = new List<atom_movable>();
        foreach (int level in LinkedLevels.Around(on, (int)range).Prepend(0))
        {
            int z = (int)on.z + level;
            // (on its own level it is as high as the room)
            bool Touches(double px, double py, double lift)
            {
                double up = level == 0 ? 0 : (level * LevelPixels + lift) / FlightArc.PixelsPerTile;
                return (px - x) * (px - x) + (py - y) * (py - y) + up * up < (range + 0.5) * (range + 0.5);
            }
            foreach (Body body in _bodies.Values)
            {
                (double px, double py, double lift) = body.Arc.At(world.Tick);
                if (body.Arc.Z == z && body.Thing != at && Touches(px, py, lift))
                    inside.Add(body.Thing);
            }
            foreach ((obj thing, double px, double py, int on_z, double lift) in LocomotionSeam.UnderWay(world))
                if (on_z == z && Touches(px, py, lift))
                    inside.Add(thing);
            foreach (Bodies.Body body in Bodies.Of(world).On(z))
                if (Touches(body.X / FlightArc.PixelsPerTile, body.Y / FlightArc.PixelsPerTile, Bodies.PlaceOf(world, body.Thing).Up))
                    inside.Add(body.Thing);
        }
        foreach (atom_movable thing in inside)
            if (!QDELETED(hole) && !QDELETED(thing) && thing.loc is turf)
                hole.consume(hole, thing);
    }
}
