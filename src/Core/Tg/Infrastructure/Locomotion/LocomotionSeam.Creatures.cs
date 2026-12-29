using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2006): a creature walks with a body of its own, as a player does, and not from tile to tile (docs/ai/specs/real-3d.md, section 5.5).
// tg's AI still decides who goes where, how near and how fast, and its move loops still run: a firing of a loop does not move the creature a tile but
// keeps up its walk (Walk) and answers as tg's step would. The locomotion phase steers the body along the walk every tick, on the same controller and
// with the same crossings (tg's Move) as a player's, so what a tile does to one who enters it happens as before.

public static partial class LocomotionSeam
{
    /// <summary>How a creature goes where it is told to.</summary>
    internal enum WalkKind : byte
    {
        /// <summary>To the target, by a way round what stands between.</summary>
        Way,

        /// <summary>Straight at it.</summary>
        Straight,

        /// <summary>Away from it.</summary>
        Away,

        /// <summary>Straight at it, at the speed tg gives a charge.</summary>
        Charge,
    }

    // Where a creature goes: a move loop keeps the walk up as long as it fires (Owner), or it is one step of the creature's own.
    internal sealed class Walk
    {
        internal datum_move_loop Owner;
        internal WalkKind Kind;
        internal atom Target; // null: the point (X, Y), subunits, of the level it stands on
        internal int X, Y;
        internal float Near; // how many of tg's tiles from the target it stops
        internal float Delay; // tg's deciseconds for a tile
        internal long Until; // the last tick it goes on without a new firing
        internal bool Firm; // a sidestep: a loop waits for its end
        internal bool There;

        // where the body was at the last firing, for its answer
        internal int FiredX, FiredY, FiredHeight;
        internal long FiredAt;

        // what it heads for until it looks again: the target itself (Direct) or a point of its way
        internal bool Direct;
        internal int AimX, AimY;
        internal bool Level; // one on wings stays as high as it is on the way there
        internal long LookAt;
        internal (int X, int Y) LookedFrom;
        internal (int X, int Y, int Z) LookedTo;

        // its way, which point of it is the next (the one before that is where it set out or has been), the tile it leads to, and whether the way to the next is a flight
        // of stairs, a fall or a flight; the search for one, when it may ask again, and how often in a row there was none
        internal List<WayPoint> Way;
        internal int At;
        internal (int X, int Y, int Z) WayTo;
        internal bool Climbs;
        internal WaySearch Search;
        internal long AskAt;
        internal int Failed;

        // the side on which it goes round what is in its way (1 right, -1 left), and whether it gets on at all
        internal sbyte Side;
        internal int SeenX, SeenY, SeenHeight, Stuck;
        internal long CheckAt;

        internal void Hash(ref StateHasher h)
        {
            h.Add((int)Kind);
            h.Add((Target as atom_movable)?.dm_id ?? 0);
            h.Add(X);
            h.Add(Y);
            h.Add(Near);
            h.Add(Delay);
            h.Add(Until);
            h.Add(There);
            h.Add(AimX);
            h.Add(AimY);
            h.Add(Level);
            h.Add((int)Side);
        }
    }

    // Where a walk leads now: a point, the body that stands there with its radius (0 for one that is in nobody's way), or a whole tile (Floor), which the creature may
    // be unable to enter (Solid, also for a thing that fills its tile). How high over the floor it is, and whether another level keeps the creature from it (Away).
    internal readonly record struct Goal(int X, int Y, int Z, long Body, int Radius, bool Solid, bool Floor, int Height = 0, bool Away = false)
    {
        internal (int X, int Y) Tile => (MotionMath.TileOf(X), MotionMath.TileOf(Y));

        internal (int X, int Y, int Z) Place => (MotionMath.TileOf(X), MotionMath.TileOf(Y), Z);
    }

    private const int LookTicks = 5; // it looks for its way again after so many ticks, or on another tile
    private const int AskTicks = 20; // and searches for one at most so often
    private const int CheckTicks = 10; // how often it notices that it does not get on
    private const int RestTicks = 10; // how often a body is looked at that nothing moves
    private const int WakeTicks = 20; // and how long after a belt, a drift, the wind or a pull had it

    // subunits, 128 to the metre
    private const int OnPoint = 26; // at a point: within 0.2 m of it
    private const int EdgeGap = 38; // one tile away: 0.3 m from edge to edge, from head to foot too
    private const int Farther = 32; // it follows once its target is 0.25 m farther than where it stopped
    private const int Ahead = 77; // it goes round bodies nearer than 0.6 m
    private const int Queue = 192; // and waits behind one that stands before its goal, when the goal is nearer than 1.5 m

    private const int TurnStep = 4551; // it turns 25 degrees a tick

    // ---- bodies ----

    /// <summary>A living mob was made: it has a body from now on, with a player in it or without.</summary>
    internal static void Embody(mob_living mob)
    {
        World world = World.CurrentOrNull;
        if (world != null && Seam.Of(world).Installed && HasBody(mob))
            Register(mob);
    }

