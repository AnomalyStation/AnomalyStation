using System.Linq;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV416): the owner (2026-11-13), revising D127: throws are smooth and not by the tile; things fly by physics and fall correctly on a
// station of several levels, and explosions and the air move everything smoothly. Host code beside tg's throwing: a thrown thing that is no
// mob flies a ballistic arc (FlightArc) instead of tg's tile steps; every tile it crosses is still tg's own Move (so Bump, Cross, hitby,
// catching and every throw_impact are tg's), tg's per-tick checks of /datum/thrownthing/tick stand, and it lands (tg's finalize) when it
// touches the floor instead of at the target's tile or at maxrange. Open space under it lets it fall to the level below on its way; a
// ceiling turns it back down. After a hit in the air it falls where it was; the wind and gravity pulls slide a thing along the floor
// (FlightSeam.Slides) and friction stops it. Where it stops is kept as a rest point (atom_movable.dm_flight), drawn there until tg moves it again.

public partial class atom_movable
{
    /// <summary>DV416: the free motion the clients draw (protocol 81): a moving segment, a rest point, or none (drawn on its tile).</summary>
    public FlightArc dm_flight;
}

/// <summary>DV416: the free-motion bodies of a world (a Kernel extension): their physics, their tile crossings through tg, and what the replicator reads.</summary>
public sealed partial class FlightSeam
{
    /// <summary>The name of the world phase that moves the bodies no throw drives (a fall after a hit, a slide).</summary>
    public const string PhaseName = "flight";

    /// <summary>tg's throw speed is tiles a decisecond (30 tiles, 60 m a second for an item's 3); the 3D throw flies at this share of it.</summary>
    public const float ThrowPace = 0.4f;

    /// <summary>Tile pixels to a metre (a 2 m tile is 32 pixels high: ShotGeometry's heights).</summary>
    public const float PixelsPerMetre = 16f;

    /// <summary>Gravity, metres a second squared.</summary>
    public const float GravityMetres = 9.8f;

    /// <summary>The highest a point flies under a ceiling (tile pixels; a pixel under the level's top, <see cref="ShotGeometry.CeilingPixels"/>).</summary>
    public static float CeilingPixels => ShotGeometry.CeilingPixels - 1f;

    /// <summary>A table's top (0.75 m, the client's WorldScale.TableTopHeight): a thing lands on it.</summary>
    public const float TableTopPixels = 12f;

    /// <summary>Where a standing thrower lets go (about the hand: 1 m), and a lying one.</summary>
    public const float HandPixels = 16f, LyingHandPixels = 4f;

    /// <summary>Where a throw at a standing mob aims (ShotGeometry's unaimed height, a mob's middle), and at a lying one.</summary>
    public const float MobTargetPixels = ShotGeometry.UnaimedHeightPixels, LyingTargetPixels = 3f;

    /// <summary>The shortest flight (ticks): a throw at the own feet still leaves the hand.</summary>
    public const double MinFlightTicks = 3;

    /// <summary>The least a thing thrown from the floor rises (a blast's, a machine's: tg's flat speed would skid it; tile pixels, 0.4 m).</summary>
    public const float FloorThrowPeakPixels = 6f;

    // What comes against the side of a flight of stairs this much lower than that is there (tile pixels, 0.25 m) does not go in under it.
    private const double StairsStep = 4;

    /// <summary>How far from a wall's face a thing that hit it falls (tiles).</summary>
    public const float WallMargin = 0.2f;

    /// <summary>How much of its upward speed a thing keeps when a ceiling turns it back.</summary>
    public const float CeilingBounce = 0.3f;

    // The steepest throw without gravity still goes this share of its way along the floor: whatever asks which way it goes needs an answer.
    private const double Upright = 0.02;

    // A throw without gravity that comes to the end of the lowest or highest level flies on beside it when it is at least this fast along it (tiles a tick).
    private const double SkimPace = 0.1;

    /// <summary>The floor's friction on a sliding thing, tiles a second squared.</summary>
    public const float SlideFrictionTiles = 2.4f;

    /// <summary>Ticks a big thing (no item) takes to settle from where it stopped onto its tile's middle.</summary>
    public const double CentreTicks = 4;

    private const double Epsilon = 1e-7;

    private enum Kind : byte { Throw, Fall, Slide }

    private sealed class Body
    {
        public atom_movable Thing;
        public FlightArc Arc;
        public Kind Kind;
        public double Clock; // the tick the arc has been followed to
        public datum_thrownthing Throw;
        public bool Bridging; // the seam is moving it through tg now: its own Moved does not end it
        public Aim? Aimed; // DV2005: the crosshair a player threw it by
        public double Raise, LetGoAt, ArrivesAt; // DV2005: how far under the crosshair's line it was let go, and when that is made up
        public float ImpactLevels; // DV435: tg's fall it is in: the levels fallen, tg's zImpact due at the floor it falls to (0: none)
        public turf ImpactFrom; // DV435: the turf it fell from (zImpact's prev_turf)
        public LocomotionSeam.Force Force; // what the wind and pulls do to it (null: nothing)
        public (double X, double Y)? Drift; // the speed of a push that came while it floats (tiles a tick), until it has taken it on
        public bool Blown; // DV412: the wind blew it into weightlessness: no handhold stops it
        public double Next, Turn; // a slide's next event (its next tile, its stop, a look at what carries it), and when its segment has done what it was made for
        public double Event; // in the air: when it comes to the end of its tile, to the floor or to the ceiling, as its way was when it was last looked at
        public double AimX, AimY; // the speeds that carried it on each axis when its segment was made
        public int HeldX, HeldY, Tries; // the way tg's Move was refused on each axis since the last push, and how often it has asked again
        public int FarX, FarY; // it goes on to its tile's edge that way: open space lies ahead
        public bool Again; // it asks again soon for the tile it was refused
        public bool Unmoved; // a push found it at rest, and it has not moved yet: nothing is sent of it
        public long WakesAt; // it drifts far from everybody, and is looked at again in this tick (0: every tick)
        public bool Gusts; // DV2055: it flies in the rush of a breach, which has it off the floor
    }

    // DV94's camera aim of a click (absolute tile pixels, degrees), and how many ticks ago the player saw what it is on (DV527).
    private readonly record struct Aim(long Tick, double East, double North, double Up, double Yaw, double Pitch, float Rewind);

    private readonly SortedDictionary<long, Body> _bodies = new();
    private readonly Dictionary<long, atom_movable> _announced = new();
    private readonly Dictionary<long, Aim> _aims = new();
    private UpdateBudget _work;

    /// <summary>For tests: every body is looked at in every tick, also where nothing can happen to it.</summary>
    internal bool LooksAlways;

    /// <summary>The world's seam; the first use adds the flight phase and the hash contributor.</summary>
    public static FlightSeam Of(World world) => world.GetExtension(static w =>
    {
        var seam = new FlightSeam { _work = UpdateBudget.Of(w) };
        w.AddPhase(PhaseName, RunPhase);
        w.AddStateHasher(nameof(FlightSeam), (World _, ref StateHasher h) => seam.Hash(ref h));
        return seam;
    });

    /// <summary>The movables whose motion changed since the replicator last read them. What flies on as announced is not among them.</summary>
    public IReadOnlyCollection<long> Announced => _announced.Keys;

    /// <summary>The replicator read <paramref name="id"/>.</summary>
    public void Forget(long id) => _announced.Remove(id);

    /// <summary>Whether the seam drives <paramref name="thing"/> now.</summary>
    public bool IsFlying(atom_movable thing) => thing != null && _bodies.ContainsKey(thing.dm_id);

    /// <summary>Whether a throw of <paramref name="thing"/> flies an arc: everything, mobs too (stage 2: a capsule mob's capsule follows the arc).</summary>
    public static bool Flies(atom_movable thing) => thing != null;

    /// <summary>How far under the ceiling a mob's feet stay in flight (a thrown body tumbles about half a metre high; tile pixels).</summary>
    public const float MobHeadroomPixels = 8f;

    /// <summary>DV94's camera aim of a click by <paramref name="clicker"/>, kept for a throw the click makes this tick.</summary>
    public static void NoteAim(mob clicker, DmList modifiers)
    {
        if (clicker == null || !ClientSeam.TryReadAim(modifiers, out double east, out double north, out double up, out double yaw, out double pitch))
            return;
        World world = World.Current;
        Of(world)._aims[clicker.dm_id] = new Aim(world.Tick, east, north, up, yaw, pitch, ClientSeam.ReadRewind(modifiers));
    }

    /// <summary>Where the click that <paramref name="clicker"/> has just made aims (degrees, clockwise from north, and up).</summary>
    internal static bool TryAimOf(mob clicker, out double yaw, out double pitch)
    {
        World world = World.Current;
        bool has = Of(world)._aims.TryGetValue(clicker.dm_id, out Aim aim) && world.Tick - aim.Tick <= 1;
        (yaw, pitch) = (aim.Yaw, aim.Pitch);
        return has;
    }

