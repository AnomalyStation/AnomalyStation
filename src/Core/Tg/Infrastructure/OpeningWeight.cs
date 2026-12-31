using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2063): an opening in a deck weighs nothing where nothing under it has weight, whatever the room around it has. A hole through the whole hull is a part of space
/// this way: one flies up and down through it, and whoever walks into it floats on. A floor with gravity under it gives it its weight back.
/// </summary>
internal static class OpeningWeight
{
    /// <summary>Whether an opening is over something without weight, through any other openings on the way down.</summary>
    internal static bool IsNone(turf_open_openspace opening)
    {
        DmList levels = SSmapping?.z_list;
        for (int z = (int)opening.z; MapView.LinkedBelow(levels, z); z--)
        {
            turf under = MapView.Ask(World.Current, (int)opening.x, (int)opening.y, z - 1);
            if (under is null or turf_open_space)
                return under != null;
            if (under.loc is area place && Dm.truthy(Dm.bitand(place.area_flags, NO_GRAVITY)))
                return true;
            if (under is not turf_open_openspace)
                return Dm.truthy(under.force_no_gravity);
        }
        return false;
    }

    /// <summary>A tile became another one, or a part of another area: it, if it is an opening, and those over it may have lost their weight or got it back.</summary>
    internal static async DmTask Changed(turf tile)
    {
        DmList levels = SSmapping?.z_list;
        if (tile is turf_open_openspace changed)
            await Weigh(changed);
        for (int z = (int)tile.z + 1; MapView.LinkedBelow(levels, z) && MapView.TurfAt(World.Current, (int)tile.x, (int)tile.y, z) is turf_open_openspace over; z++)
            await Weigh(over);
    }

    private static async DmTask Weigh(turf_open_openspace opening)
    {
        float weightless = opening.loc is area_space || IsNone(opening) ? Dm.TRUE : Dm.FALSE;
        if (opening.force_no_gravity == weightless)
            return;
        opening.force_no_gravity = weightless;
        ShapeIndex.Of(World.Current).Reopened(opening);
        foreach (mob_living one in Dm.each<mob_living>(opening.contents))
            await one.refresh_gravity();
        if (weightless == Dm.FALSE)
            foreach (atom_movable thing in Dm.each<atom_movable>(opening.contents))
                await opening.zfall_if_on_turf(thing);
    }

    /// <summary>Whether a creature keeps its way over an opening without weight: by itself, or on what lies in the opening. All others float off there.</summary>
    internal static bool Crosses(turf_open_openspace opening, atom_movable one)
        => HAS_TRAIT(one, TRAIT_MOVE_FLYING) || HAS_TRAIT(one, TRAIT_SPACEWALK) || !Dm.truthy(one.can_z_move(Dm.DOWN, opening, z_move_flags: ZMOVE_ALLOW_ANCHORED));
}