    // The mobs that were there before the phase was added.
    private static void EmbodyAll(Seam seam)
    {
        if (seam.Embodied)
            return;
        seam.Embodied = true;
        foreach (mob_living mob in Dm.each<mob_living>(GLOB?.mob_living_list))
            if (HasBody(mob))
                Register(mob);
    }

    // (a dummy is a picture for a menu)
    private static bool HasBody(mob_living mob) => mob is not mob_living_carbon_human_dummy;

    /// <summary>Whether a mob's body stands in the way of others, and others in its way: as in tg one that is dense and lets no mobs pass.</summary>
    internal static bool Blocks(mob_living mob) => Dm.truthy(mob.density) && !Dm.truthy(Dm.bitand(mob.pass_flags, PASSMOB));

    /// <summary>The narrowest and the widest body, tiles (0.2 and 0.9 m): the widest still passes a door.</summary>
    internal const float Narrowest = 0.1f, Widest = 0.45f;

    // A body's half width as a share of its picture's width, from the front and from the side together: limbs, wings and a tail are in the picture and stop nobody.
    private const float PictureShare = 0.35f;

    // The half width of a body, tiles: a human's is one for all, a creature's goes by its picture.
    internal static float RadiusOf(Capsule c)
    {
        mob_living mob = c.Mob;
        if (mob is mob_living_carbon_human)
            return c.Radius = MotionMath.DefaultRadius;
        if (c.Radius > 0f && c.SizedAt == mob.current_size && Dm.eq(c.SizedIcon, mob.icon))
            return c.Radius;
        (c.SizedAt, c.SizedIcon) = (mob.current_size, mob.icon);
        float before = c.Radius;
        c.Radius = RadiusOf(mob);
        if (before > 0f && c.Radius > before && c.OnGrid && !c.State.Slide.Active && !c.Lean.Leans)
            MotionStep.ClampToTile(ref c.State, c.State.TileX, c.State.TileY, c.Radius); // grown beside a wall
        return c.Radius;
    }

    internal static float RadiusOf(mob_living mob)
    {
        if (mob.mob_size == MOB_SIZE_TINY)
            return Narrowest;
        float front = Bodies.PictureOf(mob, MotionDir.South)?.Width ?? 0f, side = Bodies.PictureOf(mob, MotionDir.East)?.Width ?? 0f;
        return front > 0f && side > 0f ? Math.Clamp(PictureShare * MathF.Sqrt(front * side) / 2f, Narrowest, Widest) : MotionMath.DefaultRadius; // (tiles of 2 m)
    }

    private static int Subunits(float radius) => MotionMath.Quantize(radius);

    /// <summary>How wide a mob's body is for others, tiles; 0 for one in nobody's way.</summary>
    public static float BodyRadius(World world, long mobId)
    {
        Seam seam = Seam.Of(world);
        return seam.Capsules.TryGetValue(mobId, out Capsule c) && c.LetsTo != long.MaxValue ? OwnRadius(c) : 0f;
    }

