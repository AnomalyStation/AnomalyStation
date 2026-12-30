using System.Numerics;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public partial class obj_projectile
{
    /// <summary>What its line met, while the shot hits it; null at any other time.</summary>
    internal ShotLine.Met? dm_met;

    // What the line met and went on through (glass, a loose bag, an ally): each thing is asked once.
    internal HashSet<long> dm_passed;

    // The tick the shot last moved in: a body that ran through it between two ticks is looked for once a tick.
    internal long dm_moved_at = -1;

    /// <summary>
    /// DEVIATION(DV2003): the shot meets what is solid inside that thing's tile, where tg's stops on the tile before: what it drops (a bolt, a dart) lies there.
    /// </summary>
    public override object drop_location()
        => dm_met is { Thing: obj { density: not 0f } thing } && thing.loc == loc && ShotLine.Before(this) is { density: 0f } before ? before : base.drop_location();
}

/// <summary>
/// DEVIATION(DV2003): a shot hits the first shape its 3D line meets (docs/ai/specs/real-3d.md, section 5.3). tg's projectile moves from tile to tile and hits what
/// stands on the tile it enters; here every step of a shot's flight looks along the line for the furniture, machines, fixtures, bodies and walls in it, so a shot
/// flies between the legs of a chair, over a table and past a locker beside its way. What a shape is made of still decides as in tg: a laser goes through
/// glass, a grille lets some shots through, a shield stops them all.
/// </summary>
public static class ShotLine
{
    /// <summary>What a line met: how far on (horizontal tile pixels), the face it met, and the body part of a carbon.</summary>
    internal readonly record struct Met(atom Thing, double At, Vector3 Normal, string Zone = null, ShapeIndex.Solid Solid = null);

    /// <summary>A line through a corner of a tile within this many pixels goes through both of its borders at once.</summary>
    internal const float CornerPixels = 0.05f;

    // A pane, a shut door's leaf or an alarm stands at the very edge of the next tile: it is met before the shot is in that tile (pixels).
    private const float Hair = 0.2f;

    // How near its line must come to a picture that has no shape (an item on the floor, a sign) for a shot aimed at it: pixels, half a metre and a metre. The
    // crosshair was on its drawn pixels; the server only checks that the line leads there.
    private const float NearItem = 8f, NearSign = 16f;

