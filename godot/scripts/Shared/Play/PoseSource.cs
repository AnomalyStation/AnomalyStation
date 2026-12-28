using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The poses the renderer draws (<see cref="IPoseSource"/>, M2 scope 2d, 1.6): the own capsule from the predictor, every other
/// capsule mob from its samples at the render time (<see cref="SampleInterpolator"/>: the newest sample held, a late Delta
/// bridged by at most a tick of extrapolation, the visible error of a catch-up bounded by <see cref="PoseSmoother"/>), and the
/// tile-driven movables (items, the singularity) by the own body's glide along their tiles (<see cref="TileDrift"/>, DV67). Each entity is evaluated once per frame (<see cref="BeginFrame"/>
/// starts a frame); P7's entity layer, the pick and the speed statistics all read the same answer.
/// </summary>
public sealed class PoseSource : IPoseSource
{
    private readonly ReplicaWorld _replica;
    private readonly OwnPrediction _own;
    private readonly InterpolationOptions _options = new();
    private readonly Dictionary<long, Track> _tracks = new();
    private readonly PoseSample[] _buffer;
    private long _frame;
    private double _renderTick, _lastRenderTick;
    private double _dt;
    private double _clock; // the real time of the frames so far (seconds)
    private readonly Func<int, int, int, bool> _ladderAt;
    private readonly Func<int, int, int, byte> _stepladderDir;

    public PoseSource(ReplicaWorld replica, OwnPrediction own)
    {
        _replica = replica ?? throw new ArgumentNullException(nameof(replica));
        _own = own;
        _buffer = new PoseSample[replica.History];
        _ladderAt = replica.LadderAt;
        _stepladderDir = replica.StepladderDir;
    }

    // DEVIATION(DV1082): the pictures a dead basic mob's posture is decided by (DrawnPosture): the compositor and the tables of the replica,
    // bound by the scene once its textures are made. Unbound, the posture is the wire's.
    private AppearanceCompositor _pictures;
    private Func<IAppearanceSource> _tablesOf;
    private IAppearanceSource _tallTables;
    private readonly Dictionary<(TableRef Look, byte Dir), bool> _tall = new();
    private const int MaxTallLooks = 4096;

    /// <summary>Binds the compositor and the appearance tables (<paramref name="tables"/>, asked each time: the replica's tables change with a snapshot).</summary>
    public void BindPictures(AppearanceCompositor compositor, Func<IAppearanceSource> tables)
    {
        _pictures = compositor;
        _tablesOf = tables;
    }

    /// <summary>Starts a frame: the render time (server ticks with a fraction) and the real time since the last frame.</summary>
    public void BeginFrame(double renderTick, double dtSeconds)
    {
        _frame++;
        (_lastRenderTick, _renderTick) = (_renderTick, renderTick);
        _dt = dtSeconds;
        _clock += Math.Max(0, dtSeconds);
        bool drawn = _own != null && _own.Active && !_own.TileDriven;
        if (drawn)
        {
            (float x, float y, _) = _own.RenderPosition();
            (_ownX, _ownY) = (x, y);
        }
        _ownDrawn = drawn;
    }

    /// <summary>
    /// DV533: what the own mob pulls as the server says (tg's <c>pulling</c>, protocol version 101), 0 for none: drawn trailing the own body.
    /// A thing the own body pushed off is left out until the server's word on it changes (tg's PushAM stops the pull a round trip later).
    /// </summary>
    public long PullTarget
    {
        get
        {
            long pulling = _replica.Own.Params.Pulling;
            if (pulling != _pushedOff)
                _pushedOff = 0;
            return pulling == _pushedOff ? 0 : pulling;
        }
    }

    private long _pushedOff;

    /// <summary>DV535: the cell of the thing the own body's drawn step presses on and is taken to push (<see cref="OwnPrediction.PushingAhead"/>).</summary>
    public (int X, int Y, int Z)? PushedCell => _own?.PushingAhead is var (x, y, z, _, _) ? (x, y, z) : null;

    /// <summary>DV533: how far behind its puller a pulled thing is drawn, along the puller's own way (tiles): tg's pulled thing stands in the next tile.</summary>
    public const float Rope = 1f;

    /// <summary>
    /// DV533: nearer its puller than this (tiles) the way between them is forgotten: the puller walked back to it, and it goes straight to him
    /// when he walks off again. A quarter turn brings the two no nearer than 0.7.
    /// </summary>
    public const float RopeSlack = 0.6f;

    /// <summary>DV533: the rope taken in per tile the puller walks (tiles) when the pull started farther apart than <see cref="Rope"/>.</summary>
    public const float RopeReel = 0.5f;

    /// <summary>DV533: a puller slower than this (tiles a second) stands, and what it pulls glides onto its own tile.</summary>
    public const float RestSpeed = 0.25f;

    /// <summary>DV533: how long the puller stands before the pulled thing starts to settle onto its tile's middle (seconds).</summary>
    public const double SettleDelaySeconds = 1.0;

