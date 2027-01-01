using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Owner: M2 P4 (docs/ai/specs/locomotion.md section 4). The seam's per-world state: the registered capsules in dm_id order,
// the speed scale, the server's collision view, and the state hash contributor.

public static partial class LocomotionSeam
{
    // The seam of one world (World.GetExtension: no static state). World state: changed only inside World.Step (and by
    // the host's boot-time SetSpeedScale), hashed by the contributor Install registers.
    internal sealed partial class Seam
    {
        internal bool Installed;
        internal float SpeedScale = 1f;
        // DV263: the walking capsules' speed ramp and slower directions (the host at boot, the dev command movefeel); none in a Core world
        internal MoveFeel Feel;
        // DV233: the subunits walked per footstep stride, running and walking (the dev command footstride)
        internal int RunStride = DefaultStride, WalkStride = DefaultStride;
        internal readonly SortedDictionary<long, Capsule> Capsules = new();
        internal readonly SortedDictionary<long, GhostCapsule> Ghosts = new(); // DV68: the ghosts' free flight
        internal readonly SortedDictionary<long, MechCapsule> Mechs = new(); // DV358: the exosuits' walk
        internal readonly SortedDictionary<long, RideCapsule> Rides = new(); // DV1719: the ridden vehicles' places
        internal readonly SortedDictionary<long, EyeCapsule> Eyes = new(); // DV423: the AI eyes' free flight
        internal readonly SortedDictionary<long, LoosePlace> Things = new(); // DV2023: where loose things are that do not rest in the middle of their tiles
        // DV2023: what the step that runs took along, and where that was before; who took each thing along last, when, and whether it hung in the air then (TakenBy)
        internal readonly List<(Mover Thing, MotionState Was)> Shifted = new();
        internal atom_movable Settling; // (the one of them that tg moves after its place now)
        internal readonly SortedDictionary<long, (long By, long Tick, bool Floats)> Takers = new();
        // DV2023: what the things were taken against in this step, until tg hears of it; and from which tick on it hears of the same two again
        internal readonly List<(long Id, MotionEvent Press)> Met = new();
        internal readonly SortedDictionary<(long Id, long Into), long> Bumps = new();
        // DV2024: what lies in the open crates and lockers, by their ids, and what came to one in this tick
        internal readonly SortedDictionary<long, Load> Loads = new();
        internal readonly List<(obj_item Item, atom_movable Into, bool Put)> Arrived = new();
        // DV357: the wind of SSair's last finished pass over high_pressure_delta (by TileKey: its way and strength),
        // the pass in progress, and the passes finished
        internal Dictionary<long, AirWind> Winds = new(), NextWinds = new();
        internal long WindCycles;
        internal readonly ServerView View;
        internal readonly UpdateBudget Work;
        private readonly CreatureView _sees;

        // DV2006: whether the mobs made before the phase was added have their bodies; the bodies around the one that is steered
        internal bool Embodied;
        internal readonly List<CapsuleObstacle> Around = new();

        // The bodies by squares of 4 tiles while the locomotion phase runs (a body that a step moves farther than a tile is missed until the next tick).
        private const int Square = 4 * MotionMath.SubunitsPerTile;
        private readonly Dictionary<(int, int, int), List<Capsule>> _squares = new();
        private readonly List<Capsule> _found = new();
        private bool _sorted;

        private Seam(World world)
        {
            View = new ServerView(world, this);
            _sees = new CreatureView(world, View);
            Work = UpdateBudget.Of(world);
        }

        // The collision view of a creature (one object: used at once).
        // DV2015: the creatures' searches for a way under way, and what is left of the visits of a tick.
        internal readonly Queue<Quest> Quests = new();
        internal int VisitsLeft;
        internal long VisitsAt = -1;

        internal CreatureView Sees(Capsule c)
        {
            _sees.Mob = c.Mob;
            return _sees;
        }

        internal void SortIntoSquares()
        {
            foreach (List<Capsule> square in _squares.Values)
                square.Clear();
            foreach (Capsule c in Capsules.Values)
                Sort(c);
            _sorted = true;
        }

        internal void ForgetSquares() => _sorted = false;

        internal void Add(Capsule c)
        {
            Capsules.Add(c.Id, c);
            if (_sorted)
                Sort(c);
        }