    /// <summary>
    /// The first thing that stops the shot on its next <paramref name="most"/> pixels, and through which borders of its tile it leaves it (0, 1 or -1 each). A line
    /// through the very corner leaves by one border, into the free one of the two tiles beside it.
    /// </summary>
    internal static async DmTask<(Met? Met, float ShiftX, float ShiftY)> First(obj_projectile p, float most, float shiftX, float shiftY, bool ends)
    {
        World world = World.Current;
        var here = (turf)p.loc;
        var line = Line.Of(p);
        turf next = shiftX == 0f && shiftY == 0f ? null : locate(here.x + shiftX, here.y + shiftY, here.z);
        var met = new List<Met>();
        foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At((int)here.x, (int)here.y, (int)here.z))
            if (!Passed(p, solid.Thing))
                Test(solid, line, most, met);
        (int from, int to) = Bodies.LevelsAround(world, (int)here.z);
        for (int level = from; level <= to; level++)
            foreach (Bodies.Body body in Bodies.Of(world).On(level))
                Test(world, p, body, line, most, met);
        p.dm_moved_at = world.Tick;
        TestAimedPicture(p, line, most, ends || next is { density: not 0f }, met);
        if (await Nearest(p, met) is { } first)
            return (first, 0f, 0f);
        if (next == null)
            return (null, shiftX, shiftY);
        if (shiftX == 0f || shiftY == 0f)
            return await Beyond(p, line, most, shiftX, shiftY) is { } beyond ? (beyond, 0f, 0f) : (null, shiftX, shiftY);
        // (asked a hair inside each of the two tiles, whose corner alone the line itself touches)
        if (await Beyond(p, line.Shifted(0, -0.1 * shiftY), most, shiftX, 0f) is not { } besideX)
            return (null, shiftX, 0f);
        return await Beyond(p, line.Shifted(-0.1 * shiftX, 0), most, 0f, shiftY) == null ? (null, 0f, shiftY) : (besideX, 0f, 0f);
    }

    /// <summary>The shot hits what its line met, at the point where it met it: the end of this step (<c>entry_x</c>, <c>entry_y</c>).</summary>
    internal static async DmTask Strike(obj_projectile p, Met met)
    {
        turf from = p.loc as turf;
        (float x, float y) = (p.pixel_x, p.pixel_y);
        (p.pixel_x, p.pixel_y) = (Dm.num(p.entry_x), Dm.num(p.entry_y));
        (double metX, double metY) = ShotGeometry.PointOf(p);
        double height = ShotGeometry.HeightAt(p, metX, metY);
        p.dm_met = met;
        if (met.Zone != null && p.dm_aimed)
            p.def_zone = met.Zone;
        await p.Bump(met.Thing);
        p.dm_met = null;
        if (QDELETED(p))
            return;
        Pass(p, met.Thing);
        if (Dm.truthy(p.temporary_unstoppable_movement)) // what it pierced is behind it: the next thing is met by the line again
        {
            p.temporary_unstoppable_movement = FALSE;
            Dm.mask(ref p.movement_type, Dm.bitnot(PHASING));
        }
        // the flight is drawn from where the step began, counted from the tile a hit may have moved the shot to (a reflector's middle)
        if (p.loc is turf now && now.z == from.z && Dm.num(get_dist(now, from)) <= 1)
            (p.pixel_x, p.pixel_y) = (x + (from.x - now.x) * ShotGeometry.PixelsPerTile, y + (from.y - now.y) * ShotGeometry.PixelsPerTile);
        else // a portal: it flies on from there, at the height it had
        {
            (p.pixel_x, p.pixel_y) = (Dm.num(p.entry_x), Dm.num(p.entry_y));
            (metX, metY) = ShotGeometry.PointOf(p);
            (p.dm_origin_x, p.dm_origin_y, p.dm_origin_h) = ((float)metX, (float)metY, (float)height);
        }
    }

    /// <summary>The turf a shot came to its own from.</summary>
    internal static turf Before(obj_projectile p) => get_step(p, Dm.num(angle2dir(Dm.num(p.angle) + 180)));

    /// <summary>The bearing a face looks to (degrees, clockwise from north).</summary>
    internal static float FaceAngle(Vector3 normal) => (float)ShotGeometry.Bearing(normal.X, -normal.Z);

    internal static void Pass(obj_projectile p, atom thing) => (p.dm_passed ??= new HashSet<long>()).Add(thing.dm_id);

    private static bool Passed(obj_projectile p, atom thing) => p.dm_passed?.Contains(thing.dm_id) == true;

    // The nearest of what the line met that stops the shot. What it asked and passed is not asked again.
    private static async DmTask<Met?> Nearest(obj_projectile p, List<Met> met)
    {
        met.Sort((a, b) => Math.Abs(a.At - b.At) > 0.01 ? a.At.CompareTo(b.At)
            : a.Thing == p.original != (b.Thing == p.original) ? (a.Thing == p.original ? -1 : 1) : b.Thing.layer.CompareTo(a.Thing.layer));
        foreach (Met m in met)
        {
            if (await Stops(p, m))
                return m;
            Pass(p, m.Thing);
        }
        return null;
    }

    // What stands at the border the shot leaves its tile by: the wall behind it, or a thing at that edge of the next tile.
    private static async DmTask<Met?> Beyond(obj_projectile p, Line line, float most, float shiftX, float shiftY)
    {
        if (locate(p.x + shiftX, p.y + shiftY, p.z) is not turf next)
            return null;
        if (!Dm.truthy(await next.CanPass(p, get_dir(next, p.loc))))
            return Passed(p, next) ? null : new Met(next, most, new Vector3(-shiftX, 0f, shiftY));
        var met = new List<Met>();
        foreach (ShapeIndex.Solid solid in ShapeIndex.Of(World.Current).At((int)next.x, (int)next.y, (int)next.z))
            if (!Passed(p, solid.Thing))
                Test(solid, line, most + Hair, met);
        return await Nearest(p, met) is { } first ? first with { At = Math.Min(first.At, most) } : null;
    }

    /// <summary>Where a line meets a thing that stands on a tile, if it does. <paramref name="thrown"/>: the way of a thrown item, which does not go between a table's legs.</summary>
    internal static void Test(ShapeIndex.Solid solid, in Line line, double most, List<Met> met, bool thrown = false)
    {
        atom_movable thing = solid.Thing;
        if (solid.Hit.Count > 0)
            Test(thing, thrown ? solid.Filled : solid.Hit, line, most, met, solid);
        else if (!Dm.truthy(thing.density))
            return;
        else if (solid.Picture is { } picture)
        {
            const double pixel = Anomaly.Core.Motion.MotionMath.SubunitsPerTile / (double)ShotGeometry.PixelsPerTile;
            (double at, double right, double up) = (line with { H = line.H - solid.At.Height / pixel }).Across(solid.At.X / pixel + picture.East * 16, solid.At.Y / pixel + picture.North * 16);
            if (at >= 0 && at <= most && picture.Seen((float)(right / 16), (float)(up / 16)))
                met.Add(new Met(thing, at, line.Round(right), Solid: solid));
        }
        else // a force field, a shield wall: all of what it keeps bodies out of
            Test(thing, [new ShapePart(new PartBoxes([.. solid.Walk]), Matrix4x4.Identity)], line, most, met, solid);
    }

    private static void Test(atom_movable thing, IReadOnlyList<ShapePart> parts, in Line line, double most, List<Met> met, ShapeIndex.Solid solid)
    {
        (bool hit, float at, Vector3 normal) = (false, (float)most, default);
        foreach (ShapePart part in parts)
            if (part.Hit(line.From, line.Way, at, out float t, out Vector3 face))
                (hit, at, normal) = (true, t, face);
        if (hit)
            met.Add(new Met(thing, at, normal, Solid: solid));
    }

    private static void Test(World world, obj_projectile p, in Bodies.Body body, Line line, double most, List<Met> met)
    {
        const double near = 4 * ShotGeometry.PixelsPerTile; // a big picture's half, and a step since the bodies were looked for
        double reach = most + (p.dm_rewind > 0 ? 2 * near : near);
        if (Math.Abs(body.X - line.X) > reach || Math.Abs(body.Y - line.Y) > reach || body.Thing.loc is not turf || Passed(p, body.Thing))
            return;
        atom_movable thing = body.Thing;
        (double x, double y, int z, byte yaw, double feet) = ShotGeometry.SeenAt(p, thing);
        (double ahead, double aside, _) = line.Across(x, y);
        if (Math.Abs(aside) > near || ahead > most + near || ahead < -near || !Bodies.ReachesInto(world, (int)p.z, x, y, z))
            return;
        line = line with { H = line.H + (p.z - z) * ShotGeometry.CeilingPixels }; // over the floor of its level
        if (Bodies.IsModelled(thing))
        {
            var parts = new List<ShapePart>();
            if (AtomShapes.Hit(world, thing, parts) != DrawnAs.Picture && parts.Count > 0) // its model stands where the vehicle does, not in its tile's middle
            {
                Test(thing, parts, line.Shifted(thing.x * ShotGeometry.PixelsPerTile - x, thing.y * ShotGeometry.PixelsPerTile - y) with { H = line.H - feet }, most, met, null);
                return;
            }
        }
        bool ranPast = ahead < 0 && p.dm_moved_at != world.Tick && WasAhead(world, p, body, line); // through the shot, since the last tick
        const double offset = 16; // the most a standing picture is drawn beside its body's own point
        if (!ranPast && (ahead > most + offset || ahead < -offset) && !(thing is mob_living down && DeadBasicLying.Lies(down)))
            return;
        (double at, Vector3 normal, string zone) = (0, default, null);
        bool crossed;
        switch (thing is mob_living living ? ShotGeometry.Cross(p, living, out zone, out at, out normal) : ShotGeometry.Crossing.NotApplicable)
        {
            case ShotGeometry.Crossing.Hit:
                (crossed, at) = (true, at - line.Flown);
                break;
            case ShotGeometry.Crossing.Miss:
                (crossed, at) = (false, at - line.Flown);
                break;
            default:
                crossed = CrossesPicture(world, thing, x, y, z, yaw, feet, line, out at, out normal);
                break;
        }
        // DEVIATION(DV96): a homing shot hits the body it homes on where it passes it (its homing offsets put the line beside the drawn body as often as on it)
        if (!crossed && !(thing == p.homing_target && Math.Abs(line.Across(x, y).Right) <= NearSign))
            return;
        if (ranPast)
            at = Math.Max(at, 0);
        if (at >= 0 && at <= most)
            met.Add(new Met(thing, at, normal, zone));
    }

    private static bool WasAhead(World world, obj_projectile p, in Bodies.Body body, in Line line)
    {
        if (ShotRewind.TickOf(p) is double tick && ShotRewind.TryPointAt(world, body.Thing.dm_id, tick, out _, out _, out int z, out _))
            return ShotRewind.TryPointAt(world, body.Thing.dm_id, tick - 1, out double x, out double y, out int then, out _) && then == z && line.Across(x, y).At > 0;
        return body.Known && line.Across(body.PastX, body.PastY).At > 0;
    }

    // A creature or an exosuit without body parts: its drawn pixels, a lying one's box; a man's size when no pixels of it are known.
    private static bool CrossesPicture(World world, atom_movable thing, double x, double y, int z, byte yaw, double feet, in Line line, out double at, out Vector3 normal)
    {
        if (thing is mob_living living && DeadBasicLying.Lies(living) && living.buckled is not mob_living)
        {
            bool hit = Bodies.LyingBox(world, living, x, y, z, yaw, feet).Hit(line.From, line.Way, 1e6f, out float entered, out normal);
            at = hit ? entered : -1;
            return hit;
        }
        BodyPicture picture = Bodies.PictureOf(thing, ShotGeometry.ChooseDir(yaw, x, y, x - line.Ux, y - line.Uy));
        (x, y) = (x + (picture?.East ?? 0f) * 16, y + (picture?.North ?? 0f) * 16);
        (at, double right, double up) = line.Across(x, y);
        up -= feet;
        normal = line.Round(right);
        double size = picture == null ? LocomotionSeam.BodyAt(world, thing, out _, out _).Tall / (double)MotionStep.BodyHeight : 1;
        return picture?.Seen((float)(right / 16), (float)(up / 16)) ?? (Math.Abs(right) <= 5.6 * size && up >= 0 && up <= 28.8 * size);
    }

    // What was aimed at has no shape of its own: an item lying about, a sign, an effect. `ends`: the shot ends on this step, at a floor or a wall.
    private static void TestAimedPicture(obj_projectile p, in Line line, double most, bool ends, List<Met> met)
    {
        if (p.original is not obj thing || thing.loc is not turf on || on.z != p.z || Passed(p, thing)
            || ShapeIndex.Of(World.Current).Find(thing) is { } solid && (solid.Hit.Count > 0 || Dm.truthy(thing.density)))
            return;
        float near = thing is obj_item ? NearItem : NearSign;
        (double x, double y) = (on.x * ShotGeometry.PixelsPerTile + thing.pixel_x, on.y * ShotGeometry.PixelsPerTile + thing.pixel_y);
        (double at, double right, _) = line.Across(x, y);
        if (at < 0 ? Math.Sqrt(at * at + right * right) > near : Math.Abs(right) > near)
            return;
        // the floor or the wall may end the line a little before the middle of a picture lying or hanging there (a sign on the wall's own tile: half a tile)
        if (at <= most || ends && at - most <= near + (on == p.loc ? 0f : NearSign))
            met.Add(new Met(thing, Math.Clamp(at, 0, most), line.Round(0)));
    }

    // Whether what the line met stops the shot.
    private static async DmTask<bool> Stops(obj_projectile p, Met met)
    {
        bool aimed = met.Thing == p.original;
        if (!Dm.truthy(await p.can_hit_target(met.Thing, aimed ? TRUE : FALSE, TRUE, TRUE)))
            return false;
        if (met.Thing is not obj thing)
            return true;
        if (p.original is mob_living { buckled: { } seat } && seat == thing) // nor is the chair of one who is aimed at in it (he is picked through it)
            return false;
        if (Dm.truthy(Dm.bitand(p.movement_type, PHASING)))
            return aimed;
        if (thing is obj_vehicle)
            return true;
        if (!Dm.truthy(thing.density))
            return Holds(thing, p.hit_threshhold, aimed) && (aimed || met.Solid != null && (p.firer is mob || thing.loc != p.starting)); // (a turret's cover)
        if (aimed || met.Solid == null || (met.Solid.Drawn == DrawnAs.Model || met.Solid.Kind == RenderKind.Table) && !AtomShapes.IsFlipped(thing))
            return true;
        // what has no form of its own that says it (a grille, a pane, a force field), and a flipped table, which covers who is behind it: tg's rule for a mover from that side
        float flags = p.pass_flags;
        Dm.mask(ref p.pass_flags, Dm.bitnot(PASSTABLE));
        try
        {
            return !Dm.truthy(await thing.CanPass(p, Dm.truthy(Dm.bitand(thing.flags_1, ON_BORDER_1)) ? thing.dir : SideOf(met.Normal, Line.Of(p).Way)));
        }
        finally
        {
            p.pass_flags = flags;
        }
    }

    /// <summary>
    /// Whether an obj that is not dense stops what flies into its shape: the furniture, the machines and the fixtures do, the things one can pick up only when they were
    /// aimed at.
    /// </summary>
    internal static bool Holds(obj thing, float threshold, bool aimed)
    {
        if (thing is obj_machinery_door) // the ends of an open door's leaves; a leaf drawn shut that lets everything pass is just opening
            return DoorAnimation.OwnSolid(AtomShapes.StateOf(thing)) != true;
        if (thing.layer < threshold) // pipes, vents and what else lies on the floor
            return false;
        return aimed || (thing is obj_structure or obj_machinery || thing is obj_item && Dm.truthy(thing.anchored))
            && thing is not (obj_structure_curtain or obj_structure_plasticflaps or obj_structure_stairs);
    }

    /// <summary>The side of a thing a face looks to; for its top, the side a line along <paramref name="way"/> comes from.</summary>
    internal static float SideOf(Vector3 normal, Vector3 way)
    {
        if (MathF.Abs(normal.X) < 0.1f && MathF.Abs(normal.Z) < 0.1f)
            normal = -way;
        return MathF.Abs(normal.X) > MathF.Abs(normal.Z) ? normal.X > 0f ? EAST : WEST : normal.Z > 0f ? SOUTH : NORTH;
    }

    /// <summary>
    /// A shot's line from where the shot is now: absolute tile pixels east and north, and the height over the level's floor in the same pixels;
    /// <see cref="Flown"/>: how far it is from the start its height is counted from. <see cref="From"/> and <see cref="Way"/> are the same in the frame of the
    /// shapes, in metres, a pixel along the line for each unit of <see cref="Way"/>.
    /// </summary>
    internal readonly record struct Line(double X, double Y, double H, double Ux, double Uy, double Slope, double Flown)
    {
        public static Line Of(obj_projectile p)
        {
            (double x, double y) = ShotGeometry.PointOf(p);
            (double ux, double uy) = ShotGeometry.Heading(Dm.num(p.angle));
            double flown = Math.Sqrt((x - p.dm_origin_x) * (x - p.dm_origin_x) + (y - p.dm_origin_y) * (y - p.dm_origin_y));
            return new Line(x, y, p.dm_origin_h + p.dm_slope * flown, ux, uy, p.dm_slope, flown);
        }

        public Vector3 From => ShotGeometry.ToMetres(X, Y, H);

        public Vector3 Way => new((float)(Ux / 16), (float)(Slope / 16), (float)(-Uy / 16));

        public Line Shifted(double east, double north) => this with { X = X + east, Y = Y + north };

        /// <summary>Where it crosses the upright plane through a point that faces it: how far on, how far to the right of the point and how high.</summary>
        public (double At, double Right, double Up) Across(double x, double y)
        {
            double at = (x - X) * Ux + (y - Y) * Uy;
            return (at, (X + Ux * at - x) * Uy - (Y + Uy * at - y) * Ux, H + Slope * at);
        }

        /// <summary>The way a round body's side faces <paramref name="right"/> pixels right of its middle.</summary>
        public Vector3 Round(double right)
        {
            double r = Math.Max(5.6, Math.Abs(right)), side = right / r, back = Math.Sqrt(1 - side * side);
            return new Vector3((float)(side * Uy - back * Ux), 0f, (float)(side * Ux + back * Uy));
        }
    }
}