    /// <summary>DV533: how the pulled thing settles onto its tile's middle (seconds: the time constant).</summary>
    public const double SettleSeconds = 0.25;

    /// <summary>
    /// DV533: a step of the pulled thing this long after its puller stopped (seconds) is still the pull's own last step, on its way over the
    /// network; a later one is tg moving it while he stands (a click that moves the pulled thing a tile), drawn as tg's glide at once.
    /// </summary>
    public const double LandSeconds = 0.35;

    /// <summary>DV533: the time the drawing takes to stop following, eased (seconds); it starts following where it is drawn, at once.</summary>
    public const double FollowBlendSeconds = 0.5;

    /// <summary>
    /// DV535: how near a thing pushed along (ux, uy) from the tile (x, y, z) is drawn to the own body's centre (tiles): the near side of its box and the body's radius;
    /// 0 when no such thing is on that tile.
    /// </summary>
    public float PushContact(int x, int y, int z, int ux, int uy)
    {
        int near = 0;
        WalkTile tile = _replica.ShapeAt(x, y, z);
        foreach (WalkBox box in tile.Boxes)
            if (!tile.IsPane(box.Thing))
                near = Math.Max(near, ux > 0 ? -box.West : ux < 0 ? box.East : uy > 0 ? -box.South : box.North);
        return near > 0 ? MotionMath.ToTiles(near) + MotionMath.DefaultRadius : 0f;
    }

    /// <summary>DV535: how a pushed thing too slow to slide eases onto its tile (seconds: the time constant).</summary>
    public const double PushEaseSeconds = 0.1;

    /// <summary>DV535: the speed below which a pushed thing creeps onto its tile instead of sliding (tiles a second).</summary>
    public const float PushCreep = 0.5f;

    private bool _ownDrawn;
    private float _ownX, _ownY;

    /// <summary>D325: the stairs' rise under a point (DV370), for what has no body of its own: going up the flight is no level jump for <see cref="LevelRise"/>.</summary>
    public RampHeight RampOn { get; set; }

    /// <summary>Frees what is kept for an entity that despawned.</summary>
    public void Forget(long id) => _tracks.Remove(id);

    public bool TryGetPose(ReplicaEntity entity, out RenderPose pose)
    {
        if (!TrackedPose(entity, out pose))
            return false;
        pose = pose with { Posture = DrawnPosture(entity, pose) };
        return true;
    }

    // DEVIATION(DV1082): the posture a dead basic mob is drawn and picked with (BasicMobLying.DrawnPosture): lying, turned, when its picture is
    // taller than wide, else lying unturned (its picture already lies). The picture is judged by the side the mob faces (no viewer here, so the pick and the
    // drawing agree); a dead mob with no picture or no bound pictures keeps the wire's posture.
    private byte DrawnPosture(ReplicaEntity entity, RenderPose pose)
    {
        if (_pictures == null || _tablesOf == null || !BasicMobLying.IsLimpLying(entity.TypePath, pose.Posture))
            return pose.Posture;
        return BasicMobLying.DrawnPosture(entity.TypePath, pose.Posture, () => TallPicture(entity, pose.Dir));
    }

    // Memoized per look and side: the picture of a look does not change while its tables stand (a snapshot's new tables start a new memo).
    // A picture whose icon is still loading is not tall yet and is not remembered: it is asked again on a later frame.
    private bool TallPicture(ReplicaEntity entity, byte dir)
    {
        IAppearanceSource tables = _tablesOf();
        if (tables == null)
            return true;
        if (!ReferenceEquals(tables, _tallTables))
        {
            _tall.Clear();
            _tallTables = tables;
        }
        byte side = dir == 0 ? ByondDir.South : dir;
        TableRef look = entity.State.Appearance;
        if (_tall.TryGetValue((look, side), out bool tall))
            return tall;
        if (_tall.Count >= MaxTallLooks)
            _tall.Clear();
        bool? known = BasicMobLying.IsTallPicture(_pictures, tables, look, side, 0);
        if (known is not bool answer)
            return false;
        _tall[(look, side)] = answer;
        return answer;
    }