        private void Sort(Capsule c)
        {
            (int, int, int) at = (c.State.X / Square, c.State.Y / Square, c.State.Z);
            if (!_squares.TryGetValue(at, out List<Capsule> square))
                _squares.Add(at, square = new List<Capsule>());
            square.Add(c);
        }

        // The bodies that may be within the range of a point on both axes, in dm_id order.
        internal IEnumerable<Capsule> Near(int x, int y, int z, int range)
        {
            if (!_sorted)
                return Capsules.Values;
            _found.Clear();
            int r = range + MotionMath.SubunitsPerTile;
            for (int sx = (x - r) / Square; sx <= (x + r) / Square; sx++)
                for (int sy = (y - r) / Square; sy <= (y + r) / Square; sy++)
                    if (_squares.TryGetValue((sx, sy, z), out List<Capsule> square))
                        _found.AddRange(square);
            _found.Sort(static (a, b) => a.Id.CompareTo(b.Id));
            return _found;
        }

        internal static Seam Of(World world) => world.GetExtension(static w => new Seam(w));

        // Adds nothing while no capsule is registered and the scale is 1 (World.AddStateHasher).
        internal void Hash(ref StateHasher h)
        {
            if (SpeedScale != 1f)
                h.Add(SpeedScale);
            if (Feel != default)
            {
                h.Add((int)Feel.AccelTicks); // hashed only when set, as the scale
                h.Add((int)Feel.DecelTicks);
                h.Add(Feel.BackSlow);
                h.Add(Feel.StrafeSlow);
            }
            if (RunStride != DefaultStride || WalkStride != DefaultStride)
            {
                h.Add(RunStride); // hashed only when set, as the scale
                h.Add(WalkStride);
            }
            if (WindCycles != 0)
            {
                h.Add(WindCycles); // hashed only once SSair blew, as the scale
                foreach (Dictionary<long, AirWind> winds in new[] { Winds, NextWinds })
                {
                    h.Add(winds.Count);
                    foreach (KeyValuePair<long, AirWind> wind in winds.OrderBy(one => one.Key))
                    {
                        h.Add(wind.Key);
                        h.Add(wind.Value.X);
                        h.Add(wind.Value.Y);
                        h.Add(wind.Value.Z);
                    }
                }
            }
            foreach (Capsule c in Capsules.Values)
                c.Hash(ref h);
            foreach (GhostCapsule g in Ghosts.Values)
                g.Hash(ref h);
            foreach (MechCapsule m in Mechs.Values)
                m.Hash(ref h);
            foreach (RideCapsule r in Rides.Values)
                r.Hash(ref h);
            foreach (EyeCapsule e in Eyes.Values)
                e.Hash(ref h);
            foreach (LoosePlace p in Things.Values)
                p.Hash(ref h);
            foreach (((long id, long into), long tick) in Bumps)
            {
                h.Add(id);
                h.Add(into);
                h.Add(tick);
            }
            foreach (Load load in Loads.Values)
            {
                h.Add(load.In.dm_id);
                foreach (obj_item item in load.Items)
                    h.Add(item.dm_id);
            }
        }
    }

    // One capsule mob.
    internal sealed class Capsule : Walker
    {
        internal mob_living Mob;

        internal override atom_movable What => Mob;

        // The frame of this tick, or the last one (repeated when none came); Framed: a frame was ever set.
        internal MotionInput Frame;
        internal bool Framed;

        // DV703: Turn around's ask to the player's client to turn the view to TurnYaw, each ask a new TurnSeq (0 none yet; MotionParams).
        internal byte TurnSeq;
        internal ushort TurnYaw;

        // tg's slowdown (deciseconds per tile) and the parameters for the next tick (the private block, TryGetState).
        internal float Slowdown;
        internal MotionParams NextParams;

        // The dev command speed: this capsule's own multiplier over the world's scale; the sum stays within SetSpeedScale's cap.
        // shortcut: held by the capsule, so a mob that unregisters (leaves, ghosts) comes back at x1; keep it elsewhere if that gets in the way.
        internal float OwnSpeed = 1f;

        internal float Scaled(float worldScale) => Math.Min(worldScale * OwnSpeed, MaxSpeedScale);

        // M10 slice J: GravityAround's masks, the tile and the tick they were taken on, and whether that tile was weightless and the mob wore magboots.
        internal ulong GravityMask;
        internal ulong WeightBelow;
        internal bool GravityBoots;
        internal turf GravityTile;
        internal bool GravityWeightless;
        internal long GravityTick;

