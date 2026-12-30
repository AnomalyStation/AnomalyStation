using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Shapes;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2004): how far a hand, a weapon and an open window reach, in metres from the eye to the nearest point of a thing, whichever floor it is on
/// (docs/ai/specs/real-3d.md, section 5.2). A hand's reach (tg's next tile) is a setting of the world, and each tile that something reaches further in tg is 2 m more.
/// A hand needs a free line to the thing, past what tg's does not pass: a wall, glass, a shut door, a floor. Built things among themselves keep tg's tiles.
/// </summary>
public static class Reach
{
    /// <summary>How far a hand reaches unless it is set otherwise, and what it can be set to, metres.</summary>
    public const float DefaultHand = OwnBlock.DefaultHandReachCm / 100f, ShortestHand = OwnBlock.MinHandReachCm / 100f, LongestHand = OwnBlock.MaxHandReachCm / 100f;

    /// <summary>As far as tg's screen reaches to each side, 7 tiles: how far one sees and hears, metres.</summary>
    public const float Screen = 7 * TileSpace.TileSize + 1f;

    private sealed class Setting
    {
        public float Hand = DefaultHand;
    }

    /// <summary>The way of a hand that is held over a thing on the floor, metres.</summary>
    private const float OverFloor = 0.05f;

    // A player's own client puts the bodies a few centimetres beside where the server has them.
    private const float Slack = 0.1f;

    /// <summary>How much longer than the straight line an arm's way round the edge of a floor may be for one who does not stand under the hole, metres.</summary>
    private const float Bend = 0.3f;

    /// <summary>How far a hand reaches in a world, metres: the server's <c>hand_reach</c>, which the dev command <c>reach</c> changes while it runs.</summary>
    public static float HandOf(World world) => world.GetExtension(static _ => new Setting()).Hand;

    public static bool IsValidHand(float metres) => metres >= ShortestHand && metres <= LongestHand;

    public static void SetHand(World world, float metres)
        => world.GetExtension(static _ => new Setting()).Hand = IsValidHand(metres) ? metres : throw new ArgumentOutOfRangeException(nameof(metres), metres, "a hand's reach outside its range");

    /// <summary>tg's reach over so many tiles in metres, where a hand's, over one, is <paramref name="hand"/>.</summary>
    public static float Metres(float hand, float tiles) => hand + (tiles - 1f) * TileSpace.TileSize;

    private static float Metres(float tiles) => Metres(HandOf(World.Current), tiles);

    /// <summary>
    /// Whether one of the two reaches the other over so many tiles; null when tg's tiles decide: neither is a body, or one is a creature that goes from tile to tile
    /// and stops on the one beside its target, which may be out of an arm's reach there.
    /// </summary>
    internal static bool? Between(atom a, atom b, float tiles = 1f)
    {
        atom_movable first = BodyOf(a), second = BodyOf(b);
        if (first == null && second == null)
            return null;
        if (first != null && Touches(first, b, tiles) || second != null && Touches(second, a, tiles))
            return true;
        return GoesByTiles(first) || GoesByTiles(second) ? null : false;
    }

    /// <summary>
    /// How far two things are from each other, metres, whatever stands between: from the eye of the one that is a body to the nearest point of the other. For a creature
    /// that goes from tile to tile, and for built things among themselves, no more than tg's tiles are.
    /// </summary>
    internal static float Distance(atom a, atom b)
    {
        atom_movable first = BodyOf(a), second = BodyOf(b);
        float away = float.PositiveInfinity;
        if ((first == null && second == null || GoesByTiles(first) || GoesByTiles(second)) && get_turf(a)?.z == get_turf(b)?.z)
            away = Metres(Math.Max(0f, get_dist(a, b)));
        if (first != null)
            away = Math.Min(away, FromEye(first, b));
        return second != null ? Math.Min(away, FromEye(second, a)) : away;
    }

    /// <summary>Whether two things are as near to each other as so many tiles are, whatever stands between (tg's <c>get_dist(thing, user) &lt;= n</c>).</summary>
    internal static bool IsNear(atom a, atom b, float tiles = 1f) => Distance(a, b) <= Metres(tiles) + Slack;