    /// <summary>The half width of a mob's body, tiles, in the way of others or not; a person's for one without a body.</summary>
    internal static float WidthOf(World world, atom_movable mob)
        => Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) ? RadiusOf(c) : MotionMath.DefaultRadius;

    // In this tick: one that lets the others through does so from a tick on that the clients know ahead.
    private static float BodyRadius(World world, Capsule c) => world.Tick >= c.LetsFrom && world.Tick < c.LetsTo ? 0f : OwnRadius(c);

    private static float OwnRadius(Capsule c) => !Blocks(c.Mob) ? 0f : c.Radius > 0f ? c.Radius : RadiusOf(c);

    // Whether a creature's own step would take it onto ground it should not tread on (lava, a chasm); a charge, the wind, a shove and a drift do not ask.
    private static bool WalksIntoHarm(Capsule c, turf to, MotionEvents events, in MotionParams parameters)
        => c.Mob.client == null && c.Framed && c.Walk?.Kind != WalkKind.Charge && to != null && !events.Drifting && !c.State.Flow.Active
            && !parameters.Belt.Active && !c.State.Lurch.Active && c.Walk is not { Climbs: true } && !IsSafe(c.Mob, to);

    private static bool StandsOnBelt(mob_living mob)
    {
        if (mob.loc is turf here)
            foreach (atom thing in here.dm_held)
                if (thing is obj_machinery_conveyor)
                    return true;
        return false;
    }

    // A body that nobody steers and nothing moves is looked at twice a second only.
    internal static bool Rests(World world, Capsule c)
    {
        mob_living mob = c.Mob;
        if (mob.client != null || c.Walk != null || world.Tick <= c.WakeUntil || world.Tick < c.AsideUntil || world.Tick < c.LetsTo || (world.Tick + c.Id) % RestTicks == 0)
            return false;
        if (!c.OnGrid)
            return true;
        MotionState s = c.State;
        return !s.Slide.Active && !s.Lurch.Active && !s.Flow.Active && (s.Height == 0 || Floats(mob)) && s.VelH == 0 && c.Stood && s.VelX == 0 && s.VelY == 0 && s.Yaw == c.Look && (byte)Dm.num(mob.dir) == c.DirSeen
            && mob.drift_handler == null
            && s.Posture == (DeadBasicLying.Lies(mob) ? Posture.Lying : Posture.Standing) && StandsOn(mob, c.Tile.X, c.Tile.Y, s.Z);
    }

    // A creature whose body walks: one without a player, on a turf.
    private static bool TryCreature(atom_movable moving, out World world, out Seam seam, out Capsule c)
    {
        (world, seam, c) = (World.CurrentOrNull, null, null);
        if (world == null || moving is not mob_living mob || mob.client != null)
            return false;
        seam = Seam.Of(world);
        return seam.Capsules.TryGetValue(mob.dm_id, out c) && ReferenceEquals(c.Mob, mob) && c.OnGrid;
    }

    /// <summary>Whether a mob without a player walks with its body, where tg moves it from tile to tile.</summary>
    internal static bool IsCreature(atom moving) => TryCreature(moving as atom_movable, out _, out _, out _);

    // What a player's own client asks before it moves, for one without: nothing holds it.
    private static bool MayWalk(mob_living mob)
        => mob.stat != DEAD && mob.buckled == null && Dm.truthy(Dm.bitand(mob.mobility_flags, MOBILITY_MOVE)) && !HAS_TRAIT(mob, TRAIT_NO_TRANSFORM)
            && !HAS_TRAIT(mob, TRAIT_AI_MOVEMENT_HALTED) && !(mob.pulledby != null && Dm.truthy(INCAPACITATED_IGNORING(mob, INCAPABLE_STASIS)));

    // ---- orders ----

    /// <summary>
    /// A firing of a move loop: true when its mover walks with its body, which goes on along this loop from now on; <paramref name="answer"/> is what tg's step would
    /// have answered (<c>MOVELOOP_SUCCESS</c> when the body got on since the last firing, <c>MOVELOOP_FAILURE</c> when it did not or is where it should be).
    /// </summary>
    internal static bool TryWalk(datum_move_loop loop, WalkKind kind, atom target, float near, out object answer)
    {
        answer = MOVELOOP_FAILURE;
        if (!TryCreature(loop.moving, out World world, out Seam seam, out Capsule c))
            return false;
        if (target == null)
            return true;
        Walk w = c.Walk;
        if (w != null && !ReferenceEquals(w.Owner, loop) && Holds(world, w, kind))
        {
            answer = MOVELOOP_NOT_READY;
            return true;
        }
        bool started = w == null || !ReferenceEquals(w.Owner, loop);
        if (started)
            c.Walk = w = Seen(new Walk { Owner = loop, FiredX = c.State.X, FiredY = c.State.Y, FiredHeight = HeightOf(seam, c), FiredAt = world.Tick }, world, seam, c);
        (w.Kind, w.Target, w.Near, w.Delay) = (kind, target, near, loop.delay);
        w.Until = world.Tick + Math.Max(1, (int)MathF.Ceiling(loop.delay / MotionMath.TickDeciseconds - 1e-3f)) + 2;
        double way = Length(c.State.X - w.FiredX, c.State.Y - w.FiredY, HeightOf(seam, c) - w.FiredHeight), whole = SpeedOf(seam, c, w) * (world.Tick - w.FiredAt);
        (w.FiredX, w.FiredY, w.FiredHeight, w.FiredAt) = (c.State.X, c.State.Y, HeightOf(seam, c), world.Tick);
        if (started)
            answer = MOVELOOP_NOT_READY;
        else if (!w.There && way * 4 >= whole)
            answer = MOVELOOP_SUCCESS;
        return true;
    }

    // How high its feet are over the lowest floor, subunits.
    private static int HeightOf(Seam seam, Capsule c) => c.State.Z * seam.View.LevelHeight + c.State.Height;

    // Its body is where it has just been seen: from here on it has to get on.
    private static Walk Seen(Walk w, World world, Seam seam, Capsule c)
    {
        (w.SeenX, w.SeenY, w.SeenHeight, w.CheckAt) = (c.State.X, c.State.Y, HeightOf(seam, c), world.Tick + CheckTicks);
        return w;
    }

    /// <summary>Whether a creature's body stands where its walk leads.</summary>
    internal static bool IsThere(atom_movable moving) => TryCreature(moving, out _, out _, out Capsule c) && c.Walk is { There: true };

    // Whether a walk goes on though another loop wants the body: a charge, and a sidestep that is not over.
    private static bool Holds(World world, Walk w, WalkKind other)
        => !Ended(world, w) && (w.Firm || w.Kind == WalkKind.Charge && other != WalkKind.Charge);

    private static bool Ended(World world, Walk w) => world.Tick > w.Until || w.Owner != null && QDELETED(w.Owner);

    /// <summary>
    /// One step of a creature's own (it wanders, it steps aside): with a body it walks to about the middle of the next tile, at the speed it goes with; without one it
    /// takes tg's step. True when nothing solid is in the way.
    /// </summary>
    internal static async DmTask<object> WalkStep(atom_movable moving, atom to, object dir = null, bool firm = false)
    {
        if (to is not turf next || !TryCreature(moving, out World world, out Seam seam, out Capsule c) || (int)next.z != c.State.Z)
            return await moving.Move(to, dir);
        if (c.Walk != null && Holds(world, c.Walk, WalkKind.Straight))
            return Dm.FALSE;
        int r = Subunits(RadiusOf(c)), loose = Math.Max(0, MotionMath.SubunitsPerTile / 2 - r - 8);
        bool solid = seam.Sees(c).IsSolid((int)next.x, (int)next.y, c.State.Z);
        Walk w = Seen(new Walk
        {
            Kind = WalkKind.Straight,
            X = (int)next.x * MotionMath.SubunitsPerTile + (solid ? 0 : (int)rand(-loose, loose)),
            Y = (int)next.y * MotionMath.SubunitsPerTile + (solid ? 0 : (int)rand(-loose, loose)),
            Delay = PaceOf(c.Mob),
            Firm = firm,
        }, world, seam, c);
        w.Until = world.Tick + (long)Math.Ceiling(Length(w.X - c.State.X, w.Y - c.State.Y) / SpeedOf(seam, c, w)) + seam.Feel.AccelTicks + seam.Feel.DecelTicks;
        c.Walk = w;
        return solid ? Dm.FALSE : Dm.TRUE;
    }

    // tg's deciseconds a tile of a creature that walks by itself.
    private static float PaceOf(mob_living mob)
    {
        float pace = mob.ai_controller is datum_ai_controller mind ? mind.movement_delay
            : mob is mob_living_simple_animal_hostile hostile ? hostile.move_to_delay : Dm.num(mob.cached_multiplicative_slowdown);
        return Math.Max(pace, 1f);
    }

    // Subunits a tick. A charge keeps tg's own speed; walking goes by the speed scale, as the players' does.
    private static double SpeedOf(Seam seam, Capsule c, Walk w)
        => MotionMath.TilesPerTickFor(w.Delay, w.Kind == WalkKind.Charge ? 1f : c.Scaled(seam.SpeedScale)) * MotionMath.SubunitsPerTile;

    /// <summary>
    /// A creature swerves (tg's dodge, one step to the side of its way): for a tile's time its body goes 45 degrees to the left or the right. False for one that goes
    /// from tile to tile.
    /// </summary>
    internal static bool Swerve(mob_living mob)
    {
        if (!TryCreature(mob, out World world, out Seam seam, out Capsule c) || !c.Bridging || c.Walk == null)
            return false;
        (c.AsideEast, c.AsideNorth) = Turned(c.Frame.MoveX / (double)MotionInput.MaxMove, c.Frame.MoveY / (double)MotionInput.MaxMove, prob(50) ? Math.PI / 4 : -Math.PI / 4);
        c.AsideUntil = world.Tick + (long)Math.Ceiling(MotionMath.SubunitsPerTile / SpeedOf(seam, c, c.Walk));
        return true;
    }

    /// <summary>A creature looks at something, wherever that is: its body turns there, not only to the side tg's <c>dir</c> names.</summary>
    internal static void LookAt(mob_living mob, atom target)
    {
        if (!TryCreature(mob, out World world, out _, out Capsule c) || Reach.Outermost(target) is not atom_movable seen || seen == mob)
            return;
        (double x, double y, _, _, _) = Bodies.PlaceOf(world, seen);
        double east = x * 8 - c.State.X, north = y * 8 - c.State.Y;
        if (Length(east, north) < 1)
            return;
        (c.Look, c.DirSeen) = (Bearing(east, north), (byte)Dm.num(mob.dir));
    }

    // ---- steering ----

    // What a creature's body wants this tick: along its walk, turned to the way it goes.
    private static MotionInput Steer(World world, Seam seam, Capsule c)
    {
        mob_living mob = c.Mob;
        double east = 0, north = 0, up = 0;
        StopYielding(world, seam, c);
        if (c.Walk is { } walk && Ended(world, walk))
            c.Walk = null;
        if (c.OnGrid && !c.State.Slide.Active && (c.Walk != null || world.Tick < c.AsideUntil) && MayWalk(mob))
            (east, north, up) = world.Tick < c.AsideUntil ? (c.AsideEast, c.AsideNorth, 0) : Heading(world, seam, c, c.Walk);
        byte dir = (byte)Dm.num(mob.dir);
        if (east != 0 || north != 0)
        {
            if (c.Walk?.Owner is not { } loop || !Dm.truthy(Dm.bitand(loop.flags, MOVEMENT_LOOP_NO_DIR_UPDATE))) // (one that backs off keeps its face to the other)
                c.Look = Sideways(mob, Bearing(east, north), c.State.Yaw);
        }
        else if (dir != c.DirSeen)
            c.Look = (ushort)(ShotGeometry.YawOfDir(dir) << 8);
        c.DirSeen = dir;
        int turn = (short)(ushort)(c.Look - c.State.Yaw);
        var yaw = (ushort)(c.State.Yaw + Math.Clamp(turn, -TurnStep, TurnStep));
        c.Framed = east != 0 || north != 0 || up != 0;
        return c.Frame = new MotionInput(0, (sbyte)Math.Round(east * MotionInput.MaxMove), (sbyte)Math.Round(north * MotionInput.MaxMove), yaw, MotionInputFlags.None, (sbyte)Math.Round(up * MotionInput.MaxMove));
    }

    // One that walks sideways (a crab) turns a shoulder the way it goes, the nearer one.
    private static ushort Sideways(mob_living mob, ushort way, ushort now)
    {
        if (ListenerOf<datum_element_sideway_movement>(mob, COMSIG_MOB_CLIENT_MOVED) == null)
            return way;
        ushort right = (ushort)(way - MotionFacing.QuarterTurn), left = (ushort)(way + MotionFacing.QuarterTurn);
        return Math.Abs((int)(short)(ushort)(right - now)) <= Math.Abs((int)(short)(ushort)(left - now)) ? right : left;
    }

    // The way along a walk (a vector of at most 1, east, north and up); none where the creature should stand.
    private static (double East, double North, double Up) Heading(World world, Seam seam, Capsule c, Walk w)
    {
        if (!TryGoal(world, seam, c, w, out Goal goal))
            return default;
        double left = Left(c, w, goal);
        w.There = left <= (w.There ? Farther : 0);
        if (w.There)
        {
            Seen(w, world, seam, c);
            if (w.Owner == null)
                c.Walk = null;
            return default;
        }
        Check(world, seam, c, w);
        (int x, int y) = w.Kind switch
        {
            WalkKind.Way => Next(world, seam, c, w, goal),
            WalkKind.Away => Flee(world, seam, c, w, goal),
            _ => (goal.X, goal.Y),
        };
        double east = x - c.State.X, north = y - c.State.Y, far = Length(east, north), speed = SpeedOf(seam, c, w);
        bool last = x == goal.X && y == goal.Y;
        int up = RiseOf(seam, c, w, goal, last);
        if (far < 1 && up == 0)
            return default;
        (east, north) = far < 1 ? default : (east / far, north / far);
        double flat = !last ? far : goal.Z == c.State.Z ? left : Math.Max(0, far - GoalOf(c, w.Near, goal).Until), way = Length(flat, up), along = 1, climb = 0;
        if (up != 0 && !last && w.Climbs && w.Way[w.At].Kind == WayKind.Flight) // through a hole: over to its middle first, and there up or down
            (along, climb) = far >= speed ? (1, 0) : (far / speed, Math.Sign(up) * Math.Sqrt(1 - far * far / (speed * speed)));
        else if (up != 0)
            (along, climb) = (flat / way, up / way);
        if (w.Kind == WalkKind.Charge)
            return (east * along, north * along, climb);
        if (far >= 1 && !Round(seam, c, w, goal, flat, ref east, ref north))
            along = 0;
        // slower at the end, so that it stops where it should
        double share = last ? Math.Clamp(way / (speed * (1 + seam.Feel.DecelTicks / 2.0)), 0.1, 1) : 1;
        return (east * along * share, north * along * share, climb * share);
    }

    // How much higher one on wings has to get (subunits): to where its goal is, or onto the floor of the level where the next point of its way lies.
    private static int RiseOf(Seam seam, Capsule c, Walk w, in Goal goal, bool last)
    {
        if (w.Level || w.Kind == WalkKind.Away || !Floats(c.Mob))
            return 0;
        (int z, int height) = last ? (goal.Z, goal.Height) : (w.Climbs ? w.Way[w.At].Z : c.State.Z, 0);
        return (z - c.State.Z) * seam.View.LevelHeight + height - c.State.Height;
    }

    private static bool TryGoal(World world, Seam seam, Capsule c, Walk w, out Goal goal)
    {
        goal = new Goal(w.X, w.Y, c.State.Z, 0, 0, false, false);
        return w.Target == null ? w.Owner == null : TryGoal(world, seam, c, w.Target, out goal, levels: w.Kind == WalkKind.Way || Floats(c.Mob));
    }

    // (levels: also one on another level that a way may lead to)
    private static bool TryGoal(World world, Seam seam, Capsule c, atom target, out Goal goal, bool levels = false)
    {
        goal = default;
        atom outer = Reach.Outermost(target);
        if (QDELETED(target) || get_turf(outer) is not turf on || (int)on.z != c.State.Z && !(levels && AreJoined(world, (int)on.z, c.State.Z)))
            return false;
        bool stands = false; // on the floor, beside whatever else is on its tile
        int x = (int)on.x * MotionMath.SubunitsPerTile, y = (int)on.y * MotionMath.SubunitsPerTile, radius = 0, height = 0;
        long body = 0;
        if (outer is not atom_movable thing)
        {
            int inside = Math.Max(0, MotionMath.SubunitsPerTile / 2 - Subunits(c.Radius) - 8); // the point of the tile nearest to the body
            (x, y) = (Math.Clamp(c.State.X, x - inside, x + inside), Math.Clamp(c.State.Y, y - inside, y + inside));
        }
        else
        {
            (double east, double north, _, _, _) = Bodies.PlaceOf(world, thing);
            (x, y) = ((int)(east * 8), (int)(north * 8));
            if (seam.Capsules.TryGetValue(thing.dm_id, out Capsule other))
                (body, radius, height, stands) = (other.Id, other.State.Posture == Posture.Standing && Blocks(other.Mob) && Blocks(c.Mob) ? Subunits(RadiusOf(other)) : 0, other.State.Height,
                    other.OnGrid && other.State.Height <= MotionStep.StepUp);
            else if (thing is obj_vehicle_sealed_mecha)
                (body, radius) = (thing.dm_id, Subunits(MotionMath.MechRadius));
        }
        (int tx, int ty) = (MotionMath.TileOf(x), MotionMath.TileOf(y));
        goal = new Goal(x, y, (int)on.z, body, radius, !stands && (tx, ty, (int)on.z) != c.Tile && seam.Sees(c).IsSolid(tx, ty, (int)on.z), outer is turf, height);
        goal = goal with { Away = goal.Z != c.State.Z && !IsOverOrUnder(seam, c, goal) };
        return true;
    }

    // Whether something on another level is an arm's length above the creature's head or under its feet, with no floor in between.
    private static bool IsOverOrUnder(Seam seam, Capsule c, in Goal goal)
    {
        int up = (goal.Z - c.State.Z) * seam.View.LevelHeight + goal.Height - c.State.Height, upper = Math.Max(goal.Z, c.State.Z);
        (int x, int y) = goal.Tile;
        return Math.Abs(up) <= MotionStep.BodyHeight + EdgeGap + (c.Walk is { There: true } ? Farther : 0)
            && seam.View.ShapeAt(x, y, upper).Through && seam.View.ShapeAt(c.State.TileX, c.State.TileY, upper).Through;
    }

    // How far (subunits) it still has to go: n tiles away are 2n metres between the middles, one is an arm's length, none is the place itself.
    private static double Left(Capsule c, Walk w, in Goal goal)
        => w.Kind == WalkKind.Away ? w.Near * MotionMath.SubunitsPerTile - Length(goal.X - c.State.X, goal.Y - c.State.Y) : Left(c, w.Near, goal);

    private static double Left(Capsule c, float near, in Goal goal)
    {
        double east = goal.X - c.State.X, north = goal.Y - c.State.Y;
        if (goal.Away)
            return Length(east, north) + Math.Abs(goal.Z - c.State.Z) * MotionMath.SubunitsPerTile; // (it is not there before it is on that level)
        if (near >= 2f)
            return Length(east, north) - near * MotionMath.SubunitsPerTile;
        if (goal.Solid || goal.Floor && near >= 1f)
        {
            const int half = MotionMath.SubunitsPerTile / 2;
            (int tx, int ty) = goal.Tile;
            east = Math.Max(0, Math.Abs(tx * MotionMath.SubunitsPerTile - c.State.X) - half);
            north = Math.Max(0, Math.Abs(ty * MotionMath.SubunitsPerTile - c.State.Y) - half);
        }
        return Length(east, north) - StopOf(c, near, goal);
    }

    // How near its middle comes to the goal's, or to the edge of a tile.
    private static int StopOf(Capsule c, float near, in Goal goal)
    {
        int r = Subunits(c.Radius) + goal.Radius;
        return near >= 1f ? r + EdgeGap : goal.Solid || goal.Radius > 0 ? r + 6 : goal.Floor ? 4 : OnPoint;
    }

    /// <summary>
    /// How many of tg's tiles a creature is from something, for its mind (<c>get_dist(pawn, target)</c>): 0 and 1 where a walk to it with that distance would end, more
    /// by the metres between them. For one that goes from tile to tile it is tg's.
    /// </summary>
    internal static float TilesTo(atom pawn, atom target)
    {
        if (!TryCreature(pawn as atom_movable, out World world, out Seam seam, out Capsule c) || target == null || !TryGoal(world, seam, c, target, out Goal goal, levels: true))
            return get_dist(pawn, target);
        if (goal.Away)
            return Math.Max(2f, get_dist(pawn, target));
        RadiusOf(c);
        if (goal.Floor && !goal.Solid ? ReferenceEquals(c.Mob.loc, target) : goal.Z == c.State.Z && Left(c, 0f, goal) <= Farther)
            return 0f;
        return Left(c, 1f, goal) <= Farther ? 1f : Math.Max(1.01f, (float)(Length(goal.X - c.State.X, goal.Y - c.State.Y) - Farther) / MotionMath.SubunitsPerTile);
    }

    // Twice a second: one that does not get on tries the other side, then another way.
    private static void Check(World world, Seam seam, Capsule c, Walk w)
    {
        if (world.Tick < w.CheckAt)
            return;
        bool stuck = Math.Abs(c.State.X - w.SeenX) + Math.Abs(c.State.Y - w.SeenY) + Math.Abs(HeightOf(seam, c) - w.SeenHeight) < 16;
        Seen(w, world, seam, c);
        if (!stuck)
        {
            w.Stuck = 0;
            return;
        }
        w.Side = (sbyte)-w.Side;
        w.LookAt = 0;
        if (++w.Stuck % 2 == 0 && w.Way != null)
        {
            LoseWay(w);
            w.AskAt = 0;
        }
    }

    // Away from the target: straight, or as near to that as there is room to go.
    private static (int X, int Y) Flee(World world, Seam seam, Capsule c, Walk w, in Goal goal)
    {
        (int, int) from = (c.State.TileX, c.State.TileY);
        if (world.Tick < w.LookAt && from == w.LookedFrom)
            return (w.AimX, w.AimY);
        (w.LookAt, w.LookedFrom) = (world.Tick + LookTicks, from);
        if (w.Side == 0)
            w.Side = 1;
        double east = c.State.X - goal.X, north = c.State.Y - goal.Y, far = Length(east, north);
        (east, north) = far < 1 ? (0, 1) : (east / far, north / far);
        Wayfarer who = WhoOf(world, seam, c);
        foreach (int eighth in (ReadOnlySpan<int>)[0, 1, -1, 2, -2, 3, -3])
        {
            (double e, double n) = Turned(east, north, eighth * w.Side * Math.PI / 4);
            (int x, int y) = (c.State.X + (int)(e * MotionMath.SubunitsPerTile), c.State.Y + (int)(n * MotionMath.SubunitsPerTile));
            if (!IsStraight(who, c, new WayGoal(x, y, c.State.Z, Height: c.State.Height), out _))
                continue;
            (w.AimX, w.AimY) = (x, y);
            return (x, y);
        }
        return (w.AimX, w.AimY) = (c.State.X, c.State.Y); // cornered
    }

    // Round the nearest body ahead, on the side its middle is not on. False where it should wait: another stands before its goal already.
    private static bool Round(Seam seam, Capsule c, Walk w, in Goal goal, double left, ref double east, ref double north)
    {
        List<CapsuleObstacle> near = seam.Around;
        near.Clear();
        int r = Subunits(c.Radius);
        seam.View.GatherCapsules(c.State.X, c.State.Y, c.State.Z, r + Ahead + Subunits(Widest), c.Id, near);
        double nearest = double.MaxValue, ox = 0, oy = 0, apart = 0, beside = 0;
        foreach (CapsuleObstacle o in near)
        {
            double x = o.X - c.State.X, y = o.Y - c.State.Y, along = x * east + y * north, across = x * north - y * east, both = r + Subunits(o.Radius) + 4;
            if (o.Id == goal.Body || along <= 0 || along - both > Math.Min(Ahead, left) || Math.Abs(across) >= both || Length(x, y) >= nearest)
                continue;
            (nearest, ox, oy, apart, beside) = (Length(x, y), x, y, both, across);
        }
        if (nearest == double.MaxValue)
        {
            w.Side = 0;
            return true;
        }
        if (goal.Body != 0 && left < Queue && nearest <= apart + 8)
            return false;
        if (w.Side == 0)
            w.Side = (sbyte)(beside > 0 ? -1 : 1);
        if (nearest < 1)
            return true;
        (east, north) = Turned(ox / nearest, oy / nearest, w.Side * (nearest > apart ? Math.Asin(apart / nearest) : Math.PI / 2));
        return true;
    }

    private static bool IsSafe(mob_living mob, turf ground) => ground != null && Dm.truthy(ground.can_cross_safely(mob));

    private static double Length(double x, double y, double z = 0) => Math.Sqrt(x * x + y * y + z * z);

    // A vector (east, north) turned clockwise.
    private static (double East, double North) Turned(double east, double north, double angle)
    {
        (double sin, double cos) = Math.SinCos(angle);
        return (east * cos + north * sin, north * cos - east * sin);
    }

    private static ushort Bearing(double east, double north) => (ushort)((int)Math.Round(Math.Atan2(east, north) / (2 * Math.PI) * 65536.0) & 0xFFFF);

    // ---- meeting others ----

    /// <summary>Whether a creature's Bump is its body touching another one: the bump's own signals run, tg's swap and push of a tile's step do not.</summary>
    internal static bool IsTouching(mob_living mob)
        => World.CurrentOrNull is World world && Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) && c.Touching;

    private const int AsideTicks = 6; // a creature that steps aside does so for 0.3 s
    private const int YieldTicks = 10; // one that still stands in the way after 0.5 s lets the other through; it says so Flow.Period ticks ahead

    // Where tg swaps two that meet, the one that has a mind of its own steps out of the other's way; when it cannot, it lets the other pass. (A body a player has left
    // stands where it is, as any other player's.)
    private static void GiveWay(World world, Seam seam, Capsule c, Capsule other)
    {
        if (other.Mob.client != null || other.Mob.ai_controller == null && other.Mob is not mob_living_simple_animal || other.State.Slide.Active || other.Mob.buckled != null
            || !Dm.truthy(c.Mob.can_mobswap_with(other.Mob)))
            return;
        long tick = world.Tick;
        if (tick > other.MetAt + YieldTicks * 2)
            other.MetSince = tick;
        other.MetAt = tick;
        if (tick - other.MetSince >= YieldTicks - Flow.Period)
        {
            if (tick >= other.LetsTo)
                (other.LetsFrom, other.LetsTo) = (tick + Flow.Period, long.MaxValue);
            other.YieldUntil = tick + Flow.Period + YieldTicks;
        }
        if (tick < other.AsideUntil)
            return;
        double x = other.State.X - c.State.X, y = other.State.Y - c.State.Y, wish = Length(c.Frame.MoveX, c.Frame.MoveY), across = x * c.Frame.MoveY - y * c.Frame.MoveX;
        if (Length(x, y) < 1 || wish < 1)
            return;
        // to the side of the other's way it already stands on, and a little ahead
        (other.AsideEast, other.AsideNorth) = Turned(c.Frame.MoveX / wish, c.Frame.MoveY / wish, (across >= 0 ? 1 : -1) * Math.PI / 3);
        other.AsideUntil = tick + AsideTicks;
    }

    // A body that let others through is in their way again once nobody stands in it.
    private static void StopYielding(World world, Seam seam, Capsule c)
    {
        if (c.LetsTo != long.MaxValue || world.Tick <= c.YieldUntil)
            return;
        int r = Subunits(c.Radius);
        foreach (Capsule o in seam.Near(c.State.X, c.State.Y, c.State.Z, r + Subunits(Widest)))
        {
            if (o != c && o.State.Posture == Posture.Standing && Blocks(o.Mob) && Length(o.State.X - c.State.X, o.State.Y - c.State.Y) < r + Subunits(o.Radius))
                return;
        }
        c.LetsTo = world.Tick + Flow.Period;
    }

    // What stands in a creature's way: as the common view, but it asks what this creature may pass (a mouse runs under a table).
    internal sealed class CreatureView(World world, ServerView all) : ICollisionView
    {
        internal mob_living Mob;

        public bool IsSolid(int x, int y, int z)
        {
            turf cell = MapView.TurfAt(world, x, y, z);
            if (cell == null)
                return true;
            if (Dm.truthy(cell.density) && !Lets(cell, cell))
                return true;
            foreach (atom thing in cell.dm_held)
            {
                if (thing is mob or obj_vehicle_sealed_mecha || RidesFree(thing) || thing is not atom_movable movable)
                    continue;
                if (Dm.truthy(movable.density) && !BlocksFace(movable) && !Lets(movable, cell))
                    return true;
            }
            return false;
        }

        public WalkTile ShapeAt(int x, int y, int z) => all.ShapeAt(x, y, z);

        public bool LetsThrough(int x, int y, int z, byte thing)
        {
            if (Dm.truthy(Dm.bitand(Mob.movement_type, PHASING)))
                return true;
            return MapView.TurfAt(world, x, y, z) is { } cell && ThingAt(world, x, y, z, thing) is { } what && !BlocksFace(what) && Lets(what, cell);
        }

        public long LooseAt(int x, int y, int z, byte thing) => all.LooseAt(x, y, z, thing);

        public bool TryGetThing(long id, out MotionState state, out MotionParams parameters) => all.TryGetThing(id, out state, out parameters);

        public void PutThing(long id, in MotionState state) => all.PutThing(id, in state);

        public TileEdges EdgesOf(int x, int y, int z) => all.EdgesOf(x, y, z);

        // tg's CanPass; most things only look at the mover's pass flags.
        private bool Lets(atom thing, turf cell)
            => Dm.truthy(Dm.bitand(Mob.movement_type, PHASING)) || Dm.truthy(Dm.bitand(Mob.pass_flags, thing.pass_flags_self))
                || Asks(thing) && Dm.truthy(Waiting.NoSleep(thing.CanPass(Mob, get_dir(cell, Mob.loc))));

        private static bool Asks(atom thing)
            => thing._listen_lookup?[COMSIG_ATOM_TRIED_PASS] != null || OwnRule.GetOrAdd(thing.GetType(), static type
                => type.GetMethod(nameof(atom.CanAllowThrough))?.DeclaringType != typeof(atom) || type.GetMethod(nameof(atom.CanPass))?.DeclaringType != typeof(atom));

        // Whether a type has a rule of its own for who passes.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, bool> OwnRule = new();

        public bool IsOutsideMap(int x, int y, int z) => all.IsOutsideMap(x, y, z);

        public bool IsLinkedBelow(int z) => all.IsLinkedBelow(z);

        public int LevelHeight => all.LevelHeight;

        public bool LadderAt(int x, int y, int z) => all.LadderAt(x, y, z);

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into) => all.GatherCapsules(x, y, z, range, exclude, into);
    }
}