        // WeightlessAround's mask, where that is not GravityMask, with the tile and the tick it was taken on, and whether that tile was weightless.
        internal ulong Weightless;
        internal turf WeightlessTile;
        internal bool WeightlessHere;
        internal long WeightlessTick;

        // A step that slept is still running: the next phase skips this capsule until it returns.
        internal bool Busy;

        // While tg asks whether its drift ends here: it holds on only to what it touches (MotionStep.CanHold).
        internal bool Drifts;

        // The way its body lies while it is down, as every client draws it (LyingFacing), and whether on its back.
        private readonly LyingFacing _lying = new();
        internal byte LiesTo;
        internal bool OnBack => _lying.OnBack;

        /// <summary>It moved so far this tick (subunits): one that crawls turns its head the way it goes, one that is pulled or thrown does not.</summary>
        internal void Lie((int East, int North) moved)
        {
            bool down = DeadBasicLying.Lies(Mob), held = Dm.num(Mob.stat) != 0 || Mob.buckled != null;
            byte look = (byte)(State.Yaw >> 8);
            if (down)
            {
                const double metres = TileSpace.TileSize / MotionMath.SubunitsPerTile, fastest = 3.0 / MotionMath.TicksPerSecond; // (EntityLayer's CrawlFastestMetresPerSecond)
                (double east, double north) = (moved.East * metres, moved.North * metres);
                if (!held && Mob.throwing == null && Math.Sqrt(east * east + north * north) <= fastest)
                    _lying.Moved(east, north, look);
                _lying.Ease(1.0 / MotionMath.TicksPerSecond);
            }
            LiesTo = _lying.Update(down, look, held);
        }

        // DV69: scoped to the bridge's Move call, not retained as momentum after that call.
        internal Thrust? CrossingPush;

        /// <summary>DV2046: a lit jet flies it in this step (LocomotionSeam.Inertia.cs), or takes it over at the end of it.</summary>
        internal bool Jets;

        /// <summary>DV2051: it kicks itself off the floor or the ceiling in this tick's step.</summary>
        internal bool Kicks;

        // DV233: the walked distance (subunits) since the last stride.
        internal int StrideTravel;
        internal bool Striding; // DV233: it walked last tick (its stop sends the halt)

        // DV535: a press of this step pushed what it pressed (PushAM): the step is taken again through the freed tile
        internal bool Pushed;

        // DV2033: the thing on its rope that it puts to a point (MotionStep.Bring), and until when it goes on with that.
        internal (long Thing, (int X, int Y, int Height) To, long Until)? Puts;

        internal bool Stood; // whether its feet were ever put onto what it stands on
        internal bool Through; // whether it went through walls and floors at its last step
        internal FootPlace? Feet; // where they were when what is under them was last looked at; null: what is there now does not count as stepped on

        // DV2008: the side on which it presses what it bumps into (0: it bumps into nothing).
        internal byte PressSide;

        // DV69: weightless, the gate's answer holds until this tick (tg's client/Move cadence: its push-off pushes once a step).
        internal long GateAgainTick;
        internal bool GateAnswer;

        // DV15: the BYOND direction the gate's COMSIG_MOB_CLIENT_PRE_MOVE handlers left in client/Move's direct (a confusion's
        // scramble), held with the weightless answer; 0 when no handler turned it.
        internal byte GateDir;

        // DV15: on a floor, a mob with a PRE_MOVE handler moves by tg steps: the direction the gate's handlers left at a step's start
        // (TurnDir, 0 for the wish's own) holds until TurnAgainTick, a move delay later, or until the wish (TurnWish) changes.
        internal long TurnAgainTick;
        internal byte TurnWish;
        internal byte TurnDir;

        internal readonly Force Force = new();

        /// <summary>DV2045: the pushes of its player's own shots and throws, and the tick in whose step each acts (<see cref="Kick"/>); null before the first.</summary>
        internal Queue<(long Tick, Thrust Way, float Newtons)> Recoils;

        internal Build Size;

        internal float Radius => Size.Radius;

        // DV2006, a creature's: its walk, the way it turns to, the dir tg last gave it, and until when it is stepped though nothing moves it.
        internal Walk Walk;
        internal Wayfarer Wayfarer;
        internal ushort Look;
        internal byte DirSeen;
        internal long WakeUntil;