    /// <summary>Whether a thing is as near as tg's screen reaches.</summary>
    internal static bool IsOnScreen(atom who, atom thing) => Distance(who, thing) <= Screen + Slack;

    /// <summary>How well an open window works for one so far from its thing (tg's 1, 2 and 5 tiles).</summary>
    internal static float WindowAt(mob who, atom_movable thing, bool sight)
    {
        float away = Distance(who, thing);
        if (away > Metres(5) + Slack || sight && !(get_turf(thing)?.z == get_turf(who)?.z ? Dm.@in(thing, view(6, who)) : Between(who, thing, 5f) == true))
            return UI_CLOSE;
        return away <= Metres(1) + Slack ? UI_INTERACTIVE : away <= Metres(2) + Slack ? UI_UPDATE : UI_DISABLED;
    }

    private static float FromEye(atom_movable body, atom target)
    {
        target = Outermost(target);
        if (get_turf(target) is not turf on)
            return float.PositiveInfinity;
        World world = World.Current;
        Vector3 eye = EyeOf(world, body, out int z);
        eye.Y += (z - on.z) * LevelHeight.Of(world).Metres;
        float nearest = float.PositiveInfinity;
        foreach (ShapePart part in Volume(world, target, null))
            nearest = Math.Min(nearest, Vector3.Distance(eye, part.Nearest(eye)));
        return Math.Max(0f, nearest - Wider(world, body));
    }

    // A creature wider than a person cannot come as near and reaches further by the difference, metres.
    private static float Wider(World world, atom_movable body)
        => Math.Max(0f, LocomotionSeam.WidthOf(world, body) - MotionMath.DefaultRadius) * TileSpace.TileSize;

    /// <summary>Whether a hand gets to a point of a level: <paramref name="point"/> in metres east, up from its floor and south.</summary>
    internal static bool Touches(mob_living who, turf on, Vector3 point, float tiles = 1f)
    {
        World world = World.Current;
        if (BodyOf(who) is not { } body)
            return false;
        Vector3 eye = EyeOf(world, body, out int z);
        point.Y += (on.z - z) * LevelHeight.Of(world).Metres;
        float reach = Metres(tiles) + Slack + Wider(world, body);
        return Vector3.Distance(eye, point) <= reach && Clear(world, body, on, z, eye, point, reach);
    }

    /// <summary>The point of a tile nearest to a body, <paramref name="inside"/> tile pixels from its edge at least and <paramref name="up"/> pixels over its floor: metres.</summary>
    internal static Vector3 PointOn(turf cell, mob_living who, double inside, double up)
    {
        (double x, double y, _, _, _) = Bodies.PlaceOf(World.Current, BodyOf(who) ?? who);
        double half = ShotGeometry.PixelsPerTile / 2 - inside, east = cell.x * ShotGeometry.PixelsPerTile, north = cell.y * ShotGeometry.PixelsPerTile;
        return ShotGeometry.ToMetres(Math.Clamp(x, east - half, east + half), Math.Clamp(y, north - half, north + half), up);
    }

    private static bool GoesByTiles(atom_movable body) => body is mob && !LocomotionSeam.TryGetState(World.Current, body.dm_id, out _, out _);

    // What a mob reaches with: itself, or the exosuit or the locker it is in.
    private static atom_movable BodyOf(atom who)
        => who is (mob or obj_vehicle_sealed_mecha) && Outermost(who) is atom_movable { dm_loc_raw: turf } body ? body : null;

    /// <summary>The thing on a turf that a thing is in, or itself.</summary>
    internal static atom Outermost(atom thing)
    {
        while (thing is atom_movable { dm_loc_raw: atom_movable holder })
            thing = holder;
        return thing;
    }

    private static Vector3 EyeOf(World world, atom_movable body, out int z)
    {
        (double x, double y, z, _, _) = Bodies.PlaceOf(world, body); // (one in a locker stands in it, not on it)
        return EyeAt(world, x, y, z, Bodies.UpOf(world, body), body is mob_living living && DeadBasicLying.Lies(living));
    }

