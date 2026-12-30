using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2005): a thrown item hits the first shape on its way, as a shot does (docs/ai/specs/real-3d.md, section 5.3). tg's thing flies from tile to tile and
/// hits what is dense on the tile it comes to, or what it was thrown at there; here an item flies past a locker beside its way, over a railing and into the back
/// of a chair. Creatures and big things that are thrown keep tg's tiles: they need a free one to come down on.
/// </summary>
internal static class ThrowLine
{
    /// <summary>A point of a thrown thing's way: absolute tile pixels, and the height over its level's floor in the same pixels.</summary>
    internal readonly record struct Point(double X, double Y, double Up);

    // How far beside its middle an item still hits a body (pixels, 0.15 m), and how far on either side of a tile's border a pane stands that is on it.
    private const double Beside = 2.4, PaneDepth = 4;

    /// <summary>Whether a movable is thrown and hits by its way: tg's rules for entering and leaving a tile then leave to it what stands there.</summary>
    internal static bool Decides(atom_movable thing) => thing is obj_item { throwing: not null };

    /// <summary>
    /// The first thing between two points of its way that stops a thrown item. <paramref name="ahead"/>: on the tile it comes to next, whose dense things it falls down
    /// before, so that no item ends inside one.
    /// </summary>
    internal static async DmTask<ShotLine.Met?> First(datum_thrownthing tt, turf cell, Point from, Point to, bool aimed, float rewind, bool ahead)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y, most = Math.Sqrt(dx * dx + dy * dy);
        if (most < 0.01)
            return null;
        World world = World.Current;
        var line = new ShotLine.Line(from.X, from.Y, from.Up, dx / most, dy / most, (to.Up - from.Up) / most, 0);
        if (ahead) // from a little before the border, which a pane at that edge of the next tile stands on
        {
            line = line with { X = line.X - line.Ux * PaneDepth, Y = line.Y - line.Uy * PaneDepth, H = line.H - line.Slope * PaneDepth };
            most += PaneDepth;
        }
        var met = new List<ShotLine.Met>();
        foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At((int)cell.x, (int)cell.y, (int)cell.z))
            if (solid.Thing != tt.thrownthing && (!ahead || Dm.truthy(solid.Thing.density) && !IsOpenTo(solid.Thing, cell, tt.thrownthing)))
                ShotLine.Test(solid, line, ahead && IsPane(solid.Thing) ? Math.Min(most, 2 * PaneDepth) : most, met, thrown: true);
        (int lowest, int highest) = ahead ? (0, -1) : Bodies.LevelsAround(world, (int)cell.z);
        for (int level = lowest; level <= highest; level++)
            foreach (Bodies.Body body in Bodies.Of(world).On(level))
                Test(world, body, (int)cell.z, line, most, rewind, met);
        met.Sort((a, b) => a.At.CompareTo(b.At));
        foreach (ShotLine.Met m in met)
            if (await Stops(tt, m, line, aimed))
                return m;
        return null;
    }

    private static bool IsPane(atom_movable thing) => Dm.truthy(Dm.bitand(thing.flags_1, ON_BORDER_1));

    // Behind the top of a flipped table there is room for an item to come down.
    private static bool IsOpenTo(atom_movable thing, turf cell, atom_movable item) => AtomShapes.IsFlipped(thing) && !Dm.truthy(Dm.bitand(Builtins.get_dir(cell, item), thing.dir));

    private static void Test(World world, in Bodies.Body body, int level, ShotLine.Line line, double most, float rewind, List<ShotLine.Met> met)
    {
        double near = most + 3 * ShotGeometry.PixelsPerTile;
        if (Math.Abs(body.X - line.X) > near || Math.Abs(body.Y - line.Y) > near || body.Thing.dm_loc_raw is not turf)
            return;
        (double x, double y, int z, _, double up) = Bodies.PlaceOf(world, body.Thing);
        if (rewind > 0 && ShotRewind.TryPointAt(world, body.Thing.dm_id, world.Tick - rewind, out double seenX, out double seenY, out int seenZ, out double seenUp)) // where the thrower saw it
            (x, y, z, up) = (seenX, seenY, seenZ, seenUp);
        if (!Bodies.ReachesInto(world, level, x, y, z))
            return;
        line = line with { H = line.H + (level - z) * ShotGeometry.CeilingPixels }; // over the floor of its level
        (bool hit, float at, System.Numerics.Vector3 normal) = (false, (float)most, default);
        foreach (ShapePart part in Reach.Volume(world, body.Thing, (x, y, z, up)))
            for (double aside = -Beside; aside <= Beside; aside += Beside)
            {
                ShotLine.Line beside = line.Shifted(line.Uy * aside, -line.Ux * aside);
                if (part.Hit(beside.From, beside.Way, at, out float t, out System.Numerics.Vector3 face))
                    (hit, at, normal) = (true, t, face);
            }
        if (hit)
            met.Add(new ShotLine.Met(body.Thing, at, normal));
    }

    // Whether what its way met stops the item: tg's rules for a thrown thing, but for what its height says.
    private static async DmTask<bool> Stops(datum_thrownthing tt, ShotLine.Met met, ShotLine.Line line, bool aimed)
    {
        atom_movable item = tt.thrownthing, thing = (atom_movable)met.Thing;
        var thrower = tt.get_thrower() as atom;
        if (thing == thrower || thing == thrower?.loc || thrower is mob_living { buckled: { } seat } && seat == thing)
            return false;
        if (tt.initial_target?.resolve() == thing)
            return true;
        if (thing is mob_living living)
            return living.stat != DEAD && !Dm.truthy(Dm.bitand(item.pass_flags, PASSMOB));
        if (thing is obj_vehicle)
            return true;
        bool flipped = AtomShapes.IsFlipped(thing);
        if (met.Solid.On == tt.starting_turf && !IsPane(thing) && !(flipped && thrower != null)) // what it lay on or in, or its thrower stands at: as in tg, only the tile's edges hold it (and nobody's throw is that of a table's flip)
            return false;
        if (flipped) // DEVIATION(DV2032): its top is in the way from either side
            return !(Dm.truthy(((obj_structure_table)thing).is_transparent) && Dm.truthy(Dm.bitand(item.pass_flags, PASSGLASS)));
        if (!Dm.truthy(thing.density))
            return ShotLine.Holds((obj)thing, PROJECTILE_HIT_THRESHHOLD_LAYER, aimed: false);
        if (Dm.truthy(Dm.bitand(thing.pass_flags_self, LETPASSTHROW))) // tg lets every throw over it: so does its height, and one comes down on its top
            return aimed && thing is not obj_structure_rack && met.Normal.Y < 0.7f
                && !Dm.truthy(Dm.bitand(item.pass_flags, Dm.bitand(thing.pass_flags_self, Dm.bitnot(PASSTABLE | LETPASSTHROW))));
        return !Dm.truthy(await thing.CanPass(item, IsPane(thing) ? thing.dir : ShotLine.SideOf(met.Normal, line.Way)));
    }
}