    /// <summary>tg moved <paramref name="thing"/> itself (a pick-up, a push, a teleport): the seam lets it go and its rest point is gone.</summary>
    public static void NoteMoved(atom_movable thing)
    {
        if (thing.dm_flight.IsNone)
            return;
        FlightSeam seam = Of(World.Current);
        if (seam._bodies.TryGetValue(thing.dm_id, out Body b) && b.Bridging)
            return;
        seam.Release(thing.dm_id);
        seam.SetArc(thing, FlightArc.None);
        LocomotionSeam.Rouse(World.Current, thing);
    }

    /// <summary>
    /// DEVIATION(DV429): <paramref name="thing"/> is drawn at a point another motion carries it to (the AI's hologram where its eye flies), moving
    /// on level at (<paramref name="vx"/>, <paramref name="vy"/>) tiles a tick from this tick; with no speed it is a rest point. tg's own moves of it
    /// clear it as they clear any rest point (<see cref="NoteMoved"/>), so it is set after them. <see cref="FlightArc.None"/>: drawn on its tile.
    /// </summary>
    public static void Glide(atom_movable thing, FlightArc arc)
    {
        FlightSeam seam = Of(World.Current);
        if (!seam._bodies.ContainsKey(thing.dm_id))
            seam.SetArc(thing, arc);
    }

    // ---- the throw: /datum/thrownthing/tick's tile loop, replaced ----

    /// <summary>
    /// DV416: one tick of <paramref name="tt"/>'s flight, in place of tg's tile loop (throwing.dm:157-198): the first call launches the arc,
    /// each call follows it to the end of this tick and makes tg's move at every tile it crosses, with tg's checks around each move.
    /// </summary>
    public static async DmTask ThrowTick(datum_thrownthing tt)
    {
        World world = World.Current;
        FlightSeam seam = Of(world);
        atom_movable am = tt.thrownthing;
        tt.last_move = world.Time;
        // What a seam's own move of it throws (hyperspace throws back what the wind blows out) flies from the next tick on. Flown at once it could come down where the wind blows it out
        // again, and so on without an end: what tg's throw_at keeps its own mover from ("stack overflow edgecases").
        if (seam._bodies.TryGetValue(am.dm_id, out Body body) && body.Bridging || Dm.truthy(am.inertia_moving))
            return;
        if (body?.Throw != tt)
            body = seam.Launch(tt, world);
        else if (body.WakesAt != 0 && (body.WakesAt > world.Tick && !seam._awake.Contains(am.dm_id) || !await seam.Resume(world, body)))
            return;
        await ComeLoose(am);

        // tg: to catch sneaky things moving on our tile while we slept (throwing.dm:150-158); a thrown item's own way meets them (ThrowLine)
        if (Dm.truthy(tt.dist_travelled) && !ThrowLine.Decides(am) && await seam.HitOnTile(tt))
            return;
        seam._work.Count(UpdateBudget.Work.Thrown);
        await seam.Advance(body, world.Tick);
        if (body.Throw == tt && seam.Drives(body))
            seam.Nap(world, body);
    }

    private Body Launch(datum_thrownthing tt, World world)
    {
        atom_movable am = tt.thrownthing;
        double now = world.Tick - 1; // as if let go at the tick's start, so the first tick (quickstart) already moves it
        (double sx, double sy, double sl) = PointNow(am, world.Tick);
        atom thrower = tt.get_thrower() as atom;
        Aim? aimed = thrower is mob tm && _aims.TryGetValue(tm.dm_id, out Aim aim) && world.Tick - aim.Tick <= 1 ? aim : null;
        bool fromHand = false;
        if (thrower is mob_living m && ReferenceEquals(get_turf(m), get_turf(am)) && !_bodies.ContainsKey(am.dm_id))
        {
            fromHand = true;
            if (LocomotionSeam.TryGetState(world, m.dm_id, out MotionState state, out _))
                (sx, sy) = (state.X / (double)MotionMath.SubunitsPerTile, state.Y / (double)MotionMath.SubunitsPerTile);
            else
                (sx, sy) = (Dm.num(m.x), Dm.num(m.y));
            bool lying = m.body_position == LYING_DOWN;
            sl = Math.Clamp(aimed is { } eye ? eye.Up - 4 : Bodies.UpOf(world, m) + (lying ? LyingHandPixels : HandPixels), 2, CeilingPixels);
        }

        bool gravity = Dm.truthy(am.has_gravity(get_turf(am) as turf));
        bool straight = !gravity && aimed != null; // DEVIATION(DV2020): what a player throws without gravity flies on where they look, up or down too
        atom target = tt.initial_target?.resolve() as atom ?? tt.target_turf;
        (double px, double py, double pl) = TargetPoint(world, target, (int)Dm.num(am.z), aimed, straight);
        if (ismob(am) && !straight)
            pl = Math.Min(pl, CeilingOf(am)); // a body's point is its feet: at most its headroom under the ceiling
        double dx = px - sx, dy = py - sy;
        // tg counts a diagonal step as one tile: the reach is maxrange steps
        double cheb = Math.Max(Math.Abs(dx), Math.Abs(dy)), range = Math.Max(0, Dm.num(tt.maxrange));
        if (cheb > range && !straight)
        {
            double k = range / cheb;
            (dx, dy, pl) = (dx * k, dy * k, 0);
        }
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (straight)
        {
            double rise = (pl - sl) / FlightArc.PixelsPerTile, flat = Upright * Math.Max(0.1, Math.Sqrt(dist * dist + rise * rise));
            if (dist < flat)
                (dx, dy, dist) = (Math.Sin(aimed.Value.Yaw * Math.PI / 180) * flat, Math.Cos(aimed.Value.Yaw * Math.PI / 180) * flat, flat);
            dist = Math.Sqrt(dist * dist + rise * rise);
        }
        double tilesPerTick = Math.Max(0.01, Dm.num(tt.speed) * ThrowPace * World.TickLag);
        double g = gravity ? Gravity(world) : 0;
        // a throw from the floor hops at least FloorThrowPeakPixels high (its peak g T^2 / 8 over a level flight of T ticks)
        double least = straight ? 0 : gravity && !fromHand ? Math.Sqrt(8 * FloorThrowPeakPixels / g) : MinFlightTicks;
        double ticks = Math.Max(least, dist / tilesPerTick);
        // a long slow throw (a mass driver's) would rise into the ceiling, bounce down and land a tile off: it flies faster and flatter,
        // its peak at most the ceiling (the rise from its start plus the fall to its end, each sqrt(2 h / g))
        if (gravity)
        {
            double top = CeilingOf(am);
            ticks = Math.Min(ticks, Math.Max(least, Math.Sqrt(2 * Math.Max(0, top - sl) / g) + Math.Sqrt(2 * Math.Max(0, top - pl) / g)));
        }
        if (thrower == null && target is atom_movable && _bodies.TryGetValue(target.dm_id, out Body goal) && goal.Arc.Z == (int)Dm.num(am.z))
        {
            // DEVIATION(DV2018): a pull throws it to where the singularity will be: ours fly slower than tg's, and it is not where it was when they come
            (px, py, _) = goal.Arc.At(now + ticks);
            (dx, dy) = (px - sx, py - sy);
        }
        double vl = gravity ? (pl - sl) / ticks + 0.5 * g * ticks : straight ? (pl - sl) / ticks : 0; // weightless: it flies on level, as tg's throw in space flies on
        var body = new Body
        {
            Thing = am,
            Kind = Kind.Throw,
            Force = _bodies.GetValueOrDefault(am.dm_id)?.Force, // (it slides on by it when it has landed)
            Throw = tt,
            Clock = now,
            Aimed = aimed,
            Raise = fromHand && aimed is { } sight ? Math.Max(0, sight.Up - sl) : 0,
            LetGoAt = now,
            ArrivesAt = now + ticks,
            Arc = new FlightArc(now, (float)sx, (float)sy, (int)Dm.num(am.z), (float)sl, (float)(dx / ticks), (float)(dy / ticks), (float)vl, (float)g),
        };
        Keep(body);
        SetArc(am, body.Arc);
        return body;
    }