    // Who stands on a table in a low room stoops: the eye stays under the ceiling, as the client's does, or the ceiling would be between the hand and everything.
    private static Vector3 EyeAt(World world, double x, double y, int z, double feet, bool lying)
    {
        Vector3 eye = ShotGeometry.ToMetres(x, y, feet + (lying ? ShotGeometry.LyingEyePixels : ShotGeometry.StandingEyePixels));
        float highest = LevelHeight.Of(world).Metres - WorldScale.EyeUnderCeiling;
        if (eye.Y > highest && (!ShapeIndex.Of(world).LinkedBelow(z + 1) || LocomotionSeam.IsCovered(world, Bodies.TileOf(x), Bodies.TileOf(y), z)))
            eye.Y = highest;
        return eye;
    }

    /// <summary>Whether somebody who stands so many metres east and north of a tile's middle, on the table there if there is one, reaches a thing from there.</summary>
    public static bool From(turf stand, mob_living who, atom target, float east = 0f, float north = 0f)
    {
        World world = World.Current;
        (double x, double y) = (stand.x * ShotGeometry.PixelsPerTile + east * 16, stand.y * ShotGeometry.PixelsPerTile + north * 16);
        return Touches(who, EyeAt(world, x, y, (int)stand.z, Bodies.Under(world, stand, x, y, lying: false, out _), lying: false), (int)stand.z, target, 1f);
    }

    private static bool Touches(atom_movable body, atom target, float tiles)
    {
        Vector3 eye = EyeOf(World.Current, body, out int z);
        return Touches(body, eye, z, target, tiles) || ClickEye(body, eye, target) is { } seen && Touches(body, seen, z, target, tiles);
    }

    // The eye a player clicked on a thing from in this tick. Their own screen shows the body a step ahead of the server's, and up to another on the way to the next frame: at a run
    // that is 0.7 m that they see themselves nearer to what they click on. An eye that is farther off than those two steps does not count.
    private static Vector3? ClickEye(atom_movable body, Vector3 eye, atom target)
    {
        World world = World.Current;
        if (body is not mob clicker || clicker.dm_attack_tick != world.Tick || clicker.dm_attack_target != Outermost(target)
            || !ClientSeam.TryReadAim(clicker.dm_attack_modifiers, out double east, out double north, out double up, out _, out _)
            || !LocomotionSeam.TryGetState(world, body.dm_id, out MotionState state, out MotionParams parameters))
            return null;
        (double x, double y, double h) = state.Flow.Now;
        double step = parameters.TilesPerTick + (Math.Sqrt(x * x + y * y + h * h) + Math.Abs(state.VelH)) / MotionMath.SubunitsPerTile;
        Vector3 seen = ShotGeometry.ToMetres(east, north, up);
        return Vector3.Distance(seen, eye) <= 2 * step * TileSpace.TileSize + Slack ? seen : null;
    }

    private static bool Touches(atom_movable body, Vector3 eye, int z, atom target, float tiles)
    {
        target = Outermost(target);
        if (get_turf(target) is not turf on)
            return false;
        World world = World.Current;
        float reach = Metres(tiles) + Slack + Wider(world, body), up = (on.z - z) * LevelHeight.Of(world).Metres;
        Vector3 local = eye - new Vector3(0f, up, 0f);
        // where it is, and where a player saw it who clicked on it
        mob clicker = body as mob;
        bool aimed = clicker?.dm_attack_target == target && clicker.dm_attack_tick == world.Tick;
        for (int seen = 0; seen < (aimed && target is mob or obj_vehicle ? 2 : 1); seen++)
        {
            (double, double, int, double)? place = null;
            if (seen == 1)
            {
                if (ClientSeam.ReadRewind(clicker.dm_attack_modifiers) is not (> 0 and var ticks)
                    || !ShotRewind.TryPointAt(world, target.dm_id, world.Tick - ticks, out double x, out double y, out int level, out double feet) || level != (int)on.z)
                    return false;
                place = (x, y, level, feet);
            }
            List<ShapePart> parts = Volume(world, target, place);
            (Vector3 nearest, float away) = (default, float.PositiveInfinity);
            var (low, high) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
            foreach (ShapePart part in parts)
            {
                Vector3 near = part.Nearest(local);
                if (Vector3.Distance(local, near) < away)
                    (nearest, away) = (near, Vector3.Distance(local, near));
                (Vector3 from, Vector3 to) = part.Bounds();
                (low, high) = (Vector3.Min(low, from), Vector3.Max(high, to));
            }
            if (away > reach)
                continue;
            bool Free(Vector3 point) => Clear(world, body, target, z, eye, point with { Y = Math.Max(point.Y, OverFloor) + up }, reach);
            // the nearest point may be hidden where another is not: the one the crosshair is on, the middle, the top over the nearest
            if (Free(nearest) || aimed && Aimed(clicker, parts, up) is { } clicked && Free(clicked) || Free((low + high) / 2) || Free(nearest with { Y = high.Y }))
                return true;
        }
        return false;
    }