        // DV2006: its Bump of a body it touches runs; the way it steps aside for a friend and until when; since when one wants to pass, when last,
        // until when that keeps it from standing in the way again, and the ticks (from, to) in which it lets everybody through, the last one open while it does.
        internal bool Touching;
        internal double AsideEast, AsideNorth;
        internal long AsideUntil, MetSince, MetAt, YieldUntil, LetsFrom, LetsTo;

        internal static Capsule Create(mob_living mob, float speedScale)
        {
            var c = new Capsule { Mob = mob, Id = mob.dm_id };
            byte dir = (byte)Dm.num(mob.dir);
            ushort yaw = MotionFacing.YawOf(dir);
            turf where = mob.loc as turf ?? get_turf(mob) as turf;
            c.State = where != null
                ? MotionState.AtTile((int)where.x, (int)where.y, (int)where.z, yaw)
                : new MotionState { Yaw = yaw };
            SyncPosture(c);
            c.Frame = MotionInput.Idle(0, yaw);
            c.Slowdown = Dm.num(mob.cached_multiplicative_slowdown);
            (c.Look, c.DirSeen) = (yaw, dir);
            if (mob.client != null) // (only a player's client asks for them)
                c.NextParams = NextParamsOf(c, speedScale);
            return c;
        }

        /// <summary>Puts the body where its mob is, for a player who comes into it.</summary>
        internal void Enter(float speedScale)
        {
            if (Mob.loc is turf here && Tile != ((int)here.x, (int)here.y, (int)here.z))
                (State, Lean, Stood) = (MotionState.AtTile((int)here.x, (int)here.y, (int)here.z, State.Yaw), default, false);
            SyncPosture(this);
            Walk = null;
            (AsideUntil, LetsTo) = (0, 0);
            NextParams = NextParamsOf(this, speedScale);
        }