    // Where the throw goes: the crosshair's point on the target (DV94's aim of the click), else the target's middle (a mob's at its height). The height is over the
    // floor of level z, on whichever level the target is. `straight`: nothing will bring it down, so it goes along the crosshair's line where that meets nothing, too.
    private static (double X, double Y, double Lift) TargetPoint(World world, atom target, int z, Aim? aimed, bool straight)
    {
        double tx = Dm.num(target?.x), ty = Dm.num(target?.y);
        turf on = get_turf(target);
        double over = on == null ? 0 : (Dm.num(on.z) - z) * LevelPixels;
        if (target is mob_living or obj_vehicle && target.loc is turf)
        {
            (double bx, double by, _, _, _) = Bodies.PlaceOf(world, (atom_movable)target);
            (tx, ty) = (bx / FlightArc.PixelsPerTile, by / FlightArc.PixelsPerTile);
        }
        else if (target is atom_movable tm && !tm.dm_flight.IsNone && !tm.dm_flight.IsMoving)
            (tx, ty) = (tm.dm_flight.X0, tm.dm_flight.Y0);
        double lift = target is mob_living ml ? (ml.body_position == LYING_DOWN ? LyingTargetPixels : MobTargetPixels) + Bodies.UpOf(world, ml) : 0;
        if (aimed is not { } aim)
            return (tx, ty, over + lift);
        double yaw = aim.Yaw * Math.PI / 180, pitch = aim.Pitch * Math.PI / 180, eye = aim.Up - over;
        double ex = aim.East / FlightArc.PixelsPerTile, ey = aim.North / FlightArc.PixelsPerTile; // the eye, tiles
        double ux = Math.Sin(yaw), uy = Math.Cos(yaw);
        double along;
        if (target is turf t && !Dm.truthy(t.density) && aim.Pitch < -1)
        {
            // the floor the crosshair is on: where its ray meets the floor, kept on that tile
            along = Math.Max(0, eye) / Math.Tan(-pitch) / FlightArc.PixelsPerTile;
            double fx = Math.Clamp(ex + ux * along, tx - 0.49, tx + 0.49), fy = Math.Clamp(ey + uy * along, ty - 0.49, ty + 0.49);
            return (fx, fy, over);
        }
        // a thing or a wall: the crosshair's point on its shape where the player saw it, or as far off as its middle when the line passes beside that
        (double, double, int, double)? seen = aim.Rewind > 0 && on != null && target is atom_movable
            && ShotRewind.TryPointAt(world, target.dm_id, world.Tick - aim.Rewind, out double sx, out double sy, out int sz, out double su) && sz == (int)Dm.num(on.z) ? (sx, sy, sz, su) : null;
        if (on != null && Reach.PointOf(world, target, seen, ShotGeometry.ToMetres(aim.East, aim.North, eye), aim.Yaw, aim.Pitch) is { } point)
            return ((point.X + 1) / 2, (1 - point.Z) / 2, over + Math.Clamp(point.Y * PixelsPerMetre, 0, CeilingPixels));
        along = Math.Sqrt((tx - ex) * (tx - ex) + (ty - ey) * (ty - ey));
        if (straight)
        {
            double off = (eye - lift) / FlightArc.PixelsPerTile, far = Math.Max(1, Math.Sqrt(along * along + off * off));
            return (ex + ux * Math.Cos(pitch) * far, ey + uy * Math.Cos(pitch) * far, aim.Up + Math.Sin(pitch) * far * FlightArc.PixelsPerTile);
        }
        double up = Math.Clamp(eye + along * FlightArc.PixelsPerTile * Math.Tan(pitch), 0, CeilingPixels);
        return (ex + ux * along, ey + uy * along, over + (target is mob_living ? up : Math.Max(lift, up)));
    }

    // tg: throwing.dm:150-158, the obstacle check at a tick's start
    private async DmTask<bool> HitOnTile(datum_thrownthing tt)
    {
        atom_movable am = tt.thrownthing;
        atom_movable actual_target = tt.initial_target?.resolve() as atom_movable;
        atom thrower = tt.get_thrower() as atom;
        foreach (atom_movable obstacle in Dm.each_cast<atom_movable>(get_turf(am)))
        {
            if (obstacle == am || (obstacle == thrower && !ismob(am)))
                continue;
            if (ismob(obstacle) && Dm.truthy(Dm.bitand(am.pass_flags, PASSMOB)) && (obstacle != actual_target))
                continue;
            if (Dm.truthy(Dm.bitand(obstacle.pass_flags_self, LETPASSTHROW)))
                continue;
            if (obstacle == actual_target || (Dm.truthy(obstacle.density) && !Dm.truthy(Dm.bitand(obstacle.flags_1, ON_BORDER_1)) && !Dm.@in(obstacle, am.buckled_mobs) && !Dm.@in(am, obstacle.buckled_mobs)))
            {
                await Finalize(tt, TRUE, obstacle);
                return true;
            }
        }
        return false;
    }

    // ---- the physics ----

    internal static double Gravity(World world)
    {
        double secondsPerTick = World.TickLag / 10.0;
        return GravityMetres * PixelsPerMetre * secondsPerTick * secondsPerTick;
    }

    internal static double Friction(World world)
    {
        double secondsPerTick = World.TickLag / 10.0;
        return SlideFrictionTiles * secondsPerTick * secondsPerTick;
    }

    // Follows the body's arc from its clock to `until`, stopping at each event (a tile crossing, the floor, the ceiling) to act on it.
    private async DmTask Advance(Body body, double until)
    {
        for (int guard = 0; guard < 256 && (body.Clock < until - Epsilon || body.Kind == Kind.Slide && body.Next <= until); guard++)
        {
            atom_movable am = body.Thing;
            // the last event let the body go (tg put the thing elsewhere: a space level's edge, a teleport): its arc is no longer where
            // the thing is; a throw still going on launches again from there on its next tick
            if (!_bodies.TryGetValue(am.dm_id, out Body live) || !ReferenceEquals(live, body))
                return;
            if (body.Throw == null && Dm.truthy(am.throwing))
                return; // (what it came to threw it: SSthrowing launches that from here)
            if (body.Kind == Kind.Slide)
            {
                await Slide(body, until);
                continue;
            }
            if (QDELETED(am) || am.loc is not turf here)
            {
                Drop(body);
                return;
            }
            if (body.Kind == Kind.Fall && (body.Gusts || body.Force != null) && body.Next <= body.Clock && !Gust(body, here))
                body.Next = body.Clock + (body.Force == null ? LookTicks : _work.Items.Next(World.Current, am.dm_id, LookTicks, (here.x, here.y, here.z)));
            if (body.Kind == Kind.Fall && body.Drift is { } push && body.Arc is { IsMoving: true, Gravity: 0f })
            {
                (double atX, double atY, double atLift) = body.Arc.At(body.Clock);
                Restart(body, atX, atY, body.Arc.Z, atLift, push.X, push.Y, body.Arc.VelocityAt(body.Clock).VLift, 0);
                body.Drift = null;
            }
            FlightArc arc = body.Arc;
            int tileX = (int)Dm.num(here.x), tileY = (int)Dm.num(here.y);
            (double x, double y, double lift) = arc.At(body.Clock);
            (double vx, double vy, double vl) = arc.VelocityAt(body.Clock);

            // the next tile edge on each axis (what is not thrown asks for the next tile where its side would touch a wall, as a slide does), the floor and the ceiling
            double edge = body.Kind == Kind.Fall && am is not mob ? 0.5 - WallMargin : 0.5;
            double tx = EdgeTime(body.Clock, x, vx, tileX, edge);
            double ty = EdgeTime(body.Clock, y, vy, tileY, edge);
            double floor = FloorLift(here, am), rise = 0;
            if (arc.Gravity > 0 && ShotGeometry.TryFlight(here, x * FlightArc.PixelsPerTile, y * FlightArc.PixelsPerTile, out double stairs, out int up))
            {
                (int east, int north) = TileFaces.Neighbour(0, 0, (byte)up);
                (floor, rise) = (stairs, (vx * east + vy * north) * LevelPixels);
            }
            double tf = LiftTime(arc, body.Clock, lift, floor, down: true, rise);
            bool roofed = Roofed(here);
            bool above = GET_TURF_ABOVE(here) is turf || OpenSpace.IsOver(here);
            double tc = roofed || !above && arc.Gravity == 0 ? LiftTime(arc, body.Clock, lift, arc.Gravity == 0 ? CeilingPixels - MobHeadroomPixels : CeilingOf(am), down: false) // (what may stay there stays in sight)
                : above ? LiftTime(arc, body.Clock, lift, LevelPixels, down: false)
                : double.PositiveInfinity; // nothing above (outside the station): nothing stops it, and gravity brings it back
            double next = Math.Min(Math.Min(tx, ty), Math.Min(tf, tc));

            // DEVIATION(DV2005): the first thing its way meets, not what shares its tile
            if (body.Throw is { } thrown && ThrowLine.Decides(am))
            {
                if (await ThrowLine.First(thrown, here, WayAt(body, body.Clock), WayAt(body, Math.Min(next, until)), body.Aimed != null, body.Aimed?.Rewind ?? 0, ahead: false) is { } met)
                {
                    await Hit(body, met.Thing, body.Clock + met.At / (Math.Sqrt(vx * vx + vy * vy) * FlightArc.PixelsPerTile), WallMargin);
                    continue;
                }
                // what it was thrown at and has not met (an item, a sign: they have no shape) is hit where the flight over its tile ends
                if (next <= until && next != tc && thrown.initial_target?.resolve() is obj aim && aim.loc == here && !Dm.truthy(Dm.bitand(aim.pass_flags_self, LETPASSTHROW)))
                {
                    await Hit(body, aim, Math.Max(body.Clock, next), next == tf ? 0 : WallMargin);
                    continue;
                }
            }

            if (next > until)
            {
                (body.Clock, body.Event) = (until, next);
                if (Drifts(body))
                    body.Next = body.Force != null ? Math.Min(next, body.Next) : next;
                PlaceCapsule(body);
                if (!arc.IsMoving)
                    await Rest(body);
                return;
            }
            body.Clock = Math.Max(body.Clock, next);
            if (next == tf)
                await Floor(body, here);
            else if (next == tc)
                await Ceiling(body, here, roofed);
            else
            {
                int dirX = next == tx ? Math.Sign(vx) : 0, dirY = next == ty ? Math.Sign(vy) : 0;
                if (dirX != 0 && dirY == 0 && Math.Abs(ty - tx) < 1e-6)
                    dirY = Math.Sign(vy);
                else if (dirY != 0 && dirX == 0 && Math.Abs(tx - ty) < 1e-6)
                    dirX = Math.Sign(vx);
                await Cross(body, dirX, dirY);
            }
        }
    }