    private bool TrackedPose(ReplicaEntity entity, out RenderPose pose)
    {
        if (!_tracks.TryGetValue(entity.Id, out Track track))
        {
            track = new Track();
            _tracks[entity.Id] = track;
        }
        if (track.Frame == _frame)
        {
            pose = track.Pose;
            return track.Has;
        }
        // not drawn last frame (a model at rest in the map's batch is drawn by its pose only while it moves): what it followed then is stale
        track.Shown = track.Has && track.Frame == _frame - 1;
        if (track.Frame != _frame - 1)
        {
            track.FollowBlend = 0;
            track.Way?.Clear();
        }
        track.Frame = _frame;
        (float lift, bool followed) = (track.Lift, track.Shown && track.FollowBlend > 0);
        track.Has = Evaluate(entity, track, out track.Pose);
        if (track.Has)
            track.Pose = Carry(entity, track, track.Pose);
        if (track.OnFeet && track.FollowBlend > 0) // drawn behind its puller, not where its body is
        {
            float feet = FeetAt(track.Pose), most = (float)(DraggedLiftSpeed * _dt);
            track.Lift = followed ? Math.Clamp(feet, lift - most, lift + most) : feet;
        }
        // DEVIATION(DV1719): the own ridden vehicle's place is its rider's capsule: it is drawn where the own prediction is, not at the server's place a
        // round trip behind
        if (track.Has && IsFreeRide(entity) && OwnRides(entity.Id))
        {
            (float ox, float oy, _) = _own.RenderPosition(out track.Lift);
            track.Pose = track.Pose with { X = ox, Y = oy };
        }
        // DEVIATION(DV573): a mob buckled to an object is drawn where that object is drawn (a dragged bed and its patient, a wheelchair and its
        // rider move as one; the mob's own glide and the object's differ), the own one too, so the own eye rides with the seat
        // DEVIATION(DV890): a mob riding a mob (a carried body, a piggyback rider) is drawn where its carrier is drawn
        track.MountId = 0;
        if (track.Has && MountOf(entity) is ReplicaEntity mount && !(entity.IsOwn && IsFreeRide(mount) && OwnRides(mount.Id))
            && TryGetPose(mount, out RenderPose carrier) && carrier.Z == track.Pose.Z)
        {
            track.Pose = track.Pose with { X = carrier.X, Y = carrier.Y };
            track.MountId = mount.Id;
            (track.Lift, track.OnFeet) = _tracks.TryGetValue(mount.Id, out Track under) ? (under.Lift, under.OnFeet) : default;
        }
        if (track.Has)
        {
            // DV371: no level change is a jump (an announced ride crosses the level over its ticks, a fall eases down)
            RenderPose p = track.Pose;
            float ramp = !track.OnFeet && RampOn != null && RampOn(p.X, p.Y, p.Z, out float h) ? h : 0f;
            // DV397: a ladder's climber is drawn on the ladder
            (float px, float py) = track.Pull.Pull(p.X, p.Y, p.Z, entity.State.Ride, _renderTick, _replica.Tick, _dt, _ladderAt, _stepladderDir, entity.State.Dir, _replica.IsSolid);
            // DV416: a free motion's height above its level's floor counts as the drawn height, so its fall to the level below is no jump to ease; so does the height of a body's feet
            track.Pose = p with { X = px, Y = py, Climb = (float)track.Pull.Share, Rise = track.Rise.Rise(p.X, p.Y, p.Z, ramp + track.Lift, entity.State.Ride, _renderTick, _replica.Tick, _clock) + track.Lift, OnFeet = track.OnFeet };
        }
        pose = track.Pose;
        return track.Has;
    }

    /// <summary>
    /// DV890: the mob <paramref name="entity"/> is drawn riding this frame (its mount, version 103, drawn on its level), null when it rides none;
    /// asked after its pose (<see cref="TryGetPose"/>).
    /// </summary>
    public ReplicaEntity DrawnMount(ReplicaEntity entity)
        => entity != null && _tracks.TryGetValue(entity.Id, out Track track) && track.Frame == _frame && track.MountId != 0
            && _replica.TryGet(track.MountId, out ReplicaEntity mount) ? mount : null;

    // What a mob is buckled to by the server's word (its mount while its posture says buckled: version 103 a mob, 116 an object too), when the
    // replica has it and it is not buckled itself (no loop of two riders)
    // DV1719: a ridden vehicle that drives freely (its place comes with it; the golf cart keeps tg's steps and has none)
    /// <summary>A ridden vehicle that moves off the tile grid (DV1719): it has a continuous place of its own.</summary>
    public static bool IsFreeRide(ReplicaEntity entity) => entity.HasPos && entity.TypePath?.StartsWith("/obj/vehicle/ridden", StringComparison.Ordinal) == true;

    // Whether the own predicted body sits buckled on the entity with this id.
    private bool OwnRides(long id)
        => _own != null && _own.Active && !_own.TileDriven && _replica.TryGet(_replica.OwnEntity, out ReplicaEntity own)
            && PostureBits.IsBuckled(own.State.Posture) && RiderPose.MountId(own.State) == id;

    private ReplicaEntity MountOf(ReplicaEntity rider)
    {
        long id = RiderPose.MountId(rider.State);
        return id != 0 && _replica.TryGet(id, out ReplicaEntity mount) && !mount.IsVisual && !PostureBits.IsBuckled(mount.State.Posture) ? mount : null;
    }

    // How fast a dragged body goes up onto a bed or down from it, metres a second: faster than one is dragged up a flight of stairs.
    private const double DraggedLiftSpeed = 8;

    // How high a body stands at the place it is drawn at (metres): on the stairs, on a table, on the floor.
    private float FeetAt(in RenderPose p)
        => MotionMath.ToTiles(MotionStep.RestHeight(_replica.CollisionView, MotionMath.Quantize(p.X), MotionMath.Quantize(p.Y), p.Z, MotionParams.DefaultRun, PostureBits.IsLying(p.Posture))) * TileSpace.TileSize;