        internal void Hash(ref StateHasher h)
        {
            h.Add(Id);
            h.Add(State.X);
            h.Add(State.Y);
            h.Add(State.Z);
            h.Add((int)State.Yaw);
            h.Add((int)State.Posture);
            h.Add((int)State.Driver);
            h.Add(State.Slide.TargetX);
            h.Add(State.Slide.TargetY);
            h.Add((int)State.Slide.TicksLeft);
            h.Add((int)State.PressTimer);
            if (Lean.Leans)
            {
                h.Add(Lean.X); // hashed only when set, as the lurch
                h.Add(Lean.Y);
            }
            if (State.Height != 0 || State.VelH != 0 || Fall.Levels != 0f)
            {
                h.Add(0x4845); // hashed only when set, as the lurch
                h.Add(State.Height);
                h.Add(State.VelH);
                h.Add(Fall.Levels);
            }
            if (State.Lurch.Active)
            {
                h.Add((int)State.Lurch.DirX); // DV1710: hashed only while one runs, so a world without one hashes as before
                h.Add((int)State.Lurch.DirY);
                h.Add((int)State.Lurch.Reach);
                h.Add(State.Lurch.TicksLeft + (State.Lurch.Shoves ? 128 : 0));
            }
            if (State.VelX != 0 || State.VelY != 0)
            {
                h.Add(State.VelX); // DV263: hashed only when moving, so a world without a ramp hashes as before
                h.Add(State.VelY);
            }
            foreach ((long tick, Thrust way, float newtons) in Recoils ?? [])
            {
                h.Add(tick);
                h.Add(way.Angle);
                h.Add(way.Rise);
                h.Add(newtons);
            }
            if (Puts is { } puts)
            {
                h.Add(puts.Thing); // hashed only when set, as the velocity
                h.Add(puts.To.X);
                h.Add(puts.To.Y);
                h.Add(puts.To.Height);
                h.Add(puts.Until);
            }
            if (State.Fraction != default)
            {
                h.Add((int)State.Fraction.X); // hashed only when set, as the velocity
                h.Add((int)State.Fraction.Y);
                h.Add((int)State.Fraction.Z);
            }
            h.Add((long)Frame.Seq);
            h.Add((int)Frame.MoveX);
            h.Add((int)Frame.MoveY);
            h.Add((int)Frame.Yaw);
            h.Add((int)Frame.Flags);
            if (Frame.MoveZ != 0)
                h.Add((int)Frame.MoveZ);
            h.Add(Framed);
            h.Add(TurnSeq);
            h.Add(TurnYaw);
            h.Add(Slowdown);
            h.Add(NextParams.TilesPerTick);
            h.Add(NextParams.CanMove);
            if (OwnSpeed != 1f)
                h.Add(OwnSpeed); // hashed only when set, as NoClip
            if (NextParams.NoClip)
                h.Add(0x4E43); // hashed only when set, so the hashes of the worlds without a noclip capsule stay as they were
            if (NextParams.Floats)
                h.Add(0x464C); // hashed only when set, as NoClip
            if (NextParams.Passes != 0)
                h.Add((int)NextParams.Passes);
            if (NextParams.DriftX != 0 || NextParams.DriftY != 0 || NextParams.DriftZ != 0)
            {
                h.Add((int)NextParams.DriftX);
                h.Add((int)NextParams.DriftY);
                h.Add((int)NextParams.DriftZ);
            }
            h.Add((int)NextParams.MoveDelayTicks);
            if (NextParams.Belt.Active)
            {
                h.Add(0x424C); // DV347: hashed only when set, as NoClip
                h.Add(NextParams.Belt.W0);
                h.Add(NextParams.Belt.W1);
                h.Add(NextParams.Belt.W2);
                h.Add(NextParams.Belt.W3);
                h.Add(NextParams.Belt.X);
                h.Add(NextParams.Belt.Y);
                h.Add((int)NextParams.Belt.Speed);
            }
            h.Add(Busy);
            if (CrossingPush is { } push)
            {
                h.Add(0x4941); // a Move that suspends retains the way of its crossing
                h.Add(push.Angle);
                h.Add(push.Rise);
            }
            if (StrideTravel != 0 || Bridging || Striding)
            {
                h.Add(0x5354); // hashed only when set, as NoClip
                h.Add(StrideTravel);
                h.Add(Bridging);
                h.Add(Striding);
            }
            if (GateAgainTick != 0)
            {
                h.Add(GateAgainTick); // hashed only once set, so the hashes of the worlds without a weightless capsule stay as they were
                h.Add(GateAnswer);
                h.Add((int)GateDir);
            }
            if (TurnAgainTick != 0)
            {
                h.Add(TurnAgainTick); // hashed only once set, so the hashes of the worlds without a PRE_MOVE handler stay as they were
                h.Add((int)TurnWish);
                h.Add((int)TurnDir);
            }
            HashFlow(ref h, State.Flow);
            Force.Hash(ref h);
            if (Walk != null || AsideUntil != 0 || LetsTo != 0)
            {
                h.Add(0x574B); // hashed only when set, as NoClip
                Walk?.Hash(ref h);
                h.Add(AsideUntil);
                h.Add(YieldUntil);
                h.Add(LetsFrom);
                h.Add(LetsTo);
            }
            h.Add(ContactReady.Count);
            foreach (KeyValuePair<long, long> pair in ContactReady)
            {
                h.Add(pair.Key);
                h.Add(pair.Value);
            }
        }

        internal static void HashFlow(ref StateHasher h, Flow flow)
        {
            if (!flow.Active)
                return; // hashed only when set, as NoClip
            h.Add(0x574E);
            h.Add((int)flow.FromX);
            h.Add((int)flow.FromY);
            h.Add((int)flow.ToX);
            h.Add((int)flow.ToY);
            h.Add((int)flow.ThenX);
            h.Add((int)flow.ThenY);
            h.Add((int)flow.FromZ);
            h.Add((int)flow.ToZ);
            h.Add((int)flow.ThenZ);
            h.Add((int)flow.Tick);
        }

        // On a turf (in a locker or in nullspace the capsule takes no part in collisions).
        internal bool OnGrid => Mob.loc is turf;
    }

    /// <summary>
    /// The server's collision view (<see cref="CollisionView"/>): the boxes of what stands on each tile (<see cref="ShapeIndex.WalkAt"/>),
    /// <see cref="LocomotionSeam.IsSolid"/> over the world's map, and the registered standing capsules on a turf (lying ones, D51, and those of deleted mobs are left
    /// out), at their positions in the phase (the capsules stepped earlier in the tick are where their step left them).
    /// </summary>
    internal sealed class ServerView : ICollisionView
    {
        private readonly World _world;
        private readonly Seam _seam;

        internal ServerView(World world, Seam seam)
        {
            _world = world;
            _seam = seam;
        }

        public bool IsSolid(int x, int y, int z) => LocomotionSeam.IsSolid(_world, x, y, z);