    // Whether it flies on evenly, so that nothing happens to it before it comes to the end of its tile (body.Next): most of what drifts about outside.
    private static bool Drifts(Body body) => body is { Kind: Kind.Fall, Throw: null, Gusts: false, Drift: null, Arc: { IsMoving: true, Gravity: 0f } };

    // Whether nothing happens to it in a tick. Not for what is thrown, which may meet somebody anywhere on its way, and for people, whose place the clients foretell. A floor, a table or a
    // wall that comes or goes meanwhile is found at the next event.
    private static bool Waits(Body body, long tick) => body.Thing is not mob && body.Kind switch
    {
        Kind.Slide => body.Next > tick,
        // (the wind is asked at the start of a tick)
        Kind.Fall => body is { Throw: null, Drift: null, Arc.IsMoving: true } && body.Event > tick && (!body.Gusts && body.Force == null || body.Next > tick - 1),
        _ => false,
    };

    // When the point comes to `edge` past the middle of its tile on one axis (infinity: never in this segment)
    private static double EdgeTime(double clock, double pos, double v, int tile, double edge = 0.5)
        => Math.Abs(v) < 1e-9 ? double.PositiveInfinity : clock + Math.Max(0, (tile + (v > 0 ? edge : -edge) - pos) / v);

    // When the lift reaches `level` going down (or up): infinity if it does not. `rise`: how fast that level goes up itself from now on (the slope under its way)
    private static double LiftTime(FlightArc arc, double clock, double lift, double level, bool down, double rise = 0)
    {
        double since = clock - arc.StartTick;
        double g = arc.Gravity, l0 = arc.Lift0 - level + rise * since, vl = arc.VLift - rise;
        double vNow = vl - g * since;
        if (down && lift <= level + Epsilon)
        {
            if (vNow < -1e-9 || (vNow <= 0 && g > 0))
                return clock;
            if (g == 0)
                return double.PositiveInfinity; // a thing resting on it is no event
            if (vl * vl + 2 * g * l0 < 0)
                return clock + vNow / g; // (it rises beside a table, and turns back before it is over that)
        }
        if (!down && lift >= level - Epsilon)
            return vNow > 1e-9 ? clock : double.PositiveInfinity;
        // l0 + vl t - g t^2 / 2 = 0
        double t;
        if (g == 0)
        {
            if (vl == 0)
                return double.PositiveInfinity;
            t = -l0 / vl;
        }
        else
        {
            double disc = vl * vl + 2 * g * l0;
            if (disc < 0)
                return double.PositiveInfinity;
            double r = Math.Sqrt(disc);
            t = down ? (vl + r) / g : (vl - r) / g;
        }
        double at = arc.StartTick + t;
        return at >= clock - Epsilon ? Math.Max(clock, at) : double.PositiveInfinity;
    }

    // How high things come down on a tile: on the top of a table that stands there (one flipped over holds nothing up, nor does the one that is just going, or that flies itself).
    // What lies there already does not lie on a table that rolled over it (`rolling` false).
    internal static double FloorLift(turf here, atom_movable going = null, bool rolling = true)
    {
        foreach (obj_structure_table table in Dm.each<obj_structure_table>(here))
            if (table != going && !Dm.truthy(table.is_flipped) && (rolling || table is not obj_structure_table_rolling))
                return TableTopPixels;
        return 0;
    }

    // How high the flight of stairs on a tile is at a point of it (pixels over the level's floor); 0 where there is none. What flies has its lift over the level's floor, what lies or
    // slides on the stairs over them: the clients draw it that much higher.
    private static double StairsLift(turf here, double x, double y)
        => ShotGeometry.TryFlight(here, x * FlightArc.PixelsPerTile, y * FlightArc.PixelsPerTile, out double height, out _) ? height : 0;

    // Whether something at a height over the floor comes against the closed side of a flight of stairs.
    private static bool IsBesideStairs(turf to, double x, double y, double lift) => StairsLift(to, x, y) > lift + StairsStep;

    /// <summary>How high a thing stands that is put on a tile: what stands on tables (the clients draw it there: <see cref="PropKinds.StandsOnTable"/>) on the top of one.</summary>
    internal static double LiftOn(atom_movable thing, turf on)
        => FloorLift(on, rolling: false) is > 0 and double top && PropKinds.StandsOnTable(AtomShapes.PathOf(thing)) ? top : 0;

    /// <summary>A table goes from under what is on its tile (it is flipped over, taken apart, broken or moved away): that falls to the floor.</summary>
    internal static void LoseTop(atom_movable table, atom location)
    {
        if (table is not obj_structure_table or obj_structure_table_rolling || location is not turf here || FloorLift(here, table) > 0)
            return; // (what lies on a rolling table goes with it: LocomotionSeam.CarryLoads)
        World world = World.Current;
        foreach (obj thing in Dm.each<obj>(here))
        {
            double lift = thing.dm_flight.IsNone ? TableTopPixels : thing.dm_flight.Lift0;
            if (lift > 0 && !Dm.truthy(thing.anchored) && thing.dm_lies_in == null && PropKinds.StandsOnTable(AtomShapes.PathOf(thing)) && !LocomotionSeam.Unsupport(world, thing))
                LetFall(thing, (float)lift);
        }
    }

    /// <summary>A table comes over what lies on its tile (it is built there, or set upright again): that lies on it, as in tg's picture.</summary>
    internal static void GainTop(atom_movable table, atom location)
    {
        if (table is not obj_structure_table or obj_structure_table_rolling || location is not turf here)
            return; // (one that rolls passes over it)
        foreach (obj thing in Dm.each<obj>(here))
            if (thing.dm_flight is { IsNone: false, IsMoving: false, Lift0: < TableTopPixels } lies && PropKinds.StandsOnTable(AtomShapes.PathOf(thing)))
                Glide(thing, lies with { Lift0 = TableTopPixels });
    }

    /// <summary>DV425: whether <paramref name="here"/> opens up into the level above (a hole or the stairs' opening over it, no ceiling).</summary>
    internal static bool OpensUp(turf here)
    {
        int z = (int)Dm.num(here?.z);
        if (z < 1 || z > Dm.num(length(SSmapping.multiz_levels)))
            return false; // a level tg's multi-z does not know (a test world's, nullspace): nothing above it
        return (GET_TURF_ABOVE(here) is turf || OpenSpace.IsOver(here)) && !Roofed(here);
    }

    /// <summary>The same by place, also for a tile of open space that nobody needed yet.</summary>
    internal static bool OpensUp(World world, int x, int y, int z)
    {
        if (MapView.TurfAt(world, x, y, z) is { } here)
            return OpensUp(here);
        return OpenSpace.GoesOn(world, x, y, z, 1) && (MapView.TurfAt(world, x, y, z + 1) is not { } above || Dm.truthy(above.zPassIn(UP)));
    }

    // Whether the level above shuts the tile in: the port's ceiling (D295), or a floor of the level above that nothing passes
    private static bool Roofed(turf here)
    {
        if (CeilingSystem.Of(World.Current) is { Initialized: true } ceilings && ceilings.At((int)Dm.num(here.x), (int)Dm.num(here.y), (int)Dm.num(here.z)).Exists)
            return true;
        if (GET_TURF_ABOVE(here) is not turf above)
            return OpenSpace.IsOver(here) && !Dm.truthy(here.zPassOut(UP));
        return !(Dm.truthy(here.zPassOut(UP)) && Dm.truthy(above.zPassIn(UP)));
    }