    // Where the crosshair of a player's click is on a thing whose floor is `over` metres over the player's; null when its line passes the thing (it moved since).
    private static Vector3? Aimed(mob clicker, List<ShapePart> parts, float over)
        => ClientSeam.TryReadAim(clicker.dm_attack_modifiers, out double east, out double north, out double up, out double yaw, out double pitch)
            ? OnLine(parts, ShotGeometry.ToMetres(east, north, up) - new Vector3(0f, over, 0f), yaw, pitch) : null;

    /// <summary>Where a line of sight (degrees) from an eye in the frame of a thing's level first meets the thing; null when it passes it.</summary>
    internal static Vector3? PointOf(World world, atom target, (double, double, int, double)? place, Vector3 eye, double yaw, double pitch)
        => OnLine(Volume(world, Outermost(target), place), eye, yaw, pitch);

    private static Vector3? OnLine(List<ShapePart> parts, Vector3 from, double yaw, double pitch)
    {
        (double ux, double uy) = ShotGeometry.Heading(yaw);
        double level = Math.Cos(pitch * Math.PI / 180);
        Vector3 way = new((float)(ux * level), (float)Math.Sin(pitch * Math.PI / 180), (float)(-uy * level));
        float at = 40f;
        bool hit = false;
        foreach (ShapePart part in parts)
            if (part.Hit(from, way, at, out float t, out _))
                (hit, at) = (true, t);
        return hit ? from + way * at : null;
    }

    /// <summary>What a thing fills, in its level's metres: its hit shape; a body's box; a flat picture's place (a sign on the wall, a tool or dirt on the floor).</summary>
    internal static List<ShapePart> Volume(World world, atom target, (double X, double Y, int Z, double Up)? place)
    {
        var parts = new List<ShapePart>();
        if (target is turf cell)
        {
            parts.Add(Box(cell.x * TileSpace.TileSize - 1, 1 - cell.y * TileSpace.TileSize, 1f, Dm.truthy(cell.density) ? 0f : OverFloor, Dm.truthy(cell.density) ? LevelHeight.Of(world).Metres : OverFloor));
            return parts;
        }
        var thing = (atom_movable)target;
        if (thing is mob or obj_vehicle_sealed_mecha || LocomotionSeam.RidesFree(thing))
        {
            (double x, double y, int z, byte yaw, double up) = Bodies.PlaceOf(world, thing);
            if (place is { } seen)
                (x, y, z, up) = seen;
            if (thing is mob_living living && DeadBasicLying.Lies(living))
            {
                parts.Add(Bodies.LyingBox(world, living, x, y, z, yaw, up));
                return parts;
            }
            if (Bodies.IsModelled(thing) && AtomShapes.Hit(world, thing, parts) != DrawnAs.Picture && parts.Count > 0) // its model stands where the vehicle does, not in its tile's middle
            {
                var beside = Matrix4x4.CreateTranslation((float)(x / 16 - thing.x * 2), (float)(up / 16), (float)(thing.y * 2 - y / 16));
                for (int i = 0; i < parts.Count; i++)
                    parts[i] = parts[i] with { Place = parts[i].Place * beside };
                return parts;
            }
            parts.Clear();
            BodyPicture picture = thing is mob_living_carbon_human ? null : Bodies.PictureOf(thing, 2);
            Vector3 foot = ShotGeometry.ToMetres(x, y, up);
            CapsuleObstacle person = LocomotionSeam.BodyAt(world, thing, out _, out _);
            parts.Add(picture == null ? Box(foot.X, foot.Z, person.Radius * TileSpace.TileSize, foot.Y, foot.Y + MotionMath.ToTiles(person.Tall) * TileSpace.TileSize)
                : Box(foot.X + picture.East, foot.Z - picture.North, Math.Max(picture.Width / 2, 0.1f), foot.Y + picture.Foot, foot.Y + picture.Foot + picture.Height));
            return parts;
        }
        if (ShapeIndex.Of(world).Find(thing) is { } solid)
        {
            parts.AddRange(solid.Hit);
            if (parts.Count == 0)
                parts.Add(new ShapePart(new PartBoxes([.. solid.Walk]), Matrix4x4.Identity));
            return parts;
        }
        if (thing.loc is turf { density: not 0f } wall) // a poster in its wall
            return Volume(world, wall, null);
        Vector3 spot = SpotOf(world, thing);
        parts.Add(Box(spot.X, spot.Z, 0.25f, spot.Y, spot.Y + (thing is obj_item ? 0.25f : 1.8f)));
        // an item on a rack or in an open closet is drawn on a shelf of it, not where its pixel offsets put it: one reaches for it anywhere there
        if (thing is obj_item && ShelvesUnder(world, thing) is { } shelves)
            parts.AddRange(Volume(world, shelves, null));
        return parts;
    }