        public bool IsOutsideMap(int x, int y, int z) => MapView.Ask(_world, x, y, z) == null;

        public bool IsLinkedBelow(int z) => MapView.LinkedBelow(_world, z);

        public bool IsCovered(int x, int y, int z) => LocomotionSeam.IsCovered(_world, x, y, z);
        public bool IsFloored(int x, int y, int z) => LocomotionSeam.IsFloored(_world, x, y, z);

        public WalkTile ShapeAt(int x, int y, int z)
        {
            ShapeIndex shapes = ShapeIndex.Of(_world);
            return shapes.Loose.On(shapes.WalkAt(x, y, z).Boxes, x, y, z);
        }

        public long LooseAt(int x, int y, int z, byte thing) => ShapeIndex.Of(_world).Loose.At(x, y, z, thing);

        public bool TryGetThing(long id, out MotionState state, out MotionParams parameters) => LocomotionSeam.TryGetThing(_world, _seam, id, out state, out parameters);

        public void PutThing(long id, in MotionState state) => LocomotionSeam.PutThing(_world, _seam, id, in state);

        public int LevelHeight => MotionMath.LevelHeight(Tg.LevelHeight.Of(_world).Millimetres);

        public bool LadderAt(int x, int y, int z) => LocomotionSeam.LadderAt(_world, x, y, z);

        public TileEdges EdgesOf(int x, int y, int z) => LocomotionSeam.FacesOf(_world, x, y, z);

        public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
        {
            ArgumentNullException.ThrowIfNull(into);
            // DV1719: the stepping mob's own vehicle is no obstacle to it
            object ownRide = _seam.Capsules.TryGetValue(exclude, out Capsule self) ? self.Mob.buckled : null;
            // DEVIATION(DV2006): one that is not dense or passes mobs (a mouse) goes through the others, and they through it
            IEnumerable<Capsule> bodies = self != null && !Blocks(self.Mob) ? [] : _seam.Near(x, y, z, range);
            foreach (Capsule c in bodies) // dm_id order
            {
                if (c.Id == exclude || c.State.Z != z || c.State.Posture != Posture.Standing)
                    continue;
                if (c.Mob.gc_destroyed != null || c.Mob.dm_loc_raw is not turf)
                    continue;
                // DEVIATION(DV892): a mob riding a mob (a body carried over the shoulders, a piggyback rider, a cyborg's or a bot's rider) shares
                // its mount's tile and moves with it (tg's CanAllowThrough lets the mount through its buckled mobs): the mount's capsule stands
                // for both, so the rider blocks neither the mount nor anyone else
                if (c.Mob.buckled is mob)
                    continue;
                if (c.Mob.buckled is { } seat && seat.dm_id == exclude)
                    continue; // (a bed that is dragged takes its patient along)
                // DV1719: a ridden vehicle's capsule place stands for its riders too
                if (c.Mob.buckled is obj_vehicle_ridden ridden && _seam.Rides.ContainsKey(ridden.dm_id))
                    continue;
                if (Math.Abs(c.State.X - x) > range || Math.Abs(c.State.Y - y) > range)
                    continue;
                if (BodyRadius(_world, c) > 0f)
                    into.Add(MotionStep.Fitted(this, NatureOf(c), z, out _));
            }
            foreach (MechCapsule m in _seam.Mechs.Values) // DV358: the exosuits, in dm_id order after the mobs
            {
                if (m.Id == exclude || m.State.Z != z || m.Mech.gc_destroyed != null || m.Mech.dm_loc_raw is not turf)
                    continue;
                if (Math.Abs(m.State.X - x) > range || Math.Abs(m.State.Y - y) > range)
                    continue;
                into.Add(MotionStep.Fitted(this, NatureOf(m), z, out _));
            }
            foreach (RideCapsule r in _seam.Rides.Values) // DV1719: the ridden vehicles, in dm_id order after the exosuits
            {
                if (r.Id == exclude || ReferenceEquals(r.Vehicle, ownRide) || r.State.Z != z || r.Vehicle.gc_destroyed != null || r.Vehicle.dm_loc_raw is not turf)
                    continue;
                if (Math.Abs(r.State.X - x) > range || Math.Abs(r.State.Y - y) > range)
                    continue;
                into.Add(new CapsuleObstacle(r.Id, r.State.X, r.State.Y, MotionMath.VehicleRadius, r.State.Height, MotionMath.VehicleTall));
            }
        }
    }
}