    private void Restart(Body body, double x, double y, int z, double lift, double vx, double vy, double vl, double g)
    {
        body.Arc = new FlightArc(body.Clock, (float)x, (float)y, z, (float)lift, (float)vx, (float)vy, (float)vl, (float)g);
        (body.Unmoved, body.Event) = (false, body.Clock);
        SetArc(body.Thing, body.Arc);
        if (Drifts(body))
            body.Next = body.Clock; // (when something happens to it on this way is found out with its next step)
        if (body.Arc.IsMoving)
            body.Drift = null; // (tg gives it one as it changes levels: it goes on as it went)
    }

    private async DmTask Cross(Body body, int dirX, int dirY)
    {
        _work.Count(UpdateBudget.Work.Tile);
        atom_movable am = body.Thing;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        float dir = DirOf(dirX, dirY);
        turf from = am.loc as turf;
        turf to = get_step(am, dir) as turf;
        bool moved = false;
        datum_thrownthing tt = body.Throw;
        if (to == null)
        {
            // tg: going off the edge of the map makes get_step return null, don't let things go off the edge
            if (tt != null)
                await Finalize(tt);
            else
                StopAt(body, x, y, lift, vx, vy, vl, dirX, dirY);
            return;
        }
        bool beside = body.Arc.Gravity > 0 && IsBesideStairs(to, x, y, lift);
        if (beside && tt == null)
        {
            StopAt(body, x, y, lift, vx, vy, vl, dirX, dirY);
            return;
        }
        // DEVIATION(DV2005): it falls down before the tile of a dense thing its way leads into, or to the floor beside
        if (tt != null && (beside || ThrowLine.Decides(am)))
        {
            double leaves = Math.Min(EdgeTime(body.Clock, x, vx, (int)Dm.num(to.x)), EdgeTime(body.Clock, y, vy, (int)Dm.num(to.y)));
            double top = FloorLift(to);
            double lands = LiftTime(body.Arc, body.Clock, lift, lift < top - Epsilon ? 0 : top, down: true); // (what comes in lower than a table's top is not on it: the table's side is in its way)
            atom before = beside ? null : (await ThrowLine.First(tt, to, WayAt(body, body.Clock), WayAt(body, Math.Min(leaves, lands)), body.Aimed != null, 0, ahead: true))?.Thing;
            if (beside || before != null || lands < leaves && Dm.each<atom_movable>(to).Any(a => KeepsOff(a, (obj_item)am)))
            {
                await (before != null ? Finalize(tt, TRUE, before, bump: true) : Finalize(tt));
                if (_bodies.ContainsKey(am.dm_id) && ReferenceEquals(am.loc, from))
                    StopAt(body, x, y, lift, 0, 0, Math.Min(vl, 0), dirX, dirY);
                return;
            }
        }
        float passes = am.pass_flags;
        if (body.Gusts && lift >= TableTopPixels - GustPixels)
            am.pass_flags = Dm.bitor(passes, PASSTABLE); // (over a table, not against it)
        body.Bridging = true;
        try
        {
            moved = Dm.truthy(tt != null
                ? await am.Move(to, dir, DELAY_TO_GLIDE_SIZE(1 / Math.Max(0.01f, Dm.num(tt.speed))))
                : await am.Move(to, dir));
        }
        finally
        {
            body.Bridging = false;
            if (body.Gusts)
                am.pass_flags = passes;
        }
        if (QDELETED(am) || am.loc is not turf now)
        {
            Drop(body);
            return;
        }
        if (moved)
            (body.HeldX, body.HeldY) = (0, 0);
        if (!moved || !ReferenceEquals(now, to))
        {
            int fell = LevelsBelow(now, to);
            if (fell > 0)
            {
                // tg's own fall as it entered (open space under a thing no throw holds): it falls on from where it was
                Fall(body, x, y, lift + fell * LevelPixels, vx, vy, vl, now);
                return;
            }
            if (Climbed(now, to))
            {
                Restart(body, x, y, (int)now.z, Math.Max(0, lift - LevelPixels), vx, vy, vl, body.Arc.Gravity);
                return;
            }
            if (dirX != 0 && dirY != 0 && (ReferenceEquals(now, get_step(from, DirOf(dirX, 0))) || ReferenceEquals(now, get_step(from, DirOf(0, dirY)))))
                (from, dirX, dirY) = (now, now.x == to.x ? 0 : dirX, now.y == to.y ? 0 : dirY); // half of a diagonal step: only the other half is shut
            else if (!ReferenceEquals(now, from) && LevelsBelow(now, from) == 0)
            {
                Drop(body); // something else put it elsewhere
                return;
            }
            // tg: we hit something during our move... but finalize() wasn't called on Bump() because of a higher level definition
            if (tt != null && Dm.truthy(am.throwing))
                await Finalize(tt);
            if (_bodies.ContainsKey(am.dm_id) && am.loc is turf still && (ReferenceEquals(still, from) || LevelsBelow(still, from) > 0))
                StopAt(body, x, y, lift + LevelsBelow(still, from) * LevelPixels, tt != null ? 0 : vx, tt != null ? 0 : vy, tt != null ? Math.Min(vl, 0) : vl, dirX, dirY);
            return;
        }
        if (tt != null)
        {
            tt.dist_travelled++;
            atom_movable actual_target = tt.initial_target?.resolve() as atom_movable;
            if (Dm.truthy(actual_target) && !ThrowLine.Decides(am) && !Dm.truthy(Dm.bitand(actual_target.pass_flags_self, LETPASSTHROW)) && actual_target.loc == am.loc)
            {
                await Finalize(tt, TRUE, actual_target);
                return;
            }
            if (tt.dist_travelled > datum_controller_subsystem_throwing.MAX_THROWING_DIST)
            {
                await Finalize(tt);
                return;
            }
        }
        // the air changes with the tile: gravity on or off
        bool gravity = Dm.truthy(am.has_gravity(now));
        if (!body.Gusts && gravity != (body.Arc.Gravity > 0))
            Restart(body, x, y, body.Arc.Z, lift, vx, vy, gravity || tt == null || body.Aimed != null ? vl : 0, gravity ? Gravity(World.Current) : 0);
    }

    // What an item does not come to rest under or inside of (OutputSeam would have to move it off).
    private static bool KeepsOff(atom_movable thing, obj_item item) => OutputSeam.MayBlock(thing, item) && thing is not (obj_structure_rack or obj_structure_closet { opened: not 0f });

    // DV2005: a thrown item met something on the tile it is over: tg's hit, and it falls a little before it.
    private async DmTask Hit(Body body, atom thing, double when, double margin)
    {
        body.Clock = when;
        (double x, double y, double lift) = body.Arc.At(when);
        (double vx, double vy, double vl) = body.Arc.VelocityAt(when);
        double pace = Math.Sqrt(vx * vx + vy * vy), back = pace > 0 ? margin / pace : 0;
        double tileX = Dm.num(body.Thing.x), tileY = Dm.num(body.Thing.y);
        Restart(body, Math.Clamp(x - vx * back, tileX - 0.49, tileX + 0.49), Math.Clamp(y - vy * back, tileY - 0.49, tileY + 0.49), body.Arc.Z, lift, 0, 0, Math.Min(vl, 0), body.Arc.Gravity);
        await Finalize(body.Throw, TRUE, thing, bump: Dm.truthy(thing.density));
    }

    // DV2005: a point of a throw's way, on the crosshair's own line: a player's hand lets a thing go a little under the eye, or it would fly through the view.
    private static ThrowLine.Point WayAt(Body body, double clock)
    {
        (double x, double y, double lift) = body.Arc.At(clock);
        double left = Math.Max(0, (body.ArrivesAt - clock) / Math.Max(1e-6, body.ArrivesAt - body.LetGoAt));
        return new ThrowLine.Point(x * FlightArc.PixelsPerTile, y * FlightArc.PixelsPerTile, lift + body.Raise * left);
    }

    // Levels `now` lies under `above` in one column (0: not under it)
    private static int LevelsBelow(turf now, turf above)
    {
        if (now == null || above == null || Dm.num(now.x) != Dm.num(above.x) || Dm.num(now.y) != Dm.num(above.y))
            return 0;
        return Math.Max(0, (int)(Dm.num(above.z) - Dm.num(now.z)));
    }

    // Whether tg's stairs took a step to `to` up to the level above it
    private static bool Climbed(turf now, turf to) => now != null && to != null && now.z == to.z + 1 && now.x == to.x && now.y == to.y;

    // How fast (tile pixels a tick) what lost the floor under it over a level without gravity comes down to that: 1.25 m a second.
    internal const double SinkPixels = 1;

