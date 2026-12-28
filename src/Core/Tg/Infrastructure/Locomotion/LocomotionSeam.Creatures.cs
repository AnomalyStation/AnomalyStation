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
        internal int FiredX, FiredY;
        internal long FiredAt;

        // what it heads for until it looks again: the target itself (Direct) or a point of its path
        internal bool Direct;
        internal int AimX, AimY;
        internal long LookAt;
        internal (int X, int Y) LookedFrom, LookedTo;

        // its path, the one it asked for, and where they lead (a jps loop has its own)
        internal DmList Path, Asked;
        internal (int X, int Y) PathTo, AskedTo;
        internal long AskAt;

        // the side on which it goes round what is in its way (1 right, -1 left), and whether it gets on at all
        internal sbyte Side;
        internal int SeenX, SeenY, Stuck;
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
            h.Add((int)Side);
        }
    }

    // Where a walk leads now: a point, the body that stands there with its radius (0 for one that is in nobody's way), or a whole tile (Floor), which the creature may
    // be unable to enter (Solid, also for a thing that fills its tile).
    private readonly record struct Goal(int X, int Y, long Body, int Radius, bool Solid, bool Floor)
    {
        internal (int X, int Y) Tile => (MotionMath.TileOf(X), MotionMath.TileOf(Y));
    }

    private const int LookTicks = 5; // it looks for its way again after so many ticks, or on another tile
    private const int AskTicks = 20; // and asks for a path at most so often
    private const int PathAhead = 8; // how many points of its path it looks ahead
    private const int CheckTicks = 10; // how often it notices that it does not get on
    private const int RestTicks = 10; // how often a body is looked at that nothing moves
    private const int WakeTicks = 20; // and how long after a belt, a drift, the wind or a pull had it

    // subunits, 128 to the metre
    private const int OnPoint = 26; // at a point: within 0.2 m of it
    private const int EdgeGap = 38; // one tile away: 0.3 m from edge to edge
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
        return seam.Capsules.TryGetValue(mobId, out Capsule c) ? BodyRadius(c) : 0f;
    }

    /// <summary>The half width of a mob's body, tiles, in the way of others or not; a person's for one without a body.</summary>
    internal static float WidthOf(World world, atom_movable mob)
        => Seam.Of(world).Capsules.TryGetValue(mob.dm_id, out Capsule c) ? RadiusOf(c) : MotionMath.DefaultRadius;

    private static float BodyRadius(Capsule c) => !Blocks(c.Mob) || c.YieldUntil != 0 ? 0f : c.Radius > 0f ? c.Radius : RadiusOf(c);

    // Whether a creature's own step would take it onto ground it should not tread on (lava, a chasm); a charge, the wind, a shove and a drift do not ask.
    private static bool WalksIntoHarm(Capsule c, turf to, MotionEvents events, in MotionParams parameters)
        => c.Mob.client == null && c.Framed && c.Walk?.Kind != WalkKind.Charge && to != null && !events.Drifting && !c.State.Flow.Active
            && !parameters.Belt.Active && !c.State.Lurch.Active && !IsSafe(c.Mob, to);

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
        if (mob.client != null || c.Walk != null || world.Tick <= c.WakeUntil || world.Tick < c.AsideUntil || c.YieldUntil != 0 || (world.Tick + c.Id) % RestTicks == 0)
            return false;
        if (!c.OnGrid)
            return true;
        MotionState s = c.State;
        return !s.Slide.Active && !s.Lurch.Active && !s.Flow.Active && s.Height == 0 && s.VelH == 0 && c.Stood && s.VelX == 0 && s.VelY == 0 && s.Yaw == c.Look && (byte)Dm.num(mob.dir) == c.DirSeen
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
            c.Walk = w = new Walk { Owner = loop, FiredX = c.State.X, FiredY = c.State.Y, FiredAt = world.Tick, SeenX = c.State.X, SeenY = c.State.Y, CheckAt = world.Tick + CheckTicks };
        (w.Kind, w.Target, w.Near, w.Delay) = (kind, target, near, loop.delay);
        w.Until = world.Tick + Math.Max(1, (int)MathF.Ceiling(loop.delay / MotionMath.TickDeciseconds - 1e-3f)) + 2;
        double way = Length(c.State.X - w.FiredX, c.State.Y - w.FiredY), whole = SpeedOf(seam, c, w) * (world.Tick - w.FiredAt);
        (w.FiredX, w.FiredY, w.FiredAt) = (c.State.X, c.State.Y, world.Tick);
        if (started)
            answer = MOVELOOP_NOT_READY;
        else if (!w.There && way * 4 >= whole)
            answer = MOVELOOP_SUCCESS;
        return true;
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
        var w = new Walk
        {
            Kind = WalkKind.Straight,
            X = (int)next.x * MotionMath.SubunitsPerTile + (solid ? 0 : (int)rand(-loose, loose)),
            Y = (int)next.y * MotionMath.SubunitsPerTile + (solid ? 0 : (int)rand(-loose, loose)),
            Delay = PaceOf(c.Mob),
            Firm = firm,
            SeenX = c.State.X,
            SeenY = c.State.Y,
            CheckAt = world.Tick + CheckTicks,
        };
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
        double east = 0, north = 0;
        StopYielding(world, seam, c);
        if (c.Walk is { } walk && Ended(world, walk))
            c.Walk = null;
        if (c.OnGrid && !c.State.Slide.Active && (c.Walk != null || world.Tick < c.AsideUntil) && MayWalk(mob))
            (east, north) = world.Tick < c.AsideUntil ? (c.AsideEast, c.AsideNorth) : Heading(world, seam, c, c.Walk);
        bool walks = east != 0 || north != 0;
        byte dir = (byte)Dm.num(mob.dir);
        if (walks)
        {
            if (c.Walk?.Owner is not { } loop || !Dm.truthy(Dm.bitand(loop.flags, MOVEMENT_LOOP_NO_DIR_UPDATE))) // (one that backs off keeps its face to the other)
                c.Look = Sideways(mob, Bearing(east, north), c.State.Yaw);
        }
        else if (dir != c.DirSeen)
            c.Look = (ushort)(ShotGeometry.YawOfDir(dir) << 8);
        c.DirSeen = dir;
        int turn = (short)(ushort)(c.Look - c.State.Yaw);
        var yaw = (ushort)(c.State.Yaw + Math.Clamp(turn, -TurnStep, TurnStep));
        c.Framed = walks;
        return c.Frame = new MotionInput(0, (sbyte)Math.Round(east * MotionInput.MaxMove), (sbyte)Math.Round(north * MotionInput.MaxMove), yaw, MotionInputFlags.None);
    }

    // One that walks sideways (a crab) turns a shoulder the way it goes, the nearer one.
    private static ushort Sideways(mob_living mob, ushort way, ushort now)
    {
        if (ListenerOf<datum_element_sideway_movement>(mob, COMSIG_MOB_CLIENT_MOVED) == null)
            return way;
        ushort right = (ushort)(way - MotionFacing.QuarterTurn), left = (ushort)(way + MotionFacing.QuarterTurn);
        return Math.Abs((int)(short)(ushort)(right - now)) <= Math.Abs((int)(short)(ushort)(left - now)) ? right : left;
    }

    // The way along a walk (a vector of at most 1, east and north); none where the creature should stand.
    private static (double East, double North) Heading(World world, Seam seam, Capsule c, Walk w)
    {
        if (!TryGoal(world, seam, c, w, out Goal goal))
            return default;
        double left = Left(c, w, goal);
        w.There = left <= (w.There ? Farther : 0);
        if (w.There)
        {
            (w.SeenX, w.SeenY, w.CheckAt) = (c.State.X, c.State.Y, world.Tick + CheckTicks);
            if (w.Owner == null)
                c.Walk = null;
            return default;
        }
        Check(world, c, w);
        (int x, int y) = w.Kind switch
        {
            WalkKind.Way => Next(world, seam, c, w, goal),
            WalkKind.Away => Flee(world, seam, c, w, goal),
            _ => (goal.X, goal.Y),
        };
        double east = x - c.State.X, north = y - c.State.Y, far = Length(east, north);
        if (far < 1)
            return default;
        (east, north) = (east / far, north / far);
        if (w.Kind == WalkKind.Charge)
            return (east, north);
        bool last = x == goal.X && y == goal.Y;
        if (!Round(seam, c, w, goal, last ? left : far, ref east, ref north))
            return default;
        // slower at the end, so that it stops where it should
        double share = last ? Math.Clamp(left / (SpeedOf(seam, c, w) * (1 + seam.Feel.DecelTicks / 2.0)), 0.1, 1) : 1;
        return (east * share, north * share);
    }

    private static bool TryGoal(World world, Seam seam, Capsule c, Walk w, out Goal goal)
    {
        goal = new Goal(w.X, w.Y, 0, 0, false, false);
        return w.Target == null ? w.Owner == null : TryGoal(world, seam, c, w.Target, out goal);
    }

    private static bool TryGoal(World world, Seam seam, Capsule c, atom target, out Goal goal)
    {
        goal = default;
        atom outer = Reach.Outermost(target);
        if (QDELETED(target) || get_turf(outer) is not turf on || (int)on.z != c.State.Z)
            return false;
        int x = (int)on.x * MotionMath.SubunitsPerTile, y = (int)on.y * MotionMath.SubunitsPerTile, radius = 0;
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
                (body, radius) = (other.Id, other.State.Posture == Posture.Standing && Blocks(other.Mob) && Blocks(c.Mob) ? Subunits(RadiusOf(other)) : 0);
            else if (thing is obj_vehicle_sealed_mecha)
                (body, radius) = (thing.dm_id, Subunits(MotionMath.MechRadius));
        }
        (int tx, int ty) = (MotionMath.TileOf(x), MotionMath.TileOf(y));
        goal = new Goal(x, y, body, radius, (tx, ty, c.State.Z) != c.Tile && seam.Sees(c).IsSolid(tx, ty, c.State.Z), outer is turf);
        return true;
    }

    // How far (subunits) it still has to go: n tiles away are 2n metres between the middles, one is an arm's length, none is the place itself.
    private static double Left(Capsule c, Walk w, in Goal goal)
        => w.Kind == WalkKind.Away ? w.Near * MotionMath.SubunitsPerTile - Length(goal.X - c.State.X, goal.Y - c.State.Y) : Left(c, w.Near, goal);

    private static double Left(Capsule c, float near, in Goal goal)
    {
        double east = goal.X - c.State.X, north = goal.Y - c.State.Y;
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
        if (!TryCreature(pawn as atom_movable, out World world, out Seam seam, out Capsule c) || target == null || !TryGoal(world, seam, c, target, out Goal goal))
            return get_dist(pawn, target);
        RadiusOf(c);
        if (goal.Floor && !goal.Solid ? ReferenceEquals(c.Mob.loc, target) : Left(c, 0f, goal) <= Farther)
            return 0f;
        return Left(c, 1f, goal) <= Farther ? 1f : Math.Max(1.01f, (float)(Length(goal.X - c.State.X, goal.Y - c.State.Y) - Farther) / MotionMath.SubunitsPerTile);
    }

    // Twice a second: one that does not get on tries the other side, then another path.
    private static void Check(World world, Capsule c, Walk w)
    {
        if (world.Tick < w.CheckAt)
            return;
        bool stuck = Math.Abs(c.State.X - w.SeenX) + Math.Abs(c.State.Y - w.SeenY) < 16;
        (w.SeenX, w.SeenY, w.CheckAt) = (c.State.X, c.State.Y, world.Tick + CheckTicks);
        if (!stuck)
        {
            w.Stuck = 0;
            return;
        }
        w.Side = (sbyte)-w.Side;
        w.LookAt = 0;
        if (++w.Stuck % 2 == 0)
            (w.Path, w.AskAt) = (null, 0);
    }

    // The point to head for on the way to the goal: the goal itself when the body can go straight there, else the farthest point of its path that it can.
    private static (int X, int Y) Next(World world, Seam seam, Capsule c, Walk w, in Goal goal)
    {
        (int, int) from = (c.State.TileX, c.State.TileY);
        if (world.Tick >= w.LookAt || from != w.LookedFrom || goal.Tile != w.LookedTo || !w.Direct && Length(w.AimX - c.State.X, w.AimY - c.State.Y) < OnPoint)
        {
            (w.LookAt, w.LookedFrom, w.LookedTo) = (world.Tick + LookTicks, from, goal.Tile);
            CreatureView view = seam.Sees(c);
            w.Direct = IsFree(view, c, goal.X, goal.Y, goal.Solid || goal.Radius > 0 ? StopOf(c, w.Near, goal) : 0, goal.Solid ? goal.Tile : null);
            if (!w.Direct && !Along(world, view, c, w, goal.Tile))
            {
                // no way there: straight on until something stops it, which its AI may break; while a path is searched for it waits
                w.Direct = w.Owner is not datum_move_loop_has_target_jps && w.Asked == null;
                (w.AimX, w.AimY) = (c.State.X, c.State.Y);
                if (!w.Direct)
                    w.LookAt = world.Tick + 1;
            }
        }
        return w.Direct ? (goal.X, goal.Y) : (w.AimX, w.AimY);
    }

    // Along its path: the points behind it are dropped, and it heads for the farthest of the next ones it can go straight to.
    private static bool Along(World world, CreatureView view, Capsule c, Walk w, (int X, int Y) to)
    {
        var jps = w.Owner as datum_move_loop_has_target_jps;
        if (jps == null)
        {
            if (w.Asked is { Count: > 0 } answer)
                (w.Path, w.PathTo, w.Asked) = (answer[1] as DmList, w.AskedTo, null);
            if (w.Asked == null && world.Tick >= w.AskAt && (w.Path is not { Count: > 0 } || w.PathTo != to))
                Ask(world, c, w, to);
        }
        DmList path = jps != null ? jps.movement_path : w.Path;
        if (path == null)
            return false;
        int most = Math.Min(path.Count, PathAhead);
        for (int i = most; i >= 1; i--)
        {
            if (!ReferenceEquals(path[i], c.Mob.loc))
                continue;
            path.Cut(1, i + 1);
            most = Math.Min(path.Count, PathAhead);
            break;
        }
        if (most == 0 || path[1] is not turf first || (int)first.z != c.State.Z)
            return false;
        (int X, int Y) aim = MiddleOf(first);
        if (IsFree(view, c, aim.X, aim.Y, 0, null))
        {
            for (int i = 2; i <= most && path[i] is turf later && (int)later.z == c.State.Z; i++)
            {
                (int X, int Y) next = MiddleOf(later);
                if (!IsFree(view, c, next.X, next.Y, 0, null))
                    break;
                aim = next;
            }
        }
        else if (Math.Abs((int)first.x - c.State.TileX) > 1 || Math.Abs((int)first.y - c.State.TileY) > 1)
        {
            // pushed off its path, out of sight of it
            if (jps != null)
                jps.movement_path = null;
            w.Path = null;
            return false;
        }
        else
        {
            // a gap as wide as a tile, or a door that its push opens: first onto the middle line, then in
            int loose = Math.Max(8, MotionMath.SubunitsPerTile / 2 - Subunits(c.Radius) - 4);
            if ((int)first.y == c.State.TileY && Math.Abs(aim.Y - c.State.Y) > loose)
                aim.X = c.State.X;
            else if ((int)first.x == c.State.TileX && Math.Abs(aim.X - c.State.X) > loose)
                aim.Y = c.State.Y;
        }
        (w.AimX, w.AimY) = aim;
        return true;
    }

    private static (int X, int Y) MiddleOf(turf cell) => ((int)cell.x * MotionMath.SubunitsPerTile, (int)cell.y * MotionMath.SubunitsPerTile);

    // tg's path search; its answer comes into the list, in a tick or a few.
    private static void Ask(World world, Capsule c, Walk w, (int X, int Y) to)
    {
        w.AskAt = world.Tick + AskTicks;
        if (SSpathfinder == null)
            return;
        DmList answer = Dm.list();
        DmList then = Dm.list(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(pathfinding_finished), answer));
        if (Dm.truthy(SSpathfinder.pathfind(c.Mob, w.Target, null, w.Near, c.Mob.get_access(), Dm.num(!HAS_TRAIT(c.Mob, TRAIT_SPACEWALK)), null, TRUE, DIAGONAL_REMOVE_CLUNKY, then)))
            (w.Asked, w.AskedTo) = (answer, to);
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
        CreatureView view = seam.Sees(c);
        foreach (int eighth in (ReadOnlySpan<int>)[0, 1, -1, 2, -2, 3, -3])
        {
            (double e, double n) = Turned(east, north, eighth * w.Side * Math.PI / 4);
            (int x, int y) = (c.State.X + (int)(e * MotionMath.SubunitsPerTile), c.State.Y + (int)(n * MotionMath.SubunitsPerTile));
            if (!IsFree(view, c, x, y, 0, null))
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

    // Whether the body can go straight to a point, or to <paramref name="until"/> before it: past everything solid, over no ground it should not tread on.
    private static bool IsFree(CreatureView view, Capsule c, int x, int y, double until, (int X, int Y)? but)
    {
        double east = x - c.State.X, north = y - c.State.Y, far = Length(east, north), share = far <= until ? 0 : (far - until) / far;
        (int endX, int endY) = (c.State.X + (int)(east * share), c.State.Y + (int)(north * share));
        MotionParams body = BodyOf(c);
        if (!MotionStep.IsFree(view, c.State.X, c.State.Y, endX, endY, c.State.Z, in body, but, c.State.Height))
            return false;
        (int X, int Y) tile = (c.State.TileX, c.State.TileY);
        int steps = (int)Math.Ceiling(Length(endX - c.State.X, endY - c.State.Y) / (MotionMath.SubunitsPerTile / 4));
        for (int i = 1; i <= steps; i++)
        {
            (int X, int Y) now = (MotionMath.TileOf(c.State.X + (endX - c.State.X) * i / steps), MotionMath.TileOf(c.State.Y + (endY - c.State.Y) * i / steps));
            if (now != tile && !IsSafe(c.Mob, MapView.TurfAt(World.Current, now.X, now.Y, c.State.Z)))
                return false;
            tile = now;
        }
        return true;
    }

    private static bool IsSafe(mob_living mob, turf ground) => ground != null && Dm.truthy(ground.can_cross_safely(mob));

    private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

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
    private const int YieldTicks = 10; // one that still stands in the way after 0.5 s lets the other through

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
        if (tick - other.MetSince >= YieldTicks)
            other.YieldUntil = tick + YieldTicks;
        if (tick < other.AsideUntil)
            return;
        double x = other.State.X - c.State.X, y = other.State.Y - c.State.Y, far = Length(x, y), across = x * c.Frame.MoveY - y * c.Frame.MoveX;
        if (far < 1)
            return;
        // to the side of the other's way it already stands on, and a little ahead
        (other.AsideEast, other.AsideNorth) = Turned(c.Frame.MoveX / Length(c.Frame.MoveX, c.Frame.MoveY), c.Frame.MoveY / Length(c.Frame.MoveX, c.Frame.MoveY),
            (across >= 0 ? 1 : -1) * Math.PI / 3);
        other.AsideUntil = tick + AsideTicks;
    }

    // A body that let others through is in their way again once nobody stands in it.
    private static void StopYielding(World world, Seam seam, Capsule c)
    {
        if (c.YieldUntil == 0 || world.Tick <= c.YieldUntil)
            return;
        int r = Subunits(c.Radius);
        foreach (Capsule o in seam.Near(c.State.X, c.State.Y, c.State.Z, r + Subunits(Widest)))
        {
            if (o != c && o.State.Posture == Posture.Standing && Blocks(o.Mob) && Length(o.State.X - c.State.X, o.State.Y - c.State.Y) < r + Subunits(o.Radius))
                return;
        }
        c.YieldUntil = 0;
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
            if (thing == 0 || MapView.TurfAt(world, x, y, z) is not { } cell)
                return false;
            IReadOnlyList<atom_movable> things = ShapeIndex.Of(world).WalkAt(x, y, z).Things;
            return thing <= things.Count && !BlocksFace(things[thing - 1]) && Lets(things[thing - 1], cell);
        }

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

        public int LevelHeight => all.LevelHeight;

        public bool LadderAt(int x, int y, int z) => all.LadderAt(x, y, z);

        public bool DoorAt(int x, int y, int z) => all.DoorAt(x, y, z);

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into) => all.GatherCapsules(x, y, z, range, exclude, into);
    }
}
