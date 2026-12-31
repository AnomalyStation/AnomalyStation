using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// The bodies on the map: living creatures, exosuits and the vehicles one rides (docs/ai/specs/real-3d.md, section 5.1). They stand anywhere on a tile and move
/// between two ticks, so they are in no tile of the <see cref="ShapeIndex"/>: a shot asks for those of its level, and for where each was a tick ago.
/// </summary>
public sealed class Bodies
{
    /// <summary>A body and its middle now and a tick ago, absolute tile pixels (<see cref="Known"/>: it was on this level then, and did not jump).</summary>
    public readonly record struct Body(atom_movable Thing, double X, double Y, double PastX, double PastY, bool Known);

    private static IReadOnlyList<Body> None => [];

    private readonly World _world;
    private readonly Dictionary<int, List<Body>> _levels = new();
    private Dictionary<long, (double X, double Y, int Z)> _now = new(), _past = new();
    private long _tick = -2;
    private int _count;

    private Bodies(World world) => _world = world;

    public static Bodies Of(World world) => world.GetExtension(static w => new Bodies(w));

    /// <summary>The bodies on a level, looked for once a tick (and again when one was made).</summary>
    public IReadOnlyList<Body> On(int z)
    {
        int count = GLOB.mob_living_list.Count + GLOB.mechas_list.Count + ShapeIndex.Of(_world).Rides.Count;
        if (_tick != _world.Tick || _count != count)
            Look(count);
        return _levels.GetValueOrDefault(z) ?? None;
    }

    private void Look(int count)
    {
        if (_tick != _world.Tick)
        {
            (_past, _now) = (_now, _past);
            if (_tick != _world.Tick - 1)
                _past.Clear();
        }
        _now.Clear();
        foreach (List<Body> level in _levels.Values)
            level.Clear();
        foreach (atom_movable thing in All(_world))
        {
            (double x, double y, int z, _, _) = PlaceOf(_world, thing);
            _now[thing.dm_id] = (x, y, z);
            if (!_levels.TryGetValue(z, out List<Body> level))
                _levels[z] = level = new List<Body>();
            const double jump = ShotRewind.JumpTiles * ShotGeometry.PixelsPerTile;
            bool known = _past.TryGetValue(thing.dm_id, out (double X, double Y, int Z) was) && was.Z == z && Math.Abs(was.X - x) <= jump && Math.Abs(was.Y - y) <= jump;
            level.Add(new Body(thing, x, y, was.X, was.Y, known));
        }
        (_tick, _count) = (_world.Tick, count);
    }

    // Every body that stands on a tile (not in a locker, an exosuit or a bag).
    private static IEnumerable<atom_movable> All(World world)
    {
        foreach (DmList list in new[] { GLOB.mob_living_list, GLOB.mechas_list })
            for (int i = 1; i <= list.Count; i++)
                if (list[(float)i] is atom_movable { dm_loc_raw: turf } body)
                    yield return body;
        foreach (long id in ShapeIndex.Of(world).Rides)
            if (world.Objects.TryGet(id, out object known) && known is atom_movable { dm_loc_raw: turf } ride)
                yield return ride;
    }

    /// <summary>
    /// The middle of a body (absolute tile pixels), its level, the way it faces and how high over the level's floor its feet are (tile pixels): its capsule's, else its
    /// tile's, its <c>dir</c>'s and what it stands on. A capsule follows a teleport only when the bodies move next, so one farther than a tile from its mob is not where
    /// the mob is.
    /// </summary>
    internal static (double X, double Y, int Z, byte Yaw, double Up) PlaceOf(World world, atom_movable thing)
    {
        if (LocomotionSeam.TryGetState(world, thing.dm_id, out MotionState state, out _) && thing.dm_loc_raw is turf on
                && state.Z == (int)on.z && Math.Abs(state.TileX - on.x) <= 1 && Math.Abs(state.TileY - on.y) <= 1)
            return (state.X / 8.0, state.Y / 8.0, state.Z, (byte)(state.Yaw >> 8), state.Height / 8.0);
        (double x, double y) = (Dm.num(thing.x) * ShotGeometry.PixelsPerTile, Dm.num(thing.y) * ShotGeometry.PixelsPerTile);
        // (one buckled to a machine gun or a spike stands beside it, not on it)
        double up = thing is mob_living or obj_vehicle && thing.dm_loc_raw is turf tile ? Under(world, tile, x, y, lying: false, out _, (thing as mob_living)?.buckled) : 0;
        return (x, y, (int)Dm.num(thing.z), ShotGeometry.YawOfDir((byte)Dm.num(thing.dir)), up);
    }