    private static bool OpenBelow(atom_movable am, turf here) => GET_TURF_BELOW(here) is turf below && Dm.truthy(am.can_z_move(DOWN, here, below, 0));

    // It leaves the floor (or the throw let it go in the air): gravity takes it, its way kept, no friction
    private void Fall(Body body, double x, double y, double lift, double vx, double vy, double vl, turf here)
    {
        body.Kind = body.Throw != null ? Kind.Throw : Kind.Fall;
        Restart(body, x, y, (int)Dm.num(here.z), lift, vx, vy, vl, Dm.truthy(body.Thing.has_gravity(here)) ? Gravity(World.Current) : 0);
    }

    // It met a wall or a thing on its way: it stops there, short of the face, and falls on if it is in the air (its fall kept). What drifts without weight bounces; what was thrown
    // has no speed left here, for tg itself sends it back (hitby_react).
    private void StopAt(Body body, double x, double y, double lift, double vx, double vy, double vl, int dirX, int dirY)
    {
        atom_movable am = body.Thing;
        int tileX = (int)Dm.num(am.x), tileY = (int)Dm.num(am.y);
        if (dirX != 0)
            x = tileX + dirX * (0.5 - WallMargin);
        if (dirY != 0)
            y = tileY + dirY * (0.5 - WallMargin);
        bool gravity = Dm.truthy(am.has_gravity(am.loc as turf)), falls = gravity || body.Throw == null;
        if (gravity || body.Gusts)
            (vx, vy, vl) = (0, 0, Math.Min(vl, 0));
        else
            (vx, vy) = (dirX != 0 ? Bounced(vx) : vx, dirY != 0 ? Bounced(vy) : vy);
        if (body.Gusts)
            (body.HeldX, body.HeldY, body.Gusts, body.Next) = (dirX != 0 ? dirX : body.HeldX, dirY != 0 ? dirY : body.HeldY, false, body.Clock + GustTicks);
        body.Kind = Kind.Fall;
        body.Throw = null;
        Restart(body, x, y, (int)Dm.num(am.z), lift, vx, vy, falls ? vl : 0, gravity ? Gravity(World.Current) : 0);
    }

    // DEVIATION(DV2066): the speed (tiles a tick) of a thing without weight after it came against something.
    private static double Bounced(double speed) => MotionStep.Bounced(speed * MotionMath.SubunitsPerTile) / MotionMath.SubunitsPerTile;

    // The same up and down (tile pixels a tick): it comes off a floor or a ceiling. False when it is too slow for that, or has weight.
    private bool BouncesUpright(Body body, double x, double y, double lift, double vx, double vy, double vl)
    {
        double back = body.Arc.Gravity > 0 ? 0 : Bounced(vl / FlightArc.PixelsPerTile) * FlightArc.PixelsPerTile;
        if (back == 0)
            return false;
        body.Kind = Kind.Fall;
        Restart(body, x, y, body.Arc.Z, lift, vx, vy, back, 0);
        return true;
    }

    private async DmTask Floor(Body body, turf here)
    {
        atom_movable am = body.Thing;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        if (body.Arc.Gravity > 0)
            lift = Math.Max(0, lift - StairsLift(here, x, y));
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        if (body.ImpactLevels > 0)
        {
            // DV435: tg's zImpact as it reaches the floor it fell to: it falls on (tg's zFall to the next level), something takes it, or it lands (onZImpact)
            float levels = body.ImpactLevels;
            turf from = body.ImpactFrom;
            FlightArc fell = body.Arc;
            (body.ImpactLevels, body.ImpactFrom) = (0, null);
            body.Bridging = true;
            try
            {
                await here.zImpact(am, levels, from);
            }
            finally
            {
                body.Bridging = false;
            }
            if (body.ImpactLevels > 0 || !Drives(body) || body.Arc != fell)
                return; // it falls on below, or tg moved it
            if (QDELETED(am) || !ReferenceEquals(am.loc, here))
            {
                Drop(body);
                return;
            }
            Restart(body, x, y, body.Arc.Z, lift, 0, 0, 0, 0); // it lies where it landed (Rest)
            return;
        }
        // open space under it: it goes on falling on the level below (tg's throw does not fall until it ends: can_z_move's ZMOVE_FALL_CHECKS)
        if (lift <= Epsilon && OpenSpace.Below(here) is turf below && Dm.truthy(am.can_z_move(DOWN, here, below, 0)))
        {
            body.Bridging = true;
            try
            {
                await am.zMove(DOWN, below, 0);
            }
            finally
            {
                body.Bridging = false;
            }
            if (QDELETED(am) || !ReferenceEquals(am.loc, below))
            {
                Drop(body);
                return;
            }
            Restart(body, x, y, (int)Dm.num(below.z), lift + LevelPixels, vx, vy, vl, body.Arc.Gravity);
            return;
        }
        if (body.Throw is not null && body.Arc.Gravity == 0)
        {
            await EndOfLevel(body, here is turf_open_space);
            return;
        }
        if (body.Throw is datum_thrownthing tt)
        {
            // tg's landing: finalize (throw_impact on the turf, the drift, zFall, the landed signals)
            Restart(body, x, y, body.Arc.Z, lift, 0, 0, 0, 0);
            await Finalize(tt);
            return;
        }
        if (!BouncesUpright(body, x, y, lift, vx, vy, vl) && !await HandOver(body, vx, vy))
            Slides(body, x, y, body.Arc.Z, lift, vx, vy);
    }

    // DEVIATION(DV2025): what is down and has a box of its own goes on by its own step, from where it came down. False for an item, a mob, and what keeps to tg's tiles.
    private async DmTask<bool> HandOver(Body body, double vx, double vy)
    {
        if (body.Thing is not obj thing || thing is obj_item)
            return false;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        double since = World.Current.Tick - body.Clock;
        Release(thing.dm_id);
        if (await LocomotionSeam.Land(thing, x + vx * since, y + vy * since, lift, vx, vy, body.Force, body.Drift))
            return true;
        Keep(body);
        return false;
    }

    private async DmTask Ceiling(Body body, turf here, bool roofed)
    {
        atom_movable am = body.Thing;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        if (!roofed && OpenSpace.Above(here) is turf above && Dm.truthy(am.can_z_move(UP, here, above, 0)))
        {
            body.Bridging = true;
            try
            {
                await am.zMove(UP, above, 0);
            }
            finally
            {
                body.Bridging = false;
            }
            if (QDELETED(am) || !ReferenceEquals(am.loc, above))
            {
                Drop(body);
                return;
            }
            Restart(body, x, y, (int)Dm.num(above.z), lift - LevelPixels, vx, vy, vl, body.Arc.Gravity);
            return;
        }
        if (body.Throw is not null && body.Arc.Gravity == 0)
        {
            await EndOfLevel(body, !roofed && GET_TURF_ABOVE(here) is not turf);
            return;
        }
        Restart(body, x, y, body.Arc.Z, Math.Min(lift, CeilingOf(am)), vx, vy, -Math.Abs(vl) * CeilingBounce, body.Arc.Gravity);
    }

    // DEVIATION(DV2020): a throw without gravity comes to a floor or a ceiling: it ends there as it does on the ground, and what is not broken bounces off or drifts on slowly along it. Over
    // and under the station there is only space: it flies on beside the last level.
    private async DmTask EndOfLevel(Body body, bool space)
    {
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        if (space && vx * vx + vy * vy >= SkimPace * SkimPace)
        {
            Restart(body, x, y, body.Arc.Z, lift, vx, vy, 0, 0);
            return;
        }
        object on = body.Thing.loc;
        await Finalize(body.Throw);
        if (_bodies.TryGetValue(body.Thing.dm_id, out Body still) && still == body && body.Thing.loc == on && !space)
            BouncesUpright(body, x, y, lift, body.Drift?.X ?? 0, body.Drift?.Y ?? 0, vl);
    }

    /// <summary>DV2020: the way a player's throw without gravity went that is ending now; null for any other: tg reckons that by the tiles to the target.</summary>
    internal static LocomotionSeam.Thrust? WayOf(datum_thrownthing tt)
    {
        if (!Of(World.Current)._bodies.TryGetValue(tt.thrownthing.dm_id, out Body body) || body.Throw != tt || body.Aimed == null || body.Arc.Gravity > 0)
            return null;
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        const int fine = 1 << 16;
        return LocomotionSeam.Thrust.Along((int)(vx * fine), (int)(vy * fine), (int)(vl / FlightArc.PixelsPerTile * fine));
    }

    // The height of a level (tile pixels)
    private static float LevelPixels => ShotGeometry.CeilingPixels;

    private static double CeilingOf(atom_movable am) => ismob(am) ? CeilingPixels - MobHeadroomPixels : CeilingPixels;

