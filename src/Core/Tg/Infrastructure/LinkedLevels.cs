using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

// DEVIATION(DV395): the levels of a multi-z stack around a turf, for the blasts and pulls the port makes three-dimensional.

public static class LinkedLevels
{
    /// <summary>
    /// The level offsets (non-zero) of the levels linked to <paramref name="center"/>'s within <paramref name="range"/> of it, nearest first, up before down
    /// (tg's <c>GET_TURF_ABOVE</c> / <c>GET_TURF_BELOW</c>: a level not linked, or another map's, ends the walk).
    /// </summary>
    public static List<int> Around(turf center, int range)
    {
        var offsets = new List<int>();
        if (center == null || range <= 0)
            return offsets;
        World world = World.Current;
        (int x, int y, int z) = ((int)center.x, (int)center.y, (int)center.z);
        bool up = true, down = true;
        for (int d = 1; d <= range; d++)
        {
            up = up && OpenSpace.GoesOn(world, x, y, z + d - 1, 1);
            down = down && OpenSpace.GoesOn(world, x, y, z - d + 1, -1);
            if (up)
                offsets.Add(d);
            if (down)
                offsets.Add(-d);
            if (!up && !down)
                break;
        }
        return offsets;
    }
}