    /// <summary>
    /// DEVIATION(DV2020): what a flier leaves behind it (a jetpack's trail, an exosuit's or a bike's flame) hangs where the flier is, not on the floor in the middle of the tile. It
    /// is on the flier's tile or one beside it, on any level; made farther off, it stays where it was made.
    /// </summary>
    internal static void LeaveAt(atom_movable effect, atom flier)
    {
        if (World.CurrentOrNull is not World world || effect?.loc is not turf on || flier is not atom_movable { dm_loc_raw: turf } body || !LocomotionSeam.TryGetState(world, body.dm_id, out _, out _))
            return;
        (double x, double y, int z, _, double up) = PlaceOf(world, body);
        const double tile = ShotGeometry.PixelsPerTile;
        if (Math.Abs(on.x - x / tile) > 2 || Math.Abs(on.y - y / tile) > 2 || Math.Abs(on.z - z) > 1)
            return;
        FlightSeam.Glide(effect, FlightArc.Rest(world.Tick, (float)(x / tile), (float)(y / tile), (int)on.z, (float)Math.Max(0, up + (z - on.z) * ShotGeometry.CeilingPixels)));
    }

    /// <summary>How high over its level's floor (tile pixels) a body is: its feet, a lying one on the bed or the table under it.</summary>
    internal static double UpOf(World world, atom_movable body)
    {
        (double x, double y, int z, _, double up) = PlaceOf(world, body);
        return body is mob_living living && DeadBasicLying.Lies(living)
            ? Math.Max(up, Under(world, MapView.TurfAt(world, TileOf(x), TileOf(y), z), x, y, lying: true, out _)) : up;
    }

    /// <summary>The levels whose bodies a line on a level may meet: one on the stairs reaches into the next, and one seen a moment ago may have left for it.</summary>
    internal static (int From, int To) LevelsAround(World world, int z) => (MapView.LinkedBelow(world, z) ? z - 1 : z, MapView.LinkedBelow(world, z + 1) ? z + 1 : z);

    /// <summary>Whether a body at a point of a level may reach into <paramref name="level"/>: it is on it, or under a hole in its floor.</summary>
    internal static bool ReachesInto(World world, int level, double x, double y, int z)
        => z == level || z == level - 1 && FlightSeam.OpensUp(world, TileOf(x), TileOf(y), z);