    // tg's finalize (waitfor = FALSE), with the seam holding the body: what it does to the thing decides where it rests
    private async DmTask Finalize(datum_thrownthing tt, float? hit = null, object target = null, bool bump = false)
    {
        atom_movable am = tt.thrownthing;
        if (am == null)
            return;
        _bodies.TryGetValue(am.dm_id, out Body body);
        turf before = am.loc as turf;
        if (body != null)
            body.Bridging = true;
        try
        {
            if (bump)
                await am.Bump(target as atom); // tg's own end of a throw at what stands in its way (atoms_movable.dm:991), which something may take over
            if (!bump)
                tt.finalize(hit, target);
            else if (ReferenceEquals(am.throwing, tt))
                tt.finalize();
        }
        finally
        {
            if (body != null)
                body.Bridging = false;
        }
        if (body == null || !_bodies.ContainsKey(am.dm_id))
            return;
        body.Throw = null;
        if (QDELETED(am) || am.loc is not turf now)
        {
            Drop(body);
            return;
        }
        if (body.ImpactLevels > 0)
        {
            body.Kind = Kind.Fall; // DV435: finalize's zFall took it down: FallTo set its fall from where it was
            return;
        }
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        double vl = Math.Min(0, body.Arc.VelocityAt(body.Clock).VLift);
        if (!ReferenceEquals(now, before))
        {
            // zFall took it down (an end over open space): it falls the rest of the way from where it was
            if (before != null && Dm.num(now.x) == Dm.num(before.x) && Dm.num(now.y) == Dm.num(before.y) && Dm.num(now.z) < Dm.num(before.z))
                lift += (Dm.num(before.z) - Dm.num(now.z)) * LevelPixels;
            else
            {
                Drop(body);
                return;
            }
        }
        bool gravity = Dm.truthy(am.has_gravity(now));
        body.Kind = Kind.Fall;
        Restart(body, x, y, (int)Dm.num(now.z), lift, 0, 0, gravity ? vl : 0, gravity ? Gravity(World.Current) : 0);
        if (!gravity || lift <= FloorLift(now, am) + Epsilon)
            await Rest(body);
    }

