using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;

namespace Anomaly.Core.Tg;

// Where magboots hold their wearer (docs/ai/specs/space-walking.md).
public static partial class LocomotionSeam
{
    /// <summary>
    /// DEVIATION(DV2065): whether magboots hold their wearer on a tile: on tg's ground (not <c>isgroundlessturf</c>), on a lattice or other metal over nothing, and on top of what
    /// fills the level below: its roof, a wall, a grille. A tile of open space that nobody needed yet may have such a top under it too.
    /// </summary>
    internal static bool BootsHold(World world, int x, int y, int z)
        => MapView.TurfAt(world, x, y, z) is { } turf && (!isgroundlessturf(turf) || HasMetal(turf)) || HasRoofUnder(world, x, y, z)
            || ShapeIndex.Of(world).LinkedBelow(z) && (MapView.TurfAt(world, x, y, z - 1) is turf_closed
                || MapView.TurfAt(world, x, y, z) is not turf_open_openspace && HasMetalTop(world, x, y, z - 1)); // (through a hole between two decks one falls)

    /// <summary>The same for where somebody is (inside of a thing they hold, as in tg).</summary>
    internal static bool BootsHold(atom place)
        => place is turf turf ? BootsHold(World.Current, (int)turf.x, (int)turf.y, (int)turf.z) : !isgroundlessturf(place);

    private static bool IsMetal(atom thing) => thing is obj_structure { anchored: not 0, dm_holds_boots: true };

    private static bool HasMetal(turf on)
    {
        foreach (atom thing in on.dm_held)
            if (IsMetal(thing))
                return true;
        return false;
    }

    // Whether something of metal is as high as the level it stands on (a safe is not).
    private static bool HasMetalTop(World world, int x, int y, int z)
    {
        foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At(x, y, z))
            if (IsMetal(solid.Thing))
                foreach (ShapeBox box in solid.Walk)
                    if (box.Y1 >= WalkTile.Full)
                        return true;
        return false;
    }

    /// <summary>Lets the boots take hold or let go: what is under them may have come or gone since their wearer's last move, which is when tg looks. Returns whether they hold.</summary>
    internal static bool CheckBoots(mob_living mob)
    {
        if (!HAS_TRAIT(mob, TRAIT_NEGATES_GRAVITY))
            return false;
        bool hold = BootsHold(mob.loc);
        if (hold != HAS_TRAIT_FROM(mob, TRAIT_IGNORING_GRAVITY, IGNORING_GRAVITY_NEGATION))
            mob.on_negate_gravity();
        return hold;
    }
}

public partial class obj_structure
{
    /// <summary>Whether magboots hold on it: what conducts (a grille), and the metal that tg gives no such flag.</summary>
    public virtual bool dm_holds_boots => ((int)Dm.num(obj_flags) & CONDUCTS_ELECTRICITY) != 0;
}

public partial class obj_structure_lattice
{
    public override bool dm_holds_boots => true;
}

public partial class obj_structure_girder
{
    public override bool dm_holds_boots => true;
}