    /// <summary>
    /// How high over its level's floor (tile pixels) the thing under an absolute point holds a body, as the client draws it: the stairs' flight, a table or what else one
    /// climbs, for a lying one a bed (<paramref name="bed"/>, null for none).
    /// </summary>
    internal static double Under(World world, turf on, double x, double y, bool lying, out ShapeIndex.Solid bed, atom_movable beside = null)
    {
        bed = null;
        if (on == null)
            return 0;
        if (ShotGeometry.TryFlight(on, x, y, out double flight, out _))
            return flight;
        float top = 0f;
        Vector3 over = ShotGeometry.ToMetres(x, y, 1600);
        foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At((int)on.x, (int)on.y, (int)on.z))
        {
            if (solid.Thing == beside || AtomShapes.IsFlipped(solid.Thing))
                continue;
            bool isBed = solid.Model is { RestOnTop: true } && solid.Hit.Count > 0;
            if (isBed && lying)
                bed = solid;
            // what one stands on is what one can climb: not a fixture on the wall, not a machine as high as the room
            if (!isBed && solid.Kind != RenderKind.Table
                && (lying || !Dm.truthy(solid.Thing.density) || solid.Model is not { FitHeight: not "wall", Rule: not ModelRule.Wall }))
                continue;
            foreach (ShapePart part in solid.Filled)
                if (part.Hit(over, -Vector3.UnitY, 100f - top, out float down, out _))
                    top = 100f - down;
        }
        return top * 16;
    }

    /// <summary>
    /// The pixels a creature or an exosuit is drawn with where it is, seen from a side (<paramref name="dir"/>, the frame shown); null when its icon has none in the table.
    /// </summary>
    internal static BodyPicture PictureOf(atom_movable body, byte dir)
    {
        float scale = ShotGeometry.ScaleOf(body, out float pressed);
        BodyPicture picture = AtomShapes.PictureOf(body, dir, scale, tall: pressed);
        if (picture == null || body is not mob_living { buckled: null } living || DeadBasicLying.Lies(living))
            return picture;
        float hover = FlyerHeights.Of(AtomShapes.PathOf(body), AtomShapes.StateOf(body), picture.Height);
        return hover > 0f ? AtomShapes.PictureOf(body, dir, scale, hover, tall: pressed) : picture;
    }

    /// <summary>The same by nature: under an open sky, on the floor, and without the matrix that makes it larger, smaller or flat.</summary>
    internal static BodyPicture PlainOf(atom_movable body, byte dir) => AtomShapes.PictureOf(body, dir, PlainScaleOf(body), plain: true);

    /// <summary>Whether a model draws a body as it draws a thing: an exosuit or a vehicle that has one, and a few mobs.</summary>
    internal static bool IsModelled(atom_movable body) => body is not mob || PropKinds.IsModelledMob(AtomShapes.PathOf(body));

    private static readonly PlanProbe Alone = new() { IsWall = static (_, _, _) => false };
    private static readonly ModelPose.Surroundings NothingAround = new();

    /// <summary>Half the width and the height, metres, of the model that draws a mob; null for one drawn as a picture.</summary>
    internal static (float Wide, float High)? ModelOf(atom_movable body)
    {
        if (body is not mob || !IsModelled(body))
            return null;
        var parts = new List<ShapePart>();
        if (ThingShapes.Hit(AtomShapes.PlanOf(body), AtomShapes.LookOf(body), false, Alone, NothingAround, parts) != DrawnAs.Model || parts.Count == 0)
            return null;
        (Vector3 low, Vector3 high) = ShapePart.BoundsOf(parts);
        return (MathF.Sqrt((high.X - low.X) * (high.Z - low.Z)) / 2f, high.Y);
    }

    /// <summary>The scale a body's picture has by nature (the tile scale is 1): DV1713, a xenomorph has a height of its own; an exosuit fills its tile.</summary>
    internal static float PlainScaleOf(atom_movable body) => XenoSizes.Scale(AtomShapes.PathOf(body)) ?? (body is mob ? ShotGeometry.MobScale : 1f);

    /// <summary>Half the length and half the width of a body that lies, and how high it is, metres, as large as it is where it lies.</summary>
    internal static (float Length, float Width, float Height) LyingSize(World world, mob_living body)
    {
        LocomotionSeam.BodyAt(world, body, out _, out int even);
        return BodyPicture.LyingSize(even, body is not mob_living_carbon && PictureOf(body, 2) is { } picture ? (picture.Width, picture.Height) : null);
    }

    /// <summary>
    /// The box a body lying at an absolute point fills, along its length (its own x points to the head, its z to the head's right), on what it lies on
    /// (<paramref name="feet"/>: how high its capsule is). A human is drawn as a card that rolls toward the eye; the box is the body it stands for.
    /// </summary>
    internal static ShapePart LyingBox(World world, mob_living body, double x, double y, int z, byte yaw, double feet)
    {
        Rest rest = RestOf(world, body, x, y, z, yaw, feet);
        (float length, float width, float height) = LyingSize(world, body);
        var (e, n) = ((float)rest.HeadEast, (float)rest.HeadNorth);
        var place = new Matrix4x4(
            e, 0f, -n, 0f,
            0f, 1f, 0f, 0f,
            n, 0f, e, 0f,
            (float)(rest.X / 16 - 1), (float)(rest.Up / 16), (float)(1 - rest.Y / 16), 1f);
        static int Units(float metres) => (int)MathF.Round(metres * ShapeBox.UnitsPerMetre);
        return new ShapePart(new PartBoxes([new ShapeBox(-Units(length), 0, -Units(width), Units(length), Units(height), Units(width))]), place);
    }

    /// <summary>
    /// How a body lies: the point under its middle (absolute tile pixels, and over the level's floor), the way its head points (east, north), and the bed's model when it
    /// lies on one (<see cref="OnTop"/>: on a bed or a table). tg's lying pixel offset is not in it: the client lays the body on its own point.
    /// </summary>
    internal readonly record struct Rest(double X, double Y, double Up, double HeadEast, double HeadNorth, bool OnTop, string Bed);

    internal static Rest RestOf(World world, mob_living body, double x, double y, int z, byte yaw, double feet)
    {
        turf on = MapView.TurfAt(world, TileOf(x), TileOf(y), z);
        double up = Under(world, on, x, y, lying: true, out ShapeIndex.Solid bed);
        (double east, double north) = HeadWay(world, body, yaw, bed);
        bool onTop = up > 0 && !ShotGeometry.TryFlight(on, x, y, out _, out _);
        if (bed != null) // one that stands off its tile's middle has the body on it, and a tray slid out has it on its own middle
        {
            Vector3 middle = bed.Hit[0].Place.Translation;
            if (bed.Model.Id is "morgue_tray" or "crematorium_tray")
            {
                (Vector3 low, Vector3 high) = bed.Hit[0].Bounds();
                middle = (low + high) / 2;
            }
            (x, y) = (x + (middle.X + 1) * 16 - bed.On.x * ShotGeometry.PixelsPerTile, y + (1 - middle.Z) * 16 - bed.On.y * ShotGeometry.PixelsPerTile);
        }
        return new Rest(x, y, Math.Max(up, feet), east, north, onTop, bed?.Model.Id);
    }

    /// <summary>The way a lying body's head points, east and north: along the bed it lies on, else the way it fell or crawls (<see cref="LyingFacing"/>).</summary>
    private static (double East, double North) HeadWay(World world, mob_living body, byte yaw, ShapeIndex.Solid bed)
    {
        if (bed != null && HeadEnds.Turn(bed.Model.Id) is float turn)
        {
            Matrix4x4 place = bed.Hit[0].Place;
            double model = Math.Atan2(-place.M13, place.M11) + turn;
            return (-Math.Sin(model), Math.Cos(model));
        }
        return ShotGeometry.Heading((LocomotionSeam.LiesTo(world, body.dm_id) ?? yaw) * 360.0 / 256.0);
    }

    internal static int TileOf(double pixels) => (int)Math.Floor(pixels / ShotGeometry.PixelsPerTile + 0.5);
}