    // It stopped: an item keeps its point; a big thing settles onto its tile's middle; what the wind, a pull or a drift has hold of slides on
    private async DmTask Rest(Body body)
    {
        atom_movable am = body.Thing;
        if (QDELETED(am) || am.loc is not turf here)
        {
            Drop(body);
            return;
        }
        if (body.Kind != Kind.Slide && await HandOver(body, 0, 0))
            return;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        if (body.Kind != Kind.Slide && (body.Force != null || body.Drift != null || IsOnSlope(am, here)))
        {
            Slides(body, x, y, body.Arc.Z, lift, 0, 0);
            return;
        }
        Release(am.dm_id);
        if (body.Unmoved)
            return;
        int z = (int)Dm.num(here.z);
        bool weightless = !Dm.truthy(am.has_gravity(here));
        if (!weightless)
            lift = Math.Max(lift, FloorLift(here, am));
        if (am is mob_living landed && LocomotionSeam.HasCapsule(World.Current, landed))
        {
            LocomotionSeam.PlaceInFlight(World.Current, landed, x, y, weightless ? lift : lift + StairsLift(here, x, y));
            SetArc(am, FlightArc.None); // the capsule's own position from here on
            return;
        }
        if (am is obj_item || body.Kind == Kind.Slide)
        {
            SetArc(am, !Fills(am) ? FlightArc.Rest(body.Clock, (float)x, (float)y, z, (float)lift) : FlightArc.None); // (a big thing's slide ends in a middle)
            OutputSeam.NoteArrived(am); // DV1030: an item that comes to rest on a solid thing's tile is moved off it
            return;
        }
        double cx = Dm.num(here.x), cy = Dm.num(here.y);
        double dx = cx - x, dy = cy - y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 0.01 && lift < 0.5)
        {
            SetArc(am, FlightArc.None);
            return;
        }
        // (a big thing that nothing carries slides onto the middle)
        Slides(body, x, y, z, 0, 0, 0);
        Keep(body);
        await DmTask.CompletedTask;
    }

    // A capsule mob's capsule stands where its arc is now (LocomotionSeam.PlaceInFlight)
    private static void PlaceCapsule(Body body)
    {
        if (body.Thing is not mob_living mob || QDELETED(mob))
            return;
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        LocomotionSeam.PlaceInFlight(World.Current, mob, x, y, lift);
    }

    private void Drop(Body body)
    {
        Release(body.Thing.dm_id);
        if (!QDELETED(body.Thing))
            SetArc(body.Thing, FlightArc.None);
    }


    private void SetArc(atom_movable am, FlightArc arc)
    {
        if (am.dm_flight == arc)
            return;
        am.dm_flight = arc;
        _announced[am.dm_id] = am;
    }

    // The point of a thing now: its body's, where it lies; without weight it rose from the floor to the height of a hand
    private (double X, double Y, double Lift) PointNow(atom_movable am, double tick)
    {
        bool flies = _bodies.TryGetValue(am.dm_id, out Body b);
        if (flies && b.Kind != Kind.Slide)
            return b.Arc.At(tick);
        (double x, double y, double lift) = flies ? b.Arc.At(tick) : LiesAt(World.Current, am);
        if (!(am.loc is turf here && Dm.truthy(am.has_gravity(here))))
            return (x, y, lift == 0 && am is not mob_living && (am.dm_flight.IsNone || am.dm_flight.IsMoving) ? HandPixels : lift);
        bool own = !flies && LocomotionSeam.TryGetState(World.Current, am.dm_id, out _, out _); // (its height is over the level's floor already)
        return (x, y, own ? lift : lift + StairsLift(here, x, y));
    }

    /// <summary>
    /// Where a thing is that does not fly (tiles, and pixels over the floor): a body and a loose thing at their places, an item at its rest point or its pixel offsets, all else in
    /// the middle of its tile; on the table there, if it stands on tables.
    /// </summary>
    internal static (double X, double Y, double Lift) LiesAt(World world, atom_movable am)
    {
        static double Off(object pixels) => Math.Clamp(Dm.num(pixels) / FlightArc.PixelsPerTile, -OnTile, OnTile);
        if (LocomotionSeam.PlaceIn(world, am) is { } inside)
            return inside;
        FlightArc rest = am.dm_flight;
        if (!rest.IsNone && !rest.IsMoving && rest.Z == (int)Dm.num(am.z))
            return (rest.X0, rest.Y0, rest.Lift0);
        const double subunits = MotionMath.SubunitsPerTile;
        if (am is mob_living or obj && am.loc is turf && LocomotionSeam.TryGetState(world, am.dm_id, out MotionState at, out _))
            return (at.X / subunits, at.Y / subunits, at.Height * FlightArc.PixelsPerTile / subunits);
        if (am is not obj || am.loc is not turf on)
            return (Dm.num(am.x), Dm.num(am.y), 0);
        return am is obj_item ? (Dm.num(on.x) + Off(am.pixel_x), Dm.num(on.y) + Off(am.pixel_y), LiftOn(am, on)) : (Dm.num(on.x), Dm.num(on.y), LiftOn(am, on));
    }

    // ---- tg's fall ----

    /// <summary>DV435: whether <paramref name="thing"/> is falling to a tg impact that comes when it reaches a floor.</summary>
    public static bool FallsToImpact(atom_movable thing)
        => thing != null && World.CurrentOrNull is World world
            && (Of(world)._bodies.TryGetValue(thing.dm_id, out Body b) && b.ImpactLevels > 0 || LocomotionSeam.FallOf(world, thing) is { Levels: > 0f });

    /// <summary>
    /// DV435: the first of the next ticks (1 the next one) on which <paramref name="thing"/>'s tg fall has landed on the lowest floor its open column
    /// lets it reach (protocol 50's UnblockTicks, so its client's prediction walks on with the server); 0 when it is in no such fall.
    /// </summary>
    public short FallLandsIn(atom_movable thing)
    {
        if (!_bodies.TryGetValue(thing.dm_id, out Body body) || body.ImpactLevels <= 0 || body.Arc.Gravity <= 0 || thing.loc is not turf here)
            return 0;
        int levels = 0;
        for (turf t = here; levels < 64 && OpenBelow(thing, t) && GET_TURF_BELOW(t) is turf below; t = below)
            levels++;
        (_, _, double lift) = body.Arc.At(body.Clock);
        double at = LiftTime(body.Arc, body.Clock, lift, -levels * LevelPixels, down: true);
        if (double.IsInfinity(at))
            return 0;
        return (short)Math.Clamp(Math.Ceiling(at - World.Current.Tick) + 1, 1, short.MaxValue);
    }

    /// <summary>
    /// DEVIATION(DV435): tg's fall of <paramref name="falling"/> from <paramref name="from"/> to <paramref name="target"/> (turf.dm:372-373): tg's zMove
    /// now, and tg's zImpact (its damage, its spin, a fall on to the next level) when the thing, falling under gravity from where it was, reaches the
    /// floor it fell to (Floor), not at once; at once where it does not fall down under gravity. A mob on its own feet falls with its body (<see cref="LocomotionSeam"/>).
    /// </summary>
    public static async DmTask FallTo(atom_movable falling, turf from, turf target, float levels)
    {
        World world = World.Current;
        FlightSeam seam = Of(world);
        // where it is before tg's move, which ends a rest point
        seam._bodies.TryGetValue(falling.dm_id, out Body body);
        LocomotionSeam.FallMark own = body == null ? LocomotionSeam.FallOf(world, falling) : null;
        double x, y, lift, vx = 0, vy = 0, vl = 0;
        int z;
        if (body != null)
        {
            (x, y, lift) = body.Arc.At(body.Clock);
            (vx, vy, vl) = body.Arc.VelocityAt(body.Clock);
            z = body.Arc.Z;
        }
        else
        {
            (x, y, lift) = seam.PointNow(falling, world.Tick);
            z = (int)Dm.num(from.z);
        }
        if (body != null)
            body.Bridging = true;
        try
        {
            await falling.zMove(null, target, ZMOVE_CHECK_PULLEDBY);
        }
        finally
        {
            if (body != null)
                body.Bridging = false;
        }
        int below = (int)Dm.num(target.z);
        if (own != null)
            own.New = ReferenceEquals(falling.loc, target) && below < (int)Dm.num(from.z);
        // the top of the stairs takes a one-level fall at once (stairs.dm intercept_zImpact): a walker steps down onto the flight, it does not drop to the floor under it
        if (QDELETED(falling) || !ReferenceEquals(falling.loc, target) || below >= (int)Dm.num(from.z) || !Dm.truthy(falling.has_gravity(target))
            || levels == 1 && Dm.each<obj_structure_stairs>(target.contents).Any(s => Dm.truthy(s.isTerminator())))
        {
            await target.zImpact(falling, levels, from);
            if (own == null && below < z && ReferenceEquals(falling.loc, target) && !Dm.truthy(falling.has_gravity(target)) && (body == null || seam.Drives(body)))
            {
                // out of gravity: it goes on as it went, and sinks to the lower level
                if (body == null)
                    seam.Keep(body = new Body { Thing = falling, Clock = world.Tick });
                body.Kind = body.Throw != null ? Kind.Throw : Kind.Fall;
                seam.Restart(body, x, y, below, lift + (z - below) * LevelPixels, vx, vy, Math.Min(vl, -SinkPixels), 0);
            }
            return;
        }
        if (own != null)
        {
            (own.Thing, own.Levels, own.From) = (falling, levels, from);
            return;
        }
        if (body == null || !seam._bodies.ContainsKey(falling.dm_id))
        {
            body = new Body { Thing = falling, Clock = world.Tick };
            seam.Keep(body);
        }
        body.Kind = body.Throw != null ? Kind.Throw : Kind.Fall;
        seam.Restart(body, x, y, below, lift + (z - below) * LevelPixels, vx, vy, vl, Gravity(world));
        (body.ImpactLevels, body.ImpactFrom) = (levels, from);
    }

    /// <summary>
    /// DEVIATION(DV1700): <paramref name="thing"/>, just made on its tile, falls to the floor from <paramref name="liftPixels"/> over it under
    /// gravity (a folded stepladder's item, let go at the folded ladder's height; what lay on a table that is gone). What slides there falls and keeps its way. Without gravity
    /// it hangs there. Nothing happens to what flies or falls already.
    /// </summary>
    public static void LetFall(atom_movable thing, float liftPixels)
    {
        World world = World.Current;
        FlightSeam seam = Of(world);
        if (thing?.loc is not turf here)
            return;
        bool gravity = Dm.truthy(thing.has_gravity(here));
        (double x, double y, double lift) = LiesAt(world, thing);
        if (seam._bodies.TryGetValue(thing.dm_id, out Body slides))
        {
            if (slides.Kind != Kind.Slide || !gravity)
                return;
            (x, y, lift) = slides.Arc.At(slides.Clock);
            (double vx, double vy, _) = slides.Arc.VelocityAt(slides.Clock);
            seam.Fall(slides, x, y, lift, vx, vy, 0, here);
            return;
        }
        if (!gravity)
        {
            seam.SetArc(thing, FlightArc.Rest(world.Tick, (float)x, (float)y, (int)Dm.num(here.z), liftPixels));
            return;
        }
        var body = new Body { Thing = thing, Clock = world.Tick, Kind = Kind.Fall };
        seam.Keep(body);
        seam.Restart(body, x, y, (int)Dm.num(here.z), liftPixels, 0, 0, 0, Gravity(world));
    }

    // ---- the phase ----

    private static void RunPhase(World world)
    {
        FlightSeam seam = Of(world);
        RunBodies(world, seam);
        seam.RunHoles(world);
        LocomotionSeam.CarryLoads(world); // DV2024: after all that moves things
    }

    private static void RunBodies(World world, FlightSeam seam)
    {
        if (seam._announced.Count > 0)
        {
            // a thing deleted before the replicator read it is not polled for ever
            List<long> gone = null;
            foreach ((long id, atom_movable thing) in seam._announced)
                if (QDELETED(thing)) (gone ??= new List<long>()).Add(id);
            if (gone != null)
                foreach (long id in gone) { seam._announced.Remove(id); seam.Release(id); }
        }
        if (seam._bodies.Count == 0)
        {
            seam._aims.Clear();
            seam._pushed.Clear();
            return;
        }
        seam.WakeUp(world);
        List<long> ids = [.. seam._pushed, .. seam._awake];
        seam._pushed.Clear();
        foreach (long id in ids)
        {
            if (!seam._bodies.TryGetValue(id, out Body body))
                continue;
            if (body.Kind == Kind.Slide && Dm.truthy(body.Thing.pulledby))
            {
                seam.Drop(body); // somebody took hold of it
                continue;
            }
            if (!seam.LooksAlways && Waits(body, world.Tick))
            {
                body.Clock = world.Tick; // nothing happens to it yet
                continue;
            }
            if (body.Throw != null)
            {
                if (body.Throw.thrownthing == body.Thing && ReferenceEquals(body.Thing.throwing, body.Throw) && !QDELETED(body.Throw))
                {
                    seam._awake.Add(id); // (one that sleeps and was pushed wakes)
                    continue; // SSthrowing drives it
                }
                // the throw ended without the seam (deleted, ended by another hand): it falls from where it is
                body.Throw = null;
                body.Kind = Kind.Fall;
                if (QDELETED(body.Thing) || body.Thing.loc is not turf t)
                {
                    seam.Drop(body);
                    continue;
                }
                (double x, double y, double lift) = body.Arc.At(body.Clock);
                seam.Restart(body, x, y, (int)Dm.num(t.z), lift, 0, 0, 0, Dm.truthy(body.Thing.has_gravity(t)) ? Gravity(world) : 0);
            }
            seam._work.Count(UpdateBudget.Work.Flying);
            Waiting.Detach(seam.GoOn(world, body));
        }
        // a click's aim lives for its tick and the next
        if (seam._aims.Count > 0)
        {
            var stale = new List<long>();
            foreach ((long mobId, var aim) in seam._aims)
                if (world.Tick - aim.Tick > 1) stale.Add(mobId);
            foreach (long mobId in stale) seam._aims.Remove(mobId);
        }
    }

    private void Hash(ref StateHasher h)
    {
        if (_bodies.Count == 0)
            return;
        foreach ((long id, Body b) in _bodies)
        {
            h.Add(id);
            h.Add((int)b.Kind);
            h.Add(b.Clock);
            FlightArc a = b.Arc;
            h.Add(a.StartTick);
            h.Add(a.X0);
            h.Add(a.Y0);
            h.Add(a.Z);
            h.Add(a.Lift0);
            h.Add(a.VX);
            h.Add(a.VY);
            h.Add(a.VLift);
            h.Add(a.Gravity);
            h.Add(a.ToX);
            h.Add(a.ToY);
            h.Add(a.RampTicks);
            h.Add(Math.Round(b.Next, 6)); // (worked out anew on the way it differs in the last digits)
            h.Add(b.HeldX);
            h.Add(b.HeldY);
            h.Add(b.Drift?.X ?? 0);
            h.Add(b.Drift?.Y ?? 0);
            b.Force?.Hash(ref h);
            h.Add(b.ImpactLevels);
            if (b.WakesAt != 0)
                h.Add(b.WakesAt); // hashed only when set, as NoClip
            if (b.Gusts)
                h.Add(0x4755);
        }
    }
}