    // The mob that pulls a thing by the server's word (its mount while it is not buckled, version 116): tg's pulledby, or the puller of a mob
    // buckled to it. None for two mobs pulling each other (each walks on its own), nor for what the own body just pushed off.
    private ReplicaEntity PullerOf(ReplicaEntity thing)
    {
        EntityState s = thing.State;
        long id = s.Mount;
        if (id == 0 || id == thing.Id || PostureBits.IsBuckled(s.Posture) || thing.Id == _pushedOff && PullTarget == 0)
            return null;
        return _replica.TryGet(id, out ReplicaEntity puller) && !puller.IsVisual
            && (puller.State.Mount != thing.Id || PostureBits.IsBuckled(puller.State.Posture)) ? puller : null;
    }

    // DEVIATION(DV1082): a mob with no capsule (never player-controlled) has no sampled posture; its wire posture is kept only for a dead basic
    // mob, so that it can be drawn lying (DrawnPosture). Every other such mob is drawn standing, as before.
    private static byte UnsampledPosture(ReplicaEntity entity)
        => BasicMobLying.IsLimpLying(entity.TypePath, entity.State.Posture) ? entity.State.Posture : (byte)0;

    private bool Evaluate(ReplicaEntity entity, Track track, out RenderPose pose)
    {
        EntityState state = entity.State;
        // DEVIATION(DV416) stage 2: the own body thrown is drawn on the server's arc, the camera with it (its capsule takes no wish in the air)
        track.Lift = 0f;
        track.OnFeet = false;
        FlightArc arc = entity.FlightAt(_renderTick, out FlightArc next);
        if (!arc.IsNone && (!entity.IsOwn || arc.IsMoving && !state.Flight.IsNone)) // (the own body is the prediction's again as soon as it has landed)
            return ArcPose(entity, track, arc, out pose);
        // D151: a ghost (tile-driven, no capsule) is drawn as any entity, by tg's glide from its replicated tiles.
        if (entity.IsOwn && _own != null && _own.Active && !_own.TileDriven)
        {
            (float x, float y, int z) = _own.RenderPosition(out float height);
            MotionState predicted = _own.Predicted;
            if (!_own.Params.NoClip) // (a ghost has no feet: it is drawn up the stairs it is over, as a thing)
                (track.Lift, track.OnFeet) = (height, true);
            bool lying = predicted.Posture == Posture.Lying;
            int angle = PostureBits.IsLying(state.Posture) ? PostureBits.LyingAngle(state.Posture) : 90;
            byte posture = PostureBits.Encode(lying, lying ? angle : 0, PostureBits.IsLimp(state.Posture));
            // DV1719: a rider faces the way the vehicle under it faces (the server turns it with the vehicle), not the way the view looks
            byte ownYaw = PostureBits.IsBuckled(state.Posture) && _replica.TryGet(RiderPose.MountId(state), out ReplicaEntity ride) && IsFreeRide(ride)
                ? BillboardMath.YawOfDir(state.Dir) : MoveWish.YawByte(_own.Yaw);
            pose = new RenderPose(x, y, z, state.Dir, ownYaw, posture);
            return true;
        }
        // DEVIATION(DV403): a thing on a moving tram is drawn in the tram's frame: where it stands on the car, the car where it is at the own
        // prediction's time (the own capsule rides it there), moving evenly
        bool onTram = _replica.TryTramAt(state.HasPos ? MotionMath.TileOf(state.PosX) : state.X, state.HasPos ? MotionMath.TileOf(state.PosY) : state.Y, state.Z, _replica.Tick, out TramRide tram);
        if (entity.HasPos)
        {
            track.HadFlight = false;
            int count = entity.SampleCount;
            (int ux, int uy) = tram.Unit;
            for (int age = 0; age < count; age++)
            {
                EntitySample s = entity.Sample(age);
                int px = s.PosX, py = s.PosY;
                if (onTram && s.Z == state.Z && tram.Covers(MotionMath.TileOf(px), MotionMath.TileOf(py), tram.StepsBy(s.Tick)))
                {
                    int carried = tram.StepsBy(s.Tick) * MotionMath.SubunitsPerTile; // the sample on the car, as at the trip's start
                    px -= carried * ux;
                    py -= carried * uy;
                }
                _buffer[age] = new PoseSample(s.Tick, px, py, s.Z, s.Yaw, s.Posture, s.Height);
            }
            if (!SampleInterpolator.TryEvaluate(_buffer.AsSpan(0, count), _renderTick, _replica.Tick, _options, out SampledPose sampled, _replica.LevelHeight))
            {
                pose = default;
                return false;
            }
            (float dx, float dy) = track.Smoother.Follow(sampled.X, sampled.Y, sampled.Z, _dt);
            if (!PostureBits.IsIncorporeal(state.Posture))
                (track.Lift, track.OnFeet) = (sampled.Height * TileSpace.TileSize, true);
            if (onTram)
            {
                float steps = (float)tram.StepsAt(DrawTick());
                dx += steps * ux;
                dy += steps * uy;
            }
            pose = new RenderPose(dx, dy, sampled.Z, state.Dir, (byte)((int)MathF.Round(sampled.Yaw) & 255), sampled.Posture);
            return true;
        }
        if (onTram)
        {
            (float tx, float ty) = _replica.TramDrawShift(state.X, state.Y, state.Z, _replica.Tick, DrawTick());
            pose = new RenderPose(state.X + tx, state.Y + ty, state.Z, state.Dir, BillboardMath.YawOfDir(state.Dir), UnsampledPosture(entity));
            return true;
        }
        if (entity.SampleCount > 0)
        {
            // DV67: a tile-driven thing (one on a conveyor, a ghost) is drawn by the own body's glide along its tiles
            // (by the time since it was last drawn: a thing out of sight for a while is not evaluated every frame)
            double since = track.Drift == null ? 0 : _clock - track.DriftClock;
            track.DriftClock = _clock;
            (float ownX, float ownY) = !next.IsNone || track.Drift == null && track.HadFlight ? OwnPoint(entity) : (0f, 0f);
            if (track.Drift == null && track.HadFlight)
            {
                // DV416: from where its free motion left it to its tile
                track.Drift = TileDrift.NewGlide();
                track.Drift.Start(track.FlightEnd.X - ownX, track.FlightEnd.Y - ownY, track.FlightEnd.Z);
            }
            track.HadFlight = false;
            // (a free motion that is announced but starts only after the drawn time: it stays where that starts, not on the tile the server has it on by now)
            (double toX, double toY, int toZ) = next.IsNone ? (state.X, state.Y, state.Z) : (next.X0 - ownX, next.Y0 - ownY, next.Z);
            (float gx, float gy, int gz) = TileDrift.Step(track.Drift ??= TileDrift.NewGlide(), toX, toY, toZ, since, state.GlideSize);
            pose = new RenderPose(gx, gy, gz, state.Dir, BillboardMath.YawOfDir(state.Dir), UnsampledPosture(entity)); // a mob with an AI turns by its dir
            return true;
        }
        pose = default;
        return false;
    }