    private static atom_movable ShelvesUnder(World world, atom_movable item)
    {
        if (item.dm_lies_in != null)
            return item.dm_lies_in as obj_structure_closet;
        if (item.loc is turf on)
            foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At((int)on.x, (int)on.y, (int)on.z))
                if (solid.Model is { RestOnShelves: true })
                    return solid.Thing;
        return null;
    }

    /// <summary>
    /// Where a loose picture stands, metres: an item where it lies, anything else by its pixel offsets, at most at its tile's edge (on the wall beside the tile, not in it).
    /// </summary>
    internal static Vector3 SpotOf(World world, atom_movable thing)
    {
        static double Near(double pixels) => Math.Clamp(pixels, -12, 12);
        (double x, double y, double lift) = FlightSeam.LiesAt(world, thing);
        (double east, double north) = (x * ShotGeometry.PixelsPerTile, y * ShotGeometry.PixelsPerTile);
        if (thing is not obj_item)
            (east, north) = (east + Near(thing.pixel_x), north + Near(thing.pixel_y));
        return ShotGeometry.ToMetres(east, north, Math.Max(lift, Bodies.Under(world, get_turf(thing), east, north, lying: false, out _)));
    }

    private static ShapePart Box(float east, float south, float half, float low, float high)
    {
        static int Units(float metres) => (int)MathF.Round(metres * ShapeBox.UnitsPerMetre);
        return new ShapePart(new PartBoxes([new ShapeBox(-Units(half), Units(low), -Units(half), Units(half), Units(high), Units(half))]), Matrix4x4.CreateTranslation(east, 0f, south));
    }

    // Whether nothing a hand does not pass is between the eye and a point, or round the edge of the floor between them: held up through a hole and over its edge.
    private static bool Clear(World world, atom_movable reacher, atom target, int z, Vector3 eye, Vector3 to, float reach)
    {
        if (Straight(world, reacher, target, z, eye, to))
            return true;
        float high = LevelHeight.Of(world).Metres;
        int upper = Math.Max((int)MathF.Floor(eye.Y / high), (int)MathF.Floor(to.Y / high));
        if ((int)MathF.Floor(eye.Y / high) == (int)MathF.Floor(to.Y / high))
            return false;
        Vector3 cross = eye + (to - eye) * ((upper * high - eye.Y) / (to.Y - eye.Y));
        float most = to.Y > eye.Y && OpensAt(world, eye, z) ? reach : Vector3.Distance(eye, to) + Bend;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                (int x, int y) = (TileSpace.TileAt(cross.X) + dx, TileSpace.TileAt(-cross.Z) + dy);
                if (MapView.TurfAt(world, x, y, z + upper - 1) is not turf lower || !FlightSeam.OpensUp(lower))
                    continue;
                const float half = 0.95f;
                var edge = new Vector3(Math.Clamp(cross.X, x * TileSpace.TileSize - 1 - half, x * TileSpace.TileSize - 1 + half), cross.Y,
                    Math.Clamp(cross.Z, 1 - y * TileSpace.TileSize - half, 1 - y * TileSpace.TileSize + half));
                if (Vector3.Distance(eye, edge) + Vector3.Distance(edge, to) <= most
                    && Straight(world, reacher, target, z, eye, edge) && Straight(world, reacher, target, z, edge, to))
                    return true;
            }
        return false;
    }

    // One through the corner of a tile may pass on either side of it, as tg's diagonal step may.
    internal static bool Straight(World world, atom_movable reacher, atom target, int z, Vector3 eye, Vector3 to)
    {
        var aside = new Vector3(eye.Z - to.Z, 0f, to.X - eye.X);
        if (aside.Length() < 0.01f)
            return Free(world, reacher, target, z, eye, to);
        aside *= 0.01f / aside.Length();
        return Free(world, reacher, target, z, eye + aside, to + aside) || Free(world, reacher, target, z, eye - aside, to - aside);
    }

    private static bool Free(World world, atom_movable reacher, atom target, int z, Vector3 from, Vector3 to)
    {
        float high = LevelHeight.Of(world).Metres;
        Vector3 way = to - from;
        var cuts = new List<float>(8) { 1f }; // where the line goes from a tile to the next, or through a floor
        void Cut(float start, float along, float every)
        {
            if (MathF.Abs(along) < 1e-6f)
                return;
            (float low, float top) = along > 0f ? (start, start + along) : (start + along, start);
            for (float border = (MathF.Floor(low / every) + 1f) * every; border < top; border += every)
                cuts.Add((border - start) / along);
        }
        Cut(from.X, way.X, TileSpace.TileSize);
        Cut(from.Z, way.Z, TileSpace.TileSize);
        Cut(from.Y, way.Y, high);
        cuts.Sort();
        turf home = null, goal = get_turf(target);
        int level = 0;
        float past = 0f;
        foreach (float cut in cuts)
        {
            Vector3 at = from + way * ((past + cut) / 2), entered = from + way * past;
            past = cut;
            int over = z + (int)MathF.Floor(at.Y / high);
            if (MapView.TurfAt(world, TileSpace.TileAt(at.X), TileSpace.TileAt(-at.Z), over) is not turf cell)
                return false;
            if (home == null)
                home = cell;
            else if (over != level && !OpensAt(world, entered, Math.Min(over, level)))
                return false;
            level = over;
            if (cell != home && cell != goal && Dm.truthy(cell.density))
                return false;
            foreach (ShapeIndex.Solid solid in ShapeIndex.Of(world).At((int)cell.x, (int)cell.y, over))
                if (solid.Thing != target && solid.Thing != reacher && Stops(reacher, solid, home, goal, new Vector3(from.X, from.Y - (over - z) * high, from.Z), way))
                    return false;
        }
        return true;
    }

    // Whether the floor over a level is open where a line goes through it.
    private static bool OpensAt(World world, Vector3 at, int level)
        => MapView.TurfAt(world, TileSpace.TileAt(at.X), TileSpace.TileAt(-at.Z), level) is turf lower && FlightSeam.OpensUp(lower);

    // tg's ClickCross: a dense thing one cannot throw or click over is in the way, one of the two tiles' own only when it stands on the tile's border.
    private static bool Stops(atom_movable reacher, ShapeIndex.Solid solid, turf home, turf goal, Vector3 from, Vector3 way)
    {
        atom_movable thing = solid.Thing;
        bool border = Dm.truthy(Dm.bitand(thing.flags_1, ON_BORDER_1));
        if (!Dm.truthy(thing.density) || Dm.truthy(Dm.bitand(thing.pass_flags_self, Dm.bitor(LETPASSTHROW, LETPASSCLICKS))) || !border && (solid.On == home || solid.On == goal))
            return false;
        IReadOnlyList<ShapePart> parts = solid.Hit.Count > 0 ? solid.Hit : [new ShapePart(new PartBoxes([.. solid.Walk]), Matrix4x4.Identity)];
        foreach (ShapePart part in parts)
            if (part.Hit(from, way, 1f, out _, out Vector3 normal))
                return !Dm.truthy(Waiting.NoSleep(thing.CanPass(reacher, border ? thing.dir : ShotLine.SideOf(normal, way))));
        return false;
    }
}