    /// <summary>DV416: how long (seconds) a thing takes to come onto the path of a free motion that it was drawn beside when that took over.</summary>
    public const double JoinSeconds = 0.4;

    /// <summary>DV416: farther than this (tiles) from where it was drawn, a free motion starts in another place, not beside it.</summary>
    public const float JoinReach = 3f;

    // DEVIATION(DV416): a thing in free motion (a throw's arc, a fall, a slide) or resting where one left it is drawn on the server's own
    // segment at the render time. Where it was drawn beside that until now (by the glide, which trails the server's tile, or on along the old
    // segment, when the new one came late), it goes on from there and comes onto the segment's path. When it ends the tile glide starts from the point last drawn
    private bool ArcPose(ReplicaEntity entity, Track track, FlightArc arc, out RenderPose pose)
    {
        EntityState state = entity.State;
        (double fx, double fy, double fl) = arc.At(_renderTick);
        if (!track.Shown)
            track.Join = 0;
        else if (!track.HadFlight || track.Arc != arc)
        {
            // the drawn point and the new segment's at one time: when it starts, or in the last frame, when it came later than that
            double when = _lastRenderTick, up = 0;
            (float ownX, float ownY) = track.HadFlight ? (0f, 0f) : OwnPoint(entity);
            (double fromX, double fromY) = (track.Pose.X + ownX, track.Pose.Y + ownY);
            if (track.HadFlight)
            {
                when = Math.Max(when, Math.Min(arc.StartTick, _renderTick));
                (fromX, fromY, up) = track.Arc.At(when);
                float still = Eased(track.Join);
                (fromX, fromY) = (fromX + track.JoinX * still, fromY + track.JoinY * still);
                up += track.JoinLift * still + (track.Arc.Z - arc.Z) * FlightArc.PixelsPerTile - arc.At(when).Lift;
            }
            (double toX, double toY, _) = arc.At(when);
            (track.JoinX, track.JoinY, track.JoinLift) = ((float)(fromX - toX), (float)(fromY - toY), (float)up);
            track.Join = Math.Abs(track.Pose.Z - arc.Z) <= 1 && Apart(track.JoinX, track.JoinY, 0, 0) <= JoinReach ? 1 : 0;
            track.FollowBlend = 0;
        }
        track.Join = Math.Max(0, track.Join - _dt / JoinSeconds);
        float beside = Eased(track.Join), x = (float)fx + track.JoinX * beside, y = (float)fy + track.JoinY * beside;
        track.Drift = null;
        track.Arc = arc;
        track.FlightEnd = (x, y, arc.Z);
        track.HadFlight = true;
        track.Lift = (float)((fl + track.JoinLift * beside) * TileSpace.LevelHeight / FlightArc.PixelsPerTile);
        byte yaw = entity.HasPos ? state.Yaw : BillboardMath.YawOfDir(state.Dir);
        pose = new RenderPose(x, y, arc.Z, state.Dir, yaw, state.Posture);
        return true;
    }

    // Where on its tile an item lies (tiles off its middle): its picture is drawn that far off a tile's pose, and a free motion starts from there.
    private (float X, float Y) OwnPoint(ReplicaEntity entity)
        => PropKinds.IsItem(entity.TypePath) && _replica.TryGetAppearance(entity.State.Appearance, out AppearanceEntry look) ? (look.PixelX / 32f, look.PixelY / 32f) : (0f, 0f);

    // DEVIATION(DV533): a pulled thing is drawn following its puller's drawn body along the way that body went, tg's one tile behind it: a
    // capsule walking at an angle makes tg step the pulled thing along a staircase at uneven times (into each tile the puller leaves), which its
    // own glide or slide drew in jerks about a step behind that tile, two tiles from the puller. It goes where the puller went, so it turns a
    // corner as he did instead of cutting it. It starts following where it is drawn (a pull that starts farther apart is taken in as the puller
    // walks) and eases out of it; while the puller stands it glides onto its own tile at tg's glide size, as tg draws a step of its own (a
    // click that moves the pulled thing a tile, Move_Pulled).
    // DEVIATION(DV535): what the own body pushes is drawn no nearer it than the capsule's edge: its glide trails the server's tile, which tg
    // steps a tile ahead of the pusher, so it was drawn inside the body.
    private RenderPose Carry(ReplicaEntity entity, Track track, RenderPose pose)
    {
        EntityState s = entity.State;
        if (!entity.IsOwn && (s.X, s.Y, s.Z) != track.TrailTile)
        {
            (int ax, int ay, int az) = track.TrailTile;
            int sx = s.X - ax, sy = s.Y - ay;
            track.TrailTile = (s.X, s.Y, s.Z);
            if (az == s.Z && Math.Abs(sx) + Math.Abs(sy) == 1 && !entity.HasPos && (entity.ServerState.Flags & EntityFlags.Pushable) != 0 && _ownDrawn)
            {
                // a step away from the own body right behind it (as the prediction has it) is tg's PushAM, which stops a pull of the thing
                MotionState me = _own.Predicted;
                if (me.Z == s.Z && ((me.TileX, me.TileY) == (ax - sx, ay - sy) || (me.TileX, me.TileY) == (ax, ay)))
                {
                    if (track.PushDir != (sx, sy))
                        (track.PushAlong, track.PushSpeed) = (float.NaN, 0f); // a new push starts where it is drawn
                    track.PushDir = (sx, sy);
                    if (entity.Id == PullTarget)
                        _pushedOff = entity.Id;
                }
            }
            // it stepped another way than the own body pushed it: that push is over (it is pulled back, or someone else moves it)
            if (track.PushDir != (0, 0) && track.PushDir != (sx, sy))
                track.PushDir = (0, 0);
        }
        // the drawn body walks on through its cell in the tick in progress: the push starts there, before the frame that makes it
        if (!entity.IsOwn && track.PushDir == (0, 0) && _own?.PushingAhead is var (px, py, pz, pdx, pdy) && (s.X, s.Y, s.Z) == (px, py, pz)
            && !entity.HasPos && (entity.ServerState.Flags & EntityFlags.Pushable) != 0)
            (track.PushDir, track.PushAlong, track.PushSpeed) = ((pdx, pdy), float.NaN, 0f);
        ReplicaEntity puller = PullerOf(entity);
        // pulled with the own body no longer behind it: an old push must not hold it (it was drawn creeping after its puller, or ahead of him)
        if (puller != null && track.PushDir != (0, 0) && !OwnBehind(s, track.PushDir))
            track.PushDir = (0, 0);
        if (puller != null || track.FollowBlend > 0)
            pose = Follow(entity, track, pose, puller);
        if (track.PushDir != (0, 0))
            pose = PushedOut(track, s, pose);
        return pose;
    }

    // Whether the own body stands where it pushes a thing on (s) along (ux, uy) from: the tile behind it, or the one before.
    private bool OwnBehind(EntityState s, (int X, int Y) push)
    {
        if (!_ownDrawn)
            return false;
        MotionState me = _own.Predicted;
        (int ux, int uy) = push;
        return me.Z == s.Z && ((me.TileX, me.TileY) == (s.X - ux, s.Y - uy) || (me.TileX, me.TileY) == (s.X - 2 * ux, s.Y - 2 * uy));
    }

    // The share of a follow's drawing left at `blend` of its way out, eased at both ends.
    private static float Eased(double blend) => (float)(blend * blend * (3 - 2 * blend));

    private static float Apart(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    private RenderPose Follow(ReplicaEntity entity, Track track, RenderPose pose, ReplicaEntity puller)
    {
        EntityState s = entity.State;
        RenderPose p = default;
        // tg keeps it in the next tile or the puller's own; two while the replica has one of their steps and not the other
        bool follows = puller != null && !track.HadFlight && s.Z == puller.State.Z
            && Math.Max(Math.Abs(s.X - puller.State.X), Math.Abs(s.Y - puller.State.Y)) <= 2
            && TryGetPose(puller, out p) && p.Z == pose.Z;
        if (!follows)
        {
            track.FollowBlend = Math.Max(0, track.FollowBlend - _dt / FollowBlendSeconds);
            float left = Eased(track.FollowBlend);
            return pose with { X = pose.X + (track.FollowX - pose.X) * left, Y = pose.Y + (track.FollowY - pose.Y) * left };
        }
        List<(float X, float Y)> way = track.Way ??= new();
        if (track.FollowBlend < 1 || track.FollowPuller != puller.Id || way.Count < 2)
        {
            // it starts where it is drawn, the rope as long as it is there
            float w = Eased(track.FollowBlend);
            (float x0, float y0) = (pose.X + (track.FollowX - pose.X) * w, pose.Y + (track.FollowY - pose.Y) * w);
            way.Clear();
            way.Add((x0, y0));
            way.Add((p.X, p.Y));
            (track.FollowBlend, track.FollowPuller, track.Stood, track.RopeLength) = (1, puller.Id, 0, Math.Max(Rope, Apart(x0, y0, p.X, p.Y)));
            track.LandTile = (s.X, s.Y);
        }
        float moved = Apart(way[^1].X, way[^1].Y, p.X, p.Y);
        bool walks = _dt > 0 && moved > RestSpeed * _dt;
        track.Stood = walks ? 0 : track.Stood + _dt;
        if (walks)
            way.Add((p.X, p.Y));
        (float hx, float hy) = way[0];
        if (track.Stood <= LandSeconds)
            track.LandTile = (s.X, s.Y);
        bool stepped = track.LandTile != (s.X, s.Y); // tg moved it while its puller stands
        if (stepped || track.Stood > SettleDelaySeconds || Apart(hx, hy, p.X, p.Y) < RopeSlack)
        {
            float gx = s.X - hx, gy = s.Y - hy, g = MathF.Sqrt(gx * gx + gy * gy);
            if (stepped && g > 1e-4f)
            {
                // onto the tile tg moved it to, at tg's glide size
                float step = MathF.Min(g, (s.GlideSize > 0 ? s.GlideSize : 8f) / 32f * MotionMath.TicksPerSecond * (float)_dt);
                (hx, hy) = (hx + gx / g * step, hy + gy / g * step);
            }
            else if (track.Stood > SettleDelaySeconds)
            {
                // the puller has stood a while: it settles onto its tile's middle
                float share = g < 0.002f ? 1f : (float)(1 - Math.Exp(-_dt / SettleSeconds));
                (hx, hy) = (hx + gx * share, hy + gy * share);
            }
            // the way between them is forgotten: a rope from here
            way.Clear();
            way.Add((hx, hy));
            way.Add((p.X, p.Y));
            track.RopeLength = Math.Max(Rope, Apart(hx, hy, p.X, p.Y));
        }
        else
        {
            // the way is taken in from its far end until it is as long as the rope
            track.RopeLength = Math.Max(Rope, track.RopeLength - RopeReel * moved);
            float excess = -track.RopeLength;
            for (int i = 1; i < way.Count; i++)
                excess += Apart(way[i - 1].X, way[i - 1].Y, way[i].X, way[i].Y);
            while (excess > 0)
            {
                (float ax, float ay) = way[0];
                (float bx, float by) = way[1];
                float part = Apart(ax, ay, bx, by);
                if (part <= excess && way.Count > 2)
                {
                    way.RemoveAt(0);
                    excess -= part;
                    continue;
                }
                float k = part > 1e-6f ? MathF.Min(1f, excess / part) : 1f;
                way[0] = (ax + (bx - ax) * k, ay + (by - ay) * k);
                break;
            }
        }
        (track.FollowX, track.FollowY) = way[0];
        return pose with { X = track.FollowX, Y = track.FollowY };
    }

    // DV535: along the push it is kept off the body while the body is in its row, and slides on by its own speed, slowed evenly to stop on its
    // tile (tg's step puts it up to a tile ahead of the body's touch, so it goes on a little when the body stops); across the push it is drawn as its glide has it. It is let go once it and its glide
    // are on the tile and the body no longer stands behind it (in the tile it pushes from or the one before).
    private RenderPose PushedOut(Track track, EntityState s, RenderPose pose)
    {
        (int ux, int uy) = track.PushDir;
        bool alongX = ux != 0;
        int dir = ux + uy;
        float glide = alongX ? pose.X : pose.Y, tile = alongX ? s.X : s.Y;
        // a new push starts where it is drawn this frame, which already has this frame's move: it slides on from the next
        bool starts = float.IsNaN(track.PushAlong);
        if (starts)
            (track.PushAlong, track.PushContact) = (glide, 0f);
        // its box is on its tile, or on the one it comes from until the frame that pushes it is stepped
        if (PushContact(s.X, s.Y, s.Z, ux, uy) is > 0f and var near || (near = PushContact(s.X - ux, s.Y - uy, s.Z, ux, uy)) > 0f)
            track.PushContact = near;
        float before = track.PushAlong, left = (tile - before) * dir;
        float glideSpeed = (s.GlideSize > 0 ? s.GlideSize : 8f) / 32f * MotionMath.TicksPerSecond;
        if (!starts && left > 0.001f && _dt > 0)
        {
            // it slides on by its own speed (at most its glide's), slowed evenly to stop on its tile; one too slow for that creeps there
            float speed = MathF.Min(track.PushSpeed, glideSpeed);
            if (speed > PushCreep)
            {
                speed = MathF.Max(0f, speed - speed * speed / (2f * left) * (float)_dt);
                track.PushAlong += dir * MathF.Min(left, speed * (float)_dt);
            }
            else
                track.PushAlong += dir * MathF.Min(PushCreep * (float)_dt, left * (float)(1 - Math.Exp(-_dt / PushEaseSeconds)));
        }
        else if (!starts && left < -0.001f && _dt > 0)
            track.PushAlong += dir * MathF.Max(left, -PushCreep * (float)_dt); // drawn past its tile for a push that did not come: back to it
        // (only from behind it: a body ahead of it in its row does not push it, and it was drawn carried before that body)
        float contact = track.PushContact > 0f ? track.PushContact : 0.5f + MotionMath.DefaultRadius;
        if (_ownDrawn && (alongX ? MathF.Abs(pose.Y - _ownY) : MathF.Abs(pose.X - _ownX)) < contact && (tile - (alongX ? _ownX : _ownY)) * dir > 0)
        {
            float off = (alongX ? _ownX : _ownY) + dir * contact;
            track.PushAlong = dir > 0 ? MathF.Max(track.PushAlong, off) : MathF.Min(track.PushAlong, off);
        }
        if (_dt > 0)
            track.PushSpeed = Math.Clamp((track.PushAlong - before) * dir / (float)_dt, 0f, glideSpeed);
        bool behind = OwnBehind(s, track.PushDir);
        if (!behind && MathF.Abs(glide - tile) < 0.01f && MathF.Abs(track.PushAlong - tile) < 0.01f)
        {
            track.PushDir = (0, 0);
            return pose;
        }
        return alongX ? pose with { X = track.PushAlong } : pose with { Y = track.PushAlong };
    }

    // DV403: the time a tram's riders are drawn at: the own prediction's (its newest frame's tick and the share of the next one), so a rider
    // and the own capsule on one car keep their places; the render time without an own capsule
    private double DrawTick()
        => _own != null && _own.Active && !_own.TileDriven ? _replica.TickOfFrame(_own.NewestSeq) + _own.Phase : _renderTick;

    /// <summary>Adds to <paramref name="into"/> every mob that has a pose, as a candidate for the camera ray (the own mob included; the pick excludes it).</summary>
    public void GatherMobs(List<PickCandidate> into)
    {
        into.Clear();
        foreach (ReplicaEntity entity in _replica.Entities)
        {
            if (!entity.IsMob() || !TryGetPose(entity, out RenderPose pose))
                continue;
            into.Add(new PickCandidate(entity.Id, pose.X, pose.Y, pose.Z, PostureBits.IsLying(pose.Posture)));
        }
    }

    private sealed class Track
    {
        public long Frame = -1;
        public bool Has;
        public RenderPose Pose;
        public readonly PoseSmoother Smoother = new();
        public OwnGlide Drift;
        public double DriftClock;
        public readonly LevelRise Rise = new();
        public readonly LadderPull Pull = new();
        public float Lift; // how high it is above its level's floor this frame, metres: in free motion (DV416), or a body's feet
        public bool OnFeet; // a body: Lift is the height of its feet, on whatever it stands
        public bool Shown; // it was drawn in the last frame
        public bool HadFlight; // DV416: it was in free motion when last drawn
        public FlightArc Arc; // DV416: the segment it was drawn along then
        public float JoinX, JoinY, JoinLift; // DV416: how far beside its segment it was drawn when that took over (tiles, tile pixels of height: stairs take it up at once)
        public double Join; // DV416: how much of that is left (1: all)
        public (float X, float Y, int Z) FlightEnd; // DV416: where it was then
        public (int X, int Y, int Z) TrailTile; // DV535: its server tile when last drawn
        public List<(float X, float Y)> Way; // DV533: where its puller went, from where it is drawn to the puller
        public float FollowX, FollowY; // DV533: where it is drawn following
        public double FollowBlend; // DV533: how much of that is drawn (1: following)
        public long FollowPuller; // DV533: whom it follows
        public float RopeLength; // DV533: how far behind along the way it is drawn now
        public double Stood; // DV533: how long its puller has stood (seconds)
        public (int X, int Y) LandTile; // DV533: its server tile when its puller stopped
        public (int X, int Y) PushDir; // DV535: the own body's push of it, else (0, 0)
        public float PushAlong = float.NaN; // DV535: where it is drawn along the push
        public float PushSpeed; // DV535: its speed along the push, tiles a second
        public float PushContact; // DV535: how near the body it is drawn, 0 until its box is known
        public long MountId; // DV573, DV890: what it is drawn riding this frame, 0 for none
    }
}
